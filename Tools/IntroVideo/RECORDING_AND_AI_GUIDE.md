# CoreBrawl 영상 실플레이 녹화 & AI 보강 가이드

`Tools/IntroVideo`는 실플레이 영상이나 AI 생성 클립이 없어도 프로젝트 내 에셋만으로 1차 완성본을 렌더링합니다. 이후 아래 규격에 맞춰 클립을 넣으면 **코드 수정 없이** `npm run sync-assets` 및 재렌더링만으로 자동 교체됩니다.

---

## 1. 실플레이 전투 클립 교체 (`CoreBrawlShowcase` 전용)

* **위치**: `Tools/IntroVideo/public/gameplay/`
* **권장 녹화 규격**: `1920×1080`, `30fps` (또는 `60fps`), `MP4 (H.264)` — 게임 사운드는 꺼두거나(BGM과 겹침 방지) Remotion `SlotMedia` 기본 음소거(`volume={0}`)로 합성됩니다.

| 파일명 | 들어갈 위치 | 권장 길이 | 추천 촬영 내용 |
| --- | --- | --- | --- |
| `clip_combat_1.mp4` | 5.0 ~ 9.5초 | 5~6초 | Kain / Vesper 근접 3연타 콤보 + 히트 셰이크 |
| `clip_combat_2.mp4` | 9.5 ~ 14.0초 | 5~6초 | 대시 회피 후 방향 스매시 넉백 연출 |
| `clip_core_ult.mp4` | 22.0 ~ 26.2초 | 5초 | 중앙 Ultimate Core 파괴 직전 → 궁극기 발동 |
| `clip_victory.mp4` | 26.2 ~ 30.0초 | 4~5초 | 적 링아웃 킬 → 포스터 승리 화면(`Image_Winner`) 전환 |

### 교체 및 재렌더 절차
1. 위 파일명으로 `Tools/IntroVideo/public/gameplay/` 폴더에 저장합니다.
2. 아래 명령어를 실행하면 `manifest.json` 갱신 후 트레일러가 재렌더링됩니다:
```powershell
cd Tools/IntroVideo
npm run sync-assets
npm run render:showcase
```

---

## 2. 제미나이(Veo) AI 보강 클립 교체 (선택 사항)

* **위치**: `Tools/IntroVideo/public/ai-clips/`
* **사용처**: `CoreBrawlOpening`의 배경/임팩트 보강 슬롯 (`ink_bg.mp4`, `core_burst.mp4`)

### Style Anchor (제미나이 이미지·Veo 공통 영문 스타일 고정 문구)
```text
Gritty 2D indie fighting game screenprint poster style, heavy black india ink woodcut silhouettes, distressed warm parchment cream background (#EFE8D8), intense burnt orange ink splatters (#EA5A1C), sharp high-contrast graphic novel lighting, no text, no letters, no watermark.
```

| 파일명 | 들어갈 위치 | 권장 프롬프트 예시 |
| --- | --- | --- |
| `ink_bg.mp4` | 0.0 ~ 2.2초 (코어 각성 배경) | `[Style Anchor] Swirling black sumi ink smoke and glowing burnt-orange embers drifting slowly across dark textured parchment paper, minimal abstract background motion, 16:9` |
| `core_burst.mp4` | 5.8 ~ 7.6초 (코어 폭주 배경) | `[Style Anchor] Explosive shockwave of black ink slashes and fiery burnt-orange sparks erupting from center frame, dramatic impact frames, no characters, no text, 16:9` |

### 교체 및 재렌더 절차
1. 클립을 `Tools/IntroVideo/public/ai-clips/`에 저장합니다.
2. `npm run sync-assets` 후 `npm run render:opening`을 실행하면 Unity `Assets/StreamingAssets/Video/CoreBrawl_Opening.mp4`까지 자동 반영됩니다.

---

## 3. 발표용 서브 타이틀(태그라인) 커스터마이징
`CoreBrawlShowcase` 아웃트로 하단 문구는 렌더링 시 `--props`로 바로 바꿀 수 있습니다.
```powershell
npx remotion render src/index.ts CoreBrawlShowcase out/CoreBrawl_Showcase.mp4 --props="{\"showcaseTagline\":\"2026 CAPSTONE PROJECT DEMO\"}"
```
