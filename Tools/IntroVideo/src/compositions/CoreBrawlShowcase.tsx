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
import gameplayManifest from '../../public/gameplay/manifest.json';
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

export interface CoreBrawlShowcaseProps {
  showcaseTagline?: string;
}

const KineticBanner: React.FC<{
  kicker: string;
  headline: string;
  subline?: string;
  align?: 'left' | 'bottom-left';
}> = ({ kicker, headline, subline, align = 'bottom-left' }) => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const pop = spring({
    frame,
    fps,
    config: { damping: 16, stiffness: 180 },
  });

  return (
    <div
      style={{
        position: 'absolute',
        left: 68,
        bottom: align === 'bottom-left' ? 68 : undefined,
        top: align === 'left' ? 92 : undefined,
        transform: `translateY(${interpolate(pop, [0, 1], [36, 0])}px)`,
        opacity: interpolate(pop, [0, 1], [0, 1]),
      }}
    >
      <div
        style={{
          display: 'inline-block',
          backgroundColor: PALETTE.burntOrange,
          color: PALETTE.inkBlack,
          padding: '6px 16px',
          fontFamily: FONT_FAMILY_DISPLAY,
          fontSize: 22,
          letterSpacing: 4,
          marginBottom: 10,
        }}
      >
        {kicker}
      </div>
      <div
        style={{
          backgroundColor: 'rgba(17,16,14,0.9)',
          borderLeft: `10px solid ${PALETTE.burntOrange}`,
          padding: '16px 32px',
          boxShadow: '12px 12px 0px rgba(234,90,28,0.65)',
        }}
      >
        <div
          style={{
            fontFamily: FONT_FAMILY_DISPLAY,
            fontSize: 56,
            lineHeight: 1.02,
            color: PALETTE.parchment,
            letterSpacing: 2,
          }}
        >
          {headline}
        </div>
        {subline && (
          <div
            style={{
              marginTop: 10,
              fontFamily: FONT_FAMILY_BODY,
              fontWeight: 700,
              fontSize: 23,
              color: '#FFB27A',
              letterSpacing: 1.5,
            }}
          >
            {subline}
          </div>
        )}
      </div>
    </div>
  );
};

// [0~5s] 훅 섹션
const ShowcaseHookSection: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const enter = spring({ frame: Math.max(0, frame - 24), fps });

  return (
    <AbsoluteFill style={{ backgroundColor: PALETTE.inkBlack }}>
      <Img
        src={staticFile('game/arena/Arena_Background.png')}
        style={{
          position: 'absolute',
          inset: 0,
          width: '100%',
          height: '100%',
          objectFit: 'cover',
          opacity: 0.34,
          filter: 'grayscale(100%) contrast(135%)',
          transform: `scale(${interpolate(frame, [0, 150], [1.14, 1.02])})`,
        }}
      />

      <UltimateCorePulse
        intensity={interpolate(frame, [0, 150], [0.1, 0.72])}
        size={430}
        shakeAmount={8}
      />

      <AbsoluteFill
        style={{
          alignItems: 'center',
          justifyContent: 'space-between',
          padding: '68px 80px',
        }}
      >
        <div
          style={{
            fontFamily: FONT_FAMILY_DISPLAY,
            fontSize: 30,
            letterSpacing: 10,
            color: PALETTE.burntOrange,
            opacity: interpolate(frame, [8, 28], [0, 1], {
              extrapolateLeft: 'clamp',
              extrapolateRight: 'clamp',
            }),
          }}
        >
          PROJECT SHOWCASE · CORE BRAWL
        </div>

        <div
          style={{
            textAlign: 'center',
            opacity: interpolate(enter, [0, 1], [0, 1]),
            transform: `scale(${interpolate(enter, [0, 1], [0.9, 1])})`,
          }}
        >
          <div
            style={{
              fontFamily: FONT_FAMILY_DISPLAY,
              fontSize: 96,
              lineHeight: 0.95,
              color: PALETTE.parchment,
              textShadow: `8px 8px 0px ${PALETTE.burntOrange}`,
              letterSpacing: 4,
            }}
          >
            INK. STEEL. CORE.
          </div>
          <div
            style={{
              marginTop: 18,
              display: 'inline-block',
              backgroundColor: PALETTE.parchment,
              color: PALETTE.inkBlack,
              padding: '8px 26px',
              fontFamily: FONT_FAMILY_BODY,
              fontWeight: 800,
              fontSize: 24,
              letterSpacing: 3,
            }}
          >
            2–4P LAN INK PLATFORM BRAWLER
          </div>
        </div>
      </AbsoluteFill>
    </AbsoluteFill>
  );
};

