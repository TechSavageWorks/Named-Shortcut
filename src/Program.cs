using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NamedShortcut
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args.Length == 1 && args[0] == "--install") { MenuRegistration.Install(); return 0; }
            if (args.Length == 1 && args[0] == "--uninstall") { MenuRegistration.Uninstall(); return 0; }

            var files = args.Where(a => File.Exists(a) || Directory.Exists(a)).ToList();
            if (files.Count == 0)
            {
                Application.Run(new SetupForm());
                return 0;
            }

            var errors = new StringBuilder();
            foreach (var f in files)
            {
                try { Shortcuts.CreateOnDesktop(f); }
                catch (Exception ex) { errors.AppendLine($"{Path.GetFileName(f)}: {ex.Message}"); }
            }
            if (errors.Length > 0)
                MessageBox.Show("Couldn't create the shortcut:\n\n" + errors, "Named Shortcut", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return errors.Length > 0 ? 1 : 0;
        }
    }

    internal static class AppName
    {
        /// <summary>The app's display name: from the exe's own details, else a tidied-up file name.</summary>
        public static string For(string exePath)
        {
            string fileBase = Path.GetFileNameWithoutExtension(exePath);
            string desc = null, product = null;
            try
            {
                var v = FileVersionInfo.GetVersionInfo(exePath);
                desc = Clean(v.FileDescription);
                product = Clean(v.ProductName);
            }
            catch { }

            bool Usable(string s) =>
                !string.IsNullOrWhiteSpace(s) && s.Length <= 80 &&
                !s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) &&
                !Regex.IsMatch(s, @"^(application|app|program|setup|launcher|main)$", RegexOptions.IgnoreCase);

            // Prefer the description, unless it's just the file name squashed together and the product name reads better.
            if (Usable(desc) && !(LooksLikeFileName(desc, fileBase) && Usable(product) && product.Contains(' '))) return desc;
            if (Usable(product)) return product;
            if (Usable(desc)) return desc;
            return FromFileName(fileBase);
        }

        private static string Clean(string s)
        {
            if (s == null) return null;
            s = s.Replace("​", "").Trim();
            s = Regex.Replace(s, @"[®™©]", "").Trim();
            return s.Length == 0 ? null : s;
        }

        private static bool LooksLikeFileName(string s, string fileBase) =>
            !s.Contains(' ') || string.Equals(s, fileBase, StringComparison.OrdinalIgnoreCase);

        /// <summary>"Network_Toolkit_1.21.83_Portable" -> "Network Toolkit"; "EdgeIconOnlyFavorites" -> "Edge Icon Only Favorites".</summary>
        public static string FromFileName(string fileBase)
        {
            var words = Regex.Split(fileBase, @"[_\s]+|(?<=[a-z])-(?=[A-Za-z])")
                .Where(w => w.Length > 0)
                .Where(w => !Regex.IsMatch(w, @"^v?\d+([.\-]\d+)*[a-z]?$", RegexOptions.IgnoreCase))       // versions
                .Where(w => !Regex.IsMatch(w, @"^(x64|x86|win64|win32|amd64|arm64|portable|windows|win|setup|installer)$", RegexOptions.IgnoreCase))
                .ToList();
            if (words.Count == 0) return fileBase;
            var name = string.Join(" ", words);
            if (!name.Contains(' ')) name = Regex.Replace(name, @"(?<=[a-z])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", " ");
            return name.Trim();
        }
    }

    internal static class Shortcuts
    {
        private static readonly string[] AppExtensions = { ".exe" };

        public static string CreateOnDesktop(string target)
        {
            target = Path.GetFullPath(target);
            if (target.Length > 3) target = target.TrimEnd('\\');            // keep "D:\\" as is
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            bool isApp = File.Exists(target) && AppExtensions.Contains(Path.GetExtension(target).ToLowerInvariant());

            // An app with a Start menu shortcut: copy that one, so the desktop icon matches what its installer made.
            if (isApp)
            {
                var startLnk = FindStartMenuShortcut(target);
                if (startLnk != null)
                {
                    string dest = UniquePath(desktop, Path.GetFileNameWithoutExtension(startLnk), target);
                    File.Copy(startLnk, dest, true);
                    return dest;
                }
            }

            string name = isApp ? AppName.For(target) : DisplayName(target);
            name = string.Concat(name.Split(Path.GetInvalidFileNameChars())).Trim().TrimEnd('.');
            if (name.Length == 0) name = Path.GetFileNameWithoutExtension(target);
            string lnk = UniquePath(desktop, name, target);

            var link = (IShellLinkW)new ShellLink();
            link.SetPath(target);
            if (File.Exists(target)) link.SetWorkingDirectory(Path.GetDirectoryName(target));
            if (isApp) { link.SetIconLocation(target, 0); link.SetDescription(name); }   // other files keep their own type's icon
            ((IPersistFile)link).Save(lnk, true);
            Marshal.ReleaseComObject(link);
            return lnk;
        }

        /// <summary>Name for a document or folder: its own name, without the extension.</summary>
        private static string DisplayName(string path)
        {
            if (Directory.Exists(path))
            {
                var n = new DirectoryInfo(path).Name;
                return n.EndsWith(":\\") || n.Length <= 3 ? $"Drive {path.Substring(0, 1).ToUpperInvariant()}" : n;
            }
            var bare = Path.GetFileNameWithoutExtension(path);
            return string.IsNullOrWhiteSpace(bare) ? Path.GetFileName(path) : bare;
        }

        /// <summary>Desktop\name.lnk, reusing it if it already points here, otherwise "name (2).lnk" and so on.</summary>
        private static string UniquePath(string desktop, string name, string target)
        {
            string lnk = Path.Combine(desktop, name + ".lnk");
            for (int i = 2; File.Exists(lnk) && !PointsTo(lnk, target); i++)
                lnk = Path.Combine(desktop, $"{name} ({i}).lnk");
            return lnk;
        }

        private static string FindStartMenuShortcut(string exePath)
        {
            var roots = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
            };
            foreach (var root in roots.Where(Directory.Exists))
            {
                string[] links;
                try { links = Directory.GetFiles(root, "*.lnk", SearchOption.AllDirectories); } catch { continue; }
                // Skip uninstallers/help links that may also point at the same exe with arguments.
                foreach (var l in links.OrderBy(x => x.Length))
                {
                    var n = Path.GetFileNameWithoutExtension(l);
                    if (Regex.IsMatch(n, @"uninstall|readme|help|website|manual", RegexOptions.IgnoreCase)) continue;
                    if (PointsTo(l, exePath)) return l;
                }
            }
            return null;
        }

        private static bool PointsTo(string lnk, string target)
        {
            try
            {
                var link = (IShellLinkW)new ShellLink();
                ((IPersistFile)link).Load(lnk, 0);
                var sb = new StringBuilder(1024);
                link.GetPath(sb, sb.Capacity, IntPtr.Zero, 0);
                Marshal.ReleaseComObject(link);
                return sb.Length > 0 && string.Equals(Path.GetFullPath(sb.ToString()).TrimEnd('\\'), target.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLink { }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int max, IntPtr findData, int flags);
            void GetIDList(out IntPtr pidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int max);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dir, int max);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int max);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
            void GetHotkey(out short hotkey);
            void SetHotkey(short hotkey);
            void GetShowCmd(out int showCmd);
            void SetShowCmd(int showCmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int max, out int index);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, int reserved);
            void Resolve(IntPtr hwnd, int flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
        }
    }

    internal static class MenuRegistration
    {
        // Classic menu (Windows 10, and Windows 11's "Show more options"): per-user
        // registry verbs, no admin needed. "*" = every file type; "Directory" = folders.
        private static readonly string[] Keys =
        {
            @"Software\Classes\*\shell\NamedDesktopShortcut",
            @"Software\Classes\Directory\shell\NamedDesktopShortcut",
        };
        public const string MenuText = "Create desktop shortcut";

        // Windows 11 main menu: a signed sparse package (NamedShortcut.msix) that
        // registers NamedShortcutMenu.dll, with this folder as its external location.
        public const string PackageName = "TechSavageWorks.NamedShortcut";
        private static string AppDir => Path.GetDirectoryName(Application.ExecutablePath);
        private static string MsixPath => Path.Combine(AppDir, "NamedShortcut.msix");
        private static string DllPath => Path.Combine(AppDir, "NamedShortcutMenu.dll");

        public static bool IsWindows11
        {
            get
            {
                try
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                        return int.TryParse(k?.GetValue("CurrentBuildNumber") as string, out var b) && b >= 22000;
                }
                catch { return false; }
            }
        }

        public static bool CanUseMainMenu => IsWindows11 && File.Exists(MsixPath) && File.Exists(DllPath);

        public static bool ClassicInstalled
        {
            get
            {
                using (var k = Registry.CurrentUser.OpenSubKey(Keys[0] + @"\command"))
                    return k?.GetValue("") is string cmd && cmd.IndexOf(Application.ExecutablePath, StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }

        public static bool PackageInstalled
        {
            get
            {
                try
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(
                        @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages"))
                        return k != null && k.GetSubKeyNames().Any(n => n.StartsWith(PackageName + "_", StringComparison.OrdinalIgnoreCase));
                }
                catch { return false; }
            }
        }

        public static bool IsInstalled => ClassicInstalled || PackageInstalled;

        /// <summary>Adds the menu entry. Returns a short description of what was done.</summary>
        public static string Install()
        {
            if (CanUseMainMenu)
            {
                string error = null;
                try { RunPowerShell($"Add-AppxPackage -Path {Ps(MsixPath)} -ExternalLocation {Ps(AppDir)} -ForceUpdateFromAnyVersion"); }
                catch (Exception ex) { error = ex.Message; }

                if (error == null && PackageInstalled)
                {
                    // The packaged entry also shows under "Show more options", so drop the classic one.
                    RemoveClassic();
                    return "Added to the main right-click menu.";
                }
                InstallClassic();
                return "Couldn't add it to Windows 11's main menu, so it was added under \"Show more options\" instead." +
                       (error != null ? "\n\nWindows said: " + error : "");
            }

            InstallClassic();
            return IsWindows11
                ? "Added under \"Show more options\". NamedShortcut.msix and NamedShortcutMenu.dll must be beside this program for the main menu."
                : "Added to the right-click menu.";
        }

        public static void Uninstall()
        {
            RemoveClassic();
            if (PackageInstalled)
                RunPowerShell($"Get-AppxPackage -Name {Ps(PackageName)} | Remove-AppxPackage");
        }

        private static void InstallClassic()
        {
            string exe = Application.ExecutablePath;
            foreach (var key in Keys)
            {
                using (var k = Registry.CurrentUser.CreateSubKey(key))
                {
                    k.SetValue("", MenuText);
                    k.SetValue("Icon", "\"" + exe + "\",0");
                    k.SetValue("MultiSelectModel", "Player");
                }
                using (var k = Registry.CurrentUser.CreateSubKey(key + @"\command"))
                    k.SetValue("", "\"" + exe + "\" \"%1\"");
            }
            // Remove the older .exe-only entry if an earlier build added it.
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\SystemFileAssociations\.exe\shell\NamedDesktopShortcut", false);
        }

        private static void RemoveClassic()
        {
            foreach (var key in Keys) Registry.CurrentUser.DeleteSubKeyTree(key, false);
        }

        /// <summary>PowerShell single-quoted string literal.</summary>
        private static string Ps(string s) => "'" + s.Replace("'", "''") + "'";

        private static void RunPowerShell(string command)
        {
            string script = "$ErrorActionPreference='Stop'; try { " + command + " } catch { [Console]::Error.WriteLine($_.Exception.Message); exit 1 }";
            var psi = new ProcessStartInfo(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe"),
                "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " +
                Convert.ToBase64String(Encoding.Unicode.GetBytes(script)))
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
            };
            using (var p = Process.Start(psi))
            {
                var errTask = p.StandardError.ReadToEndAsync();
                p.StandardOutput.ReadToEnd();
                if (!p.WaitForExit(120000)) { try { p.Kill(); } catch { } throw new TimeoutException("Windows took too long to register the package."); }
                string err = errTask.Result.Trim();
                if (p.ExitCode != 0) throw new InvalidOperationException(err.Length > 0 ? err : "PowerShell exit code " + p.ExitCode);
            }
        }
    }

    internal sealed class SetupForm : Form
    {
        private readonly Label _status;
        private readonly Button _install, _remove;

        public SetupForm()
        {
            Text = "Named Shortcut";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            Font = new Font("Segoe UI", 9.5f);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            ClientSize = new Size(470, 240);
            AutoScaleMode = AutoScaleMode.Dpi;

            var info = new Label
            {
                Location = new Point(14, 12), Size = new Size(440, 130),
                Text = $"Adds \"{MenuRegistration.MenuText}\" to the right-click menu for every file and folder. Apps get a proper " +
                       "desktop icon: a copy of their Start menu shortcut if they have one, otherwise one named after the app " +
                       "(\"Edge Icon-Only Favorites\", not \"EdgeIconOnlyFavorites.exe - Shortcut\"). Other files and folders " +
                       "get a shortcut with just their name.\n\n" +
                       "On Windows 11 it goes in the main right-click menu.\n" +
                       "Keep this folder where it is: the menu runs the program from here."
            };
            _status = new Label { Location = new Point(14, 150), Size = new Size(440, 30), ForeColor = SystemColors.GrayText };
            _install = new Button { Text = "Add to right-click menu", Location = new Point(14, 190), Size = new Size(190, 32) };
            _remove = new Button { Text = "Remove", Location = new Point(214, 190), Size = new Size(100, 32) };
            var close = new Button { Text = "Close", Location = new Point(364, 190), Size = new Size(90, 32), DialogResult = DialogResult.Cancel };
            CancelButton = close;
            Controls.AddRange(new Control[] { info, _status, _install, _remove, close });

            _install.Click += (s, e) => Run(() => MenuRegistration.Install());
            _remove.Click += (s, e) => Run(() => { MenuRegistration.Uninstall(); return null; });
            Load += (s, e) => UpdateStatus();
        }

        private void Run(Func<string> action)
        {
            _install.Enabled = _remove.Enabled = false;
            UseWaitCursor = true;
            _status.Text = "Working...";
            Application.DoEvents();
            string message = null;
            try { message = action(); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            finally { UseWaitCursor = false; _install.Enabled = true; }
            UpdateStatus();
            if (message != null && message.Contains("\n"))
                MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            else if (message != null) _status.Text = message;
        }

        private void UpdateStatus()
        {
            bool on = MenuRegistration.IsInstalled;
            _status.Text = MenuRegistration.PackageInstalled ? "In the main right-click menu. Right-click any file or folder."
                         : on ? "In the right-click menu" + (MenuRegistration.IsWindows11 ? " (under \"Show more options\")." : ".")
                         : "Not in the right-click menu yet.";
            _remove.Enabled = on;
        }
    }
}
