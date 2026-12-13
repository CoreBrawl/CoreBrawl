# CoreBrawl 3D 스타일 시네마틱 인트로 스토리보드 & 제미나이 프롬프트 가이드

콜로세움 진입 연출과 5인 파이터 각자의 사연 몽타주를 결합한 **21초(630프레임 @ 30fps) 시네마틱 오프닝** 제작 가이드입니다.  
제미나이(이미지 생성 + Veo 영상 생성)로 **7개 클립(`cinematic_01` ~ `cinematic_07`)**만 뽑아 지정 폴더에 넣으면, Remotion `CoreBrawlCinematic`이 레터박스·사연 자막·BGM/SFX 싱크·사선 종이 찢기·`Title.unity` 정합 타이틀 로고까지 한 번에 합성합니다.

---

## 1. 세계관 & 5인 파이터 사연 설정

> **배경 무대 — 지하 인더스트리얼 콜로세움**  
> 거대한 쇠사슬, 아치형 관중석, 눈부신 스포트라이트, 찢긴 주황색 깃발이 걸린 지하 원형 투기장.  
> 그 한가운데 공중에 떠 있는 **Ultimate Core**를 부수는 자만이 모든 것을 뒤바꿀 힘을 손에 넣는다.

| 순서 | 파이터 | 핵심 외형 (첨부 레퍼런스 기준) | 사연 요약 | 화면 자막 (한국어 / 영문) |
| --- | --- | --- | --- | --- |
| 01 | **KAIN** | 검은 뾰족머리, 붉은 주황 스카프·장갑·강철 어깨갑주, 거대한 양손 대검 | 몰락한 경비대의 마지막 생존자. 빼앗긴 영토와 동료를 되찾기 위해 투기장에 섰다. | **무너진 구역을 되찾기 위해** / `TO RECLAIM WHAT FELL` |
| 02 | **VESPER** | 옅은 상아색 언더컷, 청록 슬릿 세라믹 하프 마스크, 리벳 가죽 갑옷, 쌍단검 | 지하 감시망에서 지워진 암살자. 걸린 족쇄와 추적을 끊을 유일한 길이 우승이다. | **이 족쇄를 영원히 끊기 위해** / `TO SEVER EVERY CHAIN` |
| 03 | **ORIN** | 흑백 곱슬머리·짧은 수염, 왼쪽 눈 호박색 모노클, 남색 롱코트, 황동 링 비술 지팡이 | 코어 설계의 비밀을 추적하다 쫓겨난 비술 측량사. 진실을 증명하기 위해 직접 참전했다. | **코어의 진실을 밝히기 위해** / `TO UNCOVER THE CORE'S TRUTH` |
| 04 | **RUAN** | 높은 번 헤어, 따뜻한 갈색 피부, 민소매 차콜 도복, 진홍색 허리띠, 흰 주먹 붕대 | 뒷골목 투기장의 무패 맨손 격투가. 정해진 승부와 지배층의 규칙을 부수러 올라왔다. | **규칙을 부수고 살아남기 위해** / `TO SHATTER THEIR RULES` |
| 05 | **TAEK** | 뒤로 넘긴 검은 머리, 검정 무술복, 코발트 블루 허리띠, 황동 캡 장봉 | 모함으로 무너진 도장의 마지막 제자. 스승과 도장의 꺾인 이름을 되살리기 위해 왔다. | **꺾인 이름을 증명하기 위해** / `TO PROVE A FALLEN NAME` |

---

## 2. 공통 `Style Anchor` (모든 프롬프트 앞에 고정)

제미나이 이미지 생성과 Veo 영상 생성에서 컷마다 화풍이 달라지지 않도록, **아래 영문 문구를 모든 컷 프롬프트 앞에 그대로 붙여 넣어 사용**합니다.

```text
Arcane and Spider-Verse inspired stylized 3D ink-shaded cinematic animation, dramatic volumetric industrial spotlights, heavy hand-inked black contour shadows, warm parchment cream highlights (#EFE8D8), intense burnt orange rim lighting (#EA5A1C), gritty screenprint grain texture, anamorphic film lens depth of field, no text, no letters, no watermark, no subtitles.
```

---

