import { execFileSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const introRoot = path.resolve(__dirname, '..');
const repoRoot = path.resolve(introRoot, '..', '..');

const publicDir = path.join(introRoot, 'public');
const gameDir = path.join(publicDir, 'game');
const audioDir = path.join(publicDir, 'audio');
const audioRawDir = path.join(audioDir, '_raw');
const audioSfxDir = path.join(audioDir, 'sfx');
const gameplayDir = path.join(publicDir, 'gameplay');
const aiClipsDir = path.join(publicDir, 'ai-clips');
const cinematicDir = path.join(publicDir, 'cinematic');

const ASSET_MAP = [
  // 타이틀 및 모드 선택 포스터
  ['Assets/UI/Title/Poster_Title_Background.png', 'title/Poster_Title_Background.png'],
  ['Assets/UI/Title/Poster_Title_Logo.png', 'title/Poster_Title_Logo.png'],
  ['Assets/UI/ModeSelectPoster/Image_ModeBackground.png', 'title/Image_ModeBackground.png'],
  ['Assets/UI/ModeSelectPoster/Image_TrainingOption.png', 'title/Image_TrainingOption.png'],
  ['Assets/UI/ModeSelectPoster/Image_LanOption.png', 'title/Image_LanOption.png'],
  ['Assets/UI/ModeSelectPoster/Image_HoverBrush.png', 'title/Image_HoverBrush.png'],

  // 5인 캐릭터 일러스트·이름·포트레이트 및 포스터 악센트
  ['Assets/Resources/CharacterSelect/Image_KainIllustration.png', 'characters/Image_KainIllustration.png'],
  ['Assets/Resources/CharacterSelect/Image_KainPortrait.png', 'characters/Image_KainPortrait.png'],
  ['Assets/Resources/CharacterSelect/Image_VesperIllustration.png', 'characters/Image_VesperIllustration.png'],
  ['Assets/Resources/CharacterSelect/Image_VesperName.png', 'characters/Image_VesperName.png'],
  ['Assets/Resources/CharacterSelect/Image_VesperPortrait.png', 'characters/Image_VesperPortrait.png'],
  ['Assets/Resources/CharacterSelect/Image_OrinIllustration.png', 'characters/Image_OrinIllustration.png'],
  ['Assets/Resources/CharacterSelect/Image_OrinName.png', 'characters/Image_OrinName.png'],
  ['Assets/Resources/CharacterSelect/Image_OrinPortrait.png', 'characters/Image_OrinPortrait.png'],
  ['Assets/Resources/CharacterSelect/Image_RuanIllustration.png', 'characters/Image_RuanIllustration.png'],
  ['Assets/Resources/CharacterSelect/Image_RuanName.png', 'characters/Image_RuanName.png'],
  ['Assets/Resources/CharacterSelect/Image_RuanPortrait.png', 'characters/Image_RuanPortrait.png'],
  ['Assets/Resources/CharacterSelect/Image_TaekIllustration.png', 'characters/Image_TaekIllustration.png'],
  ['Assets/Resources/CharacterSelect/Image_TaekName.png', 'characters/Image_TaekName.png'],
  ['Assets/Resources/CharacterSelect/Image_TaekPortrait.png', 'characters/Image_TaekPortrait.png'],
  ['Assets/Resources/CharacterSelect/Image_OrangeInkAccent.png', 'characters/Image_OrangeInkAccent.png'],
  ['Assets/Resources/CharacterSelect/Image_TitlePaintLeft.png', 'characters/Image_TitlePaintLeft.png'],
  ['Assets/Resources/CharacterSelect/Image_TitlePaintRight.png', 'characters/Image_TitlePaintRight.png'],
  ['Assets/Resources/CharacterSelect/Image_ReadyStamp.png', 'characters/Image_ReadyStamp.png'],

  // 코어·아레나·전투 스프라이트·HUD·승리 포스터
  ['Assets/Resources/UltimateCore/Sprite_UltimateCore.png', 'core/Sprite_UltimateCore.png'],
  ['Assets/Resources/UltimateCore/Sprite_UltimateCore_Damaged.png', 'core/Sprite_UltimateCore_Damaged.png'],
  ['Assets/Resources/UltimateCore/Sprite_UltimateCore_Critical.png', 'core/Sprite_UltimateCore_Critical.png'],
  ['Assets/Resources/TrainingInk/Arena_Background.png', 'arena/Arena_Background.png'],
  ['Assets/Resources/TrainingInk/Arena_Stage.png', 'arena/Arena_Stage.png'],
  ['Assets/Resources/TrainingInk/Sprite_InkWarrior.png', 'arena/Sprite_InkWarrior.png'],
  ['Assets/Art/KainComboFX/Sprite_ComboSlash.png', 'fx/Sprite_ComboSlash.png'],
  ['Assets/Art/KainComboFX/Sprite_ComboFinish.png', 'fx/Sprite_ComboFinish.png'],
  ['Assets/Art/KainComboFX/Sprite_UltimateOpening.png', 'fx/Sprite_UltimateOpening.png'],
  ['Assets/Art/KainComboFX/Sprite_UltimateRush.png', 'fx/Sprite_UltimateRush.png'],
  ['Assets/Art/KainComboFX/Sprite_UltimateFinish.png', 'fx/Sprite_UltimateFinish.png'],
  ['Assets/Art/Vesper/Sprite_VesperCombo01.png', 'fx/Sprite_VesperCombo01.png'],
  ['Assets/Art/Vesper/Sprite_VesperCombo04.png', 'fx/Sprite_VesperCombo04.png'],
  ['Assets/Art/Vesper/Sprite_VesperEclipseBreak.png', 'fx/Sprite_VesperEclipseBreak.png'],
  ['Assets/Art/Vesper/Sprite_VesperEclipseSeal.png', 'fx/Sprite_VesperEclipseSeal.png'],
  ['Assets/Resources/BattleHud/Image_BrawlBanner.png', 'hud/Image_BrawlBanner.png'],
  ['Assets/Resources/BattleHud/Image_CountdownStamp.png', 'hud/Image_CountdownStamp.png'],
  ['Assets/Resources/Victory/Poster/Image_Winner.png', 'victory/Image_Winner.png'],
  ['Assets/Resources/Victory/Poster/Image_TornResults.png', 'victory/Image_TornResults.png'],

  // 폰트
  ['Assets/UI/Fonts/NanumGothic-Regular.ttf', 'fonts/NanumGothic-Regular.ttf'],
];

const AUDIO_SOURCES = {
  bgm: [
    ['Assets/Resources/Audio/Music/BGM_Title.ogg', 'BGM_Title.ogg'],
    ['Assets/Resources/Audio/Music/BGM_Battle.ogg', 'BGM_Battle.ogg'],
    ['Assets/Resources/Audio/Music/BGM_Victory.wav', 'BGM_Victory.wav'],
  ],
  sfx: [
    ['Assets/Resources/Audio/SFX/SFX_PaperTearShort.wav', 'SFX_PaperTearShort.wav'],
    ['Assets/Resources/Audio/UI/UI_PaperTear.wav', 'UI_PaperTear.wav'],
    ['Assets/Resources/Audio/SFX/SFX_Ringout.wav', 'SFX_Ringout.wav'],
    ['Assets/Resources/Audio/UI/UI_Confirm.wav', 'UI_Confirm.wav'],
    ['Assets/Resources/Kain/Audio/SFX_Kain_Slash1.wav', 'SFX_Kain_Slash1.wav'],
    ['Assets/Resources/Kain/Audio/SFX_Kain_SlashFinish.wav', 'SFX_Kain_SlashFinish.wav'],
    ['Assets/Resources/Kain/Audio/SFX_Kain_UltOpen.wav', 'SFX_Kain_UltOpen.wav'],
    ['Assets/Resources/Kain/Audio/SFX_Kain_UltFinish.wav', 'SFX_Kain_UltFinish.wav'],
    ['Assets/Resources/Vesper/Audio/SFX_Vesper_Slash1.wav', 'SFX_Vesper_Slash1.wav'],
    ['Assets/Resources/Vesper/Audio/SFX_Vesper_UltimateFinish.wav', 'SFX_Vesper_UltimateFinish.wav'],
  ],
};

function ensureDir(dir) {
  fs.mkdirSync(dir, { recursive: true });
}

function copyUnityAssets() {
  let count = 0;
  for (const [srcRel, destRel] of ASSET_MAP) {
    const src = path.join(repoRoot, srcRel);
    const dest = path.join(gameDir, destRel);
    if (!fs.existsSync(src)) {
      throw new Error(`필수 Unity 에셋을 찾을 수 없습니다: ${srcRel}`);
    }
    ensureDir(path.dirname(dest));
    fs.copyFileSync(src, dest);
    count++;
  }
  console.log(`[sync-assets] Unity 에셋 ${count}개 동기화 완료 -> public/game/`);
}

function extractFromGit(branch, repoPath, outPath) {
  const data = execFileSync('git', ['show', `${branch}:${repoPath}`], {
    cwd: repoRoot,
    maxBuffer: 64 * 1024 * 1024,
  });
  ensureDir(path.dirname(outPath));
  fs.writeFileSync(outPath, data);
}

function runFfmpeg(args) {
  execFileSync('ffmpeg', ['-y', '-loglevel', 'error', ...args], {
    cwd: introRoot,
    stdio: 'inherit',
  });
}

function probeMediaDuration(filePath) {
  const out = execFileSync(
    'ffprobe',
    ['-v', 'error', '-show_entries', 'format=duration', '-of', 'default=noprint_wrappers=1:nokey=1', filePath],
    { encoding: 'utf8' },
  ).trim();
  const parsed = Number.parseFloat(out);
  return Number.isFinite(parsed) && parsed > 0 ? parsed : 0;
}

function syncAudio(cinematicMeta) {
  ensureDir(audioRawDir);
  ensureDir(audioSfxDir);

  let audioRef = 'feature/game-audio';
  try {
    execFileSync('git', ['rev-parse', '--verify', audioRef], { cwd: repoRoot, stdio: 'ignore' });
  } catch {
    audioRef = 'origin/feature/game-audio';
  }

  for (const [repoPath, fileName] of [...AUDIO_SOURCES.bgm, ...AUDIO_SOURCES.sfx]) {
    extractFromGit(audioRef, repoPath, path.join(audioRawDir, fileName));
  }

  // 모든 SFX를 48kHz 16-bit Stereo WAV로 정규화
  for (const [, fileName] of AUDIO_SOURCES.sfx) {
    const inFile = path.join(audioRawDir, fileName);
    const outFile = path.join(audioSfxDir, fileName);
    runFfmpeg(['-i', inFile, '-ar', '48000', '-ac', '2', '-sample_fmt', 's16', '-af', 'volume=0.92', outFile]);
  }

  const bgmTitle = path.join(audioRawDir, 'BGM_Title.ogg');
  const bgmBattle = path.join(audioRawDir, 'BGM_Battle.ogg');
  const bgmVictory = path.join(audioRawDir, 'BGM_Victory.wav');

  // 인게임 오프닝 전용 BGM (11.2초): 도입 빌드업 → 타이틀 안착 → 자연 페이드아웃
  runFfmpeg([
    '-stream_loop', '-1', '-i', bgmTitle,
    '-t', '11.2',
    '-ar', '48000', '-ac', '2', '-sample_fmt', 's16',
    '-af', 'afade=t=in:st=0:d=0.45,afade=t=out:st=9.6:d=1.6,volume=0.78',
    path.join(audioDir, 'bgm_opening.wav'),
  ]);

  // 시연용 트레일러 전용 BGM (38.5초): Title 훅(0~5.5s) -> Battle(5~34s) -> Victory 아웃트로(33.5~38.5s)
  runFfmpeg([
    '-stream_loop', '-1', '-i', bgmTitle,
    '-stream_loop', '-1', '-i', bgmBattle,
    '-stream_loop', '-1', '-i', bgmVictory,
    '-filter_complex',
    [
      '[0:a]atrim=0:5.6,asetpts=PTS-STARTPTS,afade=t=in:st=0:d=0.35,aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo[a0]',
      '[1:a]atrim=0:29.5,asetpts=PTS-STARTPTS,aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo[a1]',
      '[2:a]atrim=0:5.5,asetpts=PTS-STARTPTS,afade=t=out:st=4.0:d=1.5,aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo[a2]',
      '[a0][a1]acrossfade=d=0.6:c1=tri:c2=tri[a01]',
      '[a01][a2]acrossfade=d=0.6:c1=tri:c2=tri,atrim=0:38.5,volume=0.76[out]',
    ].join(';'),
    '-map', '[out]',
    '-ar', '48000', '-ac', '2', '-sample_fmt', 's16',
    path.join(audioDir, 'bgm_showcase.wav'),
  ]);

  // 시네마틱 오프닝 전용 동적 BGM: Cut1~6 빌드업 -> Cut7 클라이맥스 -> Cut8 타이틀 피날레
  const d = cinematicMeta.durations;
  const climaxStartFrames =
    d.cinematic_01_gate +
    d.cinematic_02_kain +
    d.cinematic_03_vesper +
    d.cinematic_04_orin +
    d.cinematic_05_ruan +
    d.cinematic_06_taek;
  const climaxStartSec = climaxStartFrames / 30;
  const coreDurSec = d.cinematic_07_core / 30;
  const outroDurSec = cinematicMeta.outroFrames / 30;
  const totalSec = cinematicMeta.totalFrames / 30 + 0.3;

  const seg0Dur = (climaxStartSec + 0.6).toFixed(2);
  const seg1Dur = (coreDurSec + 1.2).toFixed(2);
  const seg2Dur = (outroDurSec + 1.2).toFixed(2);
  const fadeOutStart = Math.max(0.5, outroDurSec - 0.8).toFixed(2);

  runFfmpeg([
    '-stream_loop', '-1', '-i', bgmTitle,
    '-stream_loop', '-1', '-i', bgmBattle,
    '-stream_loop', '-1', '-i', bgmTitle,
    '-filter_complex',
    [
      `[0:a]atrim=0:${seg0Dur},asetpts=PTS-STARTPTS,afade=t=in:st=0:d=0.6,aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo[c0]`,
      `[1:a]atrim=0:${seg1Dur},asetpts=PTS-STARTPTS,aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo[c1]`,
      `[2:a]atrim=0:${seg2Dur},asetpts=PTS-STARTPTS,afade=t=out:st=${fadeOutStart}:d=1.8,aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo[c2]`,
      '[c0][c1]acrossfade=d=0.6:c1=tri:c2=tri[c01]',
      `[c01][c2]acrossfade=d=0.6:c1=tri:c2=tri,atrim=0:${totalSec.toFixed(2)},volume=0.78[out]`,
    ].join(';'),
    '-map', '[out]',
    '-ar', '48000', '-ac', '2', '-sample_fmt', 's16',
    path.join(audioDir, 'bgm_cinematic.wav'),
  ]);

  console.log(`[sync-assets] ${audioRef} 오디오 추출 및 BGM/SFX 정규화 완료 (cinematic ${totalSec.toFixed(2)}s)`);
}

const DEFAULT_CINEMATIC_FRAMES = {
  cinematic_01_gate: 114,
  cinematic_02_kain: 90,
  cinematic_03_vesper: 90,
  cinematic_04_orin: 90,
  cinematic_05_ruan: 90,
  cinematic_06_taek: 90,
  cinematic_07_core: 105,
};
const CINEMATIC_OUTRO_FRAMES = 105;

function writeSlotManifest(dir, knownSlots, options = {}) {
  ensureDir(dir);
  const manifest = {};
  for (const name of knownSlots) {
    const fileName = `${name}.mp4`;
    manifest[name] = fs.existsSync(path.join(dir, fileName));
  }
  if (options.includeKeyframes) {
    const keyframes = {};
    const prefix = options.publicPrefix ?? '';
    for (const name of knownSlots) {
      let found = '';
      for (const ext of ['.webp', '.png', '.jpg', '.jpeg']) {
        const candidate = `${name}${ext}`;
        if (fs.existsSync(path.join(dir, candidate))) {
          found = `${prefix}${candidate}`;
          break;
        }
      }
      keyframes[name] = found;
    }
    manifest.keyframes = keyframes;
  }
  if (options.defaultFrames) {
    const durations = {};
    let sum = 0;
    for (const name of knownSlots) {
      const mp4Path = path.join(dir, `${name}.mp4`);
      let frames = options.defaultFrames[name] ?? 90;
      if (manifest[name]) {
        const sec = probeMediaDuration(mp4Path);
        if (sec > 0) {
          frames = Math.min(300, Math.max(60, Math.floor((sec - 0.02) * 30)));
        }
      }
      durations[name] = frames;
      sum += frames;
    }
    const outroFrames = options.outroFrames ?? 105;
    manifest.durations = durations;
    manifest.outroFrames = outroFrames;
    manifest.totalFrames = sum + outroFrames;
  }
  const manifestPath = path.join(dir, 'manifest.json');
  fs.writeFileSync(manifestPath, JSON.stringify(manifest, null, 2) + '\n', 'utf8');
  return manifest;
}

function main() {
  copyUnityAssets();
  const gp = writeSlotManifest(gameplayDir, ['clip_combat_1', 'clip_combat_2', 'clip_core_ult', 'clip_victory']);
  const ai = writeSlotManifest(aiClipsDir, ['ink_bg', 'core_burst']);
  const cin = writeSlotManifest(
    cinematicDir,
    [
      'cinematic_01_gate',
      'cinematic_02_kain',
      'cinematic_03_vesper',
      'cinematic_04_orin',
      'cinematic_05_ruan',
      'cinematic_06_taek',
      'cinematic_07_core',
    ],
    {
      includeKeyframes: true,
      publicPrefix: 'cinematic/',
      defaultFrames: DEFAULT_CINEMATIC_FRAMES,
      outroFrames: CINEMATIC_OUTRO_FRAMES,
    },
  );
  syncAudio(cin);
  console.log('[sync-assets] 슬롯 매니페스트:', { gameplay: gp, aiClips: ai, cinematic: cin });
}

main();
