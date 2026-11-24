# 팀원 1 구현 계획: 네트워크 / 게임 시스템

- 작성일: 2026-11-01
- 기준: `develop` 브랜치 `bff5d74`, NGO 2.13.3, Unity Transport 2.7.4
- 근거 문서: `Docs/GameDesign.md` §2, §3, §11~13, §17~19, §22
- API와 기본값은 프로젝트에 설치된 패키지 소스에서 확인했다.

---

## 1. 요약

**0부터 만드는 일이 아니다.** LAN 프로토타입이 이미 돌아간다. 다만 기획서의 구조와 다르다.

- 지금은 `CoreBrawlGame` 하나가 연결, 로비, 입력, 스냅샷 전송을 모두 맡고, `ArenaSimulation`이 전투 전체를 숫자로 계산한다.
- NetworkObject, NetworkVariable, RPC, 플레이어 프리팹, 씬 전환은 하나도 쓰지 않는다.
- 새 타이틀 UI는 네트워크에 연결되어 있지 않다. `방 만들기`와 `접속` 버튼은 안내 문구만 띄운다.

따라서 팀원 1의 실제 일은 세 가지다.

1. 연결 코드를 `CoreBrawlGame`에서 분리하고, 타이틀 UI에 붙인다.
2. 플레이어 프리팹과 NGO 동기화 기반을 먼저 만들어 **팀원 2가 전투를 올릴 자리**를 마련한다.
3. GameManager, 승패, 로비, 씬 흐름을 완성한다.

**가장 먼저 팀원 2와 합의할 것:** 프로토타입 구조를 버리고 NGO 정식 구조로 옮기는 결정(D1). 팀원 2의 작업 방식이 바뀐다.

---

## 2. 담당 항목별 현재 상태

| 담당 항목 | 상태 | 현재 코드 | 남은 일 |
|---|---|---|---|
| Netcode for GameObjects | 부분 | `CoreBrawlGame.cs:115-135` CustomMessaging + JSON만 사용 | NetworkObject / NetworkVariable / RPC로 전환 |
| Unity Transport | 동작 | UDP 7777 (`CoreBrawlGame.cs:83`) | 타임아웃 조정 |
| Host / Client | 부분 | 프로토타입 IMGUI 메뉴에서만 동작 | 타이틀 UI 연결 |
| IP 접속 | 부분 | `LanJoinDialog.Submit`은 형식 검사만 함 (`:107-108`) | 실제 접속, 실패 메시지 |
| NetworkManager | 부분 | `Awake`에서 런타임 생성 (`CoreBrawlGame.cs:48-50`) | 씬에 배치, 프리팹 목록 연결 |
| 플레이어 생성 | 없음 | `Fighter`는 데이터일 뿐 오브젝트가 아님 | 프리팹 스폰 |
| 플레이어 상태 동기화 | 부분 | 20Hz 전체 JSON 스냅샷, 클라이언트 보간 없음 | 항목별 동기화 (§5) |
| 캐릭터 선택 동기화 | 부분 | `ClientCommand` kind 1, 2 | NetworkList로 전환 |
| 씬 전환 | 없음 | `EnableSceneManagement = false`, `Title.unity`는 빌드에 없음 | 씬 흐름 구축 |
| GameManager | 없음 | 진행 로직이 `ArenaSimulation.Tick`과 `FixedUpdate`에 분산 | 신규 작성 |
| 승패 판정 | 동작 | `ArenaSimulation.cs:134` | GameManager로 이동 |
| 로비 시스템 | 부분 | IMGUI 한 화면 (`ArenaPresentation.cs:113`) | 전용 씬, 재대결 포함 흐름 |

### 코드를 읽고 찾은 함정

