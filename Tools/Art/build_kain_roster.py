"""Rebuild class-specific ink combat animation in Aseprite from the original roster art.

Usage from the repository root: python Tools/Art/build_kain_roster.py path/to/aseprite
Frames, editable cels, and the Unity atlas are written together by the Lua script.
"""
import argparse
from pathlib import Path
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
SOURCE_REVISION = "22bb598"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("aseprite")
    editor = parser.parse_args().aseprite
    with tempfile.TemporaryDirectory() as scratch:
        for fighter in ("Orin", "Ruan", "Vesper"):
            path = f"Assets/Resources/{fighter}/Sprite_{fighter}.png"
            source = Path(scratch) / f"{fighter}.png"
            source.write_bytes(subprocess.check_output(
                ["git", "show", f"{SOURCE_REVISION}:{path}"], cwd=ROOT))
            subprocess.run([editor, "-b", "--script-param", f"name={fighter}",
                            "--script-param", f"source={source.as_posix()}",
                            "--script", "Tools/Art/AssembleKainRoster.lua"], cwd=ROOT, check=True)
    subprocess.run([sys.executable, "Tools/Art/build_roster_extra_poses.py"], cwd=ROOT, check=True)


if __name__ == "__main__":
    main()
