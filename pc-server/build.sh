#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
CSC="/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
mkdir -p ../dist
"$CSC" -nologo -target:winexe -platform:x64 -optimize+ -codepage:65001 -utf8output \
  "-out:..\\dist\\PCDeck.Server.exe" \
  -r:System.dll -r:System.Core.dll -r:System.Windows.Forms.dll -r:System.Drawing.dll -r:System.Web.Extensions.dll \
  "-resource:src\\web\\index.html,PcDeck.web.index.html" \
  "-resource:src\\web\\app.css,PcDeck.web.app.css" \
  "-resource:src\\web\\app.js,PcDeck.web.app.js" \
  "-resource:src\\web\\theme.js,PcDeck.web.theme.js" \
  "src\\Program.cs" "src\\ServerConfig.cs" "src\\NetInfo.cs" "src\\DeckServer.cs" "src\\WinActions.cs" "src\\TrayUi.cs" "src\\PixelIcons.cs" "src\\WebServer.cs" "src\\QrCode.cs" "src\\Programs.cs" "src\\UpdateChecker.cs" "src\\SelfUpdater.cs" "src\\CloseDialog.cs" "src\\UpdateApkDialog.cs" "src\\WhatsNew.cs" "src\\WhatsNewDialog.cs" "src\\Themes.cs" "src\\AutoStart.cs" "src\\SettingsDialog.cs" "src\\ApkUpdates.cs" "src\\CoreAudio.cs"
echo "BUILT: ../dist/PCDeck.Server.exe"