| 위치 | 문제 | 처리 시점 |
|---|---|---|
| `CoreBrawlGame.cs:34-40` `Boot()` | `TitleScreen`이 없는 씬이면 자동으로 게임을 만들고 NetworkManager도 하나 더 만든다. 새 씬을 추가하면 바로 충돌한다. | M1 |
| `CoreBrawlBuild.cs:32` | 빌드 씬이 `CoreBrawl.unity` 하나로 하드코딩되어 있다. | M1 |
| `CoreBrawlLanSetup.cs:65-66` | `Run LAN Checks`가 `CreateRoom()`을 호출한다. 실제 방 생성을 연결하면 편집 모드에서 StartHost를 시도하고 문구 검사도 깨진다. | M1 |
| `CoreBrawlGame.cs:188` | 입력을 60Hz로 `ReliableSequenced` 전송한다. 패킷이 유실되면 뒤 입력이 함께 밀린다. | M2에서 구조째 제거 |
| `CoreBrawlGame.cs:185` | 스냅샷을 `ReliableFragmentedSequenced`로 보낸다. 같은 문제가 있고, Wi-Fi에서 더 크게 드러날 수 있다. | M2에서 구조째 제거 |
| `ArenaPresentation.cs` | 보간 코드가 없어 클라이언트 화면이 20Hz로 끊겨 보인다. | M2 |
| `CoreBrawlGame.cs:47` | IP 표시에 VPN과 가상 어댑터까지 모두 들어간다. | M1 |
| 전송 계층 기본값 | 연결 시도 1초 × 60회, 연결 끊김 판정 30초. Host가 강제 종료되면 Client가 최대 30초 멈춰 있다. | M1 |
| `Docs/Validation.md` | **서로 다른 두 PC 간 테스트를 아직 한 적이 없다.** 지금까지는 같은 PC의 두 프로세스만 검증했다. | M0 |
| `ProjectVersion.txt` | 작업 트리는 `6000.3.27f2`, 커밋과 README는 `6000.3.27f1`. 나머지 수정된 ProjectSettings 3개는 줄바꿈 차이뿐이다. | M0 |

---

## 3. 핵심 결정

### D1. NGO 정식 구조로 전환한다

프로토타입의 호스트 시뮬레이션은 잘 동작하지만 유지하지 않는다.

- 기획서 §14의 `BaseCharacter` 상속 구조, §15의 UI, 팀원 3의 스프라이트 애니메이션이 모두 프리팹과 씬을 전제로 한다.
- 전투가 파일 하나에 모여 있으면 세 명이 나눠 작업할 수 없다.
- 보고서에 쓸 "NetworkVariable, RPC로 동기화" 설명(§11)과 실제 구현이 일치하게 된다.

전환 중에도 데모가 끊기지 않도록, 새 구조가 기능을 따라잡을 때(M3 완료)까지 `CoreBrawl.unity`를 남겨 둔다. `ArenaSimulation`의 수치와 판정은 팀원 2의 참고 자료로 쓴다.

> **대안:** 일정이 촉박하면 프로토타입 구조를 유지한다. 이 경우 M1, M6은 그대로 하고 M2는 스냅샷 보간과 프레임 입력 전송 개선으로 대체한다. M3, M4는 기존 코드를 파일로 분리하는 수준으로 줄어든다. 대신 팀원 2와 3이 프리팹 없이 작업해야 한다.

### D2. 이동은 Owner 권한, 판정은 Host 권한

| 구분 | 권한 | 이유 |
|---|---|---|
| 위치, 이동, 점프, 대시 | Owner | Client 조작이 즉시 반응한다. 액션 게임에서 입력 지연이 가장 크게 체감된다. |
| 피격, Damage %, 넉백 계산 | Host | §13 |
| Stock, 리스폰 결정, 승패 | Host | §13 |
| 코어 HP, 막타, 궁극기 지급 | Host | §13 |

§13이 "핵심 판정 위주로 Host가 담당"을 현실적 목표로 잡았으므로 이동까지 Host로 올리지 않는다. 입력 예측과 보정을 구현하지 않아도 되는 것이 가장 큰 이득이다.

**이 결정의 결과:** Host는 Client 캐릭터를 직접 움직일 수 없다. `NetworkTransform.Teleport`는 권한이 없는 쪽에서 호출하면 예외를 던진다. 따라서 넉백과 리스폰은 Host가 계산하고 `[Rpc(SendTo.Owner)]`로 보내 Owner가 적용한다.

### D3. 씬 구조

```text
Bootstrap (index 0)  NetworkManager, ConnectionManager. 자동으로 Title 로드
   ↓
Title                오프라인 메뉴. 기존 씬 재사용
   ↓ StartHost 후 Host가 Lobby 로드, Client는 접속 시 자동 동기화
Lobby                LobbyManager, 캐릭터 선택
   ↓ 둘 다 Ready
Game                 GameManager, 카메라, HUD. 맵은 프리팹으로 삽입
   ↓ 재대결은 씬 유지, 로비 복귀는 Lobby 로드
Lobby 또는 Title
```

- Bootstrap을 두는 이유: NetworkManager는 루트 오브젝트면 자동으로 DontDestroyOnLoad가 된다. Title에 두면 메뉴로 돌아올 때마다 중복된다.
- 맵을 씬 3개가 아닌 프리팹으로 두는 이유: GameManager와 카메라, HUD를 맵마다 복제하지 않아도 된다.
- 움직이는 발판은 `NetworkManager.ServerTime` 기반 공식으로 양쪽이 같은 위치를 계산한다. 프로토타입의 `Platforms(map, time)` 방식 그대로이며 전송량이 없다.