## 3. 8컷 (21초) 타임라인 구성

| 컷 | 시간 (프레임) | 길이 | 내용 | 저장 파일명 (`Tools/IntroVideo/public/cinematic/`) |
| --- | --- | --- | --- | --- |
| **Cut 1** | `0.0 ~ 3.8s` (`0~114f`) | 3.8s | 어두운 지하 철제 게이트 개방 → 거대한 인더스트리얼 콜로세움 내부 3D 돌리인 | `cinematic_01_gate.mp4` |
| **Cut 2** | `3.8 ~ 6.0s` (`114~180f`) | 2.2s | **KAIN** 사연 컷 — 연기 속 대검을 쥔 채 고개를 들며 눈빛이 타오름 | `cinematic_02_kain.mp4` |
| **Cut 3** | `6.0 ~ 8.2s` (`180~246f`) | 2.2s | **VESPER** 사연 컷 — 어두운 통로에서 마스크를 고쳐 쓰고 쌍단검을 교차 뽑음 | `cinematic_03_vesper.mp4` |
| **Cut 4** | `8.2 ~ 10.4s` (`246~312f`) | 2.2s | **ORIN** 사연 컷 — 호박색 모노클에 코어 빛이 반사되며 비술 지팡이를 들어올림 | `cinematic_04_orin.mp4` |
| **Cut 5** | `10.4 ~ 12.6s` (`312~378f`) | 2.2s | **RUAN** 사연 컷 — 주먹 붕대를 이빨/손으로 팽팽히 조이고 투기장을 노려봄 | `cinematic_05_ruan.mp4` |
| **Cut 6** | `12.6 ~ 14.8s` (`378~444f`) | 2.2s | **TAEK** 사연 컷 — 푸른 허리띠가 휘날리며 장봉을 바닥에 찍고 눈을 뜸 | `cinematic_06_taek.mp4` |
| **Cut 7** | `14.8 ~ 17.8s` (`444~534f`) | 3.0s | **CORE 각성** — 콜로세움 중앙 공중에서 균열·폭주하는 Ultimate Core로 카메라 급돌진 | `cinematic_07_core.mp4` |
| **Cut 8** | `17.8 ~ 21.0s` (`534~630f`) | 3.2s | **타이틀 안착** — Remotion 사선 종이 찢기 트랜지션 → `Title.unity` 정합 로고 홀드 | *(AI 불필요 / Remotion 자동 합성)* |

---

## 4. 제미나이 Cut 1~7 복붙 프롬프트 풀세트

> **추천 작업 순서 (일관성 100% 확보)**
> 1. 제미나이 이미지 생성 채팅에 아래 **첨부 원본 이미지**를 업로드합니다.
> 2. **First Frame 프롬프트**로 16:9 키프레임 이미지를 먼저 뽑아 얼굴·의상·무기가 맞는지 눈으로 확인합니다(어긋나면 재생성).
> 3. 확정된 First Frame 이미지(필요 시 Last Frame도 함께)를 **제미나이 Veo(영상 생성)**에 첨부하고 **Veo 프롬프트**를 붙여 넣어 클립을 생성합니다.
> 4. 생성된 MP4를 `Tools/IntroVideo/public/cinematic/` 아래 지정 파일명으로 저장합니다.

---

### Cut 1: 콜로세움 진입 (`cinematic_01_gate.mp4`)
* **첨부할 레포 원본 이미지**: `Assets/Resources/TrainingInk/Arena_Background.png`
* **First Frame 이미지 프롬프트**:
```text
[Style Anchor 적용] 16:9 widescreen cinematic shot from inside a dark underground steel corridor looking out through massive heavy iron arena gates that are cracking open. Beyond the opening gap, warm blinding spotlights and drifting embers reveal the vast tiered industrial colosseum from the attached reference image, filled with silhouettes of cheering crowds and torn burnt-orange banners. Low-angle heroic perspective, dust motes in light beams, heavy black ink shadows.
```
* **Last Frame 이미지 프롬프트 (선택)**:
```text
[Style Anchor 적용] 16:9 wide heroic establishing shot inside the massive underground industrial colosseum from the attached reference image, camera completely through the open gates, dramatic sweeping view of vaulted iron arches, hanging chains, roaring tiered crowd silhouettes, and blazing burnt-orange banners under bright volumetric spotlights.
```
* **Veo Image-to-Video 프롬프트**:
```text
[Style Anchor 적용] Smooth fast 3D dolly-in camera movement pushing forward as massive steel colosseum gates grind open, blinding warm orange spotlights flooding through rising steam and dust motes, distant cheering crowd silhouettes waving flags, epic cinematic entrance, 16:9, 24fps.
```

