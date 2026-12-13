import React from 'react';
import {
  AbsoluteFill,
  Audio,
  Img,
  Sequence,
  interpolate,
  spring,
  staticFile,
  useCurrentFrame,
  useVideoConfig,
} from 'remotion';
import cinematicManifest from '../../public/cinematic/manifest.json';
import {
  PaperGrainOverlay,
  PosterFontSetup,
} from '../components/PaperGrainOverlay';
import { PaperTearTransition } from '../components/PaperTearTransition';
import { PosterLogoOutro } from '../components/PosterLogoOutro';
import { SlotMedia } from '../components/SlotMedia';
import { UltimateCorePulse } from '../components/UltimateCorePulse';
import {
  FIGHTERS,
  FighterSpec,
  FONT_FAMILY_BODY,
  FONT_FAMILY_DISPLAY,
  PALETTE,
} from '../theme/tokens';

const LETTERBOX_HEIGHT = 96;

const CINEMATIC_SLOTS = [
  'cinematic_02_kain',
  'cinematic_03_vesper',
  'cinematic_04_orin',
  'cinematic_05_ruan',
  'cinematic_06_taek',
] as const;

interface SubtitleCue {
  from: number;
  duration: number;
  ko: string;
  en: string;
  accent?: string;
}

const SUBTITLES: readonly SubtitleCue[] = [
  {
    from: 18,
    duration: 92,
    ko: '지하 인더스트리얼 콜로세움 — 다섯 명의 도전자가 모인다',
    en: 'THE UNDERGROUND COLOSSEUM OPENS ITS GATES',
    accent: PALETTE.burntOrange,
  },
  {
    from: 114,
    duration: 66,
    ko: `KAIN — "${FIGHTERS[0].storyKo}"`,
    en: FIGHTERS[0].storyEn,
    accent: FIGHTERS[0].accent,
  },
  {
    from: 180,
    duration: 66,
    ko: `VESPER — "${FIGHTERS[1].storyKo}"`,
    en: FIGHTERS[1].storyEn,
    accent: FIGHTERS[1].accent,
  },
  {
    from: 246,
    duration: 66,
    ko: `ORIN — "${FIGHTERS[2].storyKo}"`,
    en: FIGHTERS[2].storyEn,
    accent: FIGHTERS[2].accent,
  },
  {
    from: 312,
    duration: 66,
    ko: `RUAN — "${FIGHTERS[3].storyKo}"`,
    en: FIGHTERS[3].storyEn,
    accent: FIGHTERS[3].accent,
  },
  {
    from: 378,
    duration: 66,
    ko: `TAEK — "${FIGHTERS[4].storyKo}"`,
    en: FIGHTERS[4].storyEn,
    accent: FIGHTERS[4].accent,
  },
  {
    from: 444,
    duration: 88,
    ko: '오직 최후의 1인만이 코어를 차지한다',
    en: 'ONLY ONE SURVIVOR CLAIMS THE CORE',
    accent: PALETTE.burntOrange,
  },
];

