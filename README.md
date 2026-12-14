# Core Brawl

먹선 포스터 스타일의 2D 플랫폼 격투 게임입니다. 훈련장에서 혼자 연습하거나 같은 네트워크의 PC 2~4대로 LAN 개인전을 할 수 있습니다. 케인, 베스퍼, 오린, 루안, 택이 서로 다른 기술을 사용하며, 피해가 쌓인 상대를 경기장 밖으로 밀어내 스톡을 줄입니다.

## 실행 및 빌드

| 항목 | 버전 |
| --- | --- |
| Unity | 6000.3.27f1 |
| Netcode for GameObjects | 2.13.3 |
| Unity Transport | 2.7.4 |

1. Unity Hub에서 저장소 폴더를 프로젝트로 추가합니다.
2. Unity 에디터에서 [Bootstrap.unity](Assets/Scenes/Bootstrap.unity) 씬을 열고 **Play**를 누릅니다.
3. Windows 빌드는 에디터 메뉴의 **Core Brawl → Build Windows Prototype**에서 만듭니다. 완료 후 `Builds/Windows/CoreBrawl.exe`를 실행합니다.

다른 PC로 빌드를 옮길 때는 `Builds/Windows` 폴더 전체를 복사합니다. Unity와 패키지 버전은 [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt)와 [packages-lock.json](Packages/packages-lock.json)에 기록되어 있습니다.

## 플레이

게임 시작 시 약 67초의 오프닝을 재생하고 타이틀 음악으로 전환합니다. 오프닝을 본 뒤 다음 실행부터는 키보드나 마우스 입력으로 건너뛸 수 있습니다. 개발 중 타이틀로 바로 들어가려면 실행 파일에 `-skipIntro`를 붙입니다.

### TRAINING

타이틀에서 **TRAINING**을 고르고 캐릭터 초상화를 클릭하거나 `1`~`5`를 누른 뒤 **START MATCH**를 선택합니다. `T`로 COM과 허수아비를 전환하고, `R`로 전투를 초기화합니다. `P`는 일시 정지, `F2`는 판정 보조 표시, `Esc`는 캐릭터 선택 복귀입니다.

### LAN BATTLE

1. 모든 참가자가 같은 빌드를 사용하고 같은 네트워크에 접속합니다.
2. 방장은 **LAN BATTLE → CREATE ROOM**을 선택하고 화면에 표시된 IPv4 주소를 참가자에게 전달합니다.
3. 참가자는 **LAN BATTLE → JOIN GAME**에서 방장 주소를 입력합니다. 게임은 UDP 7777을 사용합니다.
4. 각자 캐릭터를 선택합니다. 참가자 2~4명이 모두 준비하면 방장의 **START MATCH**가 활성화됩니다.
5. 경기 종료 후 **RETURN TO LOBBY**를 선택하면 로비에서 다시 캐릭터를 고를 수 있습니다.

같은 PC에서 연결을 점검할 때는 게임을 두 번 실행하고 참가 창에 `127.0.0.1`을 입력합니다. 호스트 판정 방식과 자동 연결 검사 옵션은 [LAN 통합 문서](Docs/LanGameIntegration.md)에서 확인할 수 있습니다.

## 전투 조작

| 키 | 동작 |
| --- | --- |
| `A` / `D` 또는 `←` / `→` | 좌우 이동 |
| `W` 또는 `↑` | 점프. 공중에서 한 번 더 점프 가능 |
| `S` 또는 `↓` | 상단 발판 아래로 내려가기 |
| `J` | 기본 공격. 반복 입력으로 연계 |
| `K` | 옆 스매시 |
| `W + K` 또는 `↑ + K` | 위 스매시 |
| `S + K` 또는 `↓ + K` | 아래 스매시 |
| `L` | 대시 |
| `H` 유지 | 지상 실드 |
| `I` | 코어로 획득한 궁극기 사용 |

기본 스톡은 3개입니다. 피해율이 높을수록 타격에 더 멀리 밀려납니다. 경기장 밖으로 나가면 스톡을 잃고, 마지막까지 살아남은 플레이어가 이깁니다.

경기장에 나타나는 부유 코어의 마지막 일격을 가하면 궁극기 사용권을 얻습니다. 일반 훈련장에서도 코어를 획득해 궁극기를 시험할 수 있습니다.

## 캐릭터

| 선택 | 캐릭터 | 전투 스타일 | 궁극기 |
| --- | --- | --- | --- |
| `1` | **케인 (KAIN)** | 대검 연속 베기와 돌진 | 상대를 공중으로 끌어올려 연속으로 벤 뒤 날려 보냅니다. |
| `2` | **베스퍼 (VESPER)** | 쌍단검 연계와 빠른 접근 | 던진 단검에 맞은 상대를 끌어와 연속으로 벱니다. |
| `3` | **오린 (ORIN)** | 지팡이를 사용한 마력탄과 방향별 주문 | 상대를 공중에 붙잡고 별을 붕괴시켜 날려 보냅니다. |
| `4` | **루안 (RUAN)** | 맨손 연타, 옆차기, 어퍼컷 | 상대를 포획하고 먹호랑이 발톱으로 연속 공격합니다. |
| `5` | **택 (TAEK)** | 장봉 연타, 돌진 찌르기와 상승격 | 청룡으로 상대를 붙잡고 연속 공격 후 날려 보냅니다. |

전투는 넓은 주 경기장과 다섯 개의 상단 발판을 갖춘 격투대회 스타디움에서 진행합니다. 캐릭터별 전투 효과음과 코어 피격·파괴음을 사용하며, 결과 화면에서 순위와 승리 연출을 보여 줍니다.

## 개발 참고

| 작업 | 에디터 메뉴 |
| --- | --- |
| 전투 규칙 검사 | **Core Brawl → Run Simulation Checks** |
| 네트워크 규칙 검사 | **Core Brawl → Run Network Checks** |
| 오프닝 검사 | **Core Brawl → Run Intro Checks** |
| 검사 및 Windows 빌드 | **Core Brawl → Build Windows Prototype** |

빌드 결과는 `Builds/build-result.txt`, 전투 검사 결과는 `Builds/simulation-checks.txt`에서 확인합니다. 캐릭터와 승리 연출을 개별적으로 확인할 수 있는 `Test_*.unity` 씬은 [Assets/Scenes](Assets/Scenes)에 있습니다.

- [게임 기획 원안](Docs/GameDesign.md)
- [LAN 통합과 검증 도구](Docs/LanGameIntegration.md)
- [오디오 출처](Tools/Audio/Credits.md)
- [브랜치·커밋·PR 규칙](AGENTS.md)
