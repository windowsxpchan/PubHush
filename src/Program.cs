using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("PubHush")]
[assembly: AssemblyProduct("PubHush")]
[assembly: AssemblyDescription("Turns off the \"Publisher is retiring\" message in Microsoft Publisher")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace PubHush
{
    public static class Program
    {
        public const int Ok = 0, Failed = 1, Unsupported = 2, InUse = 3, NeedsAdmin = 4, MessageOn = 10;

        [DllImport("kernel32.dll")]
        static extern bool AttachConsole(int processId);

        [STAThread]
        public static int Main(string[] args)
        {
            if (args.Length > 0)
            {
                if (!Console.IsOutputRedirected) AttachConsole(-1);
                return CommandLine(args);
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(FindPublisher()));
            return Ok;
        }

        static int CommandLine(string[] args)
        {
            string verb = args[0].ToLowerInvariant();
            if (verb == "--version") { Console.WriteLine("PubHush " + Application.ProductVersion); return Ok; }
            if (verb != "--patch" && verb != "--restore" && verb != "--status")
            {
                Console.WriteLine("PubHush --status | --patch | --restore  [path to MSPUB.EXE]");
                return verb == "--help" ? Ok : Failed;
            }
            string exe = args.Length > 1 ? args[1] : FindPublisher();
            if (exe == null) { Console.WriteLine("Publisher was not found. Add the path to MSPUB.EXE."); return Failed; }
            string error;
            int code = Run(verb, exe, out error);
            Console.WriteLine(error ?? (code == MessageOn ? "The retirement message is on." : "The retirement message is " + (verb == "--restore" ? "on (original file)." : "off.")));
            return code;
        }

        public static int Run(string verb, string exe, out string error)
        {
            error = null;
            try
            {
                if (verb == "--status") return Patcher.Inspect(exe).State == PatchState.Patched ? Ok : MessageOn;
                if (verb == "--patch") Patcher.Apply(exe); else Patcher.Restore(exe);
                return Ok;
            }
            catch (UnsupportedException e) { error = e.Message; return Unsupported; }
            catch (InUseException e) { error = e.Message; return InUse; }
            catch (UnauthorizedAccessException) { error = "Administrator permission is needed to change this file."; return NeedsAdmin; }
            catch (Exception e) { error = e.Message; return Failed; }
        }

        public static bool IsAdmin()
        {
            using (var id = System.Security.Principal.WindowsIdentity.GetCurrent())
                return new System.Security.Principal.WindowsPrincipal(id).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }

        /// <summary>Runs the change, asking Windows for administrator permission only if the file needs it.</summary>
        public static int RunElevatedIfNeeded(string verb, string exe, out string error)
        {
            int code = Run(verb, exe, out error);
            if (code != NeedsAdmin || IsAdmin()) return code;
            try
            {
                var info = new ProcessStartInfo(Application.ExecutablePath, verb + " \"" + exe + "\"") { Verb = "runas", UseShellExecute = true };
                using (Process p = Process.Start(info)) { p.WaitForExit(); code = p.ExitCode; }
            }
            catch (Win32Exception) { error = "Administrator permission was not given, so nothing was changed."; return NeedsAdmin; }
            if (code == Ok) error = null;
            else if (code == InUse) error = new InUseException().Message;
            else error = "The change did not work (code " + code + "). Run PubHush " + verb + " from an administrator command prompt to see why.";
            return code;
        }

        public static string FindPublisher()
        {
            var candidates = new List<string>();
            foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using (RegistryKey hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                    {
                        using (RegistryKey k = hklm.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\MSPUB.EXE"))
                            if (k != null) candidates.Add(k.GetValue(null) as string);
                        using (RegistryKey k = hklm.OpenSubKey(@"SOFTWARE\Microsoft\Office\ClickToRun\Configuration"))
                            if (k != null && k.GetValue("InstallationPath") is string)
                                candidates.Add(Path.Combine((string)k.GetValue("InstallationPath"), @"root\Office16\MSPUB.EXE"));
                    }
                }
                catch (Exception e) { if (!(e is UnauthorizedAccessException || e is IOException || e is System.Security.SecurityException)) throw; }
            }
            foreach (string c in candidates)
            {
                if (c == null) continue;
                string path = Environment.ExpandEnvironmentVariables(c.Trim().Trim('"'));
                if (File.Exists(path)) return path;
            }
            return null;
        }
    }

    public class MainForm : Form
    {
        // Accent: raspberry, hue 336
        static readonly Color Accent = Color.FromArgb(184, 20, 86), Tint = Color.FromArgb(253, 236, 243), Ink = Color.FromArgb(58, 14, 34), Soft = Color.FromArgb(118, 84, 98);
        readonly TextBox path = new TextBox();
        readonly Label status = new Label(), detail = new Label();
        readonly Button patch = new Button(), restore = new Button();

        public MainForm(string exe)
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9f);
            Text = "PubHush";
            BackColor = Color.White;
            ForeColor = Ink;
            ClientSize = new Size(500, 318);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            try { Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); } catch (ArgumentException) { }

            var header = new Panel { Bounds = new Rectangle(0, 0, 500, 78), BackColor = Tint };
            header.Controls.Add(new Label { Text = "PubHush", Font = new Font("Georgia", 18f, FontStyle.Bold), ForeColor = Ink, AutoSize = true, Location = new Point(78, 9) });
            header.Controls.Add(new Label { Text = "Turns off Publisher's \u201Cretiring\u201D message", ForeColor = Soft, AutoSize = true, Location = new Point(82, 46) });

            var logo = new PictureBox { Bounds = new Rectangle(18, 13, 52, 52), SizeMode = PictureBoxSizeMode.Zoom };
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("PubHush.logo.png"))
            using (var loaded = new Bitmap(s)) logo.Image = new Bitmap(loaded);
            header.Controls.Add(logo);

            var pathLabel = new Label { Text = "&Publisher program file", AutoSize = true, ForeColor = Soft, Location = new Point(20, 94) };
            path.SetBounds(22, 114, 368, 23);
            path.ReadOnly = true;
            path.BackColor = Color.White;
            var browse = new Button { Text = "&Browse\u2026", Bounds = new Rectangle(398, 113, 82, 26), FlatStyle = FlatStyle.System };
            browse.Click += delegate { Browse(); };

            status.SetBounds(20, 154, 460, 26);
            status.Font = new Font("Segoe UI Semibold", 12f);
            detail.SetBounds(21, 182, 459, 56);
            detail.ForeColor = Soft;

            patch.SetBounds(22, 256, 250, 40);
            patch.Text = "&Turn off the message";
            patch.FlatStyle = FlatStyle.Flat;
            patch.FlatAppearance.BorderSize = 0;
            patch.Font = new Font("Segoe UI Semibold", 10f);
            patch.EnabledChanged += delegate { PaintPatch(); };
            patch.Click += delegate { Do("--patch"); };
            restore.SetBounds(282, 256, 198, 40);
            restore.Text = "&Undo";
            restore.FlatStyle = FlatStyle.System;
            restore.Click += delegate { Do("--restore"); };

            Controls.AddRange(new Control[] { header, pathLabel, path, browse, status, detail, patch, restore });
            ResumeLayout(false);
            PerformLayout();
            path.Text = exe ?? "";
            RefreshState();
        }

        void PaintPatch()
        {
            patch.BackColor = patch.Enabled ? Accent : Color.FromArgb(244, 236, 240);
            patch.ForeColor = patch.Enabled ? Color.White : Soft;
        }

        void Show(string title, string text, bool canPatch, bool canRestore)
        {
            status.Text = title;
            detail.Text = text;
            patch.Enabled = canPatch;
            restore.Enabled = canRestore;
            PaintPatch();
        }

        void RefreshState()
        {
            if (path.Text.Length == 0) { Show("Publisher wasn\u2019t found", "Use Browse to pick MSPUB.EXE yourself.", false, false); return; }
            string error;
            int code = Program.Run("--status", path.Text, out error);
            if (code == Program.Ok)
            {
                bool backup = File.Exists(Patcher.BackupPath(path.Text));
                Show("The message is off", backup ? "Publisher will open without it. The original file is saved next to it as MSPUB.EXE.original." : "Publisher will open without it. No backup was found, so Undo isn\u2019t available.", false, backup);
            }
            else if (code == Program.MessageOn) Show("The message is on", "Close Publisher first. Your original file is backed up, and Windows may ask for administrator permission.", true, false);
            else Show("This file can\u2019t be changed", error, false, false);
        }

        void Browse()
        {
            using (var d = new OpenFileDialog { Filter = "Publisher (MSPUB.EXE)|MSPUB.EXE", Title = "Find MSPUB.EXE" })
                if (d.ShowDialog(this) == DialogResult.OK) { path.Text = d.FileName; RefreshState(); }
        }

        void Do(string verb)
        {
            string error;
            UseWaitCursor = true;
            int code = Program.RunElevatedIfNeeded(verb, path.Text, out error);
            UseWaitCursor = false;
            RefreshState();
            if (code != Program.Ok) MessageBox.Show(this, error, "PubHush", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