### D4. 직업별 프리팹 4개 + 수동 스폰

- 접속 승인에서 `CreatePlayerObject = false`로 두고, Game 씬 로드가 끝나면 Host가 선택된 직업의 프리팹을 스폰한다.
- 프리팹 4개를 `Assets/DefaultNetworkPrefabs.asset`에 등록한다. 지금은 비어 있다.
- 호출은 `SpawnAsPlayerObject(clientId, destroyWithScene: true)`. 기본값이 `false`라서 생략하면 플레이어가 씬 전환 후에도 남는다.

### D5. 기획 미정 항목의 기본값

나중에 바꾸기 쉽도록 상수로 둔다.

| 항목 | 기본값 | 근거 |
|---|---|---|
| 캐릭터 중복 선택 | 허용 | §17의 "전사 VS 전사" 테스트, 프로토타입 동작 |
| Stock | 3 | §8 |
| 맵 선택 권한 | Host | 프로토타입 동작 |
| 재대결 | 둘 다 동의하면 같은 직업과 맵으로 씬 유지 초기화 | 직업을 바꾸려면 로비로 복귀 |
| 전투 중 상대 이탈 | 남은 쪽을 로비로 복귀, 난입과 재접속 불가 | 프로토타입 동작 |
| 동시 Ring Out | Host가 먼저 처리한 쪽이 Stock 감소 | 별도 규칙 없이 처리 순서를 따름 |
| 인터넷 멀티, 방 자동 검색 | 범위 밖 | §16 확장 항목 |
| 2~4인 개인전·팀전 | **범위 안** (2026-11-08 결정) | 마지막 생존자(팀) 승리. 팀 인원이 달라도(2:1) 전원 Ready면 시작. M4 브랜치에서 구현 |

---

## 4. 목표 구조

폴더는 §17의 구조를 따른다. 네임스페이스는 기존과 같은 `CoreBrawl`.

```text
Assets
├─ Scripts
│  ├─ Network
│  │  ├─ ConnectionManager.cs     Host/Client 시작·종료, 승인, 오류 사유
│  │  ├─ LocalAddressProvider.cs  표시용 LAN IP 필터링
│  │  └─ SceneFlow.cs             씬 이름 상수, 씬 전환 호출
│  ├─ Manager
│  │  ├─ LobbyManager.cs          슬롯, 직업, Ready, 맵
│  │  ├─ LobbyRules.cs            NGO 의존 없는 순수 규칙 (테스트 대상)
│  │  ├─ MatchConfig.cs           로비 결과를 Game 씬으로 전달 (Host 전용)
│  │  ├─ GameManager.cs           매치 상태 머신, Stock, 승패
│  │  └─ PlayerSpawner.cs         Game 씬 로드 후 스폰
│  └─ Player
│     └─ PlayerNetworkState.cs    Damage %, Stock 등 공유 상태
├─ Prefabs
│  ├─ Network                     Player_Warrior 등 4종
│  └─ Maps
└─ Scenes
   ├─ Bootstrap.unity  ├─ Title.unity  ├─ Lobby.unity  └─ Game.unity
```

### 매치 상태 머신

```text
WaitingForPlayers ──양쪽 로드·스폰 완료──▶ Countdown(3초) ──▶ Fighting
                                              ▲                │ Stock 0
                                  둘 다 재대결 │                ▼
                                              └───────────  MatchOver ──▶ Lobby 로드

Fighting / Countdown 중 상대 이탈 ──▶ Lobby 로드 + 안내 문구
```

---

## 5. 동기화 설계

§12의 대상 전체를 방식과 쓰기 권한에 대응시켰다.

### 플레이어

