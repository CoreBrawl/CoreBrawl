import { execFileSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const introRoot = path.resolve(__dirname, '..');
const repoRoot = path.resolve(introRoot, '..', '..');

const sourceArg = process.argv[2];
const renderedOpening = sourceArg
  ? path.resolve(introRoot, sourceArg)
  : path.join(introRoot, 'out', 'CoreBrawl_Opening.mp4');
const targetDir = path.join(repoRoot, 'Assets', 'StreamingAssets', 'Video');
const targetOpening = path.join(targetDir, 'CoreBrawl_Opening.mp4');

if (!fs.existsSync(renderedOpening)) {
  throw new Error(`배포할 오프닝 파일을 찾을 수 없습니다: ${renderedOpening}`);
}

fs.mkdirSync(targetDir, { recursive: true });
execFileSync(
  'ffmpeg',
  ['-y', '-loglevel', 'error', '-i', renderedOpening, '-c', 'copy', '-movflags', '+faststart', targetOpening],
  { stdio: 'inherit' },
);

const bytes = fs.statSync(targetOpening).size;
console.log(`[deploy-opening] 배포 완료: ${renderedOpening} -> ${targetOpening} (${(bytes / (1024 * 1024)).toFixed(2)} MB)`);
