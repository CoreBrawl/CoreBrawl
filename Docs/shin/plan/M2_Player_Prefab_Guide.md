# 플레이어 프리팹 사용 안내 (팀원 2용)

M2에서 만든 네트워크 플레이어 기반이다. 이동, 공격, 직업 코드는 이 프리팹 위에 올린다.

- 브랜치: `feature/net-player`
- 프리팹: `Assets/Prefabs/Network/Player_Warrior.prefab`
- 테스트 씬: `Assets/Scenes/Game.unity` (스폰 지점 2개. 바닥은 `Assets/Prefabs/Maps/Map_Basic.prefab`을 실행 중에 생성)
- 직업 프리팹: `Player_Warrior`(0), `Player_Ninja`(1), `Player_Mage`(2), `Player_Gunner`(3). 나머지 셋은 `Player_Warrior`의 Prefab Variant다. 공통 수정은 `Player_Warrior`에 하면 셋에 반영된다

## 실행 방법

1. `Assets/Scenes/Title.unity`를 열고 Play. 자동으로 Bootstrap부터 실행된다.
2. 멀티 플레이 → 방 만들기.
3. 다른 창이나 다른 PC에서 게임 참가 → Host IP 입력.
4. 두 명이 모이면 Lobby로 이동한다. 1~4로 직업을 고르고 Space로 Ready. 둘 다 Ready면 Game 씬에서 고른 직업으로 스폰한다.

한 PC에서 두 창으로 시험할 때는 빌드(`Core Brawl → Build Windows Prototype`)를 하나 더 띄우고 `127.0.0.1`로 접속한다.

임시 조작: A / D 이동, Space 점프. 창이 포커스를 잃으면 입력을 무시한다.

## 프리팹 구성

| 컴포넌트 | 역할 | 손대도 되는지 |
|---|---|---|
| `NetworkObject` | 네트워크 객체 등록 | 그대로 둔다 |
| `NetworkTransform` | 위치 동기화. Owner 권한, X·Y 위치만 | 그대로 둔다 |
| `NetworkRigidbody2D` | 상대 캐릭터를 자동으로 Kinematic 처리 | 그대로 둔다 |
| `Rigidbody2D` | 물리. 중력 3, 회전 고정 | 수치 조정 가능 |
| `CapsuleCollider2D` | 몸통 판정 0.8 × 1.6 | 조정 가능 |
| `PlayerNetworkState` | Stock, Damage % 등 공유 값 | 값 추가 시 팀원 1과 상의 |
| `PlayerView` | 임시 외형. 슬롯 색, 바라보는 방향 표시 | 팀원 3의 애니메이션으로 교체 |
| `TemporaryPlayerMover` | 임시 이동 | **교체 대상** |

## 지켜야 할 규칙

### 1. 입력과 이동은 Owner만 처리한다

```csharp
public sealed class WarriorController : NetworkBehaviour
{
    void FixedUpdate()
    {
        if (!IsOwner) return;   // 상대 캐릭터는 NetworkTransform이 움직인다
        // 입력 읽기, Rigidbody2D 속도 설정
    }
}
```

`IsOwner` 검사를 빼면 상대 캐릭터까지 내 키보드로 움직이려 하고, 위치가 서로 덮어써진다.

`TemporaryPlayerMover`를 지우고 이동 스크립트를 붙이면 된다. 키 입력은 `Application.isFocused`일 때만 읽는다. 같은 PC에서 두 창을 띄워 시험할 때 두 창이 같이 움직이지 않게 하기 위해서다.

### 2. 판정과 수치는 Host가 정한다

피격, Damage %, 넉백 계산, Stock, 궁극기 지급은 Host에서만 계산한다(D2).

- `PlayerNetworkState`의 값은 Host만 쓸 수 있다. Client에서 `.Value`에 쓰면 오류가 난다.
- 예외: `Facing`(바라보는 방향)은 Owner가 쓴다.
- 공격은 Owner가 Host에게 요청하고, Host가 판정한다. 공격 RPC와 넉백 RPC 하나씩은 팀원 1과 같이 연결해 패턴을 만든다(M2 이후 작업).

### 3. 넉백과 리스폰은 Host가 계산하고 Owner가 적용한다

위치의 권한이 Owner에게 있어서 Host가 상대 캐릭터를 직접 움직일 수 없다. Host가 계산한 속도를 `[Rpc(SendTo.Owner)]`로 보내고, 받은 쪽이 자기 Rigidbody2D에 적용한다.

### 4. 전투 중일 때만 움직인다 (M3)

카운트다운과 결과 화면에서는 입력을 막아야 한다. 이동과 공격 코드 맨 앞에서 확인한다.

```csharp
if (!GameManager.CanAct) return;   // Fighting 단계일 때만 true
```

### 5. Death Zone과 리스폰 (M3)

- 화면 밖 판정은 지금 `GameManager.FixedUpdate`의 임시 경계 검사가 한다. Death Zone을 만들면 Host에서 아래를 호출하고, 임시 검사(`shortcut:` 주석이 있는 블록)는 지운다.

  ```csharp
  if (IsServer) GameManager.Instance.ServerReportRingOut(player.OwnerClientId);
  ```

- 같은 플레이어의 보고는 1초 동안 한 번만 처리하므로 Trigger가 여러 번 불려도 된다.
- Stock 감소, Damage 초기화, 리스폰 위치 이동은 GameManager가 한다. 리스폰은 `PlayerNetworkState.RespawnRpc`가 Owner 쪽에서 속도를 0으로 만들고 스폰 지점으로 순간이동시킨다. 리스폰 무적 같은 전투 규칙을 넣으려면 이 RPC에 붙인다.

### 6. 값이 바뀔 때 화면을 갱신하려면

```csharp
state.DamagePercent.OnValueChanged += (previous, current) => { /* HUD 갱신 */ };
```

## 직업 추가

M4에서 `Player_Ninja`, `Player_Mage`, `Player_Gunner`를 같은 구성으로 추가한다. 새 프리팹을 만들면 `Assets/DefaultNetworkPrefabs.asset`에 등록되어 있는지 확인한다. 등록이 빠지면 Client에서 스폰되지 않는다.

## 아직 없는 것

- `NetworkAnimator`: 애니메이터가 생기면 추가한다. 빈 Animator에 붙이면 오류가 나서 지금은 넣지 않았다.
- 진짜 Death Zone: 위 5번 참고. 지금은 임시 경계 검사다.
- 맵: 지금은 바닥 하나뿐이다. 팀원 3의 맵 프리팹으로 교체한다.
