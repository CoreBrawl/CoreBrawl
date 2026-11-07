# M3 GameManager와 승패 판정

계획: `Docs/shin/plan/Team1_Network_GameSystem_Plan.md` M3.

브랜치: `feature/net-gamemanager`. M2 커밋 `8d75977`에서 분기했고, 이번 작업은 아직 커밋하지 않았다.

## 작업 내용

- **M2 커밋:** M2 작업을 `feature/net-player`에 `8d75977`로 커밋했다.
  - 제외한 파일: 줄바꿈만 바뀐 설정 파일, 에디터가 자동으로 넣은 `ProjectSettings.asset`의 iOS 설정 3줄
- **`MatchRules.cs` (신규):** NGO 없이 도는 매치 규칙. 카운트다운 3초, Stock, Ring Out, 1초 리스폰 보호, 승자, 재대결 투표를 담는다.
- **`GameManager.cs` (신규):** Game 씬에 배치한 NetworkObject.
  - Host가 `MatchRules`를 돌리고 `Phase`, `WinnerSlot`, `CountdownEndTime`을 NetworkVariable로 공유한다.
  - `ServerReportRingOut`, `RequestRematchRpc`, `CanAct`를 제공한다.
- **`TemporaryMatchHud.cs` (신규):** 임시 IMGUI HUD.
  - Stock과 Damage %, 카운트다운, 승자를 표시한다.
  - R은 재대결, Esc는 나가기.
- **`PlayerNetworkState.RespawnRpc`:** Host가 지시하면 Owner가 속도를 0으로 만들고 스폰 지점으로 순간이동한다. Host만 호출할 수 있다.
- **`PlayerSpawner`:** 두 명을 스폰하면 매치를 시작한다.
- **`TemporaryPlayerMover`:** `CanAct`가 false면 이동과 점프를 막는다.
- **`CoreBrawlNetworkSetup`:**
  - Game 씬에 GameManager와 임시 HUD를 추가한다.
  - 씬에 배치한 NetworkObject의 네트워크 ID를 다시 계산하고, 0이면 중단한다.
  - 매치 규칙 검사 13개를 추가했다.
- **`Bootstrap` 자동 점검:**
  - Host가 왼쪽 끝으로 세 번 걸어 떨어진다.
  - 결과 화면에서 양쪽이 재대결을 요청한다.
  - 보고서에 단계, 승자, Stock을 기록한다.
- **문서:** README, 계획서 M3 체크, 팀원 2용 `M2_Player_Prefab_Guide.md`에 입력 잠금, Ring Out 보고, 리스폰 사용법을 추가했다.

## 판단

- **Death Zone:** 팀원 2 담당이라 임시로 프로토타입 경계(`|x| > 13.8`, `y < -7.5`, `y > 11`)를 GameManager가 검사한다. `shortcut:` 주석으로 표시했다.
- **Stock 이중 감소 방지:** 리스폰 완료 응답 대신 1초 보호 시간으로 막는다. RPC와 위치 동기화 메시지의 도착 순서를 보장할 수 없어 응답 방식은 더 복잡하기 때문이다.
- **첫 매치의 리스폰:** 시작할 때는 리스폰을 보내지 않는다. 막 스폰된 캐릭터는 이미 스폰 지점에 있고, NGO는 스폰 직후의 Teleport를 권하지 않는다. 재대결에서만 리스폰한다.
- **로비 복귀:** 로비가 없어 M4로 넘겼다. 지금은 Esc로 방을 나가 타이틀로 돌아간다. 전투 중 상대가 나가는 경우도 M2와 같이 타이틀로 복귀한다.
- **프로토타입 삭제:** 새 구조에 전투가 들어와 기능이 같아진 뒤로 미뤘다.
- **임시 HUD 문구:** IMGUI 기본 글꼴의 한글 표시를 보장할 수 없어 영어로 썼다.
- **씬 배치 NetworkObject의 ID:** 처음 저장하기 전에는 계산되지 않는다. 그래서 저장 후 NGO 내부의 `OnValidate`를 다시 호출해 계산한다.

## 검증 결과

Unity 6000.3.27f1 batchmode, 같은 PC의 빌드 프로세스 두 개, `127.0.0.1` 기준.

- `Setup Network Scenes`: 성공. `Run Network Checks` 36개 통과(M2 23개 + 매치 규칙 13개).
- Game 씬 GameManager의 네트워크 ID: `2756294508` (0 아님)
- Windows 빌드 성공, 오류 0개
- 자동 점검(Host 시간 기준). 양쪽 보고서의 단계, Stock, 승자가 일치한다.
  - 2초: Game 씬, WaitingForPlayers
  - 3~5초: Countdown, 6초: Fighting
  - 9초: 두 캐릭터가 중앙으로 이동
  - 11~16초: P1이 세 번 떨어짐. Stock 3 → 2 → 1 → 0. 떨어질 때마다 스폰 지점 x = -4로 리스폰
  - 17초: MatchOver, P2 승리
  - 20초: 양쪽 재대결 요청 → 21초 Countdown, Stock 3/3, 두 캐릭터 모두 스폰 지점으로 복귀(P2 1.29 → 4.00이므로 Client 소유 캐릭터의 리스폰 RPC도 동작)
  - 24초: Fighting
  - 26초: Host 종료 → Client가 `방장과 연결이 끊겼습니다`로 타이틀 복귀
- 두 실행 로그에 예외와 오류 없음

## 검증하지 못한 항목

- **Client 소유 캐릭터의 Ring Out:** 자동 점검에서는 Host 캐릭터만 떨어진다. 이중 감소 방지가 실제로 필요한 쪽은 이쪽이다.
- **화면 확인:** 임시 HUD 표시, R과 Esc 키 입력. 자동 점검은 화면 없이 RPC를 직접 호출한다.
- **재대결 반복:** 3회 연속 재대결(완료 기준). 자동 점검은 1회다.
- **두 PC 간 테스트:** M0부터 미실시.

## 남은 일

- 커밋하지 않았다.
- 화면을 띄워 Client 캐릭터 낙하, HUD, R과 Esc를 확인한다.
- 두 PC 테스트
- 팀원 2에게 안내서 변경(입력 잠금, Ring Out 보고, 리스폰) 공유