// Cut 1 [0~114f / 0.0~3.8s]: 어두운 지하 게이트 개방 -> 콜로세움 내부 돌리인
const ColosseumGateScene: React.FC = () => {
  const frame = useCurrentFrame();

  const gateOpen = interpolate(frame, [12, 68], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });
  const dollyScale = interpolate(frame, [0, 114], [1.0, 1.24]);
  const lightFlood = interpolate(frame, [10, 56, 114], [0.1, 0.95, 0.45]);

  return (
    <AbsoluteFill style={{ backgroundColor: '#090807', overflow: 'hidden' }}>
      <SlotMedia
        enabled={Boolean(cinematicManifest.cinematic_01_gate)}
        srcPath="cinematic/cinematic_01_gate.mp4"
        fallback={
          <AbsoluteFill>
            {/* 콜로세움 내부 배경 3D 돌리인 시뮬레이션 */}
            <Img
              src={staticFile('game/arena/Arena_Background.png')}
              style={{
                position: 'absolute',
                inset: 0,
                width: '100%',
                height: '100%',
                objectFit: 'cover',
                transform: `scale(${dollyScale})`,
                filter: `brightness(${0.55 + gateOpen * 0.45}) contrast(115%)`,
              }}
            />
            <Img
              src={staticFile('game/arena/Arena_Stage.png')}
              style={{
                position: 'absolute',
                inset: 0,
                width: '100%',
                height: '100%',
                objectFit: 'cover',
                opacity: 0.85,
                transform: `scale(${interpolate(frame, [0, 114], [1.06, 1.38])})`,
              }}
            />

            {/* 게이트 틈새로 쏟아지는 스포트라이트 */}
            <AbsoluteFill
              style={{
                background: `radial-gradient(ellipse at 50% 48%, rgba(234,90,28,${lightFlood * 0.55}) 0%, rgba(239,232,216,${lightFlood * 0.25}) 28%, rgba(9,8,7,0.75) 74%)`,
                mixBlendMode: 'screen',
              }}
            />

            {/* 좌측 강철 게이트 도어 */}
            <div
              style={{
                position: 'absolute',
                left: 0,
                top: 0,
                width: '50.5%',
                height: '100%',
                background:
                  'linear-gradient(90deg, #0C0B0A 0%, #1F1C18 88%, #3B3229 100%)',
                borderRight: '6px solid #EA5A1C',
                transform: `translateX(${-gateOpen * 102}%)`,
                boxShadow: '20px 0 60px rgba(0,0,0,0.9)',
              }}
            />

            {/* 우측 강철 게이트 도어 */}
            <div
              style={{
                position: 'absolute',
                right: 0,
                top: 0,
                width: '50.5%',
                height: '100%',
                background:
                  'linear-gradient(270deg, #0C0B0A 0%, #1F1C18 88%, #3B3229 100%)',
                borderLeft: '6px solid #EA5A1C',
                transform: `translateX(${gateOpen * 102}%)`,
                boxShadow: '-20px 0 60px rgba(0,0,0,0.9)',
              }}
            />
          </AbsoluteFill>
        }
      />

      {/* 상단 좌측 로케이션 배지 */}
      <div
        style={{
          position: 'absolute',
          left: 64,
          top: 122,
          backgroundColor: 'rgba(17,16,14,0.82)',
          borderLeft: `6px solid ${PALETTE.burntOrange}`,
          padding: '8px 18px',
          fontFamily: FONT_FAMILY_DISPLAY,
          fontSize: 20,
          letterSpacing: 4,
          color: PALETTE.parchment,
          opacity: interpolate(frame, [20, 40], [0, 1], {
            extrapolateLeft: 'clamp',
            extrapolateRight: 'clamp',
          }),
        }}
      >
        SECTOR 00 // INDUSTRIAL COLOSSEUM
      </div>
    </AbsoluteFill>
  );
};

