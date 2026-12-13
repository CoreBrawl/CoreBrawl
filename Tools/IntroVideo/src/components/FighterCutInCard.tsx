import React from 'react';
import {
  AbsoluteFill,
  Img,
  interpolate,
  spring,
  staticFile,
  useCurrentFrame,
  useVideoConfig,
} from 'remotion';
import {
  FighterSpec,
  FONT_FAMILY_BODY,
  FONT_FAMILY_DISPLAY,
  PALETTE,
} from '../theme/tokens';

interface FighterCutInCardProps {
  fighter: FighterSpec;
  index: number;
  compact?: boolean;
}

export const FighterCutInCard: React.FC<FighterCutInCardProps> = ({
  fighter,
  index,
  compact = false,
}) => {
  const frame = useCurrentFrame();
  const { fps, durationInFrames } = useVideoConfig();

  const enter = spring({
    frame,
    fps,
    config: { damping: 14, stiffness: 210, mass: 0.7 },
  });

  const altDirection = index % 2 === 0 ? 1 : -1;
  const cardSlideX = interpolate(enter, [0, 1], [-120 * altDirection, 0]);
  const drift = interpolate(frame, [0, durationInFrames], [0, -24]);
  const zoom = interpolate(frame, [0, durationInFrames], [1.01, 1.08]);
  const flashOpacity = interpolate(frame, [0, 4, 10], [0.85, 0.22, 0], {
    extrapolateRight: 'clamp',
  });
  const textSlide = interpolate(enter, [0, 1], [90, 0]);

  return (
    <AbsoluteFill style={{ backgroundColor: PALETTE.inkBlack, overflow: 'hidden' }}>
      {/* 사선 한지 배경 */}
      <AbsoluteFill
        style={{
          backgroundColor: PALETTE.parchment,
          clipPath:
            index % 2 === 0
              ? 'polygon(0% 8%, 100% 0%, 100% 92%, 0% 100%)'
              : 'polygon(0% 0%, 100% 8%, 100% 100%, 0% 92%)',
        }}
      />

      {/* 캐릭터 시그니처 컬러 사선 밴드 (우측 텍스트 존 뒤를 가로지름) */}
      <AbsoluteFill
        style={{
          backgroundColor: fighter.accent,
          opacity: 0.94,
          clipPath:
            index % 2 === 0
              ? 'polygon(64% 0%, 70% 0%, 84% 100%, 78% 100%)'
              : 'polygon(74% 0%, 80% 0%, 66% 100%, 60% 100%)',
        }}
      />

      {/* 캐릭터 일러스트 카드 (모든 일러스트는 좌측에 캐릭터, 우측 35%에 여백이 있는 2:1 구도) */}
      <div
        style={{
          position: 'absolute',
          left: 44,
          top: 72,
          width: 1720,
          height: 920,
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'flex-start',
          transform: `translateX(${cardSlideX + drift}px) scale(${zoom})`,
          filter: 'drop-shadow(18px 20px 0px rgba(17,16,14,0.8))',
        }}
      >
        <Img
          src={staticFile(fighter.illustration)}
          style={{
            width: '100%',
            height: '100%',
            objectFit: 'contain',
            objectPosition: 'left center',
          }}
        />
      </div>

      {/* 우측 빈 한지 여백에 정렬된 캐릭터 넘버·이름 타이포그래피 */}
      <div
        style={{
          position: 'absolute',
          right: 76,
          top: compact ? 150 : 180,
          maxWidth: 660,
          textAlign: 'right',
          transform: `translateX(${textSlide}px)`,
        }}
      >
        <div
          style={{
            display: 'inline-block',
            backgroundColor: PALETTE.inkBlack,
            color: PALETTE.parchment,
            padding: '10px 22px',
            fontFamily: FONT_FAMILY_DISPLAY,
            fontSize: 22,
            letterSpacing: 3.5,
            whiteSpace: 'nowrap',
            marginBottom: 16,
            borderRight: `8px solid ${fighter.accent}`,
            boxShadow: `6px 6px 0px ${fighter.accent}`,
          }}
        >
          FIGHTER 0{index + 1} // {fighter.title}
        </div>

        <div
          style={{
            fontFamily: FONT_FAMILY_DISPLAY,
            fontSize: compact ? 108 : 128,
            lineHeight: 0.92,
            color: PALETTE.inkBlack,
            letterSpacing: -2,
            whiteSpace: 'nowrap',
            textShadow: `6px 6px 0px ${fighter.accent}`,
          }}
        >
          {fighter.name}
        </div>

        <div
          style={{
            marginTop: 22,
            display: 'inline-block',
            backgroundColor: fighter.accent,
            color: PALETTE.warmCream,
            padding: '11px 22px',
            fontFamily: FONT_FAMILY_BODY,
            fontWeight: 800,
            fontSize: 22,
            letterSpacing: 2,
            whiteSpace: 'nowrap',
            boxShadow: `6px 6px 0px ${PALETTE.inkBlack}`,
          }}
        >
          {fighter.weapon}
        </div>
      </div>

      {/* 컷 인 순간 한지 플래시 */}
      <AbsoluteFill
        style={{
          backgroundColor: PALETTE.warmCream,
          opacity: flashOpacity,
          pointerEvents: 'none',
        }}
      />
    </AbsoluteFill>
  );
};
