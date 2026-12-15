import React from 'react';
import { AbsoluteFill, interpolate } from 'remotion';
import { PALETTE } from '../theme/tokens';

interface PaperTearTransitionProps {
  /** 0(닫힘) -> 1(완전 찢겨서 뒷 장면 노출) */
  progress: number;
  /** 찢기기 전에 보이던 앞 장면(예: 검정/한지 포스터 시트) */
  coverColor?: string;
  accentColor?: string;
}

export const PaperTearTransition: React.FC<PaperTearTransitionProps> = ({
  progress,
  coverColor = PALETTE.inkBlack,
  accentColor = PALETTE.burntOrange,
}) => {
  const clamped = Math.max(0, Math.min(1, progress));
  if (clamped >= 1) return null;

  // 사선 찢어짐: 좌상단 시트는 왼쪽 위(-X,-Y)로, 우하단 시트는 오른쪽 아래(+X,+Y)로 벌어짐
  const spread = interpolate(clamped, [0, 0.25, 1], [0, 8, 125], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });
  const seamFlash = interpolate(clamped, [0, 0.18, 0.5, 1], [0, 1, 0.45, 0], {
    extrapolateLeft: 'clamp',
    extrapolateRight: 'clamp',
  });

  return (
    <AbsoluteFill style={{ pointerEvents: 'none', overflow: 'hidden' }}>
      {/* 좌상단 찢긴 종이 조각 */}
      <AbsoluteFill
        style={{
          backgroundColor: coverColor,
          clipPath: 'polygon(0% 0%, 100% 0%, 62% 38%, 48% 52%, 22% 76%, 0% 100%)',
          transform: `translate(${-spread * 11}px, ${-spread * 7}px) rotate(${-spread * 0.04}deg)`,
          borderBottom: `8px solid ${PALETTE.parchment}`,
          filter: 'drop-shadow(10px 14px 20px rgba(0,0,0,0.75))',
        }}
      />

      {/* 우하단 찢긴 종이 조각 */}
      <AbsoluteFill
        style={{
          backgroundColor: coverColor,
          clipPath: 'polygon(100% 0%, 100% 100%, 0% 100%, 24% 78%, 50% 54%, 64% 40%)',
          transform: `translate(${spread * 11}px, ${spread * 7}px) rotate(${spread * 0.04}deg)`,
          filter: 'drop-shadow(-10px -14px 20px rgba(0,0,0,0.75))',
        }}
      />

      {/* 찢기는 순간 중앙 사선을 가로지르는 주황/한지 플래시 띠 */}
      <div
        style={{
          position: 'absolute',
          left: '-20%',
          top: '48%',
          width: '140%',
          height: 22 + seamFlash * 36,
          background: `linear-gradient(90deg, transparent 0%, ${PALETTE.parchment} 25%, ${accentColor} 50%, ${PALETTE.parchment} 75%, transparent 100%)`,
          transform: `rotate(-29deg) scaleY(${0.4 + seamFlash * 1.1})`,
          opacity: seamFlash,
          boxShadow: `0 0 42px ${accentColor}`,
        }}
      />
    </AbsoluteFill>
  );
};