// Cut 2~6 [각 66f / 2.2s]: 5인 사연 몽타주 컷
const FighterStoryCut: React.FC<{
  fighter: FighterSpec;
  index: number;
  slotKey: (typeof CINEMATIC_SLOTS)[number];
}> = ({ fighter, index, slotKey }) => {
  const frame = useCurrentFrame();
  const { fps, durationInFrames } = useVideoConfig();

  const enter = spring({
    frame,
    fps,
    config: { damping: 16, stiffness: 190 },
  });
  const slowZoom = interpolate(frame, [0, durationInFrames], [1.03, 1.15]);
  const panX = interpolate(
    frame,
    [0, durationInFrames],
    [index % 2 === 0 ? -18 : 18, index % 2 === 0 ? 18 : -18],
  );
  const enabled = Boolean(
    cinematicManifest[slotKey as keyof typeof cinematicManifest],
  );

  return (
    <AbsoluteFill style={{ backgroundColor: '#0D0C0A', overflow: 'hidden' }}>
      <SlotMedia
        enabled={enabled}
        srcPath={`cinematic/${slotKey}.mp4`}
        fallback={
          <AbsoluteFill>
            {/* 어두운 아레나 배경 */}
            <Img
              src={staticFile('game/arena/Arena_Background.png')}
              style={{
                position: 'absolute',
                inset: 0,
                width: '100%',
                height: '100%',
                objectFit: 'cover',
                opacity: 0.28,
                filter: 'grayscale(100%) contrast(130%)',
              }}
            />

            {/* 캐릭터 시그니처 컬러 스포트라이트 */}
            <AbsoluteFill
              style={{
                background: `radial-gradient(circle at ${
                  index % 2 === 0 ? '42%' : '58%'
                } 46%, ${fighter.accent}44 0%, rgba(13,12,10,0.92) 66%)`,
              }}
            />

            {/* 시네마틱 프레임 속 일러스트 딥 줌 폴백 */}
            <div
              style={{
                position: 'absolute',
                inset: '110px 120px 110px 120px',
                border: `3px solid ${fighter.accent}`,
                boxShadow: `0 24px 60px rgba(0,0,0,0.85), 14px 14px 0px ${fighter.accent}`,
                overflow: 'hidden',
                backgroundColor: PALETTE.parchment,
                transform: `scale(${interpolate(enter, [0, 1], [0.95, 1])})`,
              }}
            >
              <Img
                src={staticFile(fighter.illustration)}
                style={{
                  width: '100%',
                  height: '100%',
                  objectFit: 'cover',
                  objectPosition: '36% center',
                  transform: `translateX(${panX}px) scale(${slowZoom})`,
                }}
              />
              <AbsoluteFill
                style={{
                  background:
                    'linear-gradient(180deg, rgba(17,16,14,0.12) 0%, rgba(17,16,14,0) 45%, rgba(17,16,14,0.62) 100%)',
                }}
              />
            </div>
          </AbsoluteFill>
        }
      />

      {/* 좌상단 미니 파이터 네임태그 (AI 클립 재생 시에도 동일 위치 유지) */}
      <div
        style={{
          position: 'absolute',
          left: 64,
          top: 122,
          display: 'flex',
          alignItems: 'center',
          gap: 14,
          backgroundColor: 'rgba(17,16,14,0.86)',
          borderLeft: `8px solid ${fighter.accent}`,
          padding: '10px 22px',
          opacity: interpolate(frame, [0, 8], [0, 1], {
            extrapolateRight: 'clamp',
          }),
        }}
      >
        <span
          style={{
            fontFamily: FONT_FAMILY_DISPLAY,
            fontSize: 22,
            color: fighter.accent,
            letterSpacing: 3,
          }}
        >
          0{index + 1}
        </span>
        <span
          style={{
            fontFamily: FONT_FAMILY_DISPLAY,
            fontSize: 30,
            color: PALETTE.parchment,
            letterSpacing: 3,
          }}
        >
          {fighter.name}
        </span>
        <span
          style={{
            fontFamily: FONT_FAMILY_BODY,
            fontWeight: 700,
            fontSize: 18,
            color: 'rgba(239,232,216,0.72)',
            letterSpacing: 2,
          }}
        >
          // {fighter.title}
        </span>
      </div>
    </AbsoluteFill>
  );
};

