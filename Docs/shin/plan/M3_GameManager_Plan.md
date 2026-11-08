# M3. GameManager + 승패

- 상위 계획: `Team1_Network_GameSystem_Plan.md` §7 M3
- 대응: 기획서 §17 6단계. 담당 범위는 GameManager, 승패 판정
- 상태: **구현 완료.** 로비 복귀는 M4로 넘겼고, 프로토타입 정리는 미뤘다
- 기록: `Docs/shin/walkThrough/2026-11-03_M3_GameManager_승패판정.md`
- 커밋: `e6da616` (`develop`에 포함)

---

## 1. 목표

Host가 매치 진행(카운트다운, Stock, Ring Out, 승패, 재대결)을 결정하고, 양쪽이 같은 결과를 보게 한다.

## 2. 설계

### 상태 머신

```text
WaitingForPlayers ──두 명 스폰 완료──▶ Countdown(3초) ──▶ Fighting
        ▲                                                   │ 한쪽 Stock 0
        │                              둘 다 재대결 요청      ▼
        └──────────── (M4) 로비 복귀 ◀──────────────────  MatchOver
                                       └──────────▶ Countdown (재대결)
```

### 역할 분리

| 파일 | 역할 |
|---|---|
| `Manager/MatchRules.cs` | NGO 없는 순수 규칙. 시간은 NGO 서버 시간(초). 에디터 검사 대상 |
| `Manager/GameManager.cs` | Game 씬에 배치한 NetworkObject. Host가 `MatchRules`를 실행하고 결과를 NetworkVariable로 공개 |
| `Manager/TemporaryMatchHud.cs` | 임시 IMGUI HUD. 팀원 3의 HUD와 결과 화면으로 교체 |

### 공개 값과 호출

| 이름 | 종류 | 설명 |
|---|---|---|
| `Phase` | `NetworkVariable<MatchPhase>` | 현재 단계 |
| `WinnerSlot` | `NetworkVariable<int>` | -1이면 미정 |
| `CountdownEndTime` | `NetworkVariable<double>` | 종료 시각. 매 틱 보내지 않고 각자 `ServerTime`으로 남은 시간을 계산 |
| `CanAct` | static bool | Fighting일 때만 true. 이동과 공격이 확인한다 |
| `ServerStartMatch(respawn)` | Host 호출 | Stock 3, Damage 0, 궁극기 해제. 재대결일 때만 리스폰 |
| `ServerReportRingOut(clientId)` | Host 호출 | 팀원 2의 Death Zone이 호출한다 |
| `RequestRematchRpc()` | Owner → Host | 두 명 모두 요청하면 재시작 |
| `PlayerNetworkState.RespawnRpc(pos)` | Host → Owner | 속도 0, Teleport, 방향 설정 |

### 규칙의 세부 사항

- **Stock 이중 감소 방지:** Ring Out을 처리한 뒤 1초 동안 같은 플레이어의 보고는 무시한다. Host는 리스폰한 캐릭터를 몇 틱 동안 이전 위치에서 본다. RPC와 위치 메시지의 도착 순서를 보장할 수 없어서, 리스폰 완료 응답을 받는 방식은 쓰지 않는다.
- Fighting이 아닐 때 온 Ring Out 보고는 무시한다. MatchOver 이후의 보고도 여기에 포함된다.
- 첫 매치는 리스폰하지 않는다. 막 스폰된 캐릭터는 이미 스폰 지점에 있다.
- 동시 Ring Out은 Host가 먼저 처리한 쪽의 Stock이 줄어든다 (D5).
- **임시 Death Zone:** `|x| > 13.8`, `y < -7.5`, `y > 11`을 GameManager가 검사한다. `shortcut:` 주석으로 표시했고, 팀원 2의 Death Zone이 들어오면 교체한다.

## 3. 작업 목록

- [x] 상태 머신, `CanAct` 입력 잠금
- [x] `ServerReportRingOut`: Stock 감소, Damage 초기화, 리스폰 지시, Stock 0이면 MatchOver
- [x] 1초 리스폰 보호
- [x] MatchOver 이후 보고 무시
- [x] 재대결: 두 명 동의 시 씬을 유지하고 초기화
- [x] 임시 HUD: Stock, Damage %, 카운트다운, 승자. R은 재대결, Esc는 나가기
- [x] `CoreBrawlNetworkSetup`: GameManager와 HUD 배치, 씬에 배치한 NetworkObject의 ID 재계산(0이면 중단), 매치 규칙 검사 13개
- [x] 자동 점검: Host가 세 번 떨어진 뒤 양쪽이 재대결 요청
- [ ] 로비 복귀 → **M4**
- [ ] 프로토타입 정리 → **새 구조에 전투가 들어온 뒤로 연기** (팀원 2 작업 필요)
  - 삭제 대상: `CoreBrawlGame`, `ArenaPresentation`, `ArenaScenePreview`, `CoreBrawl.unity`, `CoreBrawlSceneSetup.cs`, `CoreBrawlBuild.RunChecks`의 해당 부분
  - `ArenaSimulation`은 팀원 2가 수치를 옮긴 뒤 삭제

## 4. 완료 기준과 결과

| 기준 | 결과 |
|---|---|
| 두 PC에서 Stock 3개를 다 쓸 때까지 1판, 양쪽 결과 일치 | **같은 PC 자동 점검만 통과.** 단계, Stock, 승자가 양쪽 보고서에서 일치한다 |
| 재대결 3회 연속 정상 | **1회만 확인** |

자동 점검 시간표(Host 기준): 3초 Countdown, 6초 Fighting, 11~16초 P1이 세 번 떨어짐(Stock 3 → 0), 17초 P2 승리, 20초 재대결, 21초 Countdown(Stock 3/3, 두 캐릭터 모두 스폰 지점), 26초 Host 종료.

## 5. 남은 일

- Client 소유 캐릭터의 Ring Out 확인. 이중 감소 방지가 실제로 필요한 쪽인데, 자동 점검에서는 Host 캐릭터만 떨어진다
- 화면을 띄워 HUD, R, Esc 확인
- 재대결 3회 반복
- 두 PC 간 테스트
- 팀원 2에게 입력 잠금, Ring Out 보고, 리스폰 사용법 공유