| 항목 | 방식 | 쓰는 쪽 | 비고 |
|---|---|---|---|
| 위치 | `NetworkTransform` (Owner 모드) + `NetworkRigidbody2D` | Owner | `NetworkConfig.TickRate`를 60으로 상향 |
| 방향 | `NetworkVariable<sbyte>` Owner 쓰기 | Owner | |
| 점프, 공격 애니메이션 | `NetworkAnimator` (Owner 모드) | Owner | |
| 현재 직업 | `NetworkVariable<int>` | Host | 스폰 시 설정, HUD용 |
| Damage % | `NetworkVariable<float>` | Host | |
| Stock | `NetworkVariable<int>` | Host | |
| 궁극기 보유 | `NetworkVariable<bool>` | Host | |
| 공격 요청 | `[Rpc(SendTo.Server)]` | Owner → Host | Host가 판정 |
| 넉백 결과 | `[Rpc(SendTo.Owner)]` | Host → Owner | 속도, 경직 시간 전달 |
| 리스폰 | `[Rpc(SendTo.Owner)]` + `Teleport` | Host가 결정, Owner가 실행 | §7 M3의 이중 감소 방지 참고 |
| 타격 이펙트, 사운드 | `[Rpc(SendTo.ClientsAndHost)]` | Host | 놓쳐도 게임 상태에 영향 없음 |

### 게임

| 항목 | 방식 | 비고 |
|---|---|---|
| 현재 단계 (시작, 종료, 라운드 상태) | `NetworkVariable<MatchPhase>` | |
| 카운트다운 | `NetworkVariable<double>` 종료 시각 | `ServerTime`으로 각자 계산, 매 틱 전송 불필요 |
| 승자 | `NetworkVariable<int>` 슬롯 | -1은 미정 |

### 궁극기 코어 (전투 로직은 팀원 2)

| 항목 | 방식 |
|---|---|
| 생성 여부, 위치, 파괴 여부 | Host가 NetworkObject Spawn / Despawn |
| HP | `NetworkVariable<float>` |
| 마지막 공격자 | Host 내부 값. Client는 알 필요 없음 |
| 궁극기 획득자 | 해당 플레이어의 `HasUltimate` |

### 로비

- `NetworkList<LobbySlot>`: 슬롯별 ClientId, JobId, Ready
- `NetworkVariable<int>`: MapId

### NGO 구현 주의점

- `NetworkList`는 `OnNetworkSpawn`이 아니라 필드 초기화 또는 `Awake`에서 생성한다.
- `NetworkList`의 요소는 `unmanaged` + `IEquatable<T>` 구조체여야 한다. string 대신 `FixedString` 계열을 쓴다.
- `[Rpc]` 메서드 이름은 `Rpc`로 끝나야 한다.
- 씬 전환에 쓰는 씬은 모두 Build Settings에 있어야 한다.
- `network.Shutdown()`은 즉시 끝나지 않는다. `ShutdownInProgress` 동안 재시작 버튼을 막는다.

---

## 6. 팀원과의 인터페이스

M0에서 합의하고 이후 바꿀 때는 서로 공유한다. 아래는 공개 API의 초안이다.

```csharp
// 팀원 3 사용: 메뉴
public enum ConnectionState { Offline, StartingHost, Hosting, Connecting, Connected, ShuttingDown }
public sealed class ConnectionManager : MonoBehaviour
{
    public static ConnectionManager Instance { get; }
    public ConnectionState State { get; }
    public event Action<ConnectionState, string> StateChanged;   // string: 사용자 표시 사유
    public IReadOnlyList<string> LocalAddresses { get; }
    public void CreateRoom();
    public void Join(string ipv4);
    public void Leave();
}

// 팀원 3 사용: 캐릭터 선택
public struct LobbySlot : INetworkSerializable, IEquatable<LobbySlot>
{ public ulong ClientId; public int JobId; public bool Ready; }

public sealed class LobbyManager : NetworkBehaviour
{
    public NetworkList<LobbySlot> Slots { get; }
    public NetworkVariable<int> MapId { get; }
    public void RequestJob(int jobId);
    public void RequestReady(bool ready);
    public void RequestMap(int mapId);      // Host만 유효
}

// 팀원 2, 3 사용: 전투와 HUD
public enum MatchPhase { WaitingForPlayers, Countdown, Fighting, MatchOver }
public sealed class GameManager : NetworkBehaviour
{
    public static GameManager Instance { get; }
    public NetworkVariable<MatchPhase> Phase { get; }
    public NetworkVariable<int> WinnerSlot { get; }
    public double CountdownEndTime { get; }
    public bool CanAct { get; }             // 입력 허용 여부
    public void ServerReportRingOut(ulong clientId);   // Host에서만 호출
    public void RequestRematch();
    public void RequestReturnToLobby();
}

public sealed class PlayerNetworkState : NetworkBehaviour
{
    public NetworkVariable<int> Slot, JobId, Stocks;
    public NetworkVariable<float> DamagePercent;
    public NetworkVariable<bool> HasUltimate;
}
```

### 책임 경계