// Cut 7 [444~534f / 14.8~17.8s]: 코어 각성 클라이맥스
const CoreClimaxScene: React.FC = () => {
  const frame = useCurrentFrame();
  const intensity = interpolate(frame, [0, 55, 90], [0.45, 0.85, 1], {
    extrapolateRight: 'clamp',
  });

  return (
    <AbsoluteFill style={{ backgroundColor: PALETTE.inkBlack, overflow: 'hidden' }}>
      <SlotMedia
        enabled={Boolean(cinematicManifest.cinematic_07_core)}
        srcPath="cinematic/cinematic_07_core.mp4"
        fallback={
          <AbsoluteFill>
            <Img
              src={staticFile('game/arena/Arena_Background.png')}
              style={{
                position: 'absolute',
                inset: 0,
                width: '100%',
                height: '100%',
                objectFit: 'cover',
                opacity: 0.45,
                transform: `scale(${interpolate(frame, [0, 90], [1.05, 1.3])})`,
              }}
            />
            <UltimateCorePulse intensity={intensity} size={520} shakeAmount={20} />

            {/* 하단 5인 포트레이트 스트립 */}
            <div
              style={{
                position: 'absolute',
                left: '50%',
                bottom: 122,
                transform: 'translateX(-50%)',
                display: 'flex',
                gap: 18,
                opacity: interpolate(frame, [10, 28], [0, 0.92], {
                  extrapolateLeft: 'clamp',
                  extrapolateRight: 'clamp',
                }),
              }}
            >
              {FIGHTERS.map((f) => (
                <div
                  key={f.id}
                  style={{
                    width: 84,
                    height: 84,
                    border: `3px solid ${f.accent}`,
                    backgroundColor: PALETTE.inkBlack,
                    overflow: 'hidden',
                    boxShadow: `4px 4px 0px ${f.accent}`,
                  }}
                >
                  <Img
                    src={staticFile(f.portrait)}
                    style={{ width: '100%', height: '100%', objectFit: 'cover' }}
                  />
                </div>
              ))}
            </div>
          </AbsoluteFill>
        }
      />

      <AbsoluteFill
        style={{
          backgroundColor: PALETTE.warmCream,
          opacity: interpolate(frame, [80, 90], [0, 0.88], {
            extrapolateLeft: 'clamp',
            extrapolateRight: 'clamp',
          }),
        }}
      />
    </AbsoluteFill>
  );
};

// 시네마스코프 상·하 레터박스 + 하단 사연 자막 바
const LetterboxAndSubtitles: React.FC = () => {
  const frame = useCurrentFrame();

  // 534~564f(Cut 8 종이 찢기 직후)에 레터박스가 위아래로 열림
  const openProgress = interpolate(frame, [534, 560], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });
  const barOffset = openProgress * (LETTERBOX_HEIGHT + 8);
  const activeCue = SUBTITLES.find(
    (s) => frame >= s.from && frame < s.from + s.duration,
  );

  const cueOpacity = activeCue
    ? interpolate(
        frame - activeCue.from,
        [0, 7, activeCue.duration - 7, activeCue.duration],
        [0, 1, 1, 0],
        { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' },
      )
    : 0;

  return (
    <AbsoluteFill style={{ pointerEvents: 'none' }}>
      {/* 상단 레터박스 */}
      <div
        style={{
          position: 'absolute',
          top: 0,
          left: 0,
          right: 0,
          height: LETTERBOX_HEIGHT,
          backgroundColor: '#070605',
          borderBottom: '1px solid rgba(239,232,216,0.12)',
          transform: `translateY(${-barOffset}px)`,
        }}
      />

      {/* 하단 레터박스 + 사연 자막 영역 */}
      <div
        style={{
          position: 'absolute',
          bottom: 0,
          left: 0,
          right: 0,
          height: LETTERBOX_HEIGHT,
          backgroundColor: '#070605',
          borderTop: '1px solid rgba(239,232,216,0.12)',
          transform: `translateY(${barOffset}px)`,
          display: 'flex',
          flexDirection: 'column',
          alignItems: 'center',
          justifyContent: 'center',
          padding: '0 64px',
        }}
      >
        {activeCue && (
          <div style={{ textAlign: 'center', opacity: cueOpacity }}>
            <div
              style={{
                fontFamily: FONT_FAMILY_BODY,
                fontWeight: 800,
                fontSize: 30,
                color: PALETTE.parchment,
                letterSpacing: 1.5,
              }}
            >
              {activeCue.ko}
            </div>
            <div
              style={{
                marginTop: 4,
                fontFamily: FONT_FAMILY_DISPLAY,
                fontSize: 15,
                letterSpacing: 4,
                color: activeCue.accent ?? PALETTE.burntOrange,
              }}
            >
              {activeCue.en}
            </div>
          </div>
        )}
      </div>
    </AbsoluteFill>
  );
};

