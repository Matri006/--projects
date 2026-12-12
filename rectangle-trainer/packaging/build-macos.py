#!/usr/bin/env python3
"""Build a macOS .app with its own .NET runtime; no server or global runtime needed."""
from pathlib import Path
import os
import plistlib
import shutil
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / 'src/RectangleTrainer.Desktop/RectangleTrainer.Desktop.csproj'
PUBLISHED = ROOT / 'artifacts/publish-macos'
APP = ROOT / 'Геометрия.app'


def run(*args):
    print('$', ' '.join(map(str, args)), flush=True)
    subprocess.run(list(map(str, args)), cwd=ROOT, check=True)


if sys.platform != 'darwin' or os.uname().machine != 'arm64':
    raise SystemExit('This packager targets macOS Apple Silicon (arm64).')

if not (PROJECT.parent / 'obj/project.assets.json').exists():
    run('dotnet', 'restore', PROJECT, '--ignore-failed-sources', '-p:NuGetAudit=false')

run('dotnet', 'publish', PROJECT, '-c', 'Release', '--no-restore',
    '--self-contained', 'false', '-p:UseAppHost=false', '-p:UseSharedCompilation=false', '-o', PUBLISHED)

runtime_lines = subprocess.check_output(['dotnet', '--list-runtimes'], text=True).splitlines()
runtime_version, runtime_parent = None, None
for line in runtime_lines:
    if line.startswith('Microsoft.NETCore.App 10.'):
        parts = line.split(' ', 2)
        runtime_version = parts[1]
        runtime_parent = Path(parts[2].strip('[]'))
if runtime_parent is None:
    raise SystemExit('A .NET 10 runtime is required to assemble the app.')
dotnet_root = runtime_parent.parents[1]
host_versions = sorted((dotnet_root / 'host/fxr').iterdir(), key=lambda p: tuple(map(int, p.name.split('.'))))
host_version = host_versions[-1]

CONTENTS = APP / 'Contents'
MACOS = CONTENTS / 'MacOS'
RESOURCES = CONTENTS / 'Resources'
MACOS.mkdir(parents=True, exist_ok=True)
RESOURCES.mkdir(exist_ok=True)
iconset = ROOT / 'artifacts/Geometry.iconset'
run('swift', ROOT / 'packaging/make-icon.swift', iconset)
run('iconutil', '-c', 'icns', iconset, '-o', RESOURCES / 'Geometry.icns')
APP_FILES = RESOURCES / 'app'
RUNTIME = RESOURCES / 'runtime'
if APP_FILES.exists():
    shutil.rmtree(APP_FILES)
shutil.copytree(PUBLISHED, APP_FILES)
# Framework-dependent publish includes native files for every desktop OS.
# This .app only needs the universal macOS native libraries.
native_files = APP_FILES / 'runtimes'
if native_files.exists():
    for platform in native_files.iterdir():
        if platform.is_dir() and not platform.name.startswith('osx'):
            shutil.rmtree(platform)
(RUNTIME / 'host/fxr').mkdir(parents=True, exist_ok=True)
(RUNTIME / 'shared/Microsoft.NETCore.App').mkdir(parents=True, exist_ok=True)
shutil.copy2(dotnet_root / 'dotnet', RUNTIME / 'dotnet')
shutil.copytree(host_version, RUNTIME / 'host/fxr' / host_version.name, dirs_exist_ok=True)
shutil.copytree(runtime_parent / runtime_version,
                RUNTIME / 'shared/Microsoft.NETCore.App' / runtime_version, dirs_exist_ok=True)
for name in ('LICENSE.txt', 'ThirdPartyNotices.txt'):
    shutil.copy2(dotnet_root / name, RUNTIME / name)

launcher = MACOS / 'RectangleTrainer'
launcher.write_text('''#!/bin/sh
set -eu
APP_CONTENTS=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
export DOTNET_ROOT="$APP_CONTENTS/Resources/runtime"
export DOTNET_MULTILEVEL_LOOKUP=0
exec "$DOTNET_ROOT/dotnet" "$APP_CONTENTS/Resources/app/RectangleTrainer.dll" "$@"
''')
launcher.chmod(0o755)
with (CONTENTS / 'Info.plist').open('wb') as file:
    plistlib.dump({
        'CFBundleName': 'Геометрия',
        'CFBundleDisplayName': 'Геометрия',
        'CFBundleIdentifier': 'ru.rectangletrainer.geometry',
        'CFBundleExecutable': 'RectangleTrainer',
        'CFBundleIconFile': 'Geometry.icns',
        'CFBundlePackageType': 'APPL',
        'CFBundleVersion': '1.0.0',
        'CFBundleShortVersionString': '1.0.0',
        'LSMinimumSystemVersion': '14.0',
        'NSHighResolutionCapable': True,
        'NSPrincipalClass': 'NSApplication',
    }, file)

print('Ready:', APP)