| 기능 | 팀원 1 | 상대 팀원 |
|---|---|---|
| 이동 | 프리팹 네트워크 구성, 권한 설정 | 팀원 2: 이동 코드. `if (!IsOwner) return;` 규칙 적용 |
| 공격, 피격 | RPC 틀과 사용 예시 제공, 동기화 리뷰 | 팀원 2: Host 쪽 판정과 수치 |
| Death Zone | `ServerReportRingOut`, Stock 감소, 승패 | 팀원 2: 영역 감지, 리스폰 실행 |
| 코어 | 스폰, 권한 패턴 제공 | 팀원 2: HP와 막타 로직 |
| 로비, 캐릭터 선택 | `LobbyManager`, 규칙 | 팀원 3: 화면 |
| HUD, 결과 화면 | NetworkVariable 공개 | 팀원 3: 화면. `OnValueChanged` 구독 |
| 맵 | 맵 ID와 프리팹 로드 | 팀원 3: 맵 제작 |

---

## 7. 단계별 계획

단계별 세부 계획: `M1_Connection_Plan.md`, `M2_Player_Sync_Plan.md`, `M3_GameManager_Plan.md`, `M4_Lobby_Plan.md`

순서는 §17을 따른다. 플레이어 프리팹이 나와야 팀원 2가 시작할 수 있으므로 **로비보다 플레이어 생성을 먼저** 한다. 작업량은 혼자 집중했을 때의 대략적인 추정치다.

### M0. 사전 정리 (0.5일)

- [ ] 팀 전체 Unity 버전을 `6000.3.27f1`과 `f2` 중 하나로 통일하고 README 수정
- [ ] `ProjectSettings` 줄바꿈 변경 3건 정리
- [ ] D1, D2와 §6 인터페이스를 팀원 2, 3과 합의
- [ ] Rigidbody2D 사용 여부를 팀원 2와 결정. 프로토타입은 자체 물리지만, 기획의 넉백 중심 전투에는 Rigidbody2D가 자연스럽다.
- [ ] **현재 프로토타입 빌드로 실제 두 PC LAN 테스트.** 방화벽과 공유기 문제를 구조 변경 전에 미리 파악한다.

**완료 기준:** 두 PC에서 프로토타입 1판 완주, 또는 실패 원인 기록.

### M1. 연결 기반 (2일)

대응: §17 2단계. 담당: Host/Client, IP 접속, NetworkManager, Transport.

- [x] `Bootstrap.unity` 생성, 루트에 NetworkManager + UnityTransport 배치
- [x] Build Settings 순서 지정: Bootstrap, Title, Lobby, Game (Lobby, Game은 빈 씬. M3까지 CoreBrawl을 5번째로 유지)
- [x] `CoreBrawlBuild.cs:32`를 `EditorBuildSettings.scenes` 기반으로 변경
- [x] `CoreBrawlGame.Boot()` 제거. 프로토타입 씬은 `-corePrototype`으로 실행해 확인
- [x] `ConnectionManager` 작성: 상태 머신, Start/Leave, `ShutdownInProgress` 대기
- [x] 접속 승인: 인원 2명 제한, 로비 단계만 허용, 빌드 버전 비교
  - `NetworkConfig.ConnectionData`에 `Application.version`을 담아 비교
  - 거절 사유 코드: `ROOM_FULL`, `MATCH_IN_PROGRESS`, `VERSION_MISMATCH` → 한국어 문구로 변환
  - `MatchInProgress`는 M3의 GameManager가 설정한다. 지금은 항상 false
- [x] 전송 설정: `ConnectTimeoutMS` 1000 × `MaxConnectAttempts` 9, `DisconnectTimeoutMS` 5000 (Wi-Fi 테스트에서 오탐이 나면 상향). 10회로는 실패까지 10초를 넘겨 9회로 변경
- [x] `ModeSelectionScreen.CreateRoom`, `LanJoinDialog.Submit` 연결. 실패 사유를 팝업에 표시
- [x] `CoreBrawlLanSetup.CheckNavigation`에서 실제 Host 시작이 호출되지 않도록 수정
- [x] `LocalAddressProvider`: 활성 상태이고 게이트웨이가 있는 Ethernet, Wi-Fi 주소만 표시

**완료 기준:**

- [ ] 타이틀에서 방 만들기 → 다른 PC에서 IP 입력 → 접속 성공 (두 PC와 버튼 클릭 경로 미검증)
- [x] 잘못된 IP는 10초 안에 실패 문구 표시
- [x] 3번째 접속이 사유와 함께 거절됨
- [x] `-coreHost`, `-coreJoin` 자동 점검 옵션을 새 ConnectionManager에서 유지

