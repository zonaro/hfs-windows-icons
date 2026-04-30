using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace IconExtractor
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            // fulpath is curret directory by default, but if an argument is provided, use it as the path to extract the icon from.

            var fullPath = Directory.GetCurrentDirectory();
            var outputPath = "";
            if (args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]))
            {
                fullPath = args[0];
            }

            if (args.Length > 1 && !string.IsNullOrWhiteSpace(args[1]))
            {
                outputPath = args[1];
            }

            try
            {

                var base64 = GetIconAsBase64(fullPath);
                if (string.IsNullOrEmpty(base64))
                {
                    return;
                }
                if (outputPath.Length > 0)
                {

                    if (outputPath == "clipboard-image")
                    {
                        var imgBytes = Convert.FromBase64String(base64);
                        using var stream = new MemoryStream(imgBytes);
                        using var bitmap = new Bitmap(stream);
                        System.Windows.Forms.Clipboard.SetImage(bitmap);
                        return;
                    }

                    if (outputPath == "clipboard-text")
                    {
                        System.Windows.Forms.Clipboard.SetText(base64);
                        return;
                    }

                    if (Directory.Exists(outputPath))
                    {
                        var fileName = Path.GetFileNameWithoutExtension(fullPath);
                        if (string.IsNullOrWhiteSpace(fileName))
                        {
                            fileName = "icon";
                        }

                        outputPath = Path.Combine(outputPath, $"{fileName}.png");
                    }


                    // if(outputPath is txt file, save base64 string, otherwise save png icon)
                    var extension = Path.GetExtension(outputPath);
                    if (string.Equals(extension, ".txt", StringComparison.OrdinalIgnoreCase))
                    {
                        File.WriteAllText(outputPath, base64);
                    }
                    else if (!string.Equals(extension, ".png", StringComparison.OrdinalIgnoreCase))
                    {
                        extension = ".png";
                        outputPath += extension;
                    }

                    var bytes = Convert.FromBase64String(base64);
                    File.WriteAllBytes(outputPath, bytes);

                    return;
                }

                Console.WriteLine($"data:image/png;base64,{base64}");
            }
            catch
            {
                // Silently ignore errors and produce no output.
            }
        }

        static string GetIconAsBase64(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            try
            {
                var fullPath = Path.GetFullPath(path);
                if (!File.Exists(fullPath) && !Directory.Exists(fullPath))
                {
                    return string.Empty;
                }

                using var icon = GetIconForPath(fullPath);
                if (icon is null)
                {
                    return string.Empty;
                }

                using var bitmap = icon.ToBitmap();
                using var memory = new MemoryStream();
                bitmap.Save(memory, ImageFormat.Png);
                return Convert.ToBase64String(memory.ToArray());
            }
            catch
            {
                return string.Empty;
            }
        }

        static Icon? GetIconForPath(string path)
        {
            if (Directory.Exists(path))
            {
                if (TryGetCustomFolderIcon(path, out var customIcon))
                {
                    return customIcon;
                }

                return GetFolderIcon(path);
            }

            try
            {
                return Icon.ExtractAssociatedIcon(path);
            }
            catch
            {
                return null;
            }
        }

        static bool TryGetCustomFolderIcon(string folderPath, out Icon? icon)
        {
            icon = null;
            var settings = ReadDesktopIniSettings(folderPath);
            if (settings.Count == 0)
            {
                return false;
            }

            if (settings.TryGetValue("IconResource", out var resourceValue) && !string.IsNullOrWhiteSpace(resourceValue))
            {
                var (resourcePath, index) = ParseIconResource(resourceValue);
                resourcePath = ResolveRelativePath(folderPath, resourcePath);
                icon = LoadIconFromResourcePath(resourcePath, index);
                if (icon is not null)
                {
                    return true;
                }
            }

            if (settings.TryGetValue("IconFile", out var iconFileValue) && !string.IsNullOrWhiteSpace(iconFileValue))
            {
                var iconFilePath = ResolveRelativePath(folderPath, iconFileValue);
                var index = 0;
                if (settings.TryGetValue("IconIndex", out var iconIndexValue) && int.TryParse(iconIndexValue, out var parsedIndex))
                {
                    index = parsedIndex;
                }

                icon = LoadIconFromResourcePath(iconFilePath, index);
                if (icon is not null)
                {
                    return true;
                }
            }

            return false;
        }

        static Icon? GetFolderIcon(string path)
        {
            Icon? jumboIcon = null;
            Icon? extraLargeIcon = null;
            if (TryGetShellImage(path, SHIL_JUMBO, out jumboIcon) ||
                TryGetShellImage(path, SHIL_EXTRALARGE, out extraLargeIcon))
            {
                return jumboIcon ?? extraLargeIcon;
            }

            var info = new SHFILEINFO();
            const uint flags = SHGFI_ICON | SHGFI_LARGEICON;
            uint attributes = FILE_ATTRIBUTE_DIRECTORY;
            var handle = SHGetFileInfo(path, attributes, ref info, (uint)Marshal.SizeOf(info), flags);
            if (handle == IntPtr.Zero || info.hIcon == IntPtr.Zero)
            {
                return null;
            }

            var icon = Icon.FromHandle(info.hIcon);
            var clone = (Icon)icon.Clone();
            DestroyIcon(info.hIcon);
            icon.Dispose();
            return clone;
        }

        static bool TryGetShellImage(string path, int imageListSize, out Icon? icon)
        {
            icon = null;
            var fileInfo = new SHFILEINFO();
            var handle = SHGetFileInfo(path, FILE_ATTRIBUTE_DIRECTORY, ref fileInfo, (uint)Marshal.SizeOf(fileInfo), SHGFI_SYSICONINDEX);
            if (handle == IntPtr.Zero || fileInfo.iIcon < 0)
            {
                return false;
            }

            return TryGetShellImageListIcon(fileInfo.iIcon, imageListSize, out icon);
        }

        static bool TryGetShellImageListIcon(int iconIndex, int imageListSize, out Icon? icon)
        {
            icon = null;
            var iidImageList = typeof(IImageList).GUID;
            if (SHGetImageList(imageListSize, ref iidImageList, out var imageList) != 0 || imageList is null)
            {
                return false;
            }

            if (imageList.GetIcon(iconIndex, ILD_TRANSPARENT, out var hIcon) != 0 || hIcon == IntPtr.Zero)
            {
                return false;
            }

            var shellIcon = Icon.FromHandle(hIcon);
            icon = (Icon)shellIcon.Clone();
            DestroyIcon(hIcon);
            shellIcon.Dispose();
            return icon is not null;
        }

        [ComImport]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("46EB5926-582E-4017-9FDF-E8998DAA0950")]
        private interface IImageList
        {
            [PreserveSig]
            int Add(IntPtr hbmImage, IntPtr hbmMask, ref int pi);
            [PreserveSig]
            int ReplaceIcon(int i, IntPtr hicon, ref int pi);
            [PreserveSig]
            int SetOverlayImage(int iImage, int iOverlay);
            [PreserveSig]
            int Replace(int i, IntPtr hbmImage, IntPtr hbmMask);
            [PreserveSig]
            int AddMasked(IntPtr hbmImage, uint crMask, ref int pi);
            [PreserveSig]
            int Draw(ref IMAGELISTDRAWPARAMS pimldp);
            [PreserveSig]
            int Remove(int i);
            [PreserveSig]
            int GetIcon(int i, int flags, out IntPtr phicon);
            [PreserveSig]
            int GetImageInfo(int i, out IMAGEINFO pImageInfo);
            [PreserveSig]
            int Copy(int i, IntPtr hbm, IntPtr hbmMask, ref int pi);
            [PreserveSig]
            int Merge(int i1, IntPtr hbmF, IntPtr hbmMask, int dx, int dy, ref int pi);
            [PreserveSig]
            int Clone(out IImageList pkl);
            [PreserveSig]
            int GetImageRect(int i, out RECT prc);
            [PreserveSig]
            int GetIconSize(out int cx, out int cy);
            [PreserveSig]
            int SetIconSize(int cx, int cy);
            [PreserveSig]
            int GetImageCount(out int pi);
            [PreserveSig]
            int SetImageCount(int uNewCount);
            [PreserveSig]
            int SetBkColor(int clrBk, out int pclr);
            [PreserveSig]
            int GetBkColor(out int pclr);
            [PreserveSig]
            int BeginDrag(int iTrack, int dxHotspot, int dyHotspot);
            [PreserveSig]
            int EndDrag();
            [PreserveSig]
            int DragEnter(IntPtr hwndLock, int x, int y);
            [PreserveSig]
            int DragLeave(IntPtr hwndLock, int x, int y);
            [PreserveSig]
            int DragMove(int x, int y);
            [PreserveSig]
            int SetDragCursorImage(int i, int dxHotspot, int dyHotspot, int dwFlags);
            [PreserveSig]
            int DragShowDragImage(bool fShow);
            [PreserveSig]
            int GetDragImage(out IntPtr phbmp, out POINT ppt, out POINT pptHotspot, out bool pbShow);
            [PreserveSig]
            int GetItemFlags(int i, out int dwFlags);
            [PreserveSig]
            int GetOverlayImage(int iOverlay, out int piIndex);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct IMAGEINFO
        {
            public IntPtr hbmImage;
            public IntPtr hbmMask;
            public int Unused1;
            public int Unused2;
            public int rcImage_left;
            public int rcImage_top;
            public int rcImage_right;
            public int rcImage_bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct IMAGELISTDRAWPARAMS
        {
            public int cbSize;
            public IntPtr himl;
            public int i;
            public IntPtr hdcDst;
            public int xDest;
            public int yDest;
            public int cx;
            public int cy;
            public int xBitmap;
            public int yBitmap;
            public int rgbBk;
            public int rgbFg;
            public int fStyle;
            public int dwRop;
            public int fState;
            public int Frame;
            public int crEffect;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int left;
            public int top;
            public int right;
            public int bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int x;
            public int y;
        }

        static Dictionary<string, string> ReadDesktopIniSettings(string folderPath)
        {
            var settings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var iniPath = Path.Combine(folderPath, "desktop.ini");
            if (!File.Exists(iniPath))
            {
                return settings;
            }

            try
            {
                var lines = File.ReadAllLines(iniPath);
                var inShellInfo = false;
                foreach (var rawLine in lines)
                {
                    var line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith(";"))
                    {
                        continue;
                    }

                    if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal))
                    {
                        inShellInfo = string.Equals(line.Trim('[', ']'), ".ShellClassInfo", StringComparison.OrdinalIgnoreCase);
                        continue;
                    }

                    if (!inShellInfo)
                    {
                        continue;
                    }

                    var equalsIndex = line.IndexOf('=');
                    if (equalsIndex <= 0)
                    {
                        continue;
                    }

                    var key = line.Substring(0, equalsIndex).Trim();
                    var value = line.Substring(equalsIndex + 1).Trim();
                    if (key.Length == 0 || value.Length == 0)
                    {
                        continue;
                    }

                    settings[key] = value;
                }
            }
            catch
            {
                // Ignore errors reading desktop.ini and fall back to default icon.
            }

            return settings;
        }

        static (string path, int index) ParseIconResource(string iconResource)
        {
            if (string.IsNullOrWhiteSpace(iconResource))
            {
                return (string.Empty, 0);
            }

            var trimmed = iconResource.Trim();
            var lastComma = trimmed.LastIndexOf(',');
            if (lastComma > 0 && lastComma < trimmed.Length - 1)
            {
                var pathPart = trimmed.Substring(0, lastComma).Trim().Trim('"');
                var indexPart = trimmed.Substring(lastComma + 1).Trim();
                if (int.TryParse(indexPart, out var parsedIndex))
                {
                    return (pathPart, parsedIndex);
                }

                return (pathPart, 0);
            }

            return (trimmed.Trim('"'), 0);
        }

        static string ResolveRelativePath(string folderPath, string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return string.Empty;
            }

            var trimmed = filePath.Trim().Trim('"');
            if (Path.IsPathRooted(trimmed))
            {
                return trimmed;
            }

            try
            {
                return Path.GetFullPath(Path.Combine(folderPath, trimmed));
            }
            catch
            {
                return trimmed;
            }
        }

        static Icon? LoadIconFromResourcePath(string path, int iconIndex)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            try
            {
                if (File.Exists(path))
                {
                    var extension = Path.GetExtension(path);
                    if (string.Equals(extension, ".ico", StringComparison.OrdinalIgnoreCase))
                    {
                        try
                        {
                            return new Icon(path, 256, 256);
                        }
                        catch
                        {
                            return new Icon(path);
                        }
                    }

                    if (string.Equals(extension, ".dll", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(extension, ".exe", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(extension, ".icl", StringComparison.OrdinalIgnoreCase) ||
                        iconIndex != 0)
                    {
                        return ExtractIconFromFile(path, iconIndex);
                    }

                    // If the file type is unknown, attempt to load the associated icon.
                    return Icon.ExtractAssociatedIcon(path);
                }
            }
            catch
            {
                // ignored
            }

            return null;
        }

        static Icon? ExtractIconFromFile(string filePath, int iconIndex)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                return null;
            }

            try
            {
                var largeIcons = new IntPtr[1];
                var result = ExtractIconEx(filePath, iconIndex, null, largeIcons, 1);
                if (result > 0 && largeIcons[0] != IntPtr.Zero)
                {
                    var icon = Icon.FromHandle(largeIcons[0]);
                    var clone = (Icon)icon.Clone();
                    DestroyIcon(largeIcons[0]);
                    icon.Dispose();
                    return clone;
                }
            }
            catch
            {
                // ignored
            }

            return null;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        static extern uint ExtractIconEx(string lpszFile, int nIconIndex, IntPtr[]? phiconLarge, IntPtr[]? phiconSmall, uint nIcons);

        [DllImport("shell32.dll", SetLastError = true)]
        static extern int SHGetImageList(int iImageList, ref Guid riid, out IImageList ppv);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool DestroyIcon(IntPtr hIcon);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string? szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string? szTypeName;
        }

        const uint SHGFI_ICON = 0x000000100;
        const uint SHGFI_LARGEICON = 0x000000000;
        const uint SHGFI_SMALLICON = 0x000000001;
        const uint SHGFI_SYSICONINDEX = 0x000004000;
        const int SHIL_JUMBO = 0x4;
        const int SHIL_EXTRALARGE = 0x2;
        const int ILD_TRANSPARENT = 0x00000001;
        const uint FILE_ATTRIBUTE_DIRECTORY = 0x00000010;
    }
}