export const CoreBrawlCinematic: React.FC = () => {
  const frame = useCurrentFrame();
  const tearProgress = interpolate(frame, [534, 566], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });

  return (
    <AbsoluteFill style={{ backgroundColor: PALETTE.inkBlack }}>
      <PosterFontSetup />

      {/* 21.3초 시네마틱 마스터 BGM */}
      <Audio src={staticFile('audio/bgm_cinematic.wav')} volume={0.95} />

      {/* 컷 전환 · 게이트 · 코어 · 종이 찢기 SFX */}
      <Sequence from={12} durationInFrames={55}>
        <Audio src={staticFile('audio/sfx/SFX_Kain_UltOpen.wav')} volume={0.62} />
      </Sequence>
      <Sequence from={114} durationInFrames={24}>
        <Audio src={staticFile('audio/sfx/SFX_Kain_Slash1.wav')} volume={0.65} />
      </Sequence>
      <Sequence from={180} durationInFrames={24}>
        <Audio src={staticFile('audio/sfx/SFX_Vesper_Slash1.wav')} volume={0.65} />
      </Sequence>
      <Sequence from={246} durationInFrames={24}>
        <Audio src={staticFile('audio/sfx/UI_Confirm.wav')} volume={0.68} />
      </Sequence>
      <Sequence from={312} durationInFrames={24}>
        <Audio src={staticFile('audio/sfx/SFX_Kain_SlashFinish.wav')} volume={0.68} />
      </Sequence>
      <Sequence from={378} durationInFrames={24}>
        <Audio src={staticFile('audio/sfx/SFX_PaperTearShort.wav')} volume={0.72} />
      </Sequence>
      <Sequence from={444} durationInFrames={50}>
        <Audio src={staticFile('audio/sfx/SFX_Ringout.wav')} volume={0.75} />
      </Sequence>
      <Sequence from={500} durationInFrames={50}>
        <Audio src={staticFile('audio/sfx/SFX_Kain_UltFinish.wav')} volume={0.82} />
      </Sequence>
      <Sequence from={534} durationInFrames={60}>
        <Audio src={staticFile('audio/sfx/UI_PaperTear.wav')} volume={0.85} />
      </Sequence>

      {/* Cut 1: 콜로세움 진입 */}
      <Sequence from={0} durationInFrames={114}>
        <ColosseumGateScene />
      </Sequence>

      {/* Cut 2~6: 5인 사연 몽타주 */}
      {FIGHTERS.map((fighter, idx) => (
        <Sequence
          key={fighter.id}
          from={114 + idx * 66}
          durationInFrames={66}
        >
          <FighterStoryCut
            fighter={fighter}
            index={idx}
            slotKey={CINEMATIC_SLOTS[idx]}
          />
        </Sequence>
      ))}

      {/* Cut 7: 코어 각성 클라이맥스 */}
      <Sequence from={444} durationInFrames={90}>
        <CoreClimaxScene />
      </Sequence>

      {/* Cut 8: 사선 종이 찢기 -> Title.unity 정합 타이틀 */}
      <Sequence from={534} durationInFrames={96}>
        <PosterLogoOutro mode="title-match" />
      </Sequence>

      {frame >= 534 && frame < 568 && (
        <PaperTearTransition
          progress={tearProgress}
          coverColor={PALETTE.inkBlack}
          accentColor={PALETTE.burntOrange}
        />
      )}

      {frame < 594 && (
        <PaperGrainOverlay
          tone={frame < 534 ? 'dark' : 'light'}
          grainOpacity={frame < 534 ? 0.06 : 0.04}
          showFrameBorder={false}
        />
      )}

      <LetterboxAndSubtitles />
    </AbsoluteFill>
  );
};
