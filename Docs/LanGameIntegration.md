# LAN 케인·베스퍼·오린·루안·택 전투 통합

`feature/lan-game-integration`에서 develop을 기준으로 구현했다. `feature/combat-sync`의 코드는 가져오지 않았다.

## 실행

- Bootstrap 또는 Title에서 실행한다. 양쪽 PC는 같은 빌드와 같은 LAN을 사용한다.
- LAN BATTLE → CREATE ROOM: 혼자서도 4칸 로비에 진입하며 호스트 IPv4 주소를 표시한다.
- 다른 PC에서 JOIN GAME에 호스트 IPv4를 입력한다. UDP 7777을 사용한다.
- 케인(1), 베스퍼(2), 오린(3), 루안(4), 택(5) 중 원하는 초상화를 클릭하거나 숫자 키를 누르면 준비가 완료된다. 같은 캐릭터를 다시 선택하면 취소된다. 2~4명이 입장하여 모두 캐릭터를 선택하면 방장에게 START MATCH가 활성화된다.
- 3초 카운트다운 후 개인전을 시작한다. 베스퍼의 궁극기는 단검을 맞힌 상대 한 명을 중앙으로 끌어와 8연격 후 날린다.
- 오린은 J를 연타해 마력탄, 쌍궤도, 마법창, 룬 폭발 순으로 공격한다. K는 전방 광선, W+K는 상승 나선, S+K는 착지 시 양쪽에 수정이 솟는 공격이다. 코어 획득 후 I를 누르면 전방의 상대 한 명을 포획해 공중에서 네 번 타격하고 별을 붕괴시켜 날린다. 빗나가도 코어는 소모된다.
- 루안은 J 4연격, K 옆 스매시, W+K 위 스매시, S+K 아래 스매시, L 대시를 쓴다. 코어를 얻고 지상에서 I를 누르면 전방의 한 명을 잡는다. 첫 타격과 호랑이 발톱 8연타, 마지막 날리기까지 총 10타로 60%의 피해를 준다. 빗나가도 코어는 소모된다.
- 택은 J로 장봉 4타를 이어 최대 37%의 피해를 준다. K는 돌진 찌르기, W+K는 공중 복귀가 가능한 상승격, S+K는 착지 시 양옆을 치는 내려찍기다. 코어 획득 후 지상에서 I를 누르면 청룡이 전방의 한 명을 붙잡는다. 첫 타격, 연속 8타, 마지막 날리기로 총 60%의 피해를 준다. 빗나가도 코어를 소모한다.
- A/D 이동, L 대시, W 2단 점프, S 발판 하강, J 4타 콤보, K 옆 스매시, W/S+K 위/아래 스매시, H 실드, I 궁극기. 방향키도 지원한다.
- 기본 목숨은 3개이며 마지막 생존자가 승리한다. 종료 화면에서 RETURN TO LOBBY로 모두 돌아가 다시 선택한다.
- 루안이 승리하면 종이가 찢어진 뒤 포권 영상을 재생하고 마지막 프레임을 유지한다. 택이 승리하면 장봉을 세운 일러스트를 표시한다. `Test_Victory` 씬에서는 4번 키로 루안, 5번 키로 택의 결과를 미리 볼 수 있다.
- ESC는 방 나가기다. 경기 중 누군가 나가면 남은 인원은 로비로 돌아가 준비를 다시 한다. 방장이 나가면 참가자는 타이틀로 돌아간다.

## 구조

- `ConnectionManager`와 NGO의 기존 접속·로비 씬 동기화를 사용한다.
- `LobbyManager`가 선택 상태, 방장 시작 권한, 경기 상태와 RPC를 관리한다.
- `LanArenaSession`의 호스트가 전투를 60Hz로 진행한다. 클라이언트는 일반 이동 상태와 입력을 보내며 피해, 넉백, 목숨, 코어 생성·소유, 궁극기 포획과 승패는 호스트가 판정한다. 오린의 로비 ID는 2, 전투 ID는 5다. 루안의 로비 ID는 3, 전투 ID는 6이다. 택의 로비 ID는 4, 전투 ID는 7이다. 루안과 택의 대시는 호스트가 시작 위치부터 이동을 계산한다. `MatchState.orinSpells`에 마법 종류와 소유자, 경로, 진행 시간이 담긴다.
- 호스트는 전체 상태를 30Hz로 전달하고 클라이언트는 위치를 보간한다. 입력이 0.3초간 오지 않으면 이동·실드를 해제한다. 모든 참가자가 준비될 때까지 카운트다운을 기다리며 15초 내 준비되지 않으면 로비로 복귀한다.
- 로비 네트워크 오브젝트를 유지하면서 `TrainingRoom.OpenNetwork`가 기존 먹선 전투 화면을 표시한다. LAN 경기는 Lobby 씬 안에서 진행되며 기존 임시 Game 씬은 사용하지 않는다. 싱글 훈련장 진입은 기존대로다.
- 로비는 `Canvas_LanCharacterSelect.prefab`이며 하이어라키에서 편집할 수 있다. 에디터의 Build LAN Character Selection을 실행하면 기존 훈련장 프리팹을 바탕으로 다시 생성하므로 수동 변경을 덮어쓴다.
- 네트워크 프로토콜 식별자를 추가해 기존 임시 전투 빌드와 접속되지 않게 했다.

