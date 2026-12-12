#!/usr/bin/env python3
"""Build a macOS .app with its own .NET runtime; no server or global runtime needed."""
from pathlib import Path
import os
import plistlib
import shutil
import struct
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / 'src/VectorEditor.Desktop/VectorEditor.Desktop.csproj'
PUBLISHED = ROOT / 'artifacts/publish-macos'
APP = ROOT / 'Векторный редактор.app'


def run(*args):
    print('$', ' '.join(map(str, args)), flush=True)
    subprocess.run(list(map(str, args)), cwd=ROOT, check=True)


if sys.platform != 'darwin' or os.uname().machine != 'arm64':
    raise SystemExit('This packager targets macOS Apple Silicon (arm64).')

run('dotnet', 'restore', PROJECT, '--ignore-failed-sources', '-p:NuGetAudit=false', '-m:1', '-nr:false')

run('dotnet', 'publish', PROJECT, '-c', 'Release', '--no-restore',
    '--self-contained', 'false', '-m:1', '-nr:false',
    '-p:AppHostRelativeDotNet=../Resources/runtime', '-p:UseSharedCompilation=false', '-o', PUBLISHED)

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

STAGED = ROOT / 'artifacts' / APP.name
if STAGED.exists():
    shutil.rmtree(STAGED)

CONTENTS = STAGED / 'Contents'
MACOS = CONTENTS / 'MacOS'
RESOURCES = CONTENTS / 'Resources'
shutil.copytree(PUBLISHED, MACOS)
RESOURCES.mkdir()
iconset = ROOT / 'artifacts/VectorEditor.iconset'
run('swift', ROOT / 'packaging/make-icon.swift', iconset)
icon_types = {
    'icp4': '16x16', 'icp5': '32x32', 'ic07': '128x128', 'ic08': '256x256',
    'ic09': '512x512', 'ic10': '512x512@2x', 'ic11': '16x16@2x',
    'ic12': '32x32@2x', 'ic13': '128x128@2x', 'ic14': '256x256@2x',
}
icon_chunks = bytearray()
for icon_type, size in icon_types.items():
    png = (iconset / f'icon_{size}.png').read_bytes()
    icon_chunks.extend(struct.pack('>4sI', icon_type.encode('ascii'), len(png) + 8))
    icon_chunks.extend(png)
(RESOURCES / 'VectorEditor.icns').write_bytes(struct.pack('>4sI', b'icns', len(icon_chunks) + 8) + icon_chunks)
RUNTIME = RESOURCES / 'runtime'
# Framework-dependent publish includes native files for every desktop OS.
# This .app only needs the universal macOS native libraries.
native_files = MACOS / 'runtimes'
if native_files.exists():
    for platform in native_files.iterdir():
        if platform.is_dir() and not platform.name.startswith('osx'):
            shutil.rmtree(platform)
(RUNTIME / 'host/fxr').mkdir(parents=True, exist_ok=True)
(RUNTIME / 'shared/Microsoft.NETCore.App').mkdir(parents=True, exist_ok=True)
shutil.copytree(host_version, RUNTIME / 'host/fxr' / host_version.name, dirs_exist_ok=True)
shutil.copytree(runtime_parent / runtime_version,
                RUNTIME / 'shared/Microsoft.NETCore.App' / runtime_version, dirs_exist_ok=True)
for name in ('LICENSE.txt', 'ThirdPartyNotices.txt'):
    shutil.copy2(dotnet_root / name, RUNTIME / name)

with (CONTENTS / 'Info.plist').open('wb') as file:
    plistlib.dump({
        'CFBundleName': 'Векторный редактор',
        'CFBundleDisplayName': 'Векторный редактор',
        'CFBundleIdentifier': 'local.vectoreditor.desktop',
        'CFBundleExecutable': 'VectorEditor',
        'CFBundleIconFile': 'VectorEditor.icns',
        'CFBundlePackageType': 'APPL',
        'CFBundleVersion': '1.0.0',
        'CFBundleShortVersionString': '1.0.0',
        'LSMinimumSystemVersion': '14.0',
        'NSHighResolutionCapable': True,
        'NSPrincipalClass': 'NSApplication',
    }, file)

if APP.exists():
    shutil.rmtree(APP)
STAGED.rename(APP)
print('Ready:', APP)
