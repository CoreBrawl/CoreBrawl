# M2. 씬 전환 + 플레이어 생성 + 이동 동기화

- 상위 계획: `Team1_Network_GameSystem_Plan.md` §7 M2
- 대응: 기획서 §17 3~4단계. 담당 범위는 플레이어 생성, 상태 동기화, 씬 전환
- 상태: **구현 완료.** 화면 확인과 두 PC 검증은 아직 하지 않았다
- 기록: `Docs/shin/walkThrough/2026-11-03_M2_플레이어생성_이동동기화.md`
- 팀원 2용 안내: `M2_Player_Prefab_Guide.md`
- 브랜치: `feature/net-player`, 커밋 `8d75977`

---

## 1. 목표

두 명이 접속하면 Game 씬에서 각자 자기 캐릭터를 움직이고, 상대 화면에도 같은 위치가 보이게 한다. **이 단계의 결과물에서 팀원 2의 전투 작업이 시작된다.**

## 2. 설계

### 권한 (D2)

| 항목 | 쓰는 쪽 | 방식 |
|---|---|---|
| 위치, 이동, 점프 | Owner | `NetworkTransform`(Owner 모드, X·Y만) + `NetworkRigidbody2D` |
| 방향 | Owner | `NetworkVariable<sbyte> Facing` (Owner 쓰기) |
| 슬롯, 직업, Stock, Damage %, 궁극기 | Host | `PlayerNetworkState`의 NetworkVariable |

Host는 Client 캐릭터를 직접 옮길 수 없다. 넉백과 리스폰은 `[Rpc(SendTo.Owner)]`로 보내고 Owner가 적용한다.

### 씬 전환과 스폰

```text
두 명 접속 → ConnectionManager가 SceneFlow.LoadGame (NGO SceneManager, 임시. M4에서 Lobby로 교체)
          → 모든 Client 로드 완료(OnLoadEventCompleted) → PlayerSpawner가 슬롯별 스폰
```

- `SpawnAsPlayerObject(clientId, destroyWithScene: true)`. 기본값 false로 두면 씬을 나간 뒤에도 플레이어가 남는다.
- `Slot`은 스폰한 다음에 쓴다. 스폰 전에 NetworkVariable에 쓰면 NGO가 경고한다.
- 스폰 지점: x = -4(P1), 4(P2). 프로토타입 기준이다.
- NetworkConfig: `EnableSceneManagement = true`, `TickRate = 60`

### 파일

| 파일 | 역할 |
|---|---|
| `Player/PlayerNetworkState.cs` | 공유 상태 |
| `Player/PlayerView.cs` | 임시 외형 |
| `Player/TemporaryPlayerMover.cs` | 임시 이동. `if (!IsOwner) return;` 패턴의 예시이며 팀원 2 코드로 교체한다 |
| `Manager/PlayerSpawner.cs` | Host 전용 스폰 |
| `Prefabs/Network/Player_Warrior.prefab` | NetworkObject, NetworkTransform, NetworkRigidbody2D, Rigidbody2D, PlayerNetworkState |
| `Scenes/Game.unity` | 카메라, 바닥(폭 15, 윗면 y = -2), 스폰 지점 2개 |

### 이탈 처리

| 상황 | 결과 |
|---|---|
| 게임 중 Host 종료 | Client가 `방장과 연결이 끊겼습니다`와 함께 타이틀로 |
| 게임 중 Client 종료 | Host도 방을 닫고 `상대가 나가 게임을 종료했습니다`와 함께 타이틀로 (M4에서 로비 복귀로 변경) |
| 게임 중 3번째 접속 | `이미 게임이 진행 중입니다` |

## 3. 작업 목록

- [x] `EnableSceneManagement`, TickRate 60
- [x] `SceneFlow.LoadGame`, `OnLoadEventCompleted`에서 스폰
- [x] 두 명이 모이면 바로 Game 씬으로 이동 (임시)
- [x] `Player_Warrior` 프리팹. `NetworkAnimator`는 Animator가 생기면 추가한다
- [x] `PlayerSpawner`, 스폰 지점 2개
- [x] 임시 이동으로 전사 VS 전사 확인
- [x] 게임 중 이탈 처리, 타이틀에서 종료 사유 표시
- [x] `CoreBrawlNetworkSetup`: 프리팹, 임시 스프라이트, Game 씬 생성. 다시 실행해도 기존 내용을 덮어쓰지 않는다
- [x] 팀원 2용 안내서
- [ ] 공격 RPC 하나와 넉백 RPC 하나를 팀원 2와 끝까지 연결해 패턴 만들기 (후속 작업)

## 4. 완료 기준과 결과

| 기준 | 결과 |
|---|---|
| 두 PC에서 각자 자기 캐릭터만 조작 | **같은 PC 자동 점검만 통과.** 한쪽 입력은 자기 캐릭터에만 적용된다 |
| 상대 움직임이 끊기지 않음 | **위치 일치만 확인.** 정지 위치 차이 0.01 이내. 화면으로는 보지 않았다 |
| 팀원 2용 안내 | 완료 |

## 5. 남은 일

- 화면을 띄워 움직임의 부드러움, 키보드 조작, 점프, 카메라를 확인
- 두 PC 간 접속
- 공격·넉백 RPC 패턴을 팀원 2와 연결
