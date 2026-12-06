// Extron Feature Flag Manager
//
// A tiny elevated GUI that turns the Feature Flag Control add-on on or off for
// each installed Extron app. "On" writes the reviewed Extron.Features.Factory.dll
// next to the app's Extron.Features.dll; "off" removes it.
//
// Why a tool at all: the DLL has to land with the exact name the app loads
// (Extron.Features.Factory.dll) and with no Mark-of-the-Web. A browser download
// fails on both counts. This writes the embedded bytes straight to disk, so the
// installed file is clean and correctly named every time. Re-run it after an
// Extron update wipes the folder.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Extron.FeatureFlag.Manager
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    /// <summary>One Extron app the add-on can be installed into.</summary>
    internal sealed class AppTarget
    {
        public string Display;       // shown in the UI
        public string FolderName;    // folder under ...\Extron\
        public string ProcessName;   // for "is it running" (exe name without .exe)
        public string ResourceName;  // embedded DLL resource logical name

        public string InstallDir;    // resolved folder, or null if not found
        public byte[] Payload;       // embedded Factory bytes for this app

        public const string FactoryName = "Extron.Features.Factory.dll";
        public const string MarkerName = "Extron.Features.dll";

        public string FactoryPath =>
            InstallDir == null ? null : Path.Combine(InstallDir, FactoryName);

        public bool Found => InstallDir != null;
    }

    internal enum FlagState
    {
        NotFound,   // app isn't installed on this machine
        Disabled,   // app present, no Factory DLL
        Enabled,    // Factory present, matches our bytes, not blocked
        Blocked,    // Factory present but carries Mark-of-the-Web (won't load)
        Mismatch    // Factory present but bytes differ from what we ship
    }

    internal sealed class MainForm : Form
    {
        private readonly List<AppTarget> _apps;
        private readonly Dictionary<AppTarget, CheckBox> _checks = new Dictionary<AppTarget, CheckBox>();
        private readonly Dictionary<AppTarget, Label> _states = new Dictionary<AppTarget, Label>();
        private Label _status;

        public MainForm()
        {
            _apps = LoadTargets();
            BuildUi();
            Rescan();
        }

        // ---- Targets and embedded payloads -------------------------------------

        private static List<AppTarget> LoadTargets()
        {
            var list = new List<AppTarget>
            {
                new AppTarget { Display = "Global Configurator Pro (GCP)", FolderName = "GCP",          ProcessName = "GCP",          ResourceName = "FFM.GCP.dll" },
                new AppTarget { Display = "Toolbelt",                       FolderName = "Toolbelt",     ProcessName = "Toolbelt",     ResourceName = "FFM.Toolbelt.dll" },
                new AppTarget { Display = "GUI Designer",                   FolderName = "GUI Designer", ProcessName = "GUI Designer", ResourceName = "FFM.GUIDesigner.dll" },
            };
            foreach (var a in list)
            {
                a.Payload = ReadResource(a.ResourceName);
                a.InstallDir = ResolveInstallDir(a.FolderName);
            }
            return list;
        }

        private static byte[] ReadResource(string logicalName)
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var s = asm.GetManifestResourceStream(logicalName))
            {
                if (s == null) throw new InvalidOperationException("Missing embedded resource: " + logicalName);
                using (var ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }

        // An app folder counts as "found" only when Extron.Features.dll is there,
        // because that's the file the Factory has to sit beside.
        private static string ResolveInstallDir(string folderName)
        {
            foreach (var root in new[]
            {
                Environment.GetEnvironmentVariable("ProgramFiles(x86)"),
                Environment.GetEnvironmentVariable("ProgramFiles"),
            })
            {
                if (string.IsNullOrEmpty(root)) continue;
                var dir = Path.Combine(root, "Extron", folderName);
                if (File.Exists(Path.Combine(dir, AppTarget.MarkerName))) return dir;
            }
            return null;
        }

        // ---- State ------------------------------------------------------------

        private FlagState StateOf(AppTarget a)
        {
            if (!a.Found) return FlagState.NotFound;
            if (!File.Exists(a.FactoryPath)) return FlagState.Disabled;
            if (HasMarkOfTheWeb(a.FactoryPath)) return FlagState.Blocked;
            byte[] onDisk;
            try { onDisk = File.ReadAllBytes(a.FactoryPath); }
            catch { return FlagState.Mismatch; }
            return onDisk.SequenceEqual(a.Payload) ? FlagState.Enabled : FlagState.Mismatch;
        }

        private static string Describe(FlagState s)
        {
            switch (s)
            {
                case FlagState.NotFound: return "not installed on this PC";
                case FlagState.Disabled: return "off";
                case FlagState.Enabled:  return "on";
                case FlagState.Blocked:  return "installed but BLOCKED by Windows (downloaded copy) — Apply to repair";
                case FlagState.Mismatch: return "a different build is present — Apply to replace";
                default: return "";
            }
        }

        // ---- Apply ------------------------------------------------------------

        private void OnApply(object sender, EventArgs e)
        {
            var log = new StringBuilder();
            int changed = 0, skipped = 0;

            foreach (var a in _apps)
            {
                if (!a.Found) continue;
                bool wantOn = _checks[a].Checked;
                var state = StateOf(a);

                // Already in the desired, clean state? Nothing to do.
                if (wantOn && state == FlagState.Enabled) continue;
                if (!wantOn && state == FlagState.Disabled) continue;

                if (IsRunning(a))
                {
                    log.AppendLine("• " + a.Display + ": close the app first, then Apply again.");
                    skipped++;
                    continue;
                }

                try
                {
                    if (wantOn) WriteClean(a); else RemoveFactory(a);
                    changed++;
                }
                catch (Exception ex)
                {
                    log.AppendLine("• " + a.Display + ": " + ex.Message);
                    skipped++;
                }
            }

            Rescan();

            var head = changed + " change(s) applied"
                       + (skipped > 0 ? ", " + skipped + " need attention" : "") + ".";
            _status.Text = head + (log.Length > 0 ? "\r\n" + log.ToString().TrimEnd() : "");
        }

        // Delete first, then write. Deleting drops the file's alternate data
        // streams (the Mark-of-the-Web Zone.Identifier) with it, so a previously
        // blocked, downloaded copy is fully repaired. Then confirm the bytes.
        private static void WriteClean(AppTarget a)
        {
            if (File.Exists(a.FactoryPath)) File.Delete(a.FactoryPath);
            File.WriteAllBytes(a.FactoryPath, a.Payload);
            var check = File.ReadAllBytes(a.FactoryPath);
            if (!check.SequenceEqual(a.Payload))
                throw new IOException("written file did not match the expected bytes");
        }

        private static void RemoveFactory(AppTarget a)
        {
            if (File.Exists(a.FactoryPath)) File.Delete(a.FactoryPath);
        }

        private static bool IsRunning(AppTarget a)
        {
            try { return Process.GetProcessesByName(a.ProcessName).Length > 0; }
            catch { return false; }
        }

        // ---- Mark-of-the-Web detection ----------------------------------------
        // .NET's File APIs reject a "path:stream" name, so probe the
        // Zone.Identifier alternate data stream directly with CreateFile.

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateFileW(
            string lpFileName, uint dwDesiredAccess, uint dwShareMode,
            IntPtr lpSecurityAttributes, uint dwCreationDisposition,
            uint dwFlagsAndAttributes, IntPtr hTemplateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        private const uint GENERIC_READ = 0x80000000;
        private const uint FILE_SHARE_READ = 0x1;
        private const uint OPEN_EXISTING = 3;

        private static bool HasMarkOfTheWeb(string path)
        {
            IntPtr h = CreateFileW(path + ":Zone.Identifier", GENERIC_READ, FILE_SHARE_READ,
                                   IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
            if (h == IntPtr.Zero || h == new IntPtr(-1)) return false;
            CloseHandle(h);
            return true;
        }

        // ---- UI ---------------------------------------------------------------

        private void BuildUi()
        {
            Text = "Extron Feature Flag Manager";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(560, 330);
            Font = new Font("Segoe UI", 9f);

            var intro = new Label
            {
                AutoSize = false,
                Location = new Point(16, 12),
                Size = new Size(528, 36),
                Text = "Tick an app to turn the Feature Flag Control menu on, untick to turn it off, " +
                       "then click Apply. Close the app before changing it."
            };
            Controls.Add(intro);

            int y = 60;
            foreach (var a in _apps)
            {
                var cb = new CheckBox
                {
                    Location = new Point(20, y),
                    Size = new Size(260, 22),
                    Text = a.Display
                };
                var st = new Label
                {
                    Location = new Point(288, y + 2),
                    Size = new Size(256, 34),
                    Text = ""
                };
                _checks[a] = cb;
                _states[a] = st;
                Controls.Add(cb);
                Controls.Add(st);
                y += 44;
            }

            var note = new Label
            {
                AutoSize = false,
                ForeColor = Color.DimGray,
                Location = new Point(20, y + 2),
                Size = new Size(524, 30),
                Text = "GUI Designer shows the item under a top-level Debug menu that only appears " +
                       "after a license change — sign in or out once and look again."
            };
            Controls.Add(note);

            _status = new Label
            {
                AutoSize = false,
                Location = new Point(16, y + 36),
                Size = new Size(528, 52),
                Text = ""
            };
            Controls.Add(_status);

            var apply = new Button { Text = "Apply", Location = new Point(368, 292), Size = new Size(84, 28) };
            apply.Click += OnApply;
            var close = new Button { Text = "Close", Location = new Point(460, 292), Size = new Size(84, 28) };
            close.Click += (s, e) => Close();
            Controls.Add(apply);
            Controls.Add(close);
            AcceptButton = apply;
            CancelButton = close;
        }

        private void Rescan()
        {
            foreach (var a in _apps)
            {
                var s = StateOf(a);
                _states[a].Text = Describe(s);
                var cb = _checks[a];
                cb.Enabled = a.Found;
                // Reflect reality: ticked when a Factory DLL is present in any form.
                cb.Checked = a.Found && s != FlagState.Disabled;
                _states[a].ForeColor =
                    s == FlagState.Blocked || s == FlagState.Mismatch ? Color.Firebrick :
                    s == FlagState.Enabled ? Color.ForestGreen : Color.DimGray;
            }
        }
    }
}
