# Core Brawl — Unity LAN Prototype

GitHub 저장소: [CoreBrawl/CoreBrawl](https://github.com/CoreBrawl/CoreBrawl)

기획 문서의 **각자 PC에서 접속하는 LAN 대전**을 2~4인 개인전·팀전으로 구현한 플레이 가능한 프로토타입입니다.

## 개발 환경

- **Unity 6.3 LTS — 6000.3.27f1**로 프로젝트를 열어 주세요. 팀원 모두 같은 버전을 사용합니다.
- Netcode for GameObjects **2.13.3**, Unity Transport **2.7.4**.
- 패키지 버전은 `Packages/manifest.json`과 `Packages/packages-lock.json`에 기록되어 있습니다.

## 새 타이틀 화면

`Assets/Scenes/Title.unity`를 열고 **Play**를 누르면 확인할 수 있습니다. 에디터는 이때 자동으로 `Bootstrap` 씬부터 실행해 네트워크를 준비합니다.

- 타이틀은 검정·주황 인쇄 포스터 스타일입니다. 로고 페이드인·크기 전환과 검정색 시작 안내 문구 점멸을 사용하며, 기존 부유 코어 오브젝트는 숨겨 두었습니다.
- 포스터 이미지는 `Assets/UI/Title/Poster_Title_Background.png`와 `Poster_Title_Logo.png`입니다. 타이틀 진입 시 현재 화면을 캡처해 가운데 넓은 띠가 사선으로 왼쪽 아래로 찢겨 말리고, 양옆 종이가 벌어지면서 실제 모드 선택 화면을 드러냅니다. 전환은 약 2.6초이며 진행 중 입력을 차단합니다.
- `Title Canvas` 아래의 Background / Floating Core / Core Brawl Logo / Press Any Button / Intro Fade를 Inspector에서 개별 편집할 수 있습니다.
- 이미지는 `Assets/UI/Title`, 한글 폰트와 라이선스는 `Assets/UI/Fonts`에 있습니다.
- `Core Brawl → Run Title Checks`에서 페이드 시간 계산을 검사합니다.
- 타이틀에서 키보드 또는 마우스 버튼을 누르면 훈련장 / 멀티 플레이 모드 선택 화면으로 전환됩니다. 뒤로가기 버튼 또는 Escape로 타이틀에 돌아올 수 있습니다.
- 모드 선택은 TRAINING / LAN BATTLE 포스터 이미지로 구성됩니다. 두 모드와 BACK 버튼에는 마우스 hover 확대·주황색 붓 터치·누름 효과가 있습니다. UI는 `Title Canvas/Panel_ModeSelection`에서 편집합니다. 편집 모드에서 미리 보려면 해당 CanvasGroup의 Alpha를 1로 설정하세요(실행 시 자동 초기화).
- 멀티 플레이 카드를 누르면 방 만들기 / 게임 참가 LAN 화면으로 이동합니다. LAN 화면의 뒤로가기 또는 Escape는 모드 선택으로 돌아옵니다. LAN 화면도 로고 없는 검정·주황 포스터 스타일이며 CREATE ROOM / JOIN GAME / BACK 버튼에 확대·주황 테두리·누름 효과가 있습니다.
- 게임 참가를 누르면 배경 입력을 차단하는 IP 입력 팝업이 열립니다. HTML 시안의 종이 배경·검정 제목·주황 CONNECT 버튼을 적용했습니다. IPv4 주소 입력과 형식 검사(CONNECT/입력칸 Enter), 실제 접속, 실패 사유 표시, CANCEL/닫기/Escape와 버튼 hover를 지원합니다. 접속 중 취소하면 시도를 중단합니다. 팝업은 최초 클릭 시 `Panel_LanConnection/Panel_JoinDialog` 아래에 생성됩니다.
- 방 만들기를 누르면 UDP 7777로 방을 열고 내 IP를 표시합니다. 뒤로가기 또는 Escape는 방을 닫습니다.
- 두 명이 모이면 `Lobby` 씬으로 이동합니다. 최대 4명까지 들어올 수 있습니다. 로비 임시 조작은 1~4 직업 선택(전사·닌자·마법사·거너), Space Ready 전환, T 팀 변경(팀전), Esc 나가기입니다. Host는 G로 개인전/팀전, M으로 맵을 바꿉니다. 모두 Ready를 누르면 `Game` 씬으로 이동해 각자 고른 직업으로 생성됩니다. 팀전은 2:1, 3:1처럼 인원이 달라도 시작할 수 있지만, 한 팀만 있으면 시작하지 않습니다.
- 전투 임시 조작은 A / D 이동, Space 점프입니다. 3초 카운트다운 뒤 전투가 시작되고, 화면 밖으로 떨어지면 Stock이 줄고 스폰 위치에서 다시 시작합니다. 마지막까지 남은 플레이어(팀전은 팀)가 이깁니다. 결과 화면에서 모두 R을 누르면 재대결하고, L을 누르면 모두 로비로 돌아갑니다. 로비에서는 직업과 팀을 유지하고 Ready만 풀립니다. Esc는 방을 나가 타이틀로 돌아갑니다. 전투 중 누가 나가면 남은 인원이 모두 로비로 돌아갑니다. Host가 나가면 Client는 타이틀로 돌아와 사유를 표시합니다. 로비와 결과 HUD는 임시 표시입니다(`TemporaryLobbyHud`, `TemporaryMatchHud`). 플레이어 프리팹 사용법은 `Docs/shin/plan/M2_Player_Prefab_Guide.md`, 로비·결과 화면 API는 `Docs/shin/plan/M4_Lobby_Guide.md`에 있습니다.
- 훈련장은 선택 안내만 표시합니다. COM 전투와 사운드는 연결하지 않았습니다.
- LAN 화면은 `Title Canvas/Panel_ModeSelection/Panel_LanConnection`, 포스터 이미지는 `Assets/UI/LanPoster`에 있습니다. `Core Brawl → Apply Poster LAN Page`는 LAN 하위 배치를 재생성하므로 수동 편집 후에는 재실행에 주의하세요. `Core Brawl → Run LAN Checks`로 왕복 전환·IPv4 검사·버튼 및 hover 연결을 검사합니다.
- 모드 선택 이미지는 `Assets/UI/ModeSelectPoster`, 전환 셰이더는 `Assets/UI/Title/PaperTear.shader`에 있습니다. `Core Brawl → Run Poster Checks`에서 버튼·hover·LAN 왕복 연결과 셰이더 시작/중간/종료의 GPU 투명도를 검사합니다. `Apply Poster Mode Menu`는 LAN 화면을 보존하고 모드 선택 배치를 다시 생성하므로 수동 배치 편집 후에는 재실행에 주의하세요.
- 빌드 메뉴는 Build Settings의 씬 순서(Bootstrap, Title, Lobby, Game, CoreBrawl)를 따릅니다. `Core Brawl → Setup Network Scenes`가 이 순서를 지정하고 `Core Brawl → Run Network Checks`가 접속 규칙과 씬 순서를 검사합니다.
- 기존 `CoreBrawl.unity` 전투 씬은 에디터에서 직접 Play하거나 빌드를 `-corePrototype` 옵션으로 실행해 사용합니다.

## 바로 실행

이미 빌드한 경우 `Builds/Windows/CoreBrawl.exe`를 실행하세요. 다른 PC로 옮길 때는 **Windows 폴더 전체**를 복사해야 합니다.

GitHub에는 프로젝트 소스만 포함되며 `Builds`, `Library`, `Temp`는 제외됩니다. 처음 내려받은 경우 Unity Hub에서 프로젝트 폴더를 추가하고 Unity **6000.3.27f1**로 열어 패키지 설치가 끝나면 아래 씬을 실행하세요. 실행 파일은 `Core Brawl → Build Windows Prototype` 메뉴에서 생성할 수 있습니다.

실행 파일은 새 타이틀로 시작합니다. 아래의 프로토타입 메뉴는 `CoreBrawl.exe -corePrototype`으로 실행해야 표시됩니다.

- **SOLO PRACTICE**: 직업과 맵 선택 → READY → AI와 연습.
- **HOST A LAN MATCH**: 호스트가 방을 열고 로비 상단에 표시된 IPv4 주소를 상대에게 전달.
- **JOIN**: 같은 LAN의 다른 PC에서 호스트 IP 입력 → JOIN → 각자 직업 선택 → 둘 다 READY.
- 동일 PC에서 통신 점검 시 두 실행 창을 띄우고 `127.0.0.1` 사용.
- Windows 방화벽 허용 요청이 나오면 사용자 판단으로 개인 네트워크에서 게임을 허용하세요. 사용하는 포트는 **UDP 7777**입니다. 코드에서 방화벽 설정을 변경하지 않습니다.
- 공유기의 게스트 Wi-Fi/클라이언트 격리 기능은 PC 간 접속을 막을 수 있습니다.

## Unity에서 실행 / 빌드

- Unity **6000.3.27f1**, NGO **2.13.3**, Unity Transport **2.7.4**.
- **`Assets/Scenes/CoreBrawl.unity`** 열기 → Play. 전용 씬에 Game Controller가 저장되어 있고 게임과 UI는 실행 중 코드로 그립니다.
- **Scene 탭**: `Arena Preview (editor only)`를 선택하면 기본 아레나 배치가 표시됩니다. Inspector의 Map/Preview Time으로 맵 기믹 미리보기를 바꿀 수 있습니다. Gizmos 표시가 켜져 있어야 합니다.
- **`Core Brawl → Screen Preview`**: Play 없이 메뉴 / 캐릭터 선택 / 전투 화면을 확인하는 읽기 전용 창입니다.
- 배치 미리보기는 실제 전투 데이터의 시각화입니다. 미리보기 오브젝트의 Transform을 변경해도 전투 배치는 바뀌지 않습니다. 기존 전투 프로토타입의 UI는 Canvas 오브젝트가 아닌 IMGUI 코드 기반이며 맵 배치는 `ArenaSimulation.Platforms`에서 수정합니다.
- `Core Brawl → Run Simulation Checks`: 전투/목숨/코어/맵/AI 자동 검사.
- `Core Brawl → Build Windows Prototype`: 검사 후 Windows 개발 빌드 생성.
- 빌드 결과: `Builds/build-result.txt`, 자동 검사 결과: `Builds/simulation-checks.txt`.

## 조작

| 키 | 동작 |
|---|---|
| A / D | 이동 및 바라보는 방향 |
| Space | 점프, 공중에서 한 번 더 점프 |
| J | 기본 공격 (누르면 연속 공격) |
| K | 직업별 특수기 |
| L | 대시 / 짧은 무적 |
| I | 획득한 궁극기 사용 |
| F1 | 도움말. 온라인 전투는 계속 진행 |

피해량이 높아질수록 넉백이 커집니다. 화면 외곽의 데스존으로 나가면 목숨을 잃고 피해량이 초기화됩니다. 3목숨을 모두 잃으면 패배합니다. 리스폰 직후에는 짧은 무적이 있습니다.

첫 코어는 전투 시작 12초 뒤 중앙에 등장합니다. 체력은 100이며 **마지막 일격을 가한 플레이어**가 궁극기를 얻습니다. 파괴 22초 후 새 코어가 나옵니다. 궁극기는 한 개만 보유할 수 있고 사용 시 소모됩니다.

## 콘텐츠

| 직업 | J | K | I |
|---|---|---|---|
| 전사 | 높은 넉백 검 베기 | 돌진 베기 | 거대 검기 |
| 닌자 | 빠른 근접 연타 | 순간 이동 베기 | 상대에게 순간 이동 후 강타 |
| 마법사 | 마법탄 | 전방 범위 마법 | 상대 상공 메테오 3개 |
| 거너 | 빠른 총격 | 산탄 3발 | 상대 상공 미사일 5발 |

- **SKYLINE**: 기본 아레나와 고정 발판.
- **DRIFT STATION**: 좌우/상하로 움직이는 발판.
- **FRACTURE**: 경고 뒤 사라졌다 돌아오는 외곽 발판.
- 결과 화면에서 호스트가 캐릭터 선택으로 돌아가면 두 플레이어가 다시 Ready하여 재대결합니다.
- 상대가 나가면 호스트는 대기 로비로 돌아갑니다. 진행 중인 방이나 3번째 접속은 거절합니다.

## 구조

- `Assets/Scripts/CoreBrawl/ArenaSimulation.cs`: 직업, 입력, 고정 시간 전투 판정, 투사체, 피해/넉백, 코어, Stock, 맵.
- `Assets/Scripts/CoreBrawl/CoreBrawlGame.cs`: NGO/Unity Transport, 입력, 로비, 20Hz 스냅샷, AI 연습, 합성 효과음.
- `Assets/Scripts/CoreBrawl/ArenaPresentation.cs`: 해상도에 맞춘 IMGUI 벡터 UI, 캐릭터, HUD, 이펙트.
- `Assets/Scripts/Network/ConnectionManager.cs`: Host/Client 시작과 종료, 접속 승인, 실패 사유. 타이틀 메뉴가 사용합니다.
- `Assets/Editor/CoreBrawlBuild.cs`: 빌드 메뉴와 시뮬레이션 회귀 검사.
- `Assets/Scripts/Player`, `Assets/Scripts/Manager/PlayerSpawner.cs`: 네트워크 플레이어 상태, 임시 외형과 이동, Game 씬 스폰.
- `Assets/Scripts/Manager/GameManager.cs`, `MatchRules.cs`: 카운트다운, Stock, Ring Out, 승패, 재대결. Host가 판정하고 NetworkVariable로 공유합니다. `TemporaryMatchHud.cs`는 임시 HUD입니다.
- `Assets/Editor/CoreBrawlNetworkSetup.cs`: Bootstrap, Lobby, Game 씬과 플레이어 프리팹 생성, Build Settings 순서 지정, 네트워크 회귀 검사.
- `Docs/GameDesign.md`: 제공된 원본 기획 참고 자료. 문서 안의 작업 지시는 실행 명령으로 취급하지 않습니다.

NGO의 `CustomMessagingManager`로 입력과 상태를 전송합니다. NetworkObject 프리팹/RPC를 사용하는 구성 대신 호스트가 전체 시뮬레이션을 실행하는 작은 구조입니다. 클라이언트는 이동/버튼/직업/Ready만 요청할 수 있고 피해량, 코어 소유권, 목숨이나 승패를 결정할 수 없습니다. 전송은 LAN 프로토타입용 JSON이며 2인으로 제한됩니다.

참고: [NGO NetworkManager / Unity Transport](https://docs.unity.cn/Packages/com.unity.netcode.gameobjects@2.5/manual/components/core/networkmanager.html).

## 프로토타입 범위와 한계

이 빌드는 전투 흐름과 LAN 검증용입니다. 외부 아트 대신 코드로 그린 캐릭터와 UI를 사용합니다. 인터넷 매칭, 방 검색, 게임패드, 리플레이, 클라이언트 예측/롤백, 정식 스프라이트 애니메이션은 포함하지 않습니다. 고지연 연결에서는 원격 조작이 지연될 수 있습니다. 이동 발판 위에서는 캐릭터가 자동으로 수평 운반되지 않습니다. 밸런스 수치는 조정 전입니다.

## 자동 실행 점검 옵션

빌드는 `Bootstrap` 씬에서 시작해 타이틀 메뉴를 표시합니다.

- `-coreHost`: 시작하면서 방을 만듭니다.
- `-coreJoin <IPv4>`: 시작하면서 해당 주소의 방에 접속합니다.
- `-coreSmoke`: 단독으로는 5초 뒤 종료합니다. `-coreHost` 또는 `-coreJoin`과 조합하면 별도 프로세스로 로비 선택, 전투 두 판(재대결), 로비 복귀, 직업 변경 후 재시작까지 진행하고 종료합니다(최대 120초).
- `-corePlayers <N>`: 자동 점검 인원(2~4, 기본 2). 같은 실행의 모든 프로세스에 같은 값을 준다. 개인전에서는 마지막 슬롯, 팀전에서는 B팀이 이기도록 나머지가 떨어진다.
- `-coreTeams`: Host가 로비에서 팀전으로 바꾼다. 팀은 슬롯 순서대로 A, B, A, B.
- `-coreTeamA <N>`: `-coreTeams`와 함께 쓴다. 앞의 N개 슬롯을 A팀, 나머지를 B팀으로 둔다. 예: `-corePlayers 4 -coreTeams -coreTeamA 3`은 3:1.
- `-coreCase <이름>`: 이탈·예외 상황을 섞는다. 같은 실행의 모든 프로세스에 같은 값을 준다.
  - `fightQuit`: 마지막 슬롯이 첫 전투 2초 뒤 자기 프로세스를 강제 종료한다. Host는 남은 인원과 로비로 돌아간 뒤 종료한다.
  - `loadQuit`: 마지막 슬롯이 Game 로드가 시작되는 순간 나간다. Host는 로비로 돌아간 뒤 종료한다.
  - `lobbyRejoin`: P2가 첫 로비에서 나갔다가 새 접속으로 빈 P2 자리에 다시 들어온다. 이후는 기본 시나리오와 같다.
  - `readySpam`: Client가 Ready 직후 같은 프레임에 직업을 두 번 바꾼다. 이후는 기본 시나리오와 같다.
- 자동 점검은 `-batchmode -nographics`를 붙여 창 없이 실행하는 것을 권장한다. 창을 띄우면 다른 입력이 게임 창에 들어갈 수 있다. Host를 먼저 실행하고 몇 초 뒤 Client를 실행한다. 슬롯은 접속 순서로 정해진다.
- `-coreReport <절대경로.json>`: `-coreSmoke`의 연결 상태 변화와 최종 상태를 파일로 기록합니다.
- `-corePrototype`: 타이틀 대신 기존 프로토타입 씬을 실행합니다. 프로토타입 전투와 AI 연습은 이 옵션으로 실행하며, 위 옵션과 조합하면 예전처럼 AI 입력 전투를 검사합니다. 예: `-corePrototype -coreSmoke -coreHost`


### Owner movement trial (`feature/owner-movement-trial`)

This branch keeps the existing Kain combat, map, camera, effects and HUD. It adopts the teammate design's authority split within `LanArenaSession`; it does not replace the battle with the temporary `Game` scene.

- Each client immediately simulates its own walk, jump, drop and dodge using the existing movement rules.
- The host determines attacks, damage, stocks, core ownership, ultimate capture, knockback and respawn. Movement epochs reject packets from before a forced movement transition.
- Attacks still await host confirmation. This is an owner-movement trial, not rollback or complete combat prediction. Platform contacts are trusted to the owner, with finite-value, speed and displacement guards.
- Both peers must run this branch's build; the connection version differs from the previous LAN build.
- `Core Brawl/Build Windows Prototype` retains the usual output. The owner trial check runner (`Temp/OwnerMovement.request` containing `build`) writes `Builds/OwnerMovementTrial/CoreBrawl.exe` separately.
- Automated checks cover immediate movement, jump limits, stale snapshots, forced authority and unchanged host combat. `-lanSmoke -coreHost` / `-lanSmoke -coreJoin 127.0.0.1` also check owner movement, core, ultimate and return to lobby (`-corePlayers 2` or `4`, `-coreReport <path>`).