---

### Cut 2: KAIN 사연 컷 (`cinematic_02_kain.mp4`)
* **첨부할 레포 원본 이미지**: `Assets/Resources/CharacterSelect/Image_KainIllustration.png`
* **First Frame 이미지 프롬프트**:
```text
[Style Anchor 적용] 16:9 medium close-up 3D stylized cinematic shot of the warrior from the attached reference image standing in an industrial tunnel before entering the arena. Keep his exact spiky black hair, tattered vivid burnt-orange neck scarf, dark riveted steel shoulder pauldrons, gauntlets, and broad black greatsword with orange diamond near the guard. Head bowed slightly in shadow, gripping the greatsword hilt tightly, orange sparks and ash drifting past him.
```
* **Veo Image-to-Video 프롬프트**:
```text
[Style Anchor 적용] Slow dramatic push-in camera from chest-up to eyes. The armored warrior slowly raises his head out of shadow into harsh orange arena backlight, jaw clenched with fierce determination, his tattered burnt-orange scarf billowing in the wind while embers drift around his broad greatsword, subtle breathing motion, 16:9.
```

---

### Cut 3: VESPER 사연 컷 (`cinematic_03_vesper.mp4`)
* **첨부할 레포 원본 이미지**: `Assets/Resources/CharacterSelect/Image_VesperIllustration.png`
* **First Frame 이미지 프롬프트**:
```text
[Style Anchor 적용] 16:9 medium close-up 3D stylized cinematic shot of the masked assassin from the attached reference image. Keep her exact short pale ivory swept-back undercut hair, ceramic half-face respirator mask with glowing jade-teal slit, dark riveted leather armor, torn jade-teal waist cloth, and twin short angular daggers. Standing half-hidden in deep ink shadows near a steel pillar, cold jade rim light catching one sharp eye.
```
* **Veo Image-to-Video 프롬프트**:
```text
[Style Anchor 적용] Sleek sideways parallax camera slide around the masked assassin. She snaps her ceramic respirator mask tight, draws twin angular daggers into a crossed guard with a sharp metallic glint, the jade-teal slit on her mask pulsing softly as her eyes lock onto the arena light ahead, crisp stylized motion, 16:9.
```

---

### Cut 4: ORIN 사연 컷 (`cinematic_04_orin.mp4`)
* **첨부할 레포 원본 이미지**: `Assets/Resources/CharacterSelect/Image_OrinIllustration.png`
* **First Frame 이미지 프롬프트**:
```text
[Style Anchor 적용] 16:9 medium close-up 3D stylized cinematic shot of the occult surveyor mage from the attached reference image. Keep his exact dark warm skin, short salt-and-pepper curly hair, compact beard, small amber glass monocle over his left eye, high indigo coat with parchment cuffs and woven bronze trims, and crooked arcane staff with a small brass open ring framing an amber lens. Violet ink wisps swirling softly around the staff tip.
```
* **Veo Image-to-Video 프롬프트**:
```text
[Style Anchor 적용] Subtle low-angle orbital camera arc around the mage. Glowing amber light from the distant arena core reflects across his amber glass monocle as he raises his crooked arcane staff forward, violet runic energy sparking inside the brass ring at the tip, coat collar stirring in a draft, 16:9.
```

---

