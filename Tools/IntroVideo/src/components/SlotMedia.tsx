import React from 'react';
import { AbsoluteFill, OffthreadVideo, staticFile } from 'remotion';

interface SlotMediaProps {
  enabled: boolean;
  srcPath: string;
  volume?: number | ((frame: number) => number);
  playbackRate?: number;
  style?: React.CSSProperties;
  fallback: React.ReactNode;
}

export const SlotMedia: React.FC<SlotMediaProps> = ({
  enabled,
  srcPath,
  volume = 0,
  playbackRate = 1,
  style,
  fallback,
}) => {
  if (!enabled) {
    return <>{fallback}</>;
  }

  return (
    <AbsoluteFill style={style}>
      <OffthreadVideo
        src={staticFile(srcPath)}
        volume={volume}
        playbackRate={playbackRate}
        style={{ width: '100%', height: '100%', objectFit: 'cover' }}
      />
    </AbsoluteFill>
  );
};