// [5~14s] 실전 전투 섹션 (실플레이 클립 슬롯 또는 아레나 2.5D 콤보 시퀀스 폴백)
const ShowcaseCombatSection: React.FC = () => {
  const frame = useCurrentFrame();
  const isSecondHalf = frame >= 135;

  const fxSprites = [
    'game/fx/Sprite_ComboSlash.png',
    'game/fx/Sprite_ComboFinish.png',
    'game/fx/Sprite_VesperCombo01.png',
    'game/fx/Sprite_VesperEclipseBreak.png',
  ];
  const activeFx = fxSprites[Math.floor(frame / 34) % fxSprites.length];

  return (
    <AbsoluteFill style={{ backgroundColor: PALETTE.inkBlack }}>
      {!isSecondHalf ? (
        <SlotMedia
          enabled={Boolean(gameplayManifest.clip_combat_1)}
          srcPath="gameplay/clip_combat_1.mp4"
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
                  transform: `scale(${interpolate(frame, [0, 135], [1.04, 1.14])})`,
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
                }}
              />
              <Img
                src={staticFile('game/characters/Image_KainIllustration.png')}
                style={{
                  position: 'absolute',
                  left: -80 + frame * 1.4,
                  top: 120,
                  width: 1120,
                  height: 620,
                  objectFit: 'contain',
                  filter: 'drop-shadow(12px 12px 0px #11100E)',
                }}
              />
              <Img
                src={staticFile(activeFx)}
                style={{
                  position: 'absolute',
                  right: 80,
                  top: 140,
                  width: 780,
                  height: 640,
                  objectFit: 'contain',
                  transform: `scale(${1 + Math.sin(frame * 0.25) * 0.06})`,
                }}
              />
            </AbsoluteFill>
          }
        />
      ) : (
        <SlotMedia
          enabled={Boolean(gameplayManifest.clip_combat_2)}
          srcPath="gameplay/clip_combat_2.mp4"
          fallback={
            <AbsoluteFill style={{ backgroundColor: PALETTE.deepCharcoal }}>
              <Img
                src={staticFile('game/arena/Arena_Background.png')}
                style={{
                  position: 'absolute',
                  inset: 0,
                  width: '100%',
                  height: '100%',
                  objectFit: 'cover',
                  opacity: 0.78,
                  transform: `scale(${interpolate(frame - 135, [0, 135], [1.14, 1.04])})`,
                }}
              />
              <Img
                src={staticFile('game/characters/Image_VesperIllustration.png')}
                style={{
                  position: 'absolute',
                  right: -60 + (frame - 135) * 1.3,
                  top: 100,
                  width: 1140,
                  height: 640,
                  objectFit: 'contain',
                  filter: 'drop-shadow(-14px 14px 0px #11100E)',
                }}
              />
              <Img
                src={staticFile('game/fx/Sprite_VesperEclipseSeal.png')}
                style={{
                  position: 'absolute',
                  left: 140,
                  top: 120,
                  width: 680,
                  height: 680,
                  objectFit: 'contain',
                }}
              />
            </AbsoluteFill>
          }
        />
      )}

      <Img
        src={staticFile('game/hud/Image_BrawlBanner.png')}
        style={{
          position: 'absolute',
          right: 48,
          top: 48,
          width: 340,
          height: 110,
          objectFit: 'contain',
          opacity: 0.92,
        }}
      />

      <KineticBanner
        kicker="COMBAT SYSTEM"
        headline={isSecondHalf ? 'DASH · PARRY · LAUNCH' : 'HIGH-SPEED INK COMBAT'}
        subline="3연타 체인 콤보와 방향별 스매시로 누적 피해량과 넉백을 극대화"
      />
    </AbsoluteFill>
  );
};