### Cut 5: RUAN 사연 컷 (`cinematic_05_ruan.mp4`)
* **첨부할 레포 원본 이미지**: `Assets/Resources/CharacterSelect/Image_RuanIllustration.png`
* **First Frame 이미지 프롬프트**:
```text
[Style Anchor 적용] 16:9 medium close-up 3D stylized cinematic shot of the compact barehanded martial artist from the attached reference image. Keep her exact warm tan skin, dark brown cropped hair in a small high knot, strong expressive eyebrows, sleeveless charcoal tunic with cream fold-over collar, deep crimson waist sash, and bone-white forearm and knuckle wraps. Pulling her wrist wrap tight with a fierce focused glare toward the arena.
```
* **Veo Image-to-Video 프롬프트**:
```text
[Style Anchor 적용] Dynamic tight push-in camera shot. The martial artist pulls the bone-white cloth wrap tight around her knuckle, slams both wrapped fists together emitting a crisp dust shockwave, and steps forward out of shadow with blazing crimson ink energy flaring behind her shoulders, 16:9.
```

---

### Cut 6: TAEK 사연 컷 (`cinematic_06_taek.mp4`)
* **첨부할 레포 원본 이미지**: `Assets/Resources/CharacterSelect/Image_TaekIllustration.png`
* **First Frame 이미지 프롬프트**:
```text
[Style Anchor 적용] 16:9 medium close-up 3D stylized cinematic shot of the bo-staff martial artist from the attached reference image. Keep his exact swept-back black hair, lean muscular silhouette, high-neck sleeveless black martial jacket, loose dark trousers with ankle wraps, vivid cobalt-blue ragged waist sash, and straight dark wooden bo staff with bronze end caps. Eyes closed in calm focus, gripping the long staff vertically.
```
* **Veo Image-to-Video 프롬프트**:
```text
[Style Anchor 적용] Sweeping upward tilt camera movement from the bronze cap of the bo staff to his face. He strikes the heavy staff decisively onto the stone floor creating a ring of ink dust, opens his eyes sharply as his cobalt-blue sash whips across the frame in the arena draft, 16:9.
```

---

### Cut 7: Ultimate Core 각성 (`cinematic_07_core.mp4`)
* **첨부할 레포 원본 이미지**: `Assets/Resources/UltimateCore/Sprite_UltimateCore_Critical.png` + `Assets/Resources/TrainingInk/Arena_Background.png`
* **First Frame 이미지 프롬프트**:
```text
[Style Anchor 적용] 16:9 dramatic wide-to-medium cinematic shot of the dark jagged diamond Ultimate Core from the attached sprite hovering high in the center of the industrial colosseum. Deep glowing burnt-orange magma fissures cracking across its obsidian facets, chains trembling below, volumetric spotlight beams converging on the crystal while ink lightning arcs outward.
```
* **Veo Image-to-Video 프롬프트**:
```text
[Style Anchor 적용] Fast dramatic camera rush straight toward the floating obsidian crystal core as it rotates violently, molten burnt-orange cracks widening and erupting in a massive shockwave of black ink and fiery embers filling the frame, intense impact energy, 16:9.
```

---

## 5. 클립 생성 후 원클릭 합성 & Unity 적용 방법

생성한 MP4 파일들을 아래 경로에 저장합니다(일부 컷만 넣어도 나머지 컷은 2.5D 폴백으로 자동 유지됩니다).

```text
Tools/IntroVideo/public/cinematic/
├── cinematic_01_gate.mp4
├── cinematic_02_kain.mp4
├── cinematic_03_vesper.mp4
├── cinematic_04_orin.mp4
├── cinematic_05_ruan.mp4
├── cinematic_06_taek.mp4
└── cinematic_07_core.mp4
```

그다음 터미널에서 실행합니다:

```powershell
cd Tools/IntroVideo

# 1. 넣은 클립 감지 (public/cinematic/manifest.json 자동 갱신)
npm run sync-assets

# 2. 시네마틱 영상 렌더링 -> out/CoreBrawl_Cinematic.mp4
npm run render:cinematic

# 3. (선택) 마음에 들면 Unity 인게임 오프닝으로 바로 교체
npm run deploy:cinematic-opening
```

> **팁**: 7개 클립을 한 번에 다 뽑지 않고 **Cut 1(콜로세움 게이트) + Cut 7(코어 폭발)** 2개만 먼저 만들어 넣어도 몰입감이 크게 올라갑니다. 나머지 컷은 점진적으로 채우면서 `npm run sync-assets && npm run render:cinematic`만 다시 돌리면 됩니다.
