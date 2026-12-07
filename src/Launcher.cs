// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Ecstasy (https://github.com/xfhrv)

using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace TouchpadTunerLauncher
{
    internal static class Program
    {
        private const string MutexName = @"Local\TouchpadTunerApp";
        private const string ShowEventName = @"Local\TouchpadTunerShowWindow";
        private const string ShowFlagFile = "TouchpadTuner.show";

        private static string AppDirectory
        {
            get { return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location); }
        }

        [STAThread]
        private static void Main(string[] args)
        {
            try
            {
                string dir = AppDirectory;
                string script = Path.Combine(dir, "TouchpadTuner.ps1");
                if (!File.Exists(script))
                {
                    MessageBox.Show(
                        "找不到 TouchpadTuner.ps1。\n请把 TouchpadTuner.exe 与 TouchpadTuner.ps1、TouchpadTuner.Helper.dll、app.ico 放在同一个文件夹中。",
                        "触摸板调速器", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string powershell = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.System),
                    @"WindowsPowerShell\v1.0\powershell.exe");
                if (!File.Exists(powershell))
                {
                    MessageBox.Show(
                        "找不到 Windows PowerShell，无法启动程序。",
                        "触摸板调速器", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                string arguments = "-NoProfile -NonInteractive -Sta -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + script + "\"";
                if (args != null && args.Length > 0)
                {
                    arguments += " " + string.Join(" ", args);
                }

                // Already running? Just ask the existing instance to show its window.
                if (IsInstanceRunning())
                {
                    RequestShowWindow();
                    return;
                }

                // Start with administrator rights when possible: only an elevated
                // process can synthesize mouse input for administrator programs
                // (UIPI blocks injected input from a normal process).
                if (TryStartElevated(powershell, arguments, dir))
                {
                    return;
                }

                // User declined the UAC prompt or elevation failed: start normally.
                StartNormal(powershell, arguments, dir);
            }
            catch (Exception ex)
            {
                MessageBox.Show("启动失败：" + ex.Message, "触摸板调速器",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static bool IsInstanceRunning()
        {
            try
            {
                using (Mutex.OpenExisting(MutexName))
                {
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void RequestShowWindow()
        {
            try
            {
                using (EventWaitHandle ev = EventWaitHandle.OpenExisting(ShowEventName))
                {
                    ev.Set();
                }
            }
            catch
            {
                // fall through to the flag-file fallback
            }
            try
            {
                File.WriteAllText(Path.Combine(Path.GetTempPath(), ShowFlagFile), DateTime.Now.ToString("o"));
            }
            catch
            {
            }
        }

        private static bool TryStartElevated(string powershell, string arguments, string dir)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = powershell;
                psi.Arguments = arguments;
                psi.WorkingDirectory = dir;
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void StartNormal(string powershell, string arguments, string dir)
        {
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = powershell;
            psi.Arguments = arguments;
            psi.WorkingDirectory = dir;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            Process.Start(psi);
        }
    }
}
