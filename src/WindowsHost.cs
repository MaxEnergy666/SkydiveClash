using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace SkydiveClash
{
    [ComImport, Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IApplicationActivationManager
    {
        [PreserveSig]
        int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string appId,
            [MarshalAs(UnmanagedType.LPWStr)] string arguments, uint options, out uint processId);
    }

    internal sealed class WindowsSettings : IUserSettings
    {
        private readonly string exe;
        private readonly string link;
        private const string Label = "SkydiveClash - restore temporary proxy settings";
        internal WindowsSettings(string exe, string startup)
        {
            this.exe = exe;
            link = Path.Combine(startup, Label + ".lnk");
        }

        public string UserValue(string name)
        {
            using (var key = Registry.CurrentUser.OpenSubKey("Environment"))
            {
                var value = key == null ? null : key.GetValue(name, null,
                    RegistryValueOptions.DoNotExpandEnvironmentNames);
                return value == null ? null : (value as string ?? "non-string");
            }
        }

        public string MachineValue(string name)
        {
            return Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.Machine);
        }

        public void Write(string name, string value)
        {
            Environment.SetEnvironmentVariable(name, value, EnvironmentVariableTarget.User);
        }

        // Create the link on this PC. No shortcut with the developer's path is shipped.
        private bool RecoveryLink(bool create)
        {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            try
            {
                dynamic shortcut = shell.CreateShortcut(link);
                try
                {
                    if (create)
                    {
                        shortcut.TargetPath = exe;
                        shortcut.WorkingDirectory = Path.GetDirectoryName(exe);
                        shortcut.Arguments = "--recover";
                        shortcut.Description = Label;
                        shortcut.Save();
                    }
                    return String.Equals((string)shortcut.TargetPath, exe, StringComparison.OrdinalIgnoreCase)
                        && (string)shortcut.Arguments == "--recover"
                        && (string)shortcut.Description == Label;
                }
                finally { Marshal.FinalReleaseComObject(shortcut); }
            }
            finally { Marshal.FinalReleaseComObject(shell); }
        }

        public void ArmRecovery()
        {
            if (File.Exists(link))
                throw new InvalidOperationException(Messages.Duplicate);
            RecoveryLink(true);
            if (!File.Exists(link) || !RecoveryLink(false))
                throw new InvalidOperationException(Messages.NoRecovery);
        }

        public void DisarmRecovery()
        {
            if (File.Exists(link) && RecoveryLink(false)) File.Delete(link);
        }
    }

    internal static class WindowsHost
    {
        private const string AppId = "OpenAI.Codex_2p2nqsd0c76g0!Skydive";
        private static readonly int Session = Process.GetCurrentProcess().SessionId;

        internal static int[] Ids(string name, bool currentSession = true)
        {
            var result = new System.Collections.Generic.List<int>();
            foreach (var p in Process.GetProcessesByName(name))
            using (p)
            {
                try { if (!currentSession || p.SessionId == Session) result.Add(p.Id); }
                catch (InvalidOperationException) { } // Exited during enumeration.
            }
            return result.ToArray();
        }

        internal static bool HasSky() { return Ids("Skydive").Length != 0; }

        private static string Tcp()
        {
            var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "netstat.exe"), "-ano -p tcp")
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true
            };
            using (var child = Process.Start(psi))
            {
                string report = child.StandardOutput.ReadToEnd();
                child.WaitForExit();
                return report;
            }
        }

        internal static bool SocketMatch(string report, int[] owners, int port, bool listener)
        {
            string endpoint = "127.0.0.1:" + port;
            foreach (string line in report.Split('\n'))
            {
                string[] fields = line.Split(new[] { ' ', '\t', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                int pid;
                if (fields.Length != 5 || fields[0] != "TCP" ||
                    !int.TryParse(fields[4], out pid) || !owners.Contains(pid)) continue;

                if (listener && fields[3] == "LISTENING" &&
                    (fields[1] == endpoint || fields[1] == "0.0.0.0:" + port || fields[1] == "[::]:" + port))
                    return true;
                if (!listener && fields[3] == "ESTABLISHED" && fields[2] == endpoint) return true;
            }
            return false;
        }

        internal static bool Ready(int port)
        {
            try
            {
                int[] cores = Ids("verge-mihomo", false);
                if (cores.Length == 0 || !SocketMatch(Tcp(), cores, port, true)) return false;
                using (var client = new TcpClient())
                {
                    var result = client.BeginConnect("127.0.0.1", port, null, null);
                    using (var ev = result.AsyncWaitHandle) if (!ev.WaitOne(800)) return false;
                    client.EndConnect(result);
                    client.ReceiveTimeout = 1000;
                    client.SendTimeout = 1000;
                    var stream = client.GetStream();
                    // A local HTTP error is sufficient to distinguish a mixed port from SOCKS-only.
                    var probe = Encoding.ASCII.GetBytes("OPTIONS * HTTP/1.1\r\nHost: localhost\r\nMax-Forwards: 0\r\nConnection: close\r\n\r\n");
                    stream.Write(probe, 0, probe.Length);
                    foreach (char c in "HTTP/") if (stream.ReadByte() != c) return false;
                    return true;
                }
            }
            catch (Exception) { return false; }
        }

        internal static bool EnsureClash(int port)
        {
            if (Ready(port)) return true;
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                @"Clash Verge\clash-verge.exe");
            if (Ids("clash-verge").Length == 0 && File.Exists(path))
            {
                Program.Log(Messages.StartClash);
                using (Process.Start(new ProcessStartInfo(path)
                    { UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden })) { }
            }
            var clock = Stopwatch.StartNew();
            while (clock.Elapsed.TotalSeconds < 24)
            {
                Thread.Sleep(650);
                if (Ready(port)) return true;
            }
            return false;
        }

        internal static void Activate()
        {
            var obj = Activator.CreateInstance(Type.GetTypeFromCLSID(
                new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")));
            try
            {
                uint pid;
                int hr = ((IApplicationActivationManager)obj).ActivateApplication(AppId, null, 0, out pid);
                if (hr < 0) Marshal.ThrowExceptionForHR(hr);
                Program.Log(Messages.Activate);
            }
            finally { Marshal.ReleaseComObject(obj); }
        }

        internal static int WaitForSkydive(Stopwatch clock)
        {
            bool cold = Ids("ChatGPT").Length == 0;
            Activate();
            bool retried = false;
            while (clock.Elapsed.TotalSeconds < (cold ? 44 : 23))
            {
                int[] ids = Ids("Skydive");
                if (ids.Length == 1)
                {
                    // Ignore a short-lived activation stub.
                    Thread.Sleep(210);
                    if (Ids("Skydive").Contains(ids[0])) return ids[0];
                }
                if (!retried && cold && clock.Elapsed.TotalSeconds > 14 && Ids("ChatGPT").Length != 0)
                {
                    retried = true;
                    Activate();
                }
                Thread.Sleep(110);
            }
            return 0;
        }

        internal static bool Online(int id, int port)
        {
            var sw = Stopwatch.StartNew();
            while (sw.Elapsed.TotalSeconds < 14)
            {
                if (!Ids("Skydive").Contains(id)) break;
                if (SocketMatch(Tcp(), new[] { id }, port, false)) return true;
                Thread.Sleep(300);
            }
            return false;
        }
    }
}
