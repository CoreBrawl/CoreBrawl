import React from 'react';
import { AbsoluteFill, staticFile } from 'remotion';
import { PALETTE } from '../theme/tokens';

interface PaperGrainOverlayProps {
  tone?: 'dark' | 'light';
  grainOpacity?: number;
  showFrameBorder?: boolean;
}

export const PosterFontSetup: React.FC = () => {
  const fontUrl = staticFile('game/fonts/NanumGothic-Regular.ttf');
  return (
    <style>
      {`
        @font-face {
          font-family: 'CoreBrawlNanum';
          src: url('${fontUrl}') format('truetype');
          font-weight: 400 800;
          font-style: normal;
        }
      `}
    </style>
  );
};

export const PaperGrainOverlay: React.FC<PaperGrainOverlayProps> = ({
  tone = 'dark',
  grainOpacity = 0.08,
  showFrameBorder = true,
}) => {
  const vignette =
    tone === 'dark'
      ? 'radial-gradient(ellipse at center, rgba(0,0,0,0) 48%, rgba(8,7,6,0.72) 100%)'
      : 'radial-gradient(ellipse at center, rgba(239,232,216,0) 56%, rgba(17,16,14,0.34) 100%)';

  return (
    <AbsoluteFill style={{ pointerEvents: 'none' }}>
      {/* 종이 입자(SVG Fractal Noise) */}
      <AbsoluteFill
        style={{
          opacity: grainOpacity,
          mixBlendMode: tone === 'dark' ? 'screen' : 'multiply',
        }}
      >
        <svg width="100%" height="100%" xmlns="http://www.w3.org/2000/svg">
          <filter id="corebrawl-paper-grain">
            <feTurbulence
              type="fractalNoise"
              baseFrequency="0.82"
              numOctaves="3"
              stitchTiles="stitch"
            />
            <feColorMatrix type="saturate" values="0" />
          </filter>
          <rect width="100%" height="100%" filter="url(#corebrawl-paper-grain)" />
        </svg>
      </AbsoluteFill>

      {/* 비네트 */}
      <AbsoluteFill style={{ background: vignette }} />

      {/* 인쇄 포스터 외곽선 */}
      {showFrameBorder && (
        <div
          style={{
            position: 'absolute',
            inset: 22,
            border: `2px solid ${
              tone === 'dark' ? 'rgba(239,232,216,0.18)' : 'rgba(17,16,14,0.28)'
            }`,
            boxShadow: `inset 0 0 0 1px ${
              tone === 'dark' ? 'rgba(234,90,28,0.18)' : 'rgba(234,90,28,0.25)'
            }`,
          }}
        />
      )}

      {/* 하단 우측 마이크로 코어브롤 워터마크 */}
      <div
        style={{
          position: 'absolute',
          right: 36,
          bottom: 28,
          width: 10,
          height: 10,
          backgroundColor: PALETTE.burntOrange,
          transform: 'rotate(45deg)',
          opacity: 0.75,
        }}
      />
    </AbsoluteFill>
  );
};
