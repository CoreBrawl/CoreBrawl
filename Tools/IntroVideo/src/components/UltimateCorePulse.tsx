import React from 'react';
import {
  AbsoluteFill,
  Img,
  interpolate,
  staticFile,
  useCurrentFrame,
} from 'remotion';
import { PALETTE } from '../theme/tokens';

interface UltimateCorePulseProps {
  /** 0.0~0.45: Normal, 0.45~0.75: Damaged, 0.75~1.0: Critical */
  intensity: number;
  size?: number;
  shakeAmount?: number;
}

export const UltimateCorePulse: React.FC<UltimateCorePulseProps> = ({
  intensity,
  size = 560,
  shakeAmount = 0,
}) => {
  const frame = useCurrentFrame();
  const clamped = Math.max(0, Math.min(1, intensity));

  let coreImage = 'game/core/Sprite_UltimateCore.png';
  if (clamped >= 0.75) {
    coreImage = 'game/core/Sprite_UltimateCore_Critical.png';
  } else if (clamped >= 0.45) {
    coreImage = 'game/core/Sprite_UltimateCore_Damaged.png';
  }

  const pulse = 1 + Math.sin(frame * 0.42) * (0.025 + clamped * 0.045);
  const rotSlow = frame * (0.5 + clamped * 1.4);
  const shakeX =
    shakeAmount > 0 ? Math.sin(frame * 2.7) * shakeAmount * clamped : 0;
  const shakeY =
    shakeAmount > 0 ? Math.cos(frame * 3.3) * shakeAmount * clamped : 0;
  const ringScale = interpolate((frame % 24) / 24, [0, 1], [0.75, 1.55]);
  const ringOpacity = interpolate((frame % 24) / 24, [0, 0.3, 1], [0, 0.65, 0]);

  return (
    <AbsoluteFill
      style={{
        alignItems: 'center',
        justifyContent: 'center',
        transform: `translate(${shakeX}px, ${shakeY}px)`,
      }}
    >
      {/* 후광 오라 */}
      <div
        style={{
          position: 'absolute',
          width: size * 1.35,
          height: size * 1.35,
          borderRadius: '50%',
          background: `radial-gradient(circle, rgba(234,90,28,${0.32 + clamped * 0.48}) 0%, rgba(234,90,28,0) 70%)`,
          transform: `scale(${pulse})`,
        }}
      />

      {/* 확산 충격 링 */}
      <div
        style={{
          position: 'absolute',
          width: size * 0.95,
          height: size * 0.95,
          borderRadius: '50%',
          border: `4px solid ${clamped >= 0.75 ? PALETTE.warmCream : PALETTE.burntOrange}`,
          transform: `scale(${ringScale})`,
          opacity: ringOpacity * (0.35 + clamped * 0.65),
        }}
      />

      {/* 회전 대쉬 프레임 */}
      <div
        style={{
          position: 'absolute',
          width: size * 1.08,
          height: size * 1.08,
          borderRadius: '50%',
          border: `2px dashed rgba(239,232,216,${0.25 + clamped * 0.45})`,
          transform: `rotate(${rotSlow}deg)`,
        }}
      />

      {/* 실제 Unity Ultimate Core 3단계 스프라이트 */}
      <Img
        src={staticFile(coreImage)}
        style={{
          width: size,
          height: size,
          objectFit: 'contain',
          transform: `scale(${pulse}) rotate(${Math.sin(frame * 0.1) * 4}deg)`,
          filter: `drop-shadow(0 0 ${18 + clamped * 36}px rgba(234,90,28,0.85))`,
        }}
      />
    </AbsoluteFill>
  );
};