## 검증 도구

- 호스트는 60Hz로 케인과 베스퍼의 동작별 효과음을 판정하고, 30Hz로 보내는 전투 상태에 그동안 발생한 소리를 담는다. 호스트와 참가자는 각 묶음을 한 번씩 재생한다. 오린·루안·택은 캐릭터 전용 효과음 없이 공용 음악과 경기장 효과음만 사용한다.
- `GameAudioChecks.RunChecks`는 공격 직후 피격으로 동작이 끊겨도 효과음이 한 번 전달되는지 검사한다. `-lanSmoke` 실행 로그의 `[LAN audio]` 항목에서 배경음악과 효과음 재생 요청을 확인할 수 있다.
- `LanGameIntegrationSetup.RunChecks`: 기존 케인 검사와 4인 근접 공격, 탈락, 최종 생존자 판정, 입력 검증을 실행한다.
- `Temp/LanGame.request`에 `player`를 쓰면 열린 에디터가 프리팹 생성·검사·Windows 빌드를 수행한다. 결과는 `Temp/LanGame.result`, `Builds/build-result.txt`에 남는다.
- 빌드의 `-lanSmoke -coreHost -corePlayers 2 -coreReport <경로>`와 `-lanSmoke -coreJoin 127.0.0.1 -corePlayers 2 -coreReport <경로>`를 함께 실행하면 실제 프로세스 간 자동 검사를 수행한다. 4인 검사는 `-corePlayers 4`로 호스트 1개와 클라이언트 3개를 실행한다.
- 자동 검사는 코어와 탈락 상황을 강제로 구성한다. 해당 프로세스에 `-lanVesper`, `-lanOrin`, `-lanRuan`, `-lanTaek` 중 하나를 추가해 캐릭터를 선택한다. 오린 호스트는 주문 전송과 포획 4타를 확인한다. 루안과 택 호스트는 각각 호랑이와 청룡의 8연타를 확인한다. 승리 영상이 있는 캐릭터가 방장일 때만 `-verifyVictoryFrame`을 추가하면 승리 영상 마지막 프레임이 유지되는지도 검사한다. 일반 실행에는 적용되지 않는다.

## 범위와 제한

케인, 베스퍼, 오린, 루안, 택을 지원하는 2~4인 개인전용이다. 택 추가 전 빌드와는 연결할 수 없으므로 모든 참가자가 같은 버전으로 실행해야 한다. 팀전, 호스트 이전, 경기 중 재접속, 롤백은 포함하지 않는다. 지연이 큰 환경에서는 호스트 판정을 기다리는 입력 지연이 생길 수 있다. 실제 다른 PC 사이의 LAN 및 방화벽 환경은 별도 플레이테스트가 필요하다.

## 이번 검증 결과

2026-11-25: Unity 케인 통합 검사 및 LAN 규칙 검사 PASS, Windows Development 빌드 성공(오류 0개). 127.0.0.1의 2인·4인 독립 프로세스 검사에서 코어 획득, 궁극기 난격 8타, 최종 승자/피해량/목숨 일치, 준비 초기화와 로비 복귀를 확인했다. 원시 보고서는 로컬 `Builds/LanValidation2b`, `Builds/LanValidation4`에 있다. 다른 PC 간 LAN과 실제 화면 조작 검증은 별도다.
경기 중 클라이언트 프로세스를 강제 종료한 검사에서도 호스트가 전투를 종료하고 로비로 돌아오는 것을 확인했다 (`Builds/LanValidationDisconnect`). 이 검사는 강제 중단 시나리오라 정상 경기 완료용 `passed` 대신 `fought=true`, `returned=true`, `error` 없음으로 판정한다.


