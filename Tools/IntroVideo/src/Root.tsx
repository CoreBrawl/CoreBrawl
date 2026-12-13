import React from 'react';
import { Composition } from 'remotion';
import cinematicManifest from '../public/cinematic/manifest.json';
import { CoreBrawlCinematic } from './compositions/CoreBrawlCinematic';
import { CoreBrawlOpening } from './compositions/CoreBrawlOpening';
import { CoreBrawlShowcase } from './compositions/CoreBrawlShowcase';
import {
  CINEMATIC_DURATION_FRAMES,
  OPENING_DURATION_FRAMES,
  SHOWCASE_DURATION_FRAMES,
  VIDEO_FPS,
  VIDEO_HEIGHT,
  VIDEO_WIDTH,
} from './theme/tokens';

export const RemotionRoot: React.FC = () => {
  return (
    <>
      <Composition
        id="CoreBrawlOpening"
        component={CoreBrawlOpening}
        durationInFrames={OPENING_DURATION_FRAMES}
        fps={VIDEO_FPS}
        width={VIDEO_WIDTH}
        height={VIDEO_HEIGHT}
      />
      <Composition
        id="CoreBrawlShowcase"
        component={CoreBrawlShowcase}
        durationInFrames={SHOWCASE_DURATION_FRAMES}
        fps={VIDEO_FPS}
        width={VIDEO_WIDTH}
        height={VIDEO_HEIGHT}
        defaultProps={{
          showcaseTagline: '2–4P LAN INK PLATFORM BRAWLER',
        }}
      />
      <Composition
        id="CoreBrawlCinematic"
        component={CoreBrawlCinematic}
        durationInFrames={
          (cinematicManifest as { totalFrames?: number }).totalFrames ??
          CINEMATIC_DURATION_FRAMES
        }
        fps={VIDEO_FPS}
        width={VIDEO_WIDTH}
        height={VIDEO_HEIGHT}
      />
    </>
  );
};