### M2. 씬 전환 + 플레이어 생성 + 이동 동기화 (3일)

대응: §17 3~4단계. 담당: 플레이어 생성, 상태 동기화, 씬 전환. **이 단계의 산출물이 팀원 2 작업의 시작점이다.**

- [x] `EnableSceneManagement = true`, TickRate 60
- [x] `SceneFlow`: `NetworkManager.SceneManager.LoadScene`으로 전환, `OnLoadEventCompleted` 처리 (`PlayerSpawner`가 처리)
- [x] 이 단계에 한해 두 명이 접속하면 곧바로 Game 씬 진입 (임시, M4에서 로비로 교체)
- [x] `Player_Warrior` 프리팹: NetworkObject, NetworkTransform(Owner), NetworkRigidbody2D, `PlayerNetworkState`
  - NetworkAnimator는 Animator가 생기면 추가한다. 빈 Animator에 붙이면 오류가 난다.
- [x] `PlayerSpawner`: 스폰 포인트 2개 (프로토타입 기준 x = ±4)
- [x] 임시 이동 코드로 전사 VS 전사 확인 (팀원 2 코드로 교체)
- [ ] 스폰 위치, 양쪽 카메라, 입력이 자기 캐릭터에만 적용되는지 확인 (자동 점검으로 스폰 위치와 입력 분리만 확인, 화면은 미확인)
- [x] 게임 중 상대가 나가면 남은 쪽은 타이틀로 복귀하고 사유 표시 (M3에서 Host는 로비 복귀로 변경)

**완료 기준:**

- [ ] 두 PC에서 각자 자기 캐릭터만 조작 가능 (같은 PC 자동 점검만 통과)
- [ ] 상대 움직임이 끊기지 않음 (위치 일치만 확인, 화면으로는 미확인)
- [x] 팀원 2에게 전달할 사용 안내: `Docs/shin/plan/M2_Player_Prefab_Guide.md`

**전달 후 함께 할 일:** 공격 RPC 하나와 넉백 RPC 하나를 팀원 2와 끝까지 연결해 패턴을 만든다. 나머지 기술은 이 패턴을 복제하면 된다.

### M3. GameManager + 승패 (2일)

대응: §17 6단계. 담당: GameManager, 승패 판정.

- [x] §4 상태 머신 구현, `CanAct`로 입력 잠금
- [x] `ServerReportRingOut`: Stock 감소, Damage 초기화, 리스폰 지시, Stock 0이면 MatchOver
  - Death Zone은 임시로 프로토타입 경계(`|x| > 13.8`, `y < -7.5`, `y > 11`)를 GameManager가 검사한다. 팀원 2의 Death Zone으로 교체한다.
- [x] **Stock 이중 감소 방지:** Ring Out 처리 후 1초 동안 같은 플레이어의 보고를 무시한다. 리스폰 완료 응답은 받지 않는다.
- [x] MatchOver 이후 도착하는 보고 무시
- [x] 재대결: 두 명 동의 시 Stock 3, Damage 0, 양쪽 리스폰으로 씬 유지 초기화
- [x] 결과 표시와 재대결 입력: 임시 IMGUI(`TemporaryMatchHud`). 팀원 3의 HUD와 결과 화면으로 교체한다.
- [x] 로비 복귀 요청 처리 → M4에서 완료. 로비가 없어 지금은 Esc로 나가 타이틀로 복귀한다.
- [ ] 프로토타입과 기능이 같아지면 정리 → 새 구조에 전투가 들어온 뒤로 연기 (팀원 2 작업 필요)
  - 삭제 대상: `CoreBrawlGame`, `ArenaPresentation`, `ArenaScenePreview`, `CoreBrawl.unity`
  - 함께 정리: `CoreBrawlSceneSetup.cs`, `CoreBrawlBuild.RunChecks`
  - `ArenaSimulation`은 팀원 2가 수치를 옮긴 뒤 삭제

**완료 기준:**

- [ ] 두 PC에서 Stock 3개 소진까지 1판 진행, 양쪽 결과 일치 (같은 PC 자동 점검만 통과)
- [ ] 재대결 3회 연속 정상 (자동 점검은 1회)

### M4. 로비 + 캐릭터 선택 동기화 (3일)

대응: §17 7단계. 담당: 로비 시스템, 캐릭터 선택 동기화, 씬 전환 완성. 협업: 팀원 3.

