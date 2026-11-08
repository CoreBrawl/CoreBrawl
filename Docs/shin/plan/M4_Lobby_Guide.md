# 로비 사용 안내 (팀원 3용)

M4에서 만든 로비와 결과 화면 연결이다. 캐릭터 선택 화면과 결과 화면은 여기 API를 호출해서 만든다.

- 브랜치: `feature/net-lobby`
- 씬: `Assets/Scenes/Lobby.unity` (`LobbyManager`, 임시 `TemporaryLobbyHud`)
- 임시 화면: `TemporaryLobbyHud`(로비), `TemporaryMatchHud`(전투, 결과). 새 화면을 넣으면 둘 다 지운다
- 인원: 2~4명. 모드는 개인전(`MatchMode.FreeForAll`)과 팀전(`MatchMode.Teams`, A·B 2팀)

## 흐름

Title에서 방 만들기 → 두 번째 플레이어 접속 → 모두 Lobby(3·4번째는 로비로 바로 들어온다) → 모두 Ready → Game → 결과 화면에서 재대결(전원 동의) 또는 로비 복귀(한 명만 눌러도 이동) → Lobby. 로비로 돌아오면 슬롯, 직업, 팀, 모드, 맵은 그대로이고 Ready만 풀린다.

- 시작 조건: 2명 이상, 전원 Ready. 팀전은 인원이 달라도(2:1, 3:1) 시작하지만, 모두 같은 팀이면 시작하지 않는다.
- 승리: 마지막까지 Stock이 남은 사람(개인전) 또는 팀(팀전). Stock이 0이 된 사람은 그 판에서 빠진다.
- 전투 중 누가 나가면 남은 인원과 상관없이 모두 Lobby로 돌아간다.

## 로비 API

```csharp
var lobby = LobbyManager.Instance;          // Lobby 씬에서만 있다. lobby.IsSpawned를 확인하고 쓴다
lobby.Slots                                 // NetworkList<LobbySlot>. 앉은 사람만 슬롯 순서로 들어 있다
lobby.MapId                                 // NetworkVariable<int>
lobby.Mode                                  // NetworkVariable<MatchMode>
lobby.RequestJobRpc(jobId);                 // 0 전사, 1 닌자, 2 마법사, 3 거너. 바꾸면 내 Ready가 풀린다
lobby.RequestTeamRpc(team);                 // 0 = A, 1 = B. 팀전에서만 처리된다. 바꾸면 내 Ready가 풀린다
lobby.RequestReadyRpc(bool ready);
lobby.RequestMapRpc(mapId);                 // Host만 처리된다. 바꾸면 전원 Ready가 풀린다
lobby.RequestModeRpc(MatchMode mode);       // Host만 처리된다. 바꾸면 전원 Ready가 풀린다

LobbySlot { int Slot; ulong ClientId; int JobId; int Team; bool Ready; }
bool mine = seat.ClientId == NetworkManager.Singleton.LocalClientId;
```

- **목록 인덱스는 슬롯 번호가 아니다.** P2가 나가면 P3가 목록의 두 번째에 온다. 카드 위치는 `seat.Slot`(0~3, P1~P4)으로 정한다.
- 새로 들어온 사람은 비어 있는 가장 앞 슬롯에 앉는다. 팀 기본값은 슬롯 순서대로 A, B, A, B.
- 화면은 `Slots.OnListChanged`, `MapId.OnValueChanged`, `Mode.OnValueChanged`를 구독해 다시 그린다. 처음 그릴 때는 구독 전에 현재 값을 한 번 읽는다. Host IP는 `ConnectionManager.Instance.LocalAddresses`.

## 결과 화면 API

```csharp
var game = GameManager.Instance;
game.Phase.Value == MatchPhase.MatchOver    // 결과 화면을 띄울 때
game.Mode.Value                             // 개인전 / 팀전
game.WinnerTeam.Value                       // 개인전: 이긴 슬롯(0 = P1). 팀전: 이긴 팀(0 = A). -1이면 무승부
game.TeamOf(player)                         // 개인전은 슬롯, 팀전은 팀
game.RequestRematchRpc();                   // 전원이 누르면 재시작
game.RequestReturnToLobbyRpc();             // 누른 즉시 모두 Lobby로
ConnectionManager.Instance.Leave();         // 나가기

PlayerNetworkState: Slot, JobId, Team, Stocks, DamagePercent, HasUltimate
```

## 맵 추가

1. 맵 프리팹을 `Assets/Prefabs/Maps/`에 만든다. 정적 지형이라 `NetworkObject`를 붙이지 않는다. 각자 로컬에서 생성한다.
2. Game 씬의 `GameManager.mapPrefabs` 배열 끝에 추가한다. 순서가 맵 ID다.
3. `LobbyRules.MapCount`를 배열 길이에 맞춘다. 다르면 `Core Brawl → Run Network Checks`가 실패한다.
4. 스폰 지점은 아직 Game 씬의 `PlayerSpawner` 아래에 슬롯별로 4개 고정이다(P1 -4, P2 4, P3 -1.5, P4 1.5). 맵마다 달라야 하면 팀원 1에게 말한다.
