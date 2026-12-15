import React from 'react';
import {
  AbsoluteFill,
  Audio,
  Img,
  Sequence,
  interpolate,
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

type CinematicKey =
  | 'cinematic_01_gate'
  | 'cinematic_02_kain'
  | 'cinematic_03_vesper'
  | 'cinematic_04_orin'
  | 'cinematic_05_ruan'
  | 'cinematic_06_taek'
  | 'cinematic_07_core';

interface CinematicManifestShape {
  keyframes?: Record<string, string>;
  durations?: Record<string, number>;
  outroFrames?: number;
  totalFrames?: number;
  [key: string]: unknown;
}

const manifest = cinematicManifest as CinematicManifestShape;

function getKeyframePath(key: CinematicKey): string {
  return manifest.keyframes?.[key] ?? '';
}

function getSlotDuration(key: CinematicKey, fallback: number): number {
  return manifest.durations?.[key] ?? fallback;
}

function fadeEnvelope(
  frame: number,
  totalFrames: number,
  fadeInFrames: number,
  fadeOutFrames: number,
): number {
  const fadeIn =
    fadeInFrames > 0
      ? interpolate(frame, [0, fadeInFrames], [0, 1], {
          extrapolateLeft: 'clamp',
          extrapolateRight: 'clamp',
        })
      : 1;
  const fadeOutStart = Math.max(fadeInFrames, totalFrames - fadeOutFrames);
  const fadeOut =
    fadeOutFrames > 0
      ? interpolate(frame, [fadeOutStart, totalFrames], [1, 0], {
          extrapolateLeft: 'clamp',
          extrapolateRight: 'clamp',
        })
      : 1;
  return Math.min(fadeIn, fadeOut);
}

// 매니페스트의 실제 클립 길이를 기반으로 Cut 1~8 시작/종료 프레임을 동적 계산
const TIMELINE = (() => {
  const gateDur = getSlotDuration('cinematic_01_gate', 114);
  const fighterDurs = CINEMATIC_SLOTS.map((key) => getSlotDuration(key, 90));
  const coreDur = getSlotDuration('cinematic_07_core', 105);
  const outroDur = manifest.outroFrames ?? 105;

  let cursor = 0;
  const gateFrom = cursor;
  cursor += gateDur;

  const fighterRanges = fighterDurs.map((duration) => {
    const range = { from: cursor, duration };
    cursor += duration;
    return range;
  });

  const coreFrom = cursor;
  cursor += coreDur;

  const outroFrom = cursor;
  cursor += outroDur;

  return {
    gate: { from: gateFrom, duration: gateDur },
    fighters: fighterRanges,
    core: { from: coreFrom, duration: coreDur },
    outro: { from: outroFrom, duration: outroDur },
    totalFrames: cursor,
  };
})();

interface SubtitleCue {
  from: number;
  duration: number;
  ko: string;
  en: string;
  accent?: string;
}

const SUBTITLES: readonly SubtitleCue[] = [
  {
    from: TIMELINE.gate.from + 14,
    duration: Math.max(30, TIMELINE.gate.duration - 18),
    ko: '지하 인더스트리얼 콜로세움 — 다섯 명의 도전자가 모인다',
    en: 'THE UNDERGROUND COLOSSEUM OPENS ITS GATES',
    accent: PALETTE.burntOrange,
  },
  ...FIGHTERS.map((f, idx) => ({
    from: TIMELINE.fighters[idx].from,
    duration: TIMELINE.fighters[idx].duration,
    ko: `${f.name} — "${f.storyKo}"`,
    en: f.storyEn,
    accent: f.accent,
  })),
  {
    from: TIMELINE.core.from,
    duration: Math.max(30, TIMELINE.core.duration - 4),
    ko: '오직 최후의 1인만이 코어를 차지한다',
    en: 'ONLY ONE SURVIVOR CLAIMS THE CORE',
    accent: PALETTE.burntOrange,
  },
];

// Cut 1: 콜로세움 진입 (MP4 > 키프레임 크레인 돌리인 > 게이트 폴백)
const ColosseumGateScene: React.FC = () => {
  const frame = useCurrentFrame();
  const { durationInFrames } = useVideoConfig();
  const keyframe = getKeyframePath('cinematic_01_gate');

  const fadeIn = interpolate(frame, [0, 16], [0, 1], { extrapolateRight: 'clamp' });
  const craneScale = interpolate(frame, [0, durationInFrames], [1.05, 1.24]);
  const craneY = interpolate(frame, [0, durationInFrames], [-10, 26]);
  const gateOpen = interpolate(
    frame,
    [12, Math.min(durationInFrames - 10, 68)],
    [0, 1],
    { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' },
  );
  const dollyScale = interpolate(frame, [0, durationInFrames], [1.0, 1.24]);
  const lightFlood = interpolate(
    frame,
    [10, Math.floor(durationInFrames * 0.5), durationInFrames],
    [0.1, 0.95, 0.45],
  );

  return (
    <AbsoluteFill style={{ backgroundColor: '#090807', overflow: 'hidden', opacity: fadeIn }}>
      <SlotMedia
        enabled={Boolean(manifest.cinematic_01_gate)}
        srcPath="cinematic/cinematic_01_gate.mp4"
        volume={(f) => fadeEnvelope(f, durationInFrames, 12, 15) * 1.0}
        style={{ transform: 'scale(1.09)' }}
        fallback={
          keyframe ? (
            <AbsoluteFill>
              <Img
                src={staticFile(keyframe)}
                style={{
                  position: 'absolute',
                  inset: 0,
                  width: '100%',
                  height: '100%',
                  objectFit: 'cover',
                  transform: `translateY(${craneY}px) scale(${craneScale})`,
                }}
              />
              <AbsoluteFill
                style={{
                  background:
                    'radial-gradient(ellipse at 50% 48%, rgba(234,90,28,0.16) 0%, rgba(9,8,7,0.48) 76%, rgba(9,8,7,0.85) 100%)',
                }}
              />
            </AbsoluteFill>
          ) : (
            <AbsoluteFill>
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
                  transform: `scale(${interpolate(frame, [0, durationInFrames], [1.06, 1.38])})`,
                }}
              />
              <AbsoluteFill
                style={{
                  background: `radial-gradient(ellipse at 50% 48%, rgba(234,90,28,${lightFlood * 0.55}) 0%, rgba(239,232,216,${lightFlood * 0.25}) 28%, rgba(9,8,7,0.75) 74%)`,
                  mixBlendMode: 'screen',
                }}
              />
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
          )
        }
      />

      <div
        style={{
          position: 'absolute',
          left: 56,
          top: 116,
          backgroundColor: 'rgba(17,16,14,0.82)',
          borderLeft: `6px solid ${PALETTE.burntOrange}`,
          padding: '7px 16px',
          fontFamily: FONT_FAMILY_DISPLAY,
          fontSize: 18,
          letterSpacing: 3.5,
          color: PALETTE.parchment,
          opacity: interpolate(frame, [16, 36], [0, 1], {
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

// Cut 2~6: 5인 사연 몽타주 컷
const FighterStoryCut: React.FC<{
  fighter: FighterSpec;
  index: number;
  slotKey: (typeof CINEMATIC_SLOTS)[number];
}> = ({ fighter, index, slotKey }) => {
  const frame = useCurrentFrame();
  const { durationInFrames } = useVideoConfig();

  const keyframe = getKeyframePath(slotKey);
  const deepZoom = interpolate(frame, [0, durationInFrames], [1.05, 1.15]);
  const parallaxX = interpolate(
    frame,
    [0, durationInFrames],
    [index % 2 === 0 ? -14 : 14, index % 2 === 0 ? 14 : -14],
  );
  const shutterFlash = interpolate(frame, [0, 4], [0.55, 0], {
    extrapolateRight: 'clamp',
  });
  const enabled = Boolean(manifest[slotKey]);

  return (
    <AbsoluteFill style={{ backgroundColor: '#0D0C0A', overflow: 'hidden' }}>
      <SlotMedia
        enabled={enabled}
        srcPath={`cinematic/${slotKey}.mp4`}
        volume={(f) => fadeEnvelope(f, durationInFrames, 10, 12) * 0.9}
        style={{ transform: 'scale(1.09)' }}
        fallback={
          keyframe ? (
            <AbsoluteFill>
              <Img
                src={staticFile(keyframe)}
                style={{
                  position: 'absolute',
                  inset: 0,
                  width: '100%',
                  height: '100%',
                  objectFit: 'cover',
                  transform: `translateX(${parallaxX}px) scale(${deepZoom})`,
                }}
              />
              <AbsoluteFill
                style={{
                  background: `radial-gradient(ellipse at ${
                    index % 2 === 0 ? '35%' : '65%'
                  } 46%, ${fighter.accent}18 0%, rgba(13,12,10,0.42) 72%, rgba(13,12,10,0.78) 100%)`,
                }}
              />
              <AbsoluteFill
                style={{
                  backgroundColor: PALETTE.warmCream,
                  opacity: shutterFlash,
                  pointerEvents: 'none',
                }}
              />
            </AbsoluteFill>
          ) : (
            <AbsoluteFill>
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
              <AbsoluteFill
                style={{
                  background: `radial-gradient(circle at ${
                    index % 2 === 0 ? '42%' : '58%'
                  } 46%, ${fighter.accent}44 0%, rgba(13,12,10,0.92) 66%)`,
                }}
              />
              <div
                style={{
                  position: 'absolute',
                  inset: '110px 120px 110px 120px',
                  border: `3px solid ${fighter.accent}`,
                  boxShadow: `0 24px 60px rgba(0,0,0,0.85), 14px 14px 0px ${fighter.accent}`,
                  overflow: 'hidden',
                  backgroundColor: PALETTE.parchment,
                }}
              >
                <Img
                  src={staticFile(fighter.illustration)}
                  style={{
                    width: '100%',
                    height: '100%',
                    objectFit: 'cover',
                    objectPosition: '36% center',
                    transform: `translateX(${parallaxX}px) scale(${deepZoom})`,
                  }}
                />
              </div>
            </AbsoluteFill>
          )
        }
      />

      <div
        style={{
          position: 'absolute',
          left: 44,
          top: 112,
          display: 'flex',
          alignItems: 'center',
          gap: 10,
          backgroundColor: 'rgba(17,16,14,0.82)',
          borderLeft: `6px solid ${fighter.accent}`,
          padding: '7px 16px',
          opacity: interpolate(frame, [0, 8], [0, 1], {
            extrapolateRight: 'clamp',
          }),
        }}
      >
        <span
          style={{
            fontFamily: FONT_FAMILY_DISPLAY,
            fontSize: 18,
            color: fighter.accent,
            letterSpacing: 2.5,
          }}
        >
          0{index + 1}
        </span>
        <span
          style={{
            fontFamily: FONT_FAMILY_DISPLAY,
            fontSize: 24,
            color: PALETTE.parchment,
            letterSpacing: 2.5,
          }}
        >
          {fighter.name}
        </span>
        <span
          style={{
            fontFamily: FONT_FAMILY_BODY,
            fontWeight: 700,
            fontSize: 15,
            color: 'rgba(239,232,216,0.72)',
            letterSpacing: 1.5,
          }}
        >
          // {fighter.title}
        </span>
      </div>
    </AbsoluteFill>
  );
};

// Cut 7: 코어 각성 클라이맥스
const CoreClimaxScene: React.FC = () => {
  const frame = useCurrentFrame();
  const { durationInFrames } = useVideoConfig();
  const keyframe = getKeyframePath('cinematic_07_core');
  const intensity = interpolate(
    frame,
    [0, Math.floor(durationInFrames * 0.6), durationInFrames],
    [0.45, 0.85, 1],
    { extrapolateRight: 'clamp' },
  );
  const rushScale = interpolate(frame, [0, durationInFrames], [1.05, 1.32]);
  const shakeX = Math.sin(frame * 2.9) * intensity * 14;
  const shakeY = Math.cos(frame * 3.5) * intensity * 14;
  const ringScale = interpolate((frame % 26) / 26, [0, 1], [0.55, 1.75]);
  const ringOpacity = interpolate((frame % 26) / 26, [0, 0.25, 1], [0, 0.78, 0]);

  return (
    <AbsoluteFill style={{ backgroundColor: PALETTE.inkBlack, overflow: 'hidden' }}>
      <SlotMedia
        enabled={Boolean(manifest.cinematic_07_core)}
        srcPath="cinematic/cinematic_07_core.mp4"
        volume={(f) => fadeEnvelope(f, durationInFrames, 8, 12) * 1.0}
        style={{ transform: 'scale(1.09)' }}
        fallback={
          keyframe ? (
            <AbsoluteFill
              style={{
                transform: `translate(${shakeX}px, ${shakeY}px)`,
              }}
            >
              <Img
                src={staticFile(keyframe)}
                style={{
                  position: 'absolute',
                  inset: 0,
                  width: '100%',
                  height: '100%',
                  objectFit: 'cover',
                  transform: `scale(${rushScale})`,
                }}
              />
              <div
                style={{
                  position: 'absolute',
                  left: '50%',
                  top: '48%',
                  width: 560,
                  height: 560,
                  marginLeft: -280,
                  marginTop: -280,
                  borderRadius: '50%',
                  border: `8px solid ${PALETTE.burntOrange}`,
                  transform: `scale(${ringScale})`,
                  opacity: ringOpacity,
                  boxShadow: `0 0 40px ${PALETTE.burntOrange}`,
                }}
              />
              <AbsoluteFill
                style={{
                  background:
                    'radial-gradient(circle at center, rgba(234,90,28,0.22) 0%, rgba(17,16,14,0.58) 78%)',
                }}
              />
            </AbsoluteFill>
          ) : (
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
                  transform: `scale(${interpolate(frame, [0, durationInFrames], [1.05, 1.3])})`,
                }}
              />
              <UltimateCorePulse intensity={intensity} size={520} shakeAmount={20} />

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
          )
        }
      />

      <AbsoluteFill
        style={{
          backgroundColor: PALETTE.warmCream,
          opacity: interpolate(
            frame,
            [Math.max(0, durationInFrames - 10), durationInFrames],
            [0, 0.88],
            { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' },
          ),
        }}
      />
    </AbsoluteFill>
  );
};

// 시네마스코프 상·하 레터박스 + 하단 사연 자막 바
const LetterboxAndSubtitles: React.FC = () => {
  const frame = useCurrentFrame();
  const outroFrom = TIMELINE.outro.from;

  const openProgress = interpolate(frame, [outroFrom, outroFrom + 26], [0, 1], {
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
  const outroFrom = TIMELINE.outro.from;
  const tearProgress = interpolate(frame, [outroFrom, outroFrom + 32], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });

  const fighterSfx = [
    'audio/sfx/SFX_Kain_Slash1.wav',
    'audio/sfx/SFX_Vesper_Slash1.wav',
    'audio/sfx/UI_Confirm.wav',
    'audio/sfx/SFX_Kain_SlashFinish.wav',
    'audio/sfx/SFX_PaperTearShort.wav',
  ] as const;

  const bgmVolumeAt = (f: number): number => {
    const isVeoActiveAt = (pos: number): boolean => {
      if (pos < TIMELINE.fighters[0].from) return Boolean(manifest.cinematic_01_gate);
      for (let i = 0; i < CINEMATIC_SLOTS.length; i++) {
        const r = TIMELINE.fighters[i];
        if (pos >= r.from && pos < r.from + r.duration) {
          return Boolean(manifest[CINEMATIC_SLOTS[i]]);
        }
      }
      if (pos < TIMELINE.outro.from) return Boolean(manifest.cinematic_07_core);
      return false;
    };

    // Cut 7·8 구간은 풀 볼륨, Veo 실영상 구간은 함성·현장음이 돋보이도록 0.48로 덕킹
    const target = isVeoActiveAt(f) ? 0.48 : 0.85;
    if (f >= TIMELINE.core.from - 8 && f < TIMELINE.core.from + 8) {
      const startVol = isVeoActiveAt(TIMELINE.core.from - 9) ? 0.48 : 0.85;
      const endVol = isVeoActiveAt(TIMELINE.core.from + 9) ? 0.48 : 0.85;
      return interpolate(f, [TIMELINE.core.from - 8, TIMELINE.core.from + 8], [startVol, endVol], {
        extrapolateLeft: 'clamp',
        extrapolateRight: 'clamp',
      });
    }
    return target;
  };

  return (
    <AbsoluteFill style={{ backgroundColor: PALETTE.inkBlack }}>
      <PosterFontSetup />

      {/* 동적 길이 시네마틱 마스터 BGM (Veo 실영상 구간 자동 덕킹) */}
      <Audio
        src={staticFile('audio/bgm_cinematic.wav')}
        volume={(f) => bgmVolumeAt(f)}
      />

      {/* 컷 전환 · 게이트 · 코어 · 종이 찢기 SFX */}
      <Sequence from={TIMELINE.gate.from + 12} durationInFrames={55}>
        <Audio src={staticFile('audio/sfx/SFX_Kain_UltOpen.wav')} volume={0.38} />
      </Sequence>
      {FIGHTERS.map((f, idx) => (
        <Sequence
          key={`sfx-${f.id}`}
          from={TIMELINE.fighters[idx].from}
          durationInFrames={24}
        >
          <Audio src={staticFile(fighterSfx[idx])} volume={0.38} />
        </Sequence>
      ))}
      <Sequence from={TIMELINE.core.from} durationInFrames={50}>
        <Audio src={staticFile('audio/sfx/SFX_Ringout.wav')} volume={0.75} />
      </Sequence>
      <Sequence
        from={Math.max(TIMELINE.core.from, TIMELINE.core.from + TIMELINE.core.duration - 34)}
        durationInFrames={50}
      >
        <Audio src={staticFile('audio/sfx/SFX_Kain_UltFinish.wav')} volume={0.82} />
      </Sequence>
      <Sequence from={outroFrom} durationInFrames={60}>
        <Audio src={staticFile('audio/sfx/UI_PaperTear.wav')} volume={0.85} />
      </Sequence>

      {/* Cut 1: 콜로세움 진입 */}
      <Sequence from={TIMELINE.gate.from} durationInFrames={TIMELINE.gate.duration}>
        <ColosseumGateScene />
      </Sequence>

      {/* Cut 2~6: 5인 사연 몽타주 */}
      {FIGHTERS.map((fighter, idx) => (
        <Sequence
          key={fighter.id}
          from={TIMELINE.fighters[idx].from}
          durationInFrames={TIMELINE.fighters[idx].duration}
        >
          <FighterStoryCut
            fighter={fighter}
            index={idx}
            slotKey={CINEMATIC_SLOTS[idx]}
          />
        </Sequence>
      ))}

      {/* Cut 7: 코어 각성 클라이맥스 */}
      <Sequence from={TIMELINE.core.from} durationInFrames={TIMELINE.core.duration}>
        <CoreClimaxScene />
      </Sequence>

      {/* Cut 8: 사선 종이 찢기 -> Title.unity 정합 타이틀 */}
      <Sequence from={outroFrom} durationInFrames={TIMELINE.outro.duration}>
        <PosterLogoOutro mode="title-match" />
      </Sequence>

      {frame >= outroFrom && frame < outroFrom + 34 && (
        <PaperTearTransition
          progress={tearProgress}
          coverColor={PALETTE.inkBlack}
          accentColor={PALETTE.burntOrange}
        />
      )}

      {frame < TIMELINE.totalFrames - 36 && (
        <PaperGrainOverlay
          tone={frame < outroFrom ? 'dark' : 'light'}
          grainOpacity={frame < outroFrom ? 0.06 : 0.04}
          showFrameBorder={false}
        />
      )}

      <LetterboxAndSubtitles />
    </AbsoluteFill>
  );
};
