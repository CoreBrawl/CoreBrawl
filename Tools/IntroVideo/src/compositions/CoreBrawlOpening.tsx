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
import aiManifest from '../../public/ai-clips/manifest.json';
import { FighterCutInCard } from '../components/FighterCutInCard';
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
  FONT_FAMILY_BODY,
  FONT_FAMILY_DISPLAY,
  PALETTE,
} from '../theme/tokens';

// 11초 (330프레임 @ 30fps) 구간 정의
const CUT_RANGES = [
  { from: 66, duration: 22 }, // KAIN
  { from: 88, duration: 21 }, // VESPER
  { from: 109, duration: 21 }, // ORIN
  { from: 130, duration: 22 }, // RUAN
  { from: 152, duration: 22 }, // TAEK
] as const;

const CoreAwakeningScene: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();

  const fadeIn = interpolate(frame, [0, 14], [0, 1], { extrapolateRight: 'clamp' });
  const titlePop = spring({
    frame: Math.max(0, frame - 12),
    fps,
    config: { damping: 16, stiffness: 150 },
  });
  const intensity = interpolate(frame, [0, 65], [0.05, 0.44], {
    extrapolateRight: 'clamp',
  });

  return (
    <AbsoluteFill style={{ backgroundColor: PALETTE.inkBlack, opacity: fadeIn }}>
      {/* 선택 AI 먹물 배경 슬롯 또는 아레나 실루엣 폴백 */}
      <SlotMedia
        enabled={Boolean(aiManifest.ink_bg)}
        srcPath="ai-clips/ink_bg.mp4"
        style={{ opacity: 0.45 }}
        fallback={
          <AbsoluteFill>
            <Img
              src={staticFile('game/arena/Arena_Background.png')}
              style={{
                width: '100%',
                height: '100%',
                objectFit: 'cover',
                opacity: 0.28,
                filter: 'grayscale(100%) contrast(140%)',
                transform: `scale(${interpolate(frame, [0, 66], [1.14, 1.04])})`,
              }}
            />
            <AbsoluteFill
              style={{
                background:
                  'radial-gradient(circle at center, rgba(234,90,28,0.18) 0%, rgba(17,16,14,0.92) 72%)',
              }}
            />
          </AbsoluteFill>
        }
      />

      <UltimateCorePulse intensity={intensity} size={460} shakeAmount={4} />

      {/* 상·하단 인쇄 포스터 슬로건 */}
      <div
        style={{
          position: 'absolute',
          top: 72,
          width: '100%',
          textAlign: 'center',
          fontFamily: FONT_FAMILY_DISPLAY,
          fontSize: 28,
          letterSpacing: 9,
          color: PALETTE.parchment,
          opacity: interpolate(titlePop, [0, 1], [0, 0.88]),
          transform: `translateY(${interpolate(titlePop, [0, 1], [24, 0])}px)`,
        }}
      >
        SHATTER THE CORE · CLAIM THE ULTIMATE
      </div>

      <div
        style={{
          position: 'absolute',
          bottom: 72,
          width: '100%',
          textAlign: 'center',
          fontFamily: FONT_FAMILY_BODY,
          fontWeight: 800,
          fontSize: 24,
          letterSpacing: 6,
          color: PALETTE.burntOrange,
          opacity: interpolate(frame, [10, 24], [0, 1], {
            extrapolateLeft: 'clamp',
            extrapolateRight: 'clamp',
          }),
        }}
      >
        FIVE FIGHTERS ENTER THE INK ARENA
      </div>
    </AbsoluteFill>
  );
};

const CoreOverloadScene: React.FC = () => {
  const frame = useCurrentFrame();
  const intensity = interpolate(frame, [0, 34, 54], [0.5, 0.82, 1], {
    extrapolateRight: 'clamp',
  });
  const burstScale = interpolate(frame, [34, 54], [0.4, 2.2], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });
  const burstOpacity = interpolate(frame, [32, 42, 54], [0, 0.92, 0.35], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });

  return (
    <AbsoluteFill style={{ backgroundColor: PALETTE.inkBlack, overflow: 'hidden' }}>
      <SlotMedia
        enabled={Boolean(aiManifest.core_burst)}
        srcPath="ai-clips/core_burst.mp4"
        style={{ opacity: 0.72 }}
        fallback={
          <AbsoluteFill
            style={{
              background:
                'radial-gradient(circle at center, rgba(234,90,28,0.42) 0%, rgba(17,16,14,0.98) 68%)',
            }}
          />
        }
      />

      {/* 궁극기 스매시 실루엣 교차 배경 */}
      <Img
        src={staticFile('game/fx/Sprite_UltimateOpening.png')}
        style={{
          position: 'absolute',
          left: '8%',
          top: '10%',
          width: '84%',
          height: '80%',
          objectFit: 'contain',
          opacity: 0.32,
          transform: `scale(${interpolate(frame, [0, 54], [0.95, 1.25])})`,
        }}
      />

      <UltimateCorePulse intensity={intensity} size={620} shakeAmount={22} />

      {/* 폭발 링 & 화이트/오렌지 플래시 */}
      <div
        style={{
          position: 'absolute',
          left: '50%',
          top: '50%',
          width: 720,
          height: 720,
          marginLeft: -360,
          marginTop: -360,
          borderRadius: '50%',
          border: `18px solid ${PALETTE.burntOrange}`,
          transform: `scale(${burstScale})`,
          opacity: burstOpacity,
        }}
      />

      <div
        style={{
          position: 'absolute',
          inset: 0,
          display: 'flex',
          alignItems: 'flex-end',
          justifyContent: 'center',
          paddingBottom: 68,
        }}
      >
        <div
          style={{
            backgroundColor: PALETTE.burntOrange,
            color: PALETTE.inkBlack,
            padding: '10px 32px',
            fontFamily: FONT_FAMILY_DISPLAY,
            fontSize: 38,
            letterSpacing: 6,
            boxShadow: '8px 8px 0px #EFE8D8',
          }}
        >
          CORE OVERLOAD
        </div>
      </div>

      <AbsoluteFill
        style={{
          backgroundColor: PALETTE.warmCream,
          opacity: interpolate(frame, [46, 54], [0, 0.9], {
            extrapolateLeft: 'clamp',
            extrapolateRight: 'clamp',
          }),
        }}
      />
    </AbsoluteFill>
  );
};

