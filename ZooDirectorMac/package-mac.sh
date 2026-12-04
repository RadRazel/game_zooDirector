#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
rid="${1:-osx-arm64}"
case "$rid" in osx-arm64|osx-x64) ;; *) echo "Укажите osx-arm64 или osx-x64"; exit 1 ;; esac
out="$PWD/publish/$rid"
app="$out/Директор зоопарка.app"
dotnet publish ZooDirectorMac.csproj -c Release -r "$rid" --self-contained true -p:DebugType=None -p:DebugSymbols=false -o "$out/runtime"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
ditto "$out/runtime" "$app/Contents/MacOS"
cp Info.plist "$app/Contents/Info.plist"
cp ../Assets/lion.icns "$app/Contents/Resources/lion.icns"
chmod +x "$app/Contents/MacOS/ZooDirectorDesktop"
codesign --force --deep --sign - --entitlements Entitlements.plist "$app"
ditto -c -k --sequesterRsrc --keepParent "$app" "$out/ZooDirector-$rid.zip"
echo "$out/ZooDirector-$rid.zip"
