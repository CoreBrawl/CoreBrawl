export const VIDEO_WIDTH = 1920;
export const VIDEO_HEIGHT = 1080;
export const VIDEO_FPS = 30;

export const OPENING_DURATION_FRAMES = 330; // 11.0초 @ 30fps
export const SHOWCASE_DURATION_FRAMES = 1140; // 38.0초 @ 30fps
export const CINEMATIC_DURATION_FRAMES = 630; // 21.0초 @ 30fps

export const PALETTE = {
  inkBlack: '#11100E',
  deepCharcoal: '#1D1B18',
  parchment: '#EFE8D8',
  warmCream: '#F6F0E3',
  burntOrange: '#EA5A1C',
  amberGlow: '#F59E0B',
  mutedInk: '#4A433A',
} as const;

// Title.unity 내 Core Brawl Logo RectTransform(m_AnchoredPosition: -425, 65 / m_SizeDelta: 1040, 780)과 1920x1080 기준 픽셀 일치
export const TITLE_LAYOUT = {
  logoLeft: 15,
  logoTop: 85,
  logoWidth: 1040,
  logoHeight: 780,
} as const;

export interface FighterSpec {
  id: 'kain' | 'vesper' | 'orin' | 'ruan' | 'taek';
  name: string;
  title: string;
  weapon: string;
  accent: string;
  illustration: string;
  portrait: string;
  align: 'left' | 'right';
  storyKo: string;
  storyEn: string;
}

export const FIGHTERS: readonly FighterSpec[] = [
  {
    id: 'kain',
    name: 'KAIN',
    title: 'IRON BLADE',
    weapon: 'GREATSWORD · FLAME SLASH',
    accent: '#EA5A1C',
    illustration: 'game/characters/Image_KainIllustration.png',
    portrait: 'game/characters/Image_KainPortrait.png',
    align: 'right',
    storyKo: '무너진 구역을 되찾기 위해',
    storyEn: 'TO RECLAIM WHAT FELL',
  },
  {
    id: 'vesper',
    name: 'VESPER',
    title: 'ECLIPSE ASSASSIN',
    weapon: 'TWIN DAGGERS · SHADOW STEP',
    accent: '#1FA69A',
    illustration: 'game/characters/Image_VesperIllustration.png',
    portrait: 'game/characters/Image_VesperPortrait.png',
    align: 'left',
    storyKo: '이 족쇄를 영원히 끊기 위해',
    storyEn: 'TO SEVER EVERY CHAIN',
  },
  {
    id: 'orin',
    name: 'ORIN',
    title: 'ARCANE SURVEYOR',
    weapon: 'OCCULT STAFF · RUNE BURST',
    accent: '#8B5CF6',
    illustration: 'game/characters/Image_OrinIllustration.png',
    portrait: 'game/characters/Image_OrinPortrait.png',
    align: 'right',
    storyKo: '코어의 진실을 밝히기 위해',
    storyEn: "TO UNCOVER THE CORE'S TRUTH",
  },
  {
    id: 'ruan',
    name: 'RUAN',
    title: 'CRIMSON BRAWLER',
    weapon: 'IRON FISTS · IMPACT DRIVE',
    accent: '#D93848',
    illustration: 'game/characters/Image_RuanIllustration.png',
    portrait: 'game/characters/Image_RuanPortrait.png',
    align: 'left',
    storyKo: '규칙을 부수고 살아남기 위해',
    storyEn: 'TO SHATTER THEIR RULES',
  },
  {
    id: 'taek',
    name: 'TAEK',
    title: 'IRON STAFF',
    weapon: 'BO STAFF · CYCLONE SWEEP',
    accent: '#2D6AE0',
    illustration: 'game/characters/Image_TaekIllustration.png',
    portrait: 'game/characters/Image_TaekPortrait.png',
    align: 'right',
    storyKo: '꺾인 이름을 증명하기 위해',
    storyEn: 'TO PROVE A FALLEN NAME',
  },
] as const;

export const FONT_FAMILY_DISPLAY =
  '"Arial Black", "Impact", "CoreBrawlNanum", sans-serif';
export const FONT_FAMILY_BODY = '"CoreBrawlNanum", "Malgun Gothic", sans-serif';
