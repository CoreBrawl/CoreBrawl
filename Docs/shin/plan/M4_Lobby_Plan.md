# M4. 로비 + 캐릭터 선택 동기화

- 상위 계획: `Team1_Network_GameSystem_Plan.md` §7 M4
- 대응: 기획서 §4, §15(캐릭터 선택, 결과 화면), §17 7단계. 담당 범위는 로비 시스템, 캐릭터 선택 동기화, 씬 전환 완성. 협업: 팀원 3
- 상태: **구현 완료(같은 PC 자동 점검까지).** 작성일 2026-11-08, 기준 커밋 `d0e46f0`. 화면 확인, 이탈 시나리오, 두 PC 테스트는 남았다
- 기록: `Docs/shin/walkThrough/2026-11-08_M4_로비_캐릭터선택_구현.md`
- 예상 작업량: 3일
- 브랜치: `develop`에서 `feature/net-lobby`

---

## 1. 목표

접속 → 로비에서 직업·맵 선택과 Ready → 선택한 직업과 맵으로 전투 → 결과 화면 → 로비 → 다시 선택하는 흐름을 완성한다.

## 2. 출발점

| 위치 | 지금 동작 | M4에서 바꿀 것 |
|---|---|---|
| `ConnectionManager.OnClientConnected` | 두 명이 모이면 바로 `SceneFlow.LoadGame` (M2 임시) | Lobby 로드 |
| `PlayerSpawner` | 프리팹 1개, 슬롯은 clientId로 결정 | 직업별 프리팹, `MatchConfig` 기반 |
| `Lobby.unity` | 빈 씬 | `LobbyManager`, 임시 로비 HUD |
| Game 씬 맵 | `Ground`를 씬에 직접 배치 | 맵 프리팹으로 분리 |
| 전투 중 상대 이탈 | Host도 `Leave()`로 타이틀 | Host는 로비 복귀 |
| 결과 화면 | R 재대결, Esc 나가기 | 로비 복귀 추가 |

## 3. 결정

| 항목 | 결정 | 이유 |
|---|---|---|
| Host 대기 위치 | 지금처럼 Title에서 IP를 띄우고 기다린다. P2가 접속하면 둘 다 Lobby로 간다 | 호출 하나만 바꾸면 된다. Bootstrap 자동 점검의 씬 로드 순서(`CreateRoom` 다음 Title 로드)도 그대로 둘 수 있다 |
| 로비에서 Client 이탈 | Host는 Lobby에 남아 IP를 표시하고 기다린다 | 기획서 §8 시나리오 6 |
| 슬롯 | `NetworkList<LobbySlot>`의 순서가 곧 슬롯 번호다. 0은 Host | 빈 슬롯 표시 값이 필요 없다. 목록 길이가 인원 수다 |
| 직업 중복 | 허용 | D5 |
| 맵 선택 권한 | Host | D5 |
| 결과 화면의 로비 복귀 | 한 명만 눌러도 둘 다 이동 | 재대결과 달리 동의를 받을 이유가 없다 |
| 복귀 후 선택 | 직업과 맵은 유지하고 Ready만 해제 | 같은 조합으로 다시 하기 쉽다 |
| 직업 프리팹 3종 | `Player_Warrior`의 색만 바꾼 Prefab Variant로 임시 생성 (`Player_Ninja`, `Player_Mage`, `Player_Gunner`) | 스폰 경로를 지금 완성한다. 팀원 2가 교체한다 |
| 맵 | `Ground`를 `Map_Basic` 프리팹으로 옮기고, 각자 로컬에서 Instantiate | 정적 지형이라 NetworkObject가 필요 없다 (D3). 맵 2·3은 팀원 3이 배열에 추가한다 |
| 직업 ID | 0 전사, 1 닌자, 2 마법사, 3 거너 | 기획서 §4 카드 순서 |
| 인원과 모드 (2026-11-08 추가) | 2~4인. 개인전(`FreeForAll`)과 팀전(`Teams`, A·B 2팀). 마지막까지 남은 사람 또는 팀이 승리. 팀 인원이 달라도 전원 Ready면 시작하지만, 한 팀만 있으면 시작하지 않는다 | 사용자 결정. 기록 `2026-11-08_4인_개인전팀전_확장.md` |

## 4. 설계

### 씬 흐름

