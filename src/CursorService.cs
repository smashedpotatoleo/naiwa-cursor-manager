using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace NaiwaCursorManager
{
    public static class CursorService
    {
        public const string SchemeName = "NaiwaCursors";
        public const int MinLevel = 1;
        public const int MaxLevel = 15;

        private const uint SPI_SETCURSORS = 0x0057;
        private const uint SPI_SETCURSORSIZE = 0x2029;
        private const uint SPIF_UPDATEINIFILE = 0x01;
        private const uint SPIF_SENDCHANGE = 0x02;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        public static readonly KeyValuePair<string, string>[] CursorRoles = new[]
        {
            new KeyValuePair<string, string>("Arrow", "normal_select.cur"),
            new KeyValuePair<string, string>("Help", "help_select.cur"),
            new KeyValuePair<string, string>("AppStarting", "working_in_background.cur"),
            new KeyValuePair<string, string>("Wait", "busy.cur"),
            new KeyValuePair<string, string>("Crosshair", "precision_select.cur"),
            new KeyValuePair<string, string>("IBeam", "text_select.cur"),
            new KeyValuePair<string, string>("NWPen", "handwriting.cur"),
            new KeyValuePair<string, string>("No", "unavailable.cur"),
            new KeyValuePair<string, string>("SizeNS", "vertical_resize.cur"),
            new KeyValuePair<string, string>("SizeWE", "horizontal_resize.cur"),
            new KeyValuePair<string, string>("SizeNWSE", "diagonal_resize_nwse.cur"),
            new KeyValuePair<string, string>("SizeNESW", "diagonal_resize_nesw.cur"),
            new KeyValuePair<string, string>("SizeAll", "move.cur"),
            new KeyValuePair<string, string>("UpArrow", "alternate_select.cur"),
            new KeyValuePair<string, string>("Hand", "link_select.cur"),
            new KeyValuePair<string, string>("Pin", "location_select.cur"),
            new KeyValuePair<string, string>("Person", "person_select.cur")
        };

        public static string InstallDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    @"Microsoft\Windows\Cursors\NaiwaCursors"
                );
            }
        }

        public static int LevelToPixels(int level)
        {
            if (level < MinLevel) level = MinLevel;
            if (level > MaxLevel) level = MaxLevel;
            return 32 + (level - 1) * 16;
        }

        public static int PixelsToLevel(int pixels)
        {
            if (pixels <= 32) return MinLevel;
            int level = (int)Math.Round((pixels - 32) / 16.0) + 1;
            if (level < MinLevel) level = MinLevel;
            if (level > MaxLevel) level = MaxLevel;
            return level;
        }

        private const string AppSettingsKeyPath = @"Software\NaiwaCursorManager";

        public static bool GetCloseToTraySetting()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AppSettingsKeyPath, false))
            {
                if (key == null) return true;
                object val = key.GetValue("CloseToTray");
                if (val is int) return ((int)val) != 0;
                return true;
            }
        }

        public static void SetCloseToTraySetting(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(AppSettingsKeyPath))
            {
                if (key != null)
                {
                    key.SetValue("CloseToTray", enabled ? 1 : 0, RegistryValueKind.DWord);
                }
            }
        }

        public static bool IsNaiwaEnabled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", false))
            {
                if (key == null) return false;
                object val = key.GetValue(string.Empty);
                return val != null && string.Equals(val.ToString(), SchemeName, StringComparison.OrdinalIgnoreCase);
            }
        }

        public static int GetCursorSizePixels()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", false))
            {
                if (key != null)
                {
                    object val = key.GetValue("CursorBaseSize");
                    if (val is int)
                    {
                        int px = (int)val;
                        if (px >= 32 && px <= 256) return px;
                    }
                }
            }
            return 32;
        }

        public static void SetCursorSizeLevel(int level)
        {
            int pixels = LevelToPixels(level);
            SetCursorSizePixels(pixels);
        }

        public static void SetCursorSizePixels(int pixels)
        {
            if (pixels < 32) pixels = 32;
            if (pixels > 256) pixels = 256;
            int level = PixelsToLevel(pixels);

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))
            {
                if (key != null)
                {
                    key.SetValue("CursorBaseSize", pixels, RegistryValueKind.DWord);
                }
            }

            using (RegistryKey accKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Accessibility"))
            {
                if (accKey != null)
                {
                    accKey.SetValue("CursorSize", level, RegistryValueKind.DWord);
                }
            }

            SystemParametersInfo(SPI_SETCURSORSIZE, 0, (IntPtr)pixels, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
        }

        public static bool EnsureCursorFilesAvailable(out string statusInfo)
        {
            string targetDir = InstallDir;
            if (HasAllCursorFiles(targetDir))
            {
                statusInfo = targetDir;
                return true;
            }

            Directory.CreateDirectory(targetDir);

            // 1. Try embedded resources inside this .exe (all-in-one standalone mode)
            if (TryExtractEmbeddedCursors(targetDir))
            {
                statusInfo = targetDir;
                return true;
            }

            // 2. Try local folders next to the executable
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates = new[]
            {
                exeDir,
                Path.Combine(exeDir, "cursors"),
                Path.Combine(exeDir, "naiwa-cursor")
            };

            foreach (string dir in candidates)
            {
                if (HasAllCursorFiles(dir))
                {
                    CopyCursorFiles(dir, targetDir);
                    statusInfo = targetDir;
                    return true;
                }
            }

            statusInfo = "未找到奶蛙光标素材文件 (.cur)。请点击“下载素材”或将 17 个 .cur 文件放入程序同目录的 cursors 文件夹。";
            return false;
        }

        public static void DownloadCursorAssetsFromGitHub()
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
            string targetDir = InstallDir;
            Directory.CreateDirectory(targetDir);

            using (var client = new WebClient())
            {
                client.Headers.Add("User-Agent", "NaiwaCursorManager");
                foreach (var role in CursorRoles)
                {
                    string fileName = role.Value;
                    string url = "https://raw.githubusercontent.com/65636/naiwa-cursor/main/" + fileName;
                    string dest = Path.Combine(targetDir, fileName);
                    client.DownloadFile(url, dest);
                }
            }
        }

        public static void EnableNaiwaCursors()
        {
            string info;
            if (!EnsureCursorFilesAvailable(out info))
            {
                throw new FileNotFoundException(info);
            }

            int currentPx = GetCursorSizePixels();
            string targetDir = InstallDir;

            using (RegistryKey cursorKey = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))
            {
                if (cursorKey == null) throw new InvalidOperationException("无法打开当前用户的鼠标指针注册表项。");
                cursorKey.SetValue(string.Empty, SchemeName, RegistryValueKind.String);
                cursorKey.SetValue("Scheme Source", 1, RegistryValueKind.DWord);
                cursorKey.SetValue("CursorBaseSize", currentPx, RegistryValueKind.DWord);

                var schemePaths = new List<string>();
                foreach (var role in CursorRoles)
                {
                    string fullPath = Path.Combine(targetDir, role.Value);
                    cursorKey.SetValue(role.Key, fullPath, RegistryValueKind.String);
                    schemePaths.Add(fullPath);
                }

                using (RegistryKey schemeKey = cursorKey.CreateSubKey("Schemes"))
                {
                    if (schemeKey != null)
                    {
                        schemeKey.SetValue(SchemeName, string.Join(",", schemePaths.ToArray()), RegistryValueKind.String);
                    }
                }
            }

            SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_SENDCHANGE);
            SystemParametersInfo(SPI_SETCURSORSIZE, 0, (IntPtr)currentPx, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
        }

        public static void RestoreDefaultCursors()
        {
            int currentPx = GetCursorSizePixels();
            string schemeString = null;

            using (RegistryKey hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (RegistryKey systemSchemes = hklm.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Control Panel\Cursors\Schemes", false))
            {
                if (systemSchemes != null)
                {
                    object val = systemSchemes.GetValue("Windows Aero");
                    if (val != null) schemeString = val.ToString();
                }
            }

            string[] paths;
            if (!string.IsNullOrWhiteSpace(schemeString))
            {
                paths = schemeString.Split(',');
            }
            else
            {
                // Fallback to standard Windows Aero system cursor paths
                paths = new[]
                {
                    @"%SystemRoot%\cursors\aero_arrow.cur",
                    @"%SystemRoot%\cursors\aero_helpsel.cur",
                    @"%SystemRoot%\cursors\aero_working.ani",
                    @"%SystemRoot%\cursors\aero_busy.ani",
                    "",
                    "",
                    @"%SystemRoot%\cursors\aero_pen.cur",
                    @"%SystemRoot%\cursors\aero_unavail.cur",
                    @"%SystemRoot%\cursors\aero_ns.cur",
                    @"%SystemRoot%\cursors\aero_ew.cur",
                    @"%SystemRoot%\cursors\aero_nwse.cur",
                    @"%SystemRoot%\cursors\aero_nesw.cur",
                    @"%SystemRoot%\cursors\aero_move.cur",
                    @"%SystemRoot%\cursors\aero_up.cur",
                    @"%SystemRoot%\cursors\aero_link.cur",
                    @"%SystemRoot%\cursors\aero_pin.cur",
                    @"%SystemRoot%\cursors\aero_person.cur"
                };
            }

            if (paths.Length < CursorRoles.Length)
            {
                throw new InvalidOperationException("Windows 默认指针方案数据不完整。");
            }

            using (RegistryKey cursorKey = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))
            {
                if (cursorKey == null) throw new InvalidOperationException("无法打开当前用户的鼠标指针注册表项。");
                cursorKey.SetValue(string.Empty, "Windows Aero", RegistryValueKind.String);
                for (int i = 0; i < CursorRoles.Length; i++)
                {
                    cursorKey.SetValue(CursorRoles[i].Key, paths[i], RegistryValueKind.String);
                }
                cursorKey.SetValue("Scheme Source", 2, RegistryValueKind.DWord);
                cursorKey.SetValue("CursorBaseSize", currentPx, RegistryValueKind.DWord);
            }

            SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_SENDCHANGE);
            SystemParametersInfo(SPI_SETCURSORSIZE, 0, (IntPtr)currentPx, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
        }

        private static bool HasAllCursorFiles(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return false;
            foreach (var role in CursorRoles)
            {
                if (!File.Exists(Path.Combine(dir, role.Value))) return false;
            }
            return true;
        }

        private static void CopyCursorFiles(string sourceDir, string targetDir)
        {
            foreach (var role in CursorRoles)
            {
                File.Copy(
                    Path.Combine(sourceDir, role.Value),
                    Path.Combine(targetDir, role.Value),
                    true
                );
            }
        }

        private static bool TryExtractEmbeddedCursors(string targetDir)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            string[] names = asm.GetManifestResourceNames();
            if (names == null || names.Length == 0) return false;

            int extracted = 0;
            foreach (var role in CursorRoles)
            {
                string match = null;
                foreach (string resName in names)
                {
                    if (resName.Equals(role.Value, StringComparison.OrdinalIgnoreCase) ||
                        resName.EndsWith("." + role.Value, StringComparison.OrdinalIgnoreCase))
                    {
                        match = resName;
                        break;
                    }
                }
                if (match == null) return false;

                using (Stream src = asm.GetManifestResourceStream(match))
                {
                    if (src == null) return false;
                    using (FileStream dst = File.Create(Path.Combine(targetDir, role.Value)))
                    {
                        src.CopyTo(dst);
                    }
                }
                extracted++;
            }
            return extracted == CursorRoles.Length;
        }
    }
}
