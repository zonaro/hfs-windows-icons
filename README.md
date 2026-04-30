# hfs-windows-icons

A plugin for [Rejetto HFS](https://github.com/rejetto/hfs) that extracts the native Windows icons used for files and folders and displays them in the HFS listing.

## Overview

This plugin extracts the Windows icon associated with each file or folder and injects it directly into the HFS entry.

The plugin is designed for Windows only and uses a small native C# helper to read shell icon resources and return PNG icon data.

 
## Features

- ✅ **Native Windows icon extraction** for files and folders
- ✅ **Automatic behavior** — no descriptor files required
- ✅ **Data URL rendering** — icon images are injected directly into HFS entries
- ✅ **Local cache** — reduces repeated icon extraction
 

## Windows Folder Customization - Foldrion

You can use another project of mine to customize windows folders called [Foldrion](https://zonaro.github.io/foldrion/). It allows you to set custom icons for folders, and those icons will be extracted by this plugin and shown in HFS.