```text
Title(Host 대기) ─P2 접속─▶ Lobby ─둘 다 Ready─▶ Game ─MatchOver─┬─ 둘 다 재대결 ─▶ Game(씬 유지 초기화)
                             ▲                                    └─ 한 명이 로비 ─▶ Lobby
                             └──────── 전투 중 상대 이탈(Host만) ──────────────────────┘
```

- `MatchInProgress`는 Game을 로드할 때 true, Lobby를 로드할 때 false로 둔다. 로비에서는 재접속을 받는다.

### 파일

| 파일 | 상태 | 역할 |
|---|---|---|
| `Manager/LobbyRules.cs` | 신규 | NGO 없는 순수 규칙. 에디터 검사 대상 |
| `Manager/LobbyManager.cs` | 신규 | Lobby 씬에 배치한 NetworkObject. `LobbySlot` 구조체 포함 |
| `Manager/MatchConfig.cs` | 신규 | Host 전용 static 값. 슬롯별 직업, 맵. Lobby 씬이 내려가도 남는다 |
| `Manager/TemporaryLobbyHud.cs` | 신규 | 임시 IMGUI. 팀원 3의 선택 화면으로 교체 |
| `Network/SceneFlow.cs` | 수정 | `Lobby` 상수, `LoadGame`을 `Load(string)`으로 합침 |
| `Network/ConnectionManager.cs` | 수정 | 접속 시 Lobby 로드, 전투 중 이탈 시 Lobby 복귀 |
| `Manager/PlayerSpawner.cs` | 수정 | `NetworkObject[] jobPrefabs`, `JobId` 설정 |
| `Manager/GameManager.cs` | 수정 | `MapId`, `mapPrefabs`, `RequestReturnToLobbyRpc` |
| `Manager/TemporaryMatchHud.cs` | 수정 | L 키로 로비 복귀 |
| `Network/Bootstrap.cs` | 수정 | 자동 점검에 로비 단계 추가 |
| `Editor/CoreBrawlNetworkSetup.cs` | 수정 | Lobby 씬 구성, 직업 Variant와 맵 프리팹 생성, 검사 추가 |

### 공개 API (팀원 3 사용)

```csharp
public struct LobbySlot : INetworkSerializable, IEquatable<LobbySlot>
{ public ulong ClientId; public int JobId; public bool Ready; }

public sealed class LobbyManager : NetworkBehaviour
{
    public static LobbyManager Instance { get; }
    public NetworkList<LobbySlot> Slots { get; }     // index = slot, 0 = Host
    public NetworkVariable<int> MapId { get; }
    public void RequestJobRpc(int jobId);
    public void RequestReadyRpc(bool ready);
    public void RequestMapRpc(int mapId);            // Host가 보낸 것만 처리
}

// GameManager 추가
public NetworkVariable<int> MapId { get; }
public void RequestReturnToLobbyRpc();               // MatchOver일 때만 처리
```

화면은 `Slots.OnListChanged`와 `MapId.OnValueChanged`를 구독해 다시 그린다.

### LobbyRules

| 호출 | 처리 |
|---|---|
| `Join(slot)` / `Leave(slot)` | 슬롯을 채우거나 비운다. Leave하면 남은 사람의 Ready도 해제한다 |
| `SetJob(slot, job)` | 0~3 밖이면 거부. 직업을 바꾸면 본인 Ready 해제 |
| `SetReady(slot, ready)` | 빈 슬롯이면 거부 |
| `SetMap(map)` | 0~맵 수-1 밖이면 거부. 바꾸면 전원 Ready 해제 |
| `AllReady` | 두 슬롯이 모두 차 있고 둘 다 Ready |

맵 수는 Game 씬의 `mapPrefabs` 길이와 맞춰야 한다. `LobbyRules.MapCount` 상수로 두고, Setup 검사에서 길이가 같은지 확인한다.

### LobbyManager의 Host 동작