// [22~30s] 코어 쟁탈 · 궁극기 · 링아웃 섹션
const ShowcaseCoreRuleSection: React.FC = () => {
  const frame = useCurrentFrame();
  const isVictoryPhase = frame >= 125;

  return (
    <AbsoluteFill style={{ backgroundColor: PALETTE.inkBlack }}>
      {!isVictoryPhase ? (
        <SlotMedia
          enabled={Boolean(gameplayManifest.clip_core_ult)}
          srcPath="gameplay/clip_core_ult.mp4"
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
                }}
              />
              <UltimateCorePulse
                intensity={interpolate(frame, [0, 125], [0.45, 1])}
                size={520}
                shakeAmount={16}
              />
              <Img
                src={staticFile('game/fx/Sprite_UltimateFinish.png')}
                style={{
                  position: 'absolute',
                  right: 110,
                  top: 80,
                  width: 780,
                  height: 760,
                  objectFit: 'contain',
                  opacity: interpolate(frame, [55, 80], [0, 0.95], {
                    extrapolateLeft: 'clamp',
                    extrapolateRight: 'clamp',
                  }),
                }}
              />
            </AbsoluteFill>
          }
        />
      ) : (
        <SlotMedia
          enabled={Boolean(gameplayManifest.clip_victory)}
          srcPath="gameplay/clip_victory.mp4"
          fallback={
            <AbsoluteFill style={{ backgroundColor: PALETTE.parchment }}>
              <Img
                src={staticFile('game/victory/Image_TornResults.png')}
                style={{
                  position: 'absolute',
                  inset: 0,
                  width: '100%',
                  height: '100%',
                  objectFit: 'cover',
                  opacity: 0.85,
                }}
              />
              <Img
                src={staticFile('game/characters/Image_KainIllustration.png')}
                style={{
                  position: 'absolute',
                  left: 120,
                  top: 120,
                  width: 1100,
                  height: 620,
                  objectFit: 'contain',
                }}
              />
              <Img
                src={staticFile('game/victory/Image_Winner.png')}
                style={{
                  position: 'absolute',
                  right: 110,
                  top: 160,
                  width: 620,
                  height: 240,
                  objectFit: 'contain',
                }}
              />
            </AbsoluteFill>
          }
        />
      )}

      <KineticBanner
        kicker="CORE OBJECTIVE"
        headline={isVictoryPhase ? 'RING OUT · VICTORY' : 'SHATTER THE CORE'}
        subline="중앙 코어 마지막 일격으로 궁극기 획득 · 3 스톡을 먼저 소진시키면 승리"
      />
    </AbsoluteFill>
  );
};

// [30~34s] 게임 모드 소개 섹션
const ShowcaseModesSection: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const cardSpring = spring({ frame, fps, config: { damping: 14, stiffness: 160 } });

  return (
    <AbsoluteFill style={{ backgroundColor: PALETTE.parchment }}>
      <Img
        src={staticFile('game/title/Image_ModeBackground.png')}
        style={{
          position: 'absolute',
          inset: 0,
          width: '100%',
          height: '100%',
          objectFit: 'cover',
        }}
      />

      <div
        style={{
          position: 'absolute',
          top: 42,
          left: '50%',
          transform: 'translateX(-50%)',
          backgroundColor: PALETTE.inkBlack,
          color: PALETTE.parchment,
          padding: '10px 36px',
          fontFamily: FONT_FAMILY_DISPLAY,
          fontSize: 42,
          letterSpacing: 6,
          whiteSpace: 'nowrap',
          boxShadow: `10px 10px 0px ${PALETTE.burntOrange}`,
        }}
      >
        CHOOSE YOUR BATTLEFIELD
      </div>

      {/* 좌측 Training / 우측 LAN Battle 카드 */}
      <div
        style={{
          position: 'absolute',
          inset: '130px 96px 140px 96px',
          display: 'flex',
          gap: 64,
          alignItems: 'center',
          justifyContent: 'center',
          transform: `scale(${interpolate(cardSpring, [0, 1], [0.92, 1])})`,
        }}
      >
        {[
          {
            img: 'game/title/Image_TrainingOption.png',
            badge: 'SOLO PRACTICE',
            desc: '5종 파이터 콤보 · AI 봇 훈련장',
          },
          {
            img: 'game/title/Image_LanOption.png',
            badge: '2–4P LAN MULTIPLAYER',
            desc: '개인전(FFA) · 팀전(2:2 / 3:1) · UDP 7777',
          },
        ].map((item) => (
          <div
            key={item.badge}
            style={{
              flex: 1,
              height: '100%',
              display: 'flex',
              flexDirection: 'column',
              alignItems: 'center',
              justifyContent: 'center',
              backgroundColor: 'rgba(239,232,216,0.72)',
              border: `4px solid ${PALETTE.inkBlack}`,
              boxShadow: `14px 14px 0px ${PALETTE.burntOrange}`,
              padding: 28,
            }}
          >
            <Img
              src={staticFile(item.img)}
              style={{ width: '100%', height: 500, objectFit: 'contain' }}
            />
            <div
              style={{
                marginTop: 12,
                backgroundColor: PALETTE.inkBlack,
                color: PALETTE.burntOrange,
                padding: '6px 20px',
                fontFamily: FONT_FAMILY_DISPLAY,
                fontSize: 28,
                letterSpacing: 3,
              }}
            >
              {item.badge}
            </div>
            <div
              style={{
                marginTop: 8,
                fontFamily: FONT_FAMILY_BODY,
                fontWeight: 800,
                fontSize: 22,
                color: PALETTE.inkBlack,
              }}
            >
              {item.desc}
            </div>
          </div>
        ))}
      </div>
    </AbsoluteFill>
  );
};