- [x] `Lobby.unity`와 `LobbyManager` (씬 배치 NetworkObject)
- [x] 접속과 이탈에 맞춰 슬롯 갱신. Host는 슬롯 0, Client는 슬롯 1
- [x] `LobbyRules`: 직업 변경 시 본인 Ready 해제, 맵 변경 시 전원 Ready 해제, 범위 밖 값 거부
- [x] 두 명 모두 Ready면 `MatchConfig`에 저장 후 Game 씬 전환
- [x] `PlayerSpawner`를 `MatchConfig` 기반으로 변경, 직업 프리팹 3종 추가 등록
- [x] 선택한 맵 프리팹 로드
- [x] Host IP를 로비 화면에 표시 (`LocalAddresses` 제공)
- [ ] 팀원 3의 선택 화면과 연결. 먼저 보이는 임시 UI를 만들어 주고 교체 (임시 UI와 `M4_Lobby_Guide.md`까지 완료, 교체는 팀원 3)

**완료 기준:**

- `P1 : 전사 [READY]`, `P2 : 마법사 [선택 중]`이 양쪽에 같게 표시 (§4)
- 선택한 직업과 맵으로 전투 시작
- 결과 화면 → 로비 → 다른 직업으로 다시 시작

### M5. 전투 동기화 지원 (팀원 2 일정과 병행)

대응: §17 8~9단계. 협업표(§19)의 팀원 1 협업 항목.

- [ ] 직업이 추가될 때마다 LAN 테스트 (§17)
- [ ] 투사체 패턴 제공: Host가 NetworkObject로 스폰. 거너 연사가 부담되면 풀링으로 전환
- [x] 코어 스폰과 타이머를 GameManager에 연결 (2026-11-24, 위치 고정. 부유 이동은 훈련장만)
- [x] 궁극기 사용 요청: Host가 `HasUltimate` 확인 후 소모 (2026-11-24)
- [x] 공격 요청과 넉백: Owner가 `AttackRpc` → Host 판정 → 피격자 Owner가 `KnockbackRpc` 적용 (2026-11-24, 전 직업 공통 근접 임시)
- [ ] Host 판정 위치 오차 측정. 맞았는데 안 맞는 일이 잦으면 판정 여유 범위를 팀원 2와 조정

**완료 기준:** 4개 직업 전체 조합을 두 PC에서 실행해도 판정 불일치와 동기화 오류 없음.

### M6. 안정화 + 최종 검증 (2~3일)

- [ ] §8 시나리오 전체 실행
- [ ] 지연과 손실 환경 테스트
- [ ] `Docs/Validation.md`를 새 구조 기준으로 갱신
- [ ] README의 구조, 실행 방법, 한계 수정
- [ ] 최종 빌드를 두 PC에서 확인. 배포는 Windows 폴더 전체 복사

**완료 기준:** 최종 빌드로 두 PC에서 연속 5판 진행, 크래시와 멈춤 없음.

### 범위 밖이지만 확인할 것

타이틀의 **훈련장**은 기획서 필수 범위에 없지만 프로토타입에는 AI 연습이 있다. 이식한다면 Host 1인 세션에 Host가 조종하는 더미를 스폰하는 방식이 가장 단순하다. 필수 항목이 끝난 뒤 팀과 결정한다.

---

## 8. 테스트 계획

### 단계별 도구

| 단계 | 도구 | 언제 |
|---|---|---|
| 규칙 | `LobbyRules` 등 순수 로직 테스트 (test-framework, 또는 기존 `Run ... Checks` 메뉴 방식) | 수시 |
| 한 PC | Multiplayer Play Mode 패키지, 또는 빌드 2개 + `127.0.0.1` | 커밋 전 |
| 자동 점검 | `-coreSmoke`, `-coreHost`, `-coreJoin`, `-coreReport` | 빌드마다 |
| 두 PC | 유선과 Wi-Fi 각각 | 각 M 완료 시 |
| 나쁜 네트워크 | `UnityTransport.DebugSimulator` (개발 빌드) | M5, M6 |

Multiplayer Play Mode는 아직 설치되어 있지 않다. M1 시작 시 추가를 검토한다.

### 시나리오