export const CoreBrawlOpening: React.FC = () => {
  const frame = useCurrentFrame();

  // 228f~258f(1.0초): 사선 종이 찢기 트랜지션으로 실제 Title.unity 포스터 화면 드러남
  const tearProgress = interpolate(frame, [228, 258], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });

  return (
    <AbsoluteFill style={{ backgroundColor: PALETTE.inkBlack }}>
      <PosterFontSetup />

      {/* 1. 마스터 BGM */}
      <Audio src={staticFile('audio/bgm_opening.wav')} volume={0.95} />

      {/* 2. 프레임 단위 SFX 싱크 */}
      <Sequence from={4} durationInFrames={50}>
        <Audio src={staticFile('audio/sfx/SFX_Kain_UltOpen.wav')} volume={0.68} />
      </Sequence>
      <Sequence from={66} durationInFrames={24}>
        <Audio src={staticFile('audio/sfx/SFX_Kain_Slash1.wav')} volume={0.65} />
      </Sequence>
      <Sequence from={88} durationInFrames={24}>
        <Audio src={staticFile('audio/sfx/SFX_Vesper_Slash1.wav')} volume={0.65} />
      </Sequence>
      <Sequence from={109} durationInFrames={24}>
        <Audio src={staticFile('audio/sfx/SFX_PaperTearShort.wav')} volume={0.7} />
      </Sequence>
      <Sequence from={130} durationInFrames={24}>
        <Audio src={staticFile('audio/sfx/SFX_Kain_SlashFinish.wav')} volume={0.65} />
      </Sequence>
      <Sequence from={152} durationInFrames={24}>
        <Audio src={staticFile('audio/sfx/SFX_PaperTearShort.wav')} volume={0.7} />
      </Sequence>
      <Sequence from={174} durationInFrames={50}>
        <Audio src={staticFile('audio/sfx/SFX_Ringout.wav')} volume={0.75} />
      </Sequence>
      <Sequence from={208} durationInFrames={50}>
        <Audio src={staticFile('audio/sfx/SFX_Kain_UltFinish.wav')} volume={0.82} />
      </Sequence>
      <Sequence from={228} durationInFrames={60}>
        <Audio src={staticFile('audio/sfx/UI_PaperTear.wav')} volume={0.85} />
      </Sequence>

      {/* 3. 영상 시퀀스 */}
      <Sequence from={0} durationInFrames={66}>
        <CoreAwakeningScene />
      </Sequence>

      {FIGHTERS.map((fighter, idx) => (
        <Sequence
          key={fighter.id}
          from={CUT_RANGES[idx].from}
          durationInFrames={CUT_RANGES[idx].duration}
        >
          <FighterCutInCard fighter={fighter} index={idx} />
        </Sequence>
      ))}

      <Sequence from={174} durationInFrames={54}>
        <CoreOverloadScene />
      </Sequence>

      {/* 7.6s ~ 11.0s: Title.unity 정합 아웃트로 */}
      <Sequence from={228} durationInFrames={102}>
        <PosterLogoOutro mode="title-match" />
      </Sequence>

      {/* 228f~258f 사선 종이 찢기 오버레이 */}
      {frame >= 228 && frame < 260 && (
        <PaperTearTransition
          progress={tearProgress}
          coverColor={PALETTE.inkBlack}
          accentColor={PALETTE.burntOrange}
        />
      )}

      {/* 타이틀 정합 마지막 1.2초에는 오버레이를 서서히 제거해 인게임 타이틀과 픽셀 완전 일치 */}
      {frame < 294 && (
        <PaperGrainOverlay
          tone={frame < 228 ? 'dark' : 'light'}
          grainOpacity={frame < 228 ? 0.08 : 0.04}
          showFrameBorder={frame < 228}
        />
      )}
    </AbsoluteFill>
  );
};
