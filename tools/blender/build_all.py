"""Baut alle Modelle neu: python tools/blender/build_all.py [blender.exe]"""
import subprocess, sys
from pathlib import Path

BLENDER = sys.argv[1] if len(sys.argv) > 1 else r"C:\Program Files\Blender Foundation\Blender 4.0\blender.exe"
failed = []
for script in sorted((Path(__file__).parent / "models").glob("*.py")):
    r = subprocess.run([BLENDER, "--background", "--factory-startup", "--python-exit-code", "1",
                        "--python", str(script), "--", "--no-preview"], capture_output=True, text=True)
    warn = [l for l in r.stdout.splitlines() if "WARN" in l]
    print(f"{'OK  ' if r.returncode == 0 else 'FAIL'} {script.stem} {' | '.join(warn)}")
    if r.returncode:
        failed.append(script.stem)
        print(r.stdout[-2000:], r.stderr[-2000:])
sys.exit(1 if failed else 0)