1. `OnNetworkSpawn`에서 `ConnectedClientsIds`로 슬롯을 구성한다. 게임에서 돌아와 Lobby를 다시 로드하면 접속 콜백이 다시 오지 않으므로, 콜백에만 의존하면 안 된다. `MatchConfig`에 값이 있으면 직업과 맵을 복원한다.
2. `OnClientConnected` / `OnClientDisconnected`로 슬롯을 갱신한다.
3. RPC를 받으면 보낸 사람의 슬롯을 `SenderClientId`로 찾아 `LobbyRules`에 넘긴다. 결과는 `Publish()`로 `Slots`와 `MapId`에 반영한다 (GameManager와 같은 패턴).
4. `AllReady`가 되면 `starting = true`로 두고 `MatchConfig`에 저장한 뒤 Game 씬을 로드한다.

### 맵 로드

- Host는 `GameManager.OnNetworkSpawn`에서 `MapId.Value = MatchConfig.MapId`로 설정한다.
- 모든 쪽이 `mapPrefabs[MapId]`를 로컬에서 Instantiate한다. Client는 `OnNetworkSpawn` 시점의 값을 쓰고, 혹시 늦게 도착할 때를 대비해 `OnValueChanged`도 구독한다. 맵은 한 번만 생성한다.
- 스폰 지점은 씬에 고정한다. `shortcut:` 주석을 달고, 맵마다 지형이 달라지면 맵 프리팹으로 옮긴다.

## 5. 작업 순서

### 1단계. 규칙 (0.5일)

- [x] `LobbyRules`와 `LobbyRules.JobCount = 4`, `MapCount = 1`
- [x] `CoreBrawlNetworkSetup` 검사에 추가 (맵이 1개라 "맵 변경 시 전원 Ready 해제"는 `MapCount`가 늘면 추가): 직업 변경 시 Ready 해제, 맵 변경 시 전원 Ready 해제, 범위 밖 값 거부, 한 명만 있을 때 `AllReady`가 false, 나간 뒤 남은 사람의 Ready 해제

### 2단계. LobbyManager와 씬 흐름 (1일)

- [x] `LobbySlot`, `LobbyManager`, `MatchConfig`
- [x] `SceneFlow.Lobby`, `Load(string)`
- [x] `ConnectionManager.OnClientConnected`: Lobby를 로드한다. 이미 Lobby에 있으면 다시 로드하지 않는다. 문구는 `P2 접속 완료 · 로비로 이동합니다`
- [x] Lobby를 로드할 때 `MatchInProgress = false` (`ConnectionManager.LoadScene`이 씬에 맞춰 설정)
- [x] Setup: Lobby 씬에 `LobbyManager`(NetworkObject)와 `TemporaryLobbyHud` 배치, Lobby 씬에도 `RefreshNetworkIds` 적용

### 3단계. Game 쪽 연결 (0.5일)

- [x] Setup: `Player_Warrior`의 Variant 3종 생성(색만 다르게. 몸통 색은 `PlayerView`가 슬롯 색으로 덮어쓰므로 얼굴 표시 색을 바꿨다), `DefaultNetworkPrefabs`에 등록
- [x] `PlayerSpawner.jobPrefabs[MatchConfig.Jobs[slot]]`로 스폰, `JobId.Value` 설정
- [x] Setup: Game 씬의 `Ground`를 `Assets/Prefabs/Maps/Map_Basic.prefab`으로 옮기고 `GameManager.mapPrefabs`에 연결
- [x] `GameManager.MapId`와 맵 생성 (Client는 스폰 시점 값만 쓴다. NGO가 스폰과 함께 값을 보내므로 `OnValueChanged` 구독은 넣지 않았다)

### 4단계. 로비 복귀 (0.5일)

- [x] `GameManager.RequestReturnToLobbyRpc`: MatchOver일 때만 Host가 Lobby를 로드한다
- [x] `ConnectionManager.OnClientDisconnected`: 전투 중 상대가 나가면 Host는 `Leave()` 대신 Lobby를 로드하고 `상대가 나갔습니다 · 다시 접속을 기다립니다`를 표시한다
- [x] `TemporaryMatchHud`: L 키로 로비 복귀, 안내 문구 `R REMATCH   L LOBBY   ESC LEAVE`

### 5단계. 임시 로비 UI (0.5일)

- [x] `TemporaryLobbyHud` (IMGUI. 기본 글꼴의 한글 표시를 보장할 수 없어 M3처럼 영어로 쓴다)
  - 상단: `HOST IP 192.168.0.12` (`LocalAddresses`)
  - 슬롯 줄: `P1 : WARRIOR [READY]`, `P2 : MAGE [SELECTING]` (기획서 §4 형식). 빈 슬롯은 `P2 : WAITING`
  - `MAP : BASIC`
  - 키: 1~4 직업, Space Ready 토글, M 맵 변경(Host), Esc 나가기
