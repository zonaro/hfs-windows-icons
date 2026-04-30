# hfs-windows-icons

A plugin for [Rejetto HFS](https://github.com/rejetto/hfs) that extracts the native Windows icons used for files and folders and displays them in the HFS listing.

## Overview

This plugin extracts the Windows icon associated with each file or folder and injects it directly into the HFS entry.

The plugin is designed for Windows only and uses a small native C# helper to read shell icon resources and return PNG icon data.

## How It Works

- The backend plugin (`dist/plugin.js`) resolves the actual file or folder path for each listed entry.
- It invokes the C# helper binary (`dist/bin/IconExtractor.exe`) with a JSON request containing the path.
- The helper extracts the icon using Windows shell APIs and returns the icon as Base64 PNG.
- The plugin sets `entry.icon` to a `data:image/png;base64,...` URL so HFS renders the native Windows icon.

## Installation

1. Build the C# icon extractor:

   ```powershell
   cd icon-extractor
   dotnet publish -c Release -r win-x64 -o ..\dist\bin --self-contained false
   ```

2. Deploy the plugin with the existing script:

   ```powershell
   .\deploy.ps1
   ```

The deploy script copies the full `dist` folder into the target HFS plugin directory, including the `bin/IconExtractor.exe` helper.

## Plugin Files

- `dist/plugin.js` — backend logic to resolve file/folder paths and set the icon URL
- `dist/public/main.js` — frontend hook (kept for compatibility) 
- `icon-extractor/` — C# helper project source
- `dist/bin/IconExtractor.exe` — compiled helper binary

## Notes

- The plugin is **Windows-only** and requires the native Windows shell environment to extract icons.
- If the extractor binary is missing or an icon cannot be extracted, the entry falls back to the default HFS icon.
- The plugin caches icon results for 30 seconds to reduce repeated extraction work.

## Features

- ✅ **Native Windows icon extraction** for files and folders
- ✅ **Automatic behavior** — no descriptor files required
- ✅ **Data URL rendering** — icon images are injected directly into HFS entries
- ✅ **Local cache** — reduces repeated icon extraction

## Troubleshooting

- Ensure the `dist/bin/IconExtractor.exe` exists after building.
- Run HFS on Windows so the shell icon APIs are available.
- If icons do not appear immediately, refresh the listing after build/deploy.

## Windows Folder Customization - Foldrion

You can use another project of mine to customize windows folders called [Foldrion](https://zonaro.github.io/foldrion/). It allows you to set custom icons for folders, and those icons will be extracted by this plugin and shown in HFS.