export const CoreBrawlShowcase: React.FC<CoreBrawlShowcaseProps> = ({
  showcaseTagline = '2–4P LAN INK PLATFORM BRAWLER',
}) => {
  const frame = useCurrentFrame();
  const outroTear = interpolate(frame, [1020, 1050], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });

  return (
    <AbsoluteFill style={{ backgroundColor: PALETTE.inkBlack }}>
      <PosterFontSetup />

      {/* 마스터 트레일러 BGM */}
      <Audio src={staticFile('audio/bgm_showcase.wav')} volume={0.92} />

      {/* 핵심 전환 포인트 SFX */}
      <Sequence from={150} durationInFrames={40}>
        <Audio src={staticFile('audio/sfx/SFX_Kain_SlashFinish.wav')} volume={0.72} />
      </Sequence>
      <Sequence from={420} durationInFrames={35}>
        <Audio src={staticFile('audio/sfx/SFX_PaperTearShort.wav')} volume={0.75} />
      </Sequence>
      <Sequence from={660} durationInFrames={45}>
        <Audio src={staticFile('audio/sfx/SFX_Kain_UltOpen.wav')} volume={0.75} />
      </Sequence>
      <Sequence from={785} durationInFrames={45}>
        <Audio src={staticFile('audio/sfx/SFX_Ringout.wav')} volume={0.78} />
      </Sequence>
      <Sequence from={900} durationInFrames={35}>
        <Audio src={staticFile('audio/sfx/UI_Confirm.wav')} volume={0.75} />
      </Sequence>
      <Sequence from={1020} durationInFrames={60}>
        <Audio src={staticFile('audio/sfx/UI_PaperTear.wav')} volume={0.85} />
      </Sequence>

      {/* 0~5s: 훅 */}
      <Sequence from={0} durationInFrames={150}>
        <ShowcaseHookSection />
      </Sequence>

      {/* 5~14s: 실전 전투 */}
      <Sequence from={150} durationInFrames={270}>
        <ShowcaseCombatSection />
      </Sequence>

      {/* 14~22s: 5인 파이터 로스터 (각 48프레임 = 1.6초) */}
      {FIGHTERS.map((fighter, idx) => (
        <Sequence key={fighter.id} from={420 + idx * 48} durationInFrames={48}>
          <FighterCutInCard fighter={fighter} index={idx} />
        </Sequence>
      ))}

      {/* 22~30s: 코어 쟁탈 · 궁극기 · 링아웃 */}
      <Sequence from={660} durationInFrames={240}>
        <ShowcaseCoreRuleSection />
      </Sequence>

      {/* 30~34s: 게임 모드 소개 */}
      <Sequence from={900} durationInFrames={120}>
        <ShowcaseModesSection />
      </Sequence>

      {/* 34~38s: 아웃트로 */}
      <Sequence from={1020} durationInFrames={120}>
        <PosterLogoOutro mode="center-showcase" tagline={showcaseTagline} />
      </Sequence>

      {frame >= 1020 && frame < 1052 && (
        <PaperTearTransition
          progress={outroTear}
          coverColor={PALETTE.parchment}
          accentColor={PALETTE.burntOrange}
        />
      )}

      <PaperGrainOverlay
        tone={frame >= 900 ? 'light' : 'dark'}
        grainOpacity={0.07}
      />
    </AbsoluteFill>
  );
};
