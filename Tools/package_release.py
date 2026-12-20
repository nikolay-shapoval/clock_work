"""Write separate, tested archives for the Unity project, Windows and WebGL players."""

import argparse
import hashlib
from pathlib import Path
import shutil
import subprocess
import sys
from zipfile import ZipFile, ZIP_DEFLATED

ROOT = Path(__file__).resolve().parents[1]
BUILDS = ROOT / "Builds"
OUTPUT = BUILDS / "Packages"
FONTS = ROOT / "Assets" / "_Project" / "Fonts"
OFL = [FONTS / f"{name}-OFL.txt" for name in ("alegreyasans", "ebgaramond", "marckscript")]
OFL.append(ROOT / "Assets" / "TextMesh Pro" / "Fonts" / "LiberationSans - OFL.txt")


def files_in(directory):
    for file in sorted(directory.rglob("*")):
        parts = file.relative_to(directory).parts
        if any(s.endswith("DoNotShip") or s in ("__pycache__", ".DS_Store", "Thumbs.db") for s in parts):
            continue
        if file.is_file() and not file.is_symlink():
            yield file


def archive(name, entries):
    target = OUTPUT / f"Clock-Work-{name}.zip"
    temporary = target.with_suffix(".zip.tmp")
    with ZipFile(temporary, "w", compression=ZIP_DEFLATED, compresslevel=6) as package:
        for file, relative in entries:
            package.write(file, relative)
    with ZipFile(temporary) as package:
        bad = package.testzip()
        if bad:
            raise OSError(f"Failed ZIP verification for {bad}")
        count = len(package.namelist())
    temporary.replace(target)
    digest = hashlib.sha256()
    with target.open("rb") as src:
        for block in iter(lambda: src.read(1024 * 1024), b""):
            digest.update(block)
    print(f"{target.name}  {target.stat().st_size:,} bytes, {count} verified entries")
    return f"{digest.hexdigest()}  {target.name}"


def project():
    if not (ROOT / "Assets/_Project/Scenes/Workshop.unity").is_file():
        sys.exit("Generate the Workshop scene first.")
    for folder in ("Assets", "Packages", "ProjectSettings", "Docs"):
        for file in files_in(ROOT / folder):
            if file.name in ("DriftSmokeLil.png", "DriftSmokeLil.png.meta", "Contact strokes.tga", "Contact strokes.tga.meta"):
                continue
            yield file, file.relative_to(ROOT)
    for file in sorted((ROOT / "Tools").glob("*.py")):
        yield file, file.relative_to(ROOT)
    for name in (".gitignore", "Play WebGL.cmd", "Play Mobile.cmd", "Build WebGL.cmd", "README.md", "README.en.md"):
        yield ROOT / name, name


def player(web):
    folder = BUILDS / ("WebGL" if web else "Windows")
    if web:
        script = ROOT / "Tools" / "serve_webgl.py"
        subprocess.run([sys.executable, str(script), "--check"], check=True)
        yield script, "Tools/serve_webgl.py"
        yield ROOT / "Play WebGL.cmd", "Play WebGL.cmd"
        yield ROOT / "Play Mobile.cmd", "Play Mobile.cmd"
    else:
        for name in ("Clock Work.exe", "UnityPlayer.dll", "Clock Work_Data/level0"):
            if not (folder / name).is_file():
                sys.exit(f"Build the Windows player first. Missing {name}")
    licenses = folder / "Licenses"
    licenses.mkdir(exist_ok=True)
    for file in OFL:
        shutil.copyfile(file, licenses / file.name)
    for file in files_in(folder):
        yield file, file.relative_to(ROOT if web else folder)
    yield ROOT / "Docs" / ("Play WebGL.txt" if web else "Play Windows.txt"), "Read me.txt"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--only", choices=["project", "web", "windows"])
    args = parser.parse_args()
    OUTPUT.mkdir(parents=True, exist_ok=True)
    hashes = []
    for category, title, entries in (
        ("project", "Unity", project()),
        ("web", "WebGL", player(True)),
        ("windows", "Windows-x64", player(False)),
    ):
        if not args.only or args.only == category:
            hashes.append(archive(title, entries))
    if not args.only:
        (OUTPUT / "SHA256SUMS.txt").write_text("\n".join(hashes) + "\n", encoding="ascii")


if __name__ == "__main__":
    main()
