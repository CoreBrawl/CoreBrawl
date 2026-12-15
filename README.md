<img align="right" src="Assets/UI/Title/Image_CoreBrawlLogo.png" width="148" alt="Core Brawl 로고">

# Core Brawl

**피해율을 쌓고 상대를 경기장 밖으로 날려 보내세요.** Core Brawl은 다섯 파이터가 격투대회 스타디움에서 겨루는 2D 플랫폼 격투 게임입니다. 피해율이 높아진 상대를 발판 위에서 추격하거나, 경기장을 떠다니는 코어를 먼저 깨서 궁극기를 노려 보세요.

**Windows 64비트** · **키보드·마우스** · **훈련장 COM 1~3명** · **LAN 2~4인 개인전**

[게임 시작](#play) · [조작법](#controls) · [캐릭터](#fighters) · [경기 규칙](#rules) · [Unity 실행과 빌드](#build) · [개발 및 검사](#checks)

<a name="play"></a>

## 게임 시작

**실행 파일을 받았다면** ZIP을 모두 풀고 `CoreBrawl.exe`를 실행하세요. 다른 PC에 전달할 때도 `CoreBrawl_Data`와 DLL이 포함된 **빌드 폴더 전체**가 필요합니다. GitHub에서 소스를 받았다면 [Unity 실행과 빌드](#build)부터 진행하세요.

첫 실행에서는 오프닝이 끝날 때까지 기다리세요. 다음 실행부터는 **SKIP** 안내가 나오면 키 입력이나 마우스 클릭으로 건너뛸 수 있습니다. 타이틀에서 아무 키나 누르거나 클릭하면 포스터가 찢어지며 모드 선택 화면이 열립니다.

### 혼자 연습하기 · TRAINING

1. **TRAINING**을 선택합니다. P1은 플레이어, P2는 기본 COM입니다.
2. 더 많은 상대와 연습하려면 P3 또는 P4 칸 오른쪽 위의 **+**를 누르세요. 같은 자리에 생긴 **−**로 해당 COM만 뺄 수 있습니다.
3. 초상화에 마우스를 올려 미리 보고 클릭하거나 숫자키 `1`~`5`로 선택하세요. 같은 캐릭터를 다시 선택하면 준비가 취소됩니다.
4. **START MATCH**를 누르면 각 COM의 캐릭터가 무작위로 정해집니다. 같은 캐릭터가 여러 번 나올 수 있습니다.

경기가 끝나면 **재대결**로 COM을 다시 추첨하거나 **캐릭터 선택**으로 돌아갈 수 있습니다. 같은 상대와 다시 연습하려면 경기 중 `R`을 누르세요.

### 친구와 대전하기 · LAN BATTLE

모두 **같은 빌드**를 사용하고 같은 로컬 네트워크에 연결하세요. PC 한 대에서 연결만 확인하려면 게임을 두 번 실행하고 참가 창에 `127.0.0.1`을 입력하세요.

| 순서 | 방장 | 참가자 |
|---|---|---|
| 1. 입장 | **LAN BATTLE → CREATE ROOM**을 누르고 왕관 아래의 IPv4 주소를 알려 줍니다. | **LAN BATTLE → JOIN GAME**에서 방장의 IPv4 주소를 입력하고 **CONNECT** 또는 `Enter`를 누릅니다. |
| 2. 준비 | 초상화 또는 숫자키로 캐릭터를 선택합니다. | **YOU** 표시로 내 자리를 확인하고 캐릭터를 선택합니다. |
| 3. 시작 | 방장 포함 2~4명이 모두 준비하면 **START MATCH**를 누릅니다. | 캐릭터 선택과 동시에 준비됩니다. 같은 캐릭터를 다시 고르면 취소됩니다. |

- **접속이 안 될 때**는 방장 주소, 빌드 버전, 빈자리, 경기 진행 여부를 확인하세요. 통신에는 UDP `7777`을 사용합니다. 다른 PC에서는 `127.0.0.1` 대신 방장의 LAN 주소가 필요합니다.
- **경기 종료 후** 한 명이 로비 복귀 버튼을 누르면 모두 로비로 돌아가고 준비 상태가 초기화됩니다.
- **방 나가기**는 로비에서 **BACK** 또는 `Esc`, 전투 중에는 **2초 안에 `Esc` 두 번**입니다. 참가자가 나가도 2명 이상 남으면 이탈자를 탈락 처리하고 경기를 이어 갑니다. 방장만 남으면 로비로 돌아가고, 방장이 나가면 방이 닫힙니다.

<a name="controls"></a>

## 조작법

| 키 | 동작 |
|---|---|
| `A` / `D` 또는 `←` / `→` | 좌우 이동과 방향 전환 |
| `W` 또는 `↑` | 점프. 공중에서 한 번 더 누르면 2단 점프 |
| `S` 또는 `↓` 유지 | 상단 발판을 통과해 아래로 내려가기 |
| `J` 반복 | 기본 공격을 최대 4타까지 연결 |
| `K` | 바라보는 방향으로 옆 스매시 |
| `W + K` 또는 `↑ + K` | 위 스매시. 공중에서 높이를 되찾는 복귀기로도 사용 |
| `S + K` 또는 `↓ + K` | 아래 스매시 |
| `L` | 대시 |
| `H` 유지 | 지상에서 정면 실드 |
| `I` | 코어로 얻은 궁극기 사용 |

**복귀 팁**　발판 밖으로 밀려나면 경기장 쪽으로 이동하면서 공중 점프를 쓰세요. 높이가 더 필요하면 위 방향과 `K`를 동시에 누르세요. 위 스매시는 다시 착지하기 전까지 한 번만 쓸 수 있습니다.

### 훈련장 전용 키

| 키 | 동작 |
|---|---|
| `P` | 일시정지·재개 |
| `R` | 현재 캐릭터 구성으로 경기 초기화 |
| `T` | COM과 허수아비 전환 후 경기 초기화 |
| `F2` | 캐릭터와 발판의 판정 영역 표시·숨김 |
| `Esc` | 경기에서 캐릭터 선택으로 복귀. 선택 화면에서는 모드 선택으로 복귀 |

<a name="fighters"></a>

## 캐릭터

| 선택 키 | 캐릭터 | 전투 스타일 | 궁극기 |
|:---:|---|---|---|
| `1` | [케인 · KAIN](Assets/Resources/CharacterSelect/Image_KainIllustration.png) | 대검 연격과 전진 베기 | 첫 베기에 걸린 상대를 공중에 붙잡고 8연격 후 날려 보냅니다. |
| `2` | [베스퍼 · VESPER](Assets/Resources/CharacterSelect/Image_VesperIllustration.png) | 쌍단검과 빠른 접근 | 던진 단검이 적중하면 상대 뒤로 이동해 점점 빨라지는 난격을 펼칩니다. |
| `3` | [오린 · ORIN](Assets/Resources/CharacterSelect/Image_OrinIllustration.png) | 원거리 마력탄과 방향별 주문 | 전방의 중력장에 상대를 끌어들여 공중에 가둔 뒤 폭발시킵니다. |
| `4` | [루안 · RUAN](Assets/Resources/CharacterSelect/Image_RuanIllustration.png) | 주먹과 발차기를 잇는 근접 연타 | 지상에서 먹호랑이를 불러 붙잡힌 상대를 연속으로 할큅니다. |
| `5` | [택 · TAEK](Assets/Resources/CharacterSelect/Image_TaekIllustration.png) | 장봉 찌르기와 하단 쓸기 | 지상에서 청룡을 불러 상대를 포획하고 연타 후 날려 보냅니다. |

<a name="rules"></a>

## 경기 규칙

- **승패**　3초 카운트다운 뒤 각자 목숨 3개로 시작합니다. 피해율이 높을수록 같은 공격에도 더 멀리 밀려납니다. 마지막까지 살아남으면 승리하고, 마지막 생존자들이 동시에 모두 탈락하면 무승부입니다.
- **장외와 부활**　경기장 경계를 벗어나면 하단 패널의 목숨 구슬이 하나 줄고 피해율과 보유한 궁극기가 초기화됩니다. 목숨이 남으면 2.2초간 보호받으며 부활 발판을 타고 내려옵니다. 마지막 목숨을 잃으면 패널이 깨집니다.
- **궁극기 코어**　전투 시작 후 15~25초 사이에 중앙 장치가 작동하고, 1.5초 뒤 내구도 100의 코어가 나타납니다. 공격하면 밀려나며 **마지막으로 깬 한 명**이 궁극기를 얻습니다. 보유자의 캐릭터와 하단 패널 테두리가 빛납니다. 궁극기를 사용하거나 잃은 뒤에 다음 코어의 대기 시간이 시작됩니다.
- **궁극기 시전**　시전 중에는 다른 공격을 받아도 동작이 끊기지 않고 상대의 잡기에 걸리지 않습니다. 기술에 따라 피해율은 오를 수 있습니다.
- **다인전 시야**　세 명 이상이 살아 있을 때는 궁극기 배경이 발판과 전투원 뒤에 깔려 다른 플레이어도 계속 싸울 수 있습니다. 마지막 두 명이 남으면 1대1 확대 연출로 돌아갑니다.
- **결과 화면**　마지막 장외 순간에 화면이 느려지고 **GAME SET**이 나타납니다. 종이가 찢어지면 승자의 컷씬과 나머지 플레이어의 순위가 표시됩니다.

<a name="build"></a>

## Unity 실행과 빌드

| 구성 | 버전 |
|---|---|
| [Unity 에디터](ProjectSettings/ProjectVersion.txt) | `6000.3.27f1` |
| [Netcode for GameObjects](Packages/manifest.json) | `2.13.3` |
| [Unity Transport](Packages/packages-lock.json) | `2.7.4` |

최신 개발판은 **`develop`** 브랜치에 있습니다. 처음 내려받을 때 브랜치를 지정하세요.

```bash
git clone --branch develop https://github.com/CoreBrawl/CoreBrawl.git
```

1. Unity Hub에서 `Assets`, `Packages`, `ProjectSettings`가 있는 `CoreBrawl` 폴더를 추가하고 위 버전으로 엽니다.
2. 패키지 설치와 에셋 임포트가 끝나면 [Bootstrap.unity](Assets/Scenes/Bootstrap.unity)를 열고 **Play**를 누릅니다. [Title.unity](Assets/Scenes/Title.unity)에서 시작해도 에디터가 Bootstrap을 먼저 실행합니다.
3. Windows 빌드는 **Core Brawl → Build Windows Prototype**을 선택합니다. 검사에 통과하면 `Builds/Windows/CoreBrawl.exe`가 생성됩니다. 결과는 `Builds/build-result.txt`에서 확인할 수 있습니다.

개발 빌드는 **Build Windows Prototype (Development)** 메뉴를 사용합니다. 두 메뉴의 출력 폴더가 같으니 두 버전을 보관하려면 먼저 만든 폴더를 따로 복사하세요. `Builds/`는 Git에서 제외됩니다.

<a name="checks"></a>

## 개발 및 검사

[Bootstrap](Assets/Scripts/Network/Bootstrap.cs)이 네트워크를 초기화하고 타이틀을 엽니다. 훈련장은 타이틀에서, LAN 전투는 [Lobby 씬](Assets/Scenes/Lobby.unity)에서 공통 [TrainingRoom](Assets/Scripts/CoreBrawl/TrainingRoom.cs)을 사용합니다. [캐릭터별 테스트 씬과 승리 화면 테스트 씬](Assets/Scenes)은 개별 연출을 확인하는 용도입니다.

| 확인할 부분 | 코드 | Unity의 **Core Brawl** 메뉴 |
|---|---|---|
| 오프닝과 참가 팝업 | [TitleIntroPlayer](Assets/Scripts/CoreBrawl/TitleIntroPlayer.cs) · [LanJoinDialog](Assets/Scripts/CoreBrawl/LanJoinDialog.cs) | Run Intro Checks · Run Join Dialog Checks |
| 캐릭터 선택과 준비 | [훈련장](Assets/Scripts/CoreBrawl/TrainingCharacterSelect.cs) · [LAN](Assets/Scripts/CoreBrawl/LanCharacterSelect.cs) | Check Training Character Selection · Check LAN Character Selection |
| 전투 판정과 코어 | [ArenaSimulation](Assets/Scripts/CoreBrawl/ArenaSimulation.cs) · [ArenaCore](Assets/Scripts/CoreBrawl/ArenaCore.cs) | Run Simulation Checks |
| 스타디움과 다인전 연출 | [InkArenaLayout](Assets/Scripts/CoreBrawl/InkArenaLayout.cs) · [TrainingRoomInk](Assets/Scripts/CoreBrawl/TrainingRoomInk.cs) | Check Ink Arena |
| 접속과 로비 규칙 | [ConnectionManager](Assets/Scripts/Network/ConnectionManager.cs) · [LobbyManager](Assets/Scripts/Manager/LobbyManager.cs) | Run Network Checks |

[LAN 전투](Assets/Scripts/Network/LanArenaSession.cs)는 각 플레이어의 PC에서 자신의 이동·점프·대시를 먼저 처리합니다. 호스트가 초당 60회 전투를 계산해 공격·피해·넉백·목숨·코어·승패를 판정하고 초당 30회 상태를 전송합니다. 피격과 부활 중에는 호스트가 이동까지 제어합니다.

<details>
<summary>같은 PC에서 LAN 자동 대전 검사하기</summary>

`CoreBrawl.exe`가 있는 폴더에서 PowerShell 창 두 개를 엽니다. 첫 번째 창에서 호스트를 실행하고 몇 초 뒤 두 번째 창에서 참가자를 실행하세요.

```powershell
# 호스트
.\CoreBrawl.exe -batchmode -nographics -noaudio -lanSmoke -corePlayers 2 -coreHost -coreReport "$env:TEMP\CoreBrawl-Host.json" -logFile "$env:TEMP\CoreBrawl-Host.log"

# 참가자
.\CoreBrawl.exe -batchmode -nographics -noaudio -lanSmoke -corePlayers 2 -coreJoin 127.0.0.1 -coreReport "$env:TEMP\CoreBrawl-Guest.json" -logFile "$env:TEMP\CoreBrawl-Guest.log"
```

두 프로세스가 자동 종료되면 각 JSON에서 `passed`와 `returned`가 모두 `true`인지 확인합니다. 4인 검사는 모든 창에서 `-corePlayers 4`를 사용하고, 참가자 세 명의 보고서와 로그에 서로 다른 파일명을 지정하세요.

[LanSmokeRunner](Assets/Scripts/Network/LanSmokeRunner.cs)는 코어 획득과 탈락 상황을 만들어 전투, 궁극기, 승패와 로비 복귀를 검사합니다. 화면과 소리는 꺼져 있으므로 연출과 음향은 일반 실행에서 확인하세요.

</details>

## 관련 자료

- [초기 기획안](Docs/GameDesign.md) · [프로토타입 검증 기록](Docs/Validation.md) · [케인 전용 LAN 통합 당시의 기록](Docs/LanGameIntegration.md)
- [오디오 출처](Tools/Audio/Credits.md) · [폰트 라이선스](Assets/UI/Fonts/OFL.txt)
- [개발 일지 목차](Docs/Leejunseo/Core_Brawl_목차.md) · [전체 작업 일지](Docs/Leejunseo/Core_Brawl_전체작업일지.md) · [팀 작업 규칙](AGENTS.md)