- [x] 팀원 3용 안내 (`M4_Lobby_Guide.md`): 위 공개 API와 구독 방법을 `M2_Player_Prefab_Guide.md`처럼 짧게 정리해 전달

### 6단계. 자동 점검과 검증 (0.5일)

- [x] Bootstrap 자동 점검을 시간이 아니라 단계에 맞춰 동작하게 바꾼다. 로비 단계 때문에 Game 진입 시각이 매번 달라지므로, `AutoMove`는 Fighting 시작 시각을 기준으로 한다.
- [x] 시나리오 (같은 PC 빌드 두 개로 통과):
  1. 접속 → 양쪽 Lobby
  2. Host는 전사(0), Client는 마법사(2)를 고르고 Ready
  3. Game에서 양쪽 `JobId` 확인
  4. Host가 세 번 떨어져 MatchOver → 재대결
  5. 다시 Host가 세 번 떨어져 MatchOver → Client가 로비 복귀 요청
  6. Lobby에서 양쪽 Ready 해제와 직업 유지 확인 → Client가 거너(3)로 바꾸고 둘 다 Ready
  7. Game에서 P2 `JobId` 3 확인 → Host 종료
- [x] 보고서의 플레이어 기록에 직업과 로비 슬롯 상태를 추가한다
- [x] Setup 검사: Lobby 씬 NetworkObject ID가 0이 아님, 직업 프리팹 4개가 NetworkPrefabs에 등록됨, `mapPrefabs` 길이와 `MapCount`가 같음
- [ ] **(미실시)** 화면 확인: 두 창을 띄워 로비 표시가 같은지, 키 입력이 되는지 확인. M2·M3에서 못 한 HUD, R, Esc도 함께 본다

## 6. 함정

- `NetworkList`는 필드 초기화나 `Awake`에서 만든다. `OnNetworkSpawn`에서 만들면 동기화되지 않는다.
- `NetworkList`의 요소는 `unmanaged` + `IEquatable<T>`여야 한다. 문자열을 넣지 않는다.
- `[Rpc]` 메서드 이름은 `Rpc`로 끝나야 한다.
- 두 명이 거의 동시에 Ready를 누르면 Game 로드가 두 번 호출될 수 있다. `starting` 플래그로 막는다.
- Game 씬을 로드하는 중에 Client가 나가면 `PlayerSpawner`가 매치를 시작하지 않아 화면이 멈춘다. 이 경우 4단계의 이탈 처리로 반드시 Lobby에 돌아가야 한다. `MatchInProgress`가 Game 로드 시작 시점에 true인지 확인한다.
- Lobby 씬에 배치한 NetworkObject도 처음 저장할 때 ID가 0이다. M3의 `RefreshNetworkIds`를 Lobby에도 적용한다.
- Prefab Variant도 NetworkObject 해시가 각자 달라야 한다. 등록 후 4개의 `GlobalObjectIdHash`가 서로 다른지 검사한다.

## 7. 완료 기준

- [ ] `P1 : 전사 [READY]`, `P2 : 마법사 [선택 중]`이 양쪽 화면에 같게 표시된다 (기획서 §4)
- [x] 선택한 직업과 맵으로 전투가 시작된다 (자동 점검)
- [x] 결과 화면 → 로비 → 다른 직업으로 다시 시작할 수 있다 (자동 점검)
- [ ] **(미실시)** 상위 계획 §8 시나리오 6(로비에서 Client 이탈), 7(전투 중 Client 강제 종료 → Host 로비 복귀), 10(Ready 직후 직업 변경 연타) 통과

## 8. 범위 밖

| 항목 | 담당 / 시점 |
|---|---|
| 캐릭터 카드 4장 선택 화면, 결과 화면 디자인 | 팀원 3 (임시 HUD를 교체) |
| 직업별 이동과 공격 | 팀원 2, M5 |
| 맵 2·3, 맵 기믹, 맵별 스폰 지점 | 팀원 3, 이후 |
| 프로토타입 삭제 | 새 구조에 전투가 들어온 뒤 |
| 같은 직업 선택 금지 | 하지 않음 (D5) |
