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
  FONT_FAMILY_BODY,
  FONT_FAMILY_DISPLAY,
  PALETTE,
  TITLE_LAYOUT,
} from '../theme/tokens';

interface PosterLogoOutroProps {
  mode: 'title-match' | 'center-showcase';
  tagline?: string;
}

export const PosterLogoOutro: React.FC<PosterLogoOutroProps> = ({
  mode,
  tagline = '2–4P LAN INK PLATFORM BRAWLER',
}) => {
  const frame = useCurrentFrame();
  const { fps, durationInFrames } = useVideoConfig();

  const logoSpring = spring({
    frame,
    fps,
    config: { damping: 14, stiffness: 170, mass: 0.85 },
  });

  // title-match 모드는 마지막 36프레임(1.2s) 동안 Title.unity와 완벽 동일 좌표로 정지 홀드
  const holdStart = Math.max(20, durationInFrames - 36);
  const settleMix = interpolate(frame, [0, holdStart], [0, 1], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });
  const logoScale =
    mode === 'title-match'
      ? frame >= holdStart
        ? 1
        : interpolate(logoSpring, [0, 1], [1.14, 1])
      : interpolate(logoSpring, [0, 1], [1.14, 1]);

  const logoOpacity =
    mode === 'title-match' && frame >= holdStart
      ? 1
      : interpolate(frame, [0, 10], [0, 1], { extrapolateRight: 'clamp' });

  const bgScale =
    mode === 'title-match'
      ? 1
      : interpolate(settleMix, [0, 1], [1.04, 1]);

  return (
    <AbsoluteFill style={{ backgroundColor: PALETTE.parchment, overflow: 'hidden' }}>
      {/* Title.unity와 동일한 Poster_Title_Background.png */}
      <Img
        src={staticFile('game/title/Poster_Title_Background.png')}
        style={{
          position: 'absolute',
          inset: 0,
          width: '100%',
          height: '100%',
          objectFit: 'cover',
          transform: `scale(${bgScale})`,
        }}
      />

      {mode === 'title-match' ? (
        <div
          style={{
            position: 'absolute',
            left: TITLE_LAYOUT.logoLeft,
            top: TITLE_LAYOUT.logoTop,
            width: TITLE_LAYOUT.logoWidth,
            height: TITLE_LAYOUT.logoHeight,
            opacity: logoOpacity,
            transform: `scale(${logoScale})`,
            transformOrigin: 'center center',
          }}
        >
          <Img
            src={staticFile('game/title/Poster_Title_Logo.png')}
            style={{
              width: '100%',
              height: '100%',
              objectFit: 'contain',
            }}
          />
        </div>
      ) : (
        <AbsoluteFill>
          {/* 배경 우측 파이터 일러스트와 겹치지 않도록 좌측 상단 타이틀 존에 로고 배치 */}
          <div
            style={{
              position: 'absolute',
              left: 44,
              top: 56,
              width: 980,
              height: 700,
              opacity: logoOpacity,
              transform: `scale(${logoScale})`,
              transformOrigin: 'center center',
            }}
          >
            <Img
              src={staticFile('game/title/Poster_Title_Logo.png')}
              style={{ width: '100%', height: '100%', objectFit: 'contain' }}
            />
          </div>

          {/* 좌측 하단 고대비 발표용 태그라인 박스 */}
          <div
            style={{
              position: 'absolute',
              left: 72,
              bottom: 72,
              backgroundColor: PALETTE.inkBlack,
              borderLeft: `10px solid ${PALETTE.burntOrange}`,
              padding: '18px 34px',
              boxShadow: '12px 12px 0px rgba(234,90,28,0.9)',
              opacity: interpolate(frame, [14, 28], [0, 1], {
                extrapolateLeft: 'clamp',
                extrapolateRight: 'clamp',
              }),
              transform: `translateY(${interpolate(frame, [14, 28], [24, 0], {
                extrapolateLeft: 'clamp',
                extrapolateRight: 'clamp',
              })}px)`,
            }}
          >
            <div
              style={{
                fontFamily: FONT_FAMILY_DISPLAY,
                fontSize: 34,
                letterSpacing: 4,
                color: PALETTE.parchment,
              }}
            >
              {tagline}
            </div>
            <div
              style={{
                marginTop: 8,
                fontFamily: FONT_FAMILY_BODY,
                fontWeight: 800,
                fontSize: 20,
                letterSpacing: 2.5,
                color: PALETTE.burntOrange,
              }}
            >
              SHATTER THE CORE · CLAIM THE ULTIMATE
            </div>
          </div>
        </AbsoluteFill>
      )}
    </AbsoluteFill>
  );
};