| # | 시나리오 | 기대 결과 |
|---|---|---|
| 1 | 존재하지 않는 IP로 접속 | 10초 내 실패 문구, 메뉴 사용 가능 |
| 2 | Host가 방을 만들지 않은 PC의 IP로 접속 | 1번과 동일 |
| 3 | 3번째 Client 접속 | `방이 가득 찼습니다` |
| 4 | 전투 중 추가 접속 | 사유와 함께 거절 |
| 5 | 다른 버전 빌드로 접속 | 버전 불일치 안내 |
| 6 | 로비에서 Client 이탈 | Host 대기 유지, 재입장 가능 |
| 7 | 전투 중 Client 강제 종료 | Host 5초 내 로비 복귀 |
| 8 | 전투 중 Host 강제 종료 | Client 5초 내 타이틀 복귀, 안내 표시 |
| 9 | 방 나가기 직후 바로 방 만들기 | 정상 시작 |
| 10 | Ready 직후 직업 변경 연타 | 직업과 Ready 상태 불일치 없음 |
| 11 | 둘 다 거의 동시에 Ring Out | Stock이 한 번씩만 감소 |
| 12 | 재대결 3회 반복 | 스폰 중복 없음, 수치 초기화 |
| 13 | 창 포커스를 잃은 상태 | 접속 유지, 그 창의 입력만 무시 |
| 14 | 지연 50ms, 손실 2% | 플레이 가능, 끊김 없음 |
| 15 | 15분 연속 플레이 | 메모리 누수와 스폰 누적 없음 |

---

## 9. 리스크

| 리스크 | 영향 | 대응 |
|---|---|---|
| D1 전환이 일정보다 커짐 | 데모 불가 | M3까지 프로토타입 유지. 초반에 막히면 §3 대안으로 후퇴 |
| Owner 이동으로 넉백 불일치 | 맞은 위치가 어긋나 보임 | 경직 동안 입력 잠금, 넉백 RPC 수신 즉시 속도 덮어쓰기 |
| Host에서 Client 위치가 늦게 보임 | 판정 어긋남 | TickRate 60, 판정 범위 소폭 확대, 필요 시 Host의 보간 해제 |
| 학교 Wi-Fi에서 PC 간 통신 차단 | 시연 불가 | 시연용 공유기 또는 유선 준비, 사전 현장 테스트 |
| 방화벽이 UDP 7777 차단 | 접속 실패 | README 안내. Windows 허용 팝업은 사용자가 선택 |
| 씬과 프리팹 Git 충돌 | 작업 유실 | §11의 파일별 담당 규칙 |
| 팀원 2가 M2를 기다림 | 전체 지연 | M2를 최우선 처리. 기다리는 동안 로컬 씬에서 이동 코드 개발 가능 |

---

## 10. 일정

기획서에 마감일이 없어 날짜 대신 순서로 잡았다. **마감일을 받으면 날짜로 바꿔야 한다.**

```text
M0 ─▶ M1 ─▶ M2 ─┬─▶ M3 ─▶ M4 ─▶ M6
                └─▶ M5 (팀원 2와 병행, M6 전까지)
```

| 단계 | 추정 | 막는 상대 | 필요한 것 |
|---|---|---|---|
| M0 | 0.5일 | 전원 | 두 PC, 팀원 합의 |
| M1 | 2일 | 팀원 3 일부 | - |
| M2 | 3일 | **팀원 2** | - |
| M3 | 2일 | 팀원 3 (결과 화면) | 팀원 2의 Death Zone과 리스폰 |
| M4 | 3일 | - | 팀원 3의 선택 화면 |
| M5 | 병행 | - | 팀원 2의 직업과 코어 |
| M6 | 2~3일 | - | 전원 테스트 |

M5를 제외하면 약 13일 분량이다.

---

## 11. 협업 규칙

- 브랜치: `develop`에서 `feature/net-connection`, `feature/net-player`처럼 분기해 PR로 합친다.
- 씬 담당을 나눈다. Bootstrap, Lobby, Game의 시스템 오브젝트는 팀원 1이 맡는다.
- Title UI와 화면 Canvas는 팀원 3이 맡는다. Title 변경이 필요하면 코드 연결로 해결해 씬 충돌을 피한다.
- 공유 프리팹은 한 번에 한 명만 수정한다.
- 작업할 때는 프로젝트를 닫기 전에 씬을 저장하고, `.meta` 파일을 함께 커밋한다.
- 네트워크 코드를 건드린 PR은 한 PC 2창 테스트 후 올린다.
- §6 인터페이스를 바꾸면 PR 설명에 적고 해당 팀원에게 알린다.

---

## 12. 첫 번째로 할 일

1. Unity 버전 통일 (M0)
2. 팀원 2와 D1, D2, Rigidbody2D 합의 (M0)
3. 현재 프로토타입으로 두 PC 테스트 (M0)
4. `feature/net-connection` 브랜치에서 Bootstrap과 `ConnectionManager` 시작 (M1)
