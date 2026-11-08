# M1. 연결 기반

- 상위 계획: `Team1_Network_GameSystem_Plan.md` §7 M1
- 대응: 기획서 §17 2단계. 담당 범위는 Host/Client, IP 접속, NetworkManager, Transport
- 상태: **구현 완료.** 두 PC 검증은 아직 하지 않았다
- 기록: `Docs/shin/walkThrough/2026-11-03_M1_연결기반_구현.md`
- 브랜치: `feature/net-connection`, 커밋 `f2e7ba2` (`develop`에 포함)

---

## 1. 목표

타이틀 UI의 `방 만들기`와 `접속`이 실제 NGO 연결로 동작하게 한다. 연결 코드는 프로토타입 `CoreBrawlGame`에서 떼어 낸다.

## 2. 설계

### 씬과 빌드 순서

```text
Bootstrap(0) → Title(1) → Lobby(2) → Game(3) → CoreBrawl(4, 프로토타입. 정리 전까지 유지)
```

- Bootstrap 루트에 NetworkManager, UnityTransport, `ConnectionManager`, `Bootstrap`을 둔다. 루트에 있으므로 NGO가 DontDestroyOnLoad로 유지한다.
- Lobby와 Game은 이 단계에서는 빈 씬이다.
- 에디터에서 Title을 열고 Play하면 `playModeStartScene`으로 Bootstrap부터 시작한다.

### 파일

| 파일 | 역할 |
|---|---|
| `Network/ConnectionManager.cs` | 상태 머신, `CreateRoom` / `Join` / `Leave`, 접속 승인, 종료 사유 |
| `Network/ConnectionRules.cs` | 승인 규칙과 거절 사유 문구 (NGO 의존 없음) |
| `Network/LocalAddressProvider.cs` | 표시용 LAN IP 필터 |
| `Network/SceneFlow.cs` | 씬 이름 상수, 씬 전환 |
| `Network/Bootstrap.cs` | Title 로드, 자동 점검 옵션 |
| `Editor/CoreBrawlNetworkSetup.cs` | 씬 생성, Build Settings 순서, `Run Network Checks` |

### 연결 상태

```text
Offline ─CreateRoom→ StartingHost ─성공→ Hosting ─Leave→ ShuttingDown ─OnClientStopped→ Offline
Offline ─Join→ Connecting ─접속→ Connected ─끊김/Leave→ ShuttingDown → Offline
```

- `ShuttingDown` 동안에는 새 연결을 시작하지 않고 안내 문구를 낸다. `Shutdown()`이 바로 끝나지 않기 때문이다.
- `StateChanged(state, reason)`의 `reason`이 화면에 표시할 한국어 문구다.

### 접속 승인

| 순서 | 조건 | 결과 |
|---|---|---|
| 1 | 빌드 버전 다름 (`ConnectionData`에 `Application.version`) | `VERSION_MISMATCH` |
| 2 | `MatchInProgress` | `MATCH_IN_PROGRESS` |
| 3 | 승인 인원 2명 이상 | `ROOM_FULL` |

- 인원은 `ConnectedClientsIds`가 아니라 직접 관리하는 `admitted` 집합으로 센다. NGO가 승인을 다음 업데이트에 반영하므로, 동시에 들어온 요청 둘이 모두 빈자리로 판단할 수 있다.
- `CreatePlayerObject = false`. 플레이어는 M2에서 직접 스폰한다.

### 전송 설정

| 값 | 설정 | 이유 |
|---|---|---|
| `ConnectTimeoutMS` × `MaxConnectAttempts` | 1000 × 9 | 실패까지 10초 이내. 10회면 11.38초가 걸렸다 |
| `DisconnectTimeoutMS` | 5000 | 기본 30초면 Host가 꺼진 뒤 Client가 오래 멈춘다 |

Inspector 값은 실행할 때 덮어쓰이므로 `ConnectionManager` 상수에 둔다.

## 3. 작업 목록

- [x] Bootstrap 씬, NetworkManager와 UnityTransport 배치
- [x] Build Settings 순서 지정, `CoreBrawlBuild`가 `EditorBuildSettings.scenes`로 빌드하게 변경
- [x] `CoreBrawlGame.Boot()` 제거, 프로토타입은 `-corePrototype`으로 실행
- [x] `ConnectionManager` 상태 머신, 승인, 전송 설정
- [x] `ModeSelectionScreen.CreateRoom`, `LanJoinDialog.Submit` 연결, 실패 사유 표시
- [x] `CoreBrawlLanSetup.CheckNavigation`이 실제 Host를 시작하지 않게 수정
- [x] `LocalAddressProvider`: 동작 중이고 게이트웨이가 있는 Ethernet과 Wi-Fi 주소만 표시
- [x] 자동 점검 옵션 `-coreSmoke`, `-coreHost`, `-coreJoin <ip>`, `-coreReport <path>`

## 4. 완료 기준과 결과

| 기준 | 결과 |
|---|---|
| 방 만들기 → 다른 PC에서 IP 입력 → 접속 | **미검증.** 같은 PC `127.0.0.1`만 성공 |
| 잘못된 IP는 10초 안에 실패 문구 | 통과 (10.08초, Title 로드 시간 포함) |
| 3번째 접속을 사유와 함께 거절 | 통과 (`방이 가득 찼습니다`) |
| 자동 점검 옵션 유지 | 통과 |

그 밖의 결과: 같은 포트로 Host를 두 번 시작하면 `방을 만들 수 없습니다`. Host를 강제 종료하면 Client에 `방장과 연결이 끊겼습니다`가 표시된다.

## 5. 남은 일

- 서로 다른 두 PC 간 접속 (M0부터 미실시)
- 타이틀 버튼을 실제로 클릭하는 경로 확인. 자동 점검은 `ConnectionManager`를 직접 호출한다
- 버전이 다른 빌드로 실제 접속해 거절 확인. 지금은 규칙 검사만 통과했다