## LAN 로비 표시 에셋

HOST와 YOU는 각 슬롯의 P1~P4 번호 아래에 세로로 배치하는 독립 투명 PNG다. 배지는 150×50이며 방장 본인 슬롯은 HOST 아래에 YOU가 이어진다. 하단 IP 카드는 제거했으며 왕관 아래에서 기존 BattleHud 숫자 스프라이트로 IPv4만 표시한다. 호스트는 로컬 LAN 주소를, 참가자는 연결한 호스트 주소를 표시한다. 주소가 여러 개면 같은 영역 안에 줄을 나누어 표시한다.

- `Assets/Resources/CharacterSelect/Image_HostBorderBadge.png`
- `Assets/Resources/CharacterSelect/Image_YouBorderBadge.png`
- 생성 방식: 내장 image_gen, transparent_background=true. 생성 원본을 그대로 복사했고 PNG 픽셀은 후처리하지 않았다.
- HOST 프롬프트: ONE production ready transparent PNG UI badge for CORE BRAWL. Exact text HOST, bold condensed distressed woodcut stencil capitals, cream aged-paper letters on a narrow charcoal dry-brush strip, tiny burnt-orange slash at left. Rough ink poster aesthetic, compact horizontal strip, ripped jagged edges, readable at small size. No crown, extra text, background, shadow, glow or bevel.
- YOU 프롬프트: ONE isolated transparent PNG UI badge matching a rough ink punk fighting-game poster. Exact text YOU, huge bold condensed distressed black woodcut stencil capitals on a thin horizontal burnt orange dry brush stripe. Torn ragged edges, tiny ink flecks close to edge. Compact horizontal strip, transparent margin minimal. No other words or icons, glow, shadow, bevel or mockup. Companion to charcoal HOST badge with cream letters.

2026-11-25 표시 변경 검증: Unity 스크립트 컴파일, 프리팹 생성 및 기존 LAN 통합 검사 PASS. 에디터에서 타이틀 → LAN → 방 생성 → 케인 선택을 실행해 배지 위치, 숫자 IP 및 하단 빈 공간을 확인했다. 이번 UI 변경 후 별도 PC 간 네트워크 검사는 반복하지 않았다.


## JOIN GAME 팝업 디자인

찢어진 종이 패널의 JOIN GAME/ HOST IP ADDRESS는 이미지 글자다. IP 입력, 커서, 검증 안내는 실제 UI이며 기존 입력 검증과 연결 처리를 사용한다. BACK은 캐릭터 선택 화면의 먹선 이미지를 재사용한다. 두 주요 버튼은 기존 MenuHoverEffect의 확대·주황색 강조를 사용한다.

내장 image_gen으로 각각 투명 배경 PNG를 생성했으며 생성 원본을 그대로 저장했다.
- `Assets/Resources/LanDialog/Image_JoinPaper.png`: 4:3 torn aged cream paper popup, charcoal distressed woodcut JOIN GAME title, LAN MULTIPLAYER eyebrow, HOST IP ADDRESS label, vermilion brush underline, clean blank center and bottom for interactive UI, no characters/buttons/input box, transparent perimeter.
- `Assets/Resources/LanDialog/Image_ConnectButton.png`: isolated transparent vermilion dry-brush button, bold distressed black CONNECT lettering and right arrow, punk screenprinted fighting-game aesthetic, no bevel/glow/mockup.

검증: 에디터 컴파일과 실제 팝업 표시, IPv4 오류 안내, BACK 닫기·재열기, 오류 초기화, 배경 클릭 차단 및 버튼 hover를 확인했다. 이번 변경에서는 실제 LAN 연결을 재검사하지 않았으며, 자동 입력에서 Enter/ESC 반응은 확인하지 못했다.

방 나가기 복귀: Lobby/Game에서 직접 나가면 연결 종료 후 Title 씬의 LAN 메뉴를 바로 연다. 접속 취소처럼 이미 Title 씬에 있는 경우에는 메뉴 복귀 예약을 남기지 않는다. 2026-11-25 에디터에서 초기 타이틀 → LAN → CREATE ROOM → BACK → LAN → 방 재생성 → BACK 과정을 확인했다. 다른 PC 참가자의 나가기와 강제 연결 종료는 이번 변경에서 재검증하지 않았다.
