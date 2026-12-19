"""Build a release WebGL player with the project's Unity version, even if the editor is open."""

import argparse
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[1]
VERSION = (ROOT / "ProjectSettings" / "ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
METHOD = "LastMinute.EditorBuild.WorkshopProject.BuildWebGL"


def find_editor(specified):
    candidates = []
    if specified:
        candidates.append(Path(specified))
    elif os.environ.get("UNITY_EDITOR"):
        candidates.append(Path(os.environ["UNITY_EDITOR"]))
    else:
        if os.name == "nt":
            programs = Path(os.environ["ProgramFiles"])
            for home in (
                programs / "Unity" / "Hub" / "Editor" / VERSION,
                programs / ("Unity " + VERSION),
                Path(os.environ["LOCALAPPDATA"]) / "LastMinute600054",
            ):
                candidates.extend([home / "Editor" / "Unity.com", home / "Editor" / "Unity.exe"])
        elif sys.platform == "darwin":
            candidates.append(Path("/Applications/Unity/Hub/Editor") / VERSION / "Unity.app/Contents/MacOS/Unity")
        else:
            candidates.append(Path.home() / "Unity" / "Hub" / "Editor" / VERSION / "Editor" / "Unity")
    for candidate in candidates:
        data = candidate.parent.parent if sys.platform == "darwin" else candidate.parent / "Data"
        if candidate.is_file() and (data / "PlaybackEngines" / "WebGLSupport").is_dir():
            return candidate
    sys.exit(f"Unity {VERSION} with Web Build Support is required. Set UNITY_EDITOR to its executable.")


def build(editor):
    # A private, short-lived project keeps the live editor's target, unsaved scenes
    # and Library untouched. Only files already saved to disk are included.
    cache = Path(os.getenv("LOCALAPPDATA", tempfile.gettempdir())) / "TheLastMinute"
    cache.mkdir(parents=True, exist_ok=True)
    log = cache / "WebGL.log"
    destination = ROOT / "Builds" / "WebGL"
    with tempfile.TemporaryDirectory(prefix="Build-", dir=cache) as directory:
        copy = Path(directory)
        print("Copying saved project files...", flush=True)
        for name in ("Assets", "Packages", "ProjectSettings"):
            shutil.copytree(ROOT / name, copy / name)
        print("Building WebGL. The first import and compilation can take several minutes.", flush=True)
        print(f"Unity log  {log}", flush=True)
        args = [str(editor), "-projectPath", str(copy), "-batchmode", "-nographics",
                "-buildTarget", "WebGL", "-quit", "-executeMethod", METHOD, "-logFile", str(log)]
        result = subprocess.run(args, stdout=subprocess.DEVNULL, cwd=copy)
        lines = log.read_text(encoding="utf-8", errors="replace").splitlines() if log.is_file() else []
        for line in lines:
            if line.startswith("[TLM]") or "error CS" in line:
                print(line)
        if result.returncode or not any("[TLM] WebGL build Succeeded" in line for line in lines):
            sys.exit(f"Build failed. See {log}")
        player = copy / "Builds" / "WebGL"
        subprocess.run([sys.executable, str(ROOT / "Tools" / "serve_webgl.py"),
                        "--root", str(player), "--check"], check=True)
        destination.mkdir(parents=True, exist_ok=True)
        shutil.copytree(player / "Build", destination / "Build", dirs_exist_ok=True)
        shutil.copy2(player / "index.html", destination / "index.html")
        print(f"Ready  {destination}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--unity", help="Path to the Unity Editor executable")
    parser.add_argument("--check", action="store_true", help="Only locate Web Build Support")
    options = parser.parse_args()
    unity = find_editor(options.unity)
    print(f"Unity  {unity}", flush=True)
    if not options.check:
        build(unity)
