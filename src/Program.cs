using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using SkydiveClash;

[assembly: AssemblyTitle(Messages.Title)]
[assembly: AssemblyDescription(Messages.Description)]
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]
[assembly: AssemblyProduct("SkydiveClash")]

namespace SkydiveClash
{
    internal static class Program
    {
        private const string MutexName = @"Local\SkydiveClash.Launch.v1";
        private static readonly string State = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SkydiveClash");
        private static readonly string Journal = Path.Combine(State, "launch.log");
        private static readonly string Exe = Application.ExecutablePath;
        private static readonly ProxyLease Lease = new ProxyLease(new WindowsSettings(Exe,
            Environment.GetFolderPath(Environment.SpecialFolder.Startup)), State, MutexName + ".cleanup", Log);

        internal static void Log(string message)
        {
            try
            {
                File.AppendAllText(Journal, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") +
                    "  " + message + Environment.NewLine, Encoding.UTF8);
            }
            catch (Exception) { } // Logging must never block recovery.
        }

        private static string Signal(string token, string kind)
        {
            return MutexName + "." + token + "." + kind;
        }

        // A second, short-lived copy of this executable waits for a normal
        // completion signal, a parent exit, or a hard timeout.
        private static int Watch(string token, int pid)
        {
            Guid valid;
            if (!Guid.TryParseExact(token, "N", out valid)) return 2;
            using (var ready = EventWaitHandle.OpenExisting(Signal(token, "ready")))
            using (var done = EventWaitHandle.OpenExisting(Signal(token, "done")))
            using (var parent = Process.GetProcessById(pid))
            {
                if (!String.Equals(parent.MainModule.FileName, Exe, StringComparison.OrdinalIgnoreCase))
                    return 3;
                var clock = Stopwatch.StartNew();
                ready.Set();
                while (!done.WaitOne(100))
                    if (parent.HasExited || clock.Elapsed.TotalSeconds >= 58) break;
            }
            for (int i = 0; i < 4; ++i)
            {
                if (Lease.Restore(token)) return 0;
                Thread.Sleep(200);
            }
            return 4;
        }

        private static int Open(int port)
        {
            int missing = Lease.Missing(port);
            if (missing == 0) return WindowsHost.WaitForSkydive(Stopwatch.StartNew());

            string token = Guid.NewGuid().ToString("N");
            using (var ready = new EventWaitHandle(false, EventResetMode.ManualReset, Signal(token, "ready")))
            using (var done = new EventWaitHandle(false, EventResetMode.ManualReset, Signal(token, "done")))
            using (var me = Process.GetCurrentProcess())
            using (var watchdog = Process.Start(new ProcessStartInfo(Exe, "--watch " + token + " " + me.Id)
                { UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true }))
            {
                var timer = Stopwatch.StartNew();
                try
                {
                    if (!ready.WaitOne(4000) || watchdog.HasExited)
                        throw new InvalidOperationException(Messages.Guard);
                    if (WindowsHost.HasSky()) return -1;
                    Lease.Apply(token, port, missing,
                        delegate { return !watchdog.HasExited && timer.Elapsed.TotalSeconds < 15; });
                    return WindowsHost.WaitForSkydive(timer);
                }
                finally
                {
                    // Only the launcher holds the session mutex, so it can also remove
                    // an unused recovery link if writing the first journal entry failed.
                    bool clean = Lease.Restore(null);
                    done.Set();
                    watchdog.WaitForExit(3000);
                    if (!clean && !Lease.Restore(null))
                        throw new InvalidOperationException(Messages.Recovery);
                }
            }
        }

        private static int Notify(string text, int exitCode)
        {
            if (exitCode != 0) Log(text);
            MessageBox.Show(text, Messages.Title, MessageBoxButtons.OK,
                exitCode == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            return exitCode;
        }

        internal static int ParsePort(string[] args)
        {
            if (args.Length == 0) return 7897;
            int port;
            if (args.Length == 2 && args[0] == "--port" && int.TryParse(args[1], out port)
                && port > 0 && port <= 65535) return port;
            return 0;
        }

        [STAThread]
        public static int Main(string[] args)
        {
            bool quiet = args.Length != 0 && (args[0] == "--watch" || args[0] == "--check");
            try
            {
                int parent;
                if (args.Length == 3 && args[0] == "--watch" && int.TryParse(args[2], out parent))
                    return Watch(args[1], parent);
                if (args.Length == 1 && args[0] == "--help") return Notify(Messages.Help, 0);
                if (args.Length > 0 && args[0] == "--check")
                {
                    var rest = new string[args.Length - 1];
                    Array.Copy(args, 1, rest, 0, rest.Length);
                    int checkPort = ParsePort(rest);
                    return checkPort != 0 && WindowsHost.Ready(checkPort) ? 0 : 3;
                }

                bool recovery = args.Length == 1 && args[0] == "--recover";
                int port = ParsePort(args);
                if (!recovery && port == 0) return Notify(Messages.Help, 1);
                using (var gate = new Mutex(false, MutexName))
                {
                    bool acquired;
                    try { acquired = gate.WaitOne(0); }
                    catch (AbandonedMutexException) { acquired = true; }
                    if (!acquired) return 0;
                    try
                    {
                        Directory.CreateDirectory(State);
                        if (!Lease.Restore(null)) return Notify(Messages.Recovery, 2);
                        if (recovery) return 0;
                        if (File.Exists(Journal) && new FileInfo(Journal).Length > 256000)
                            File.WriteAllText(Journal, "");
                        Log(Messages.Start);
                        if (!WindowsHost.EnsureClash(port))
                            return Notify(String.Format(Messages.MissingClash, port), 3);

                        if (WindowsHost.HasSky())
                        {
                            Log(Messages.Already);
                            WindowsHost.Activate();
                            return 0;
                        }

                        int id = Open(port);
                        if (id == -1) return 0;
                        if (id == 0) return Notify(Messages.NoLaunch, 5);
                        if (!WindowsHost.Online(id, port)) return Notify(Messages.NoConnection, 6);
                        Log(Messages.Success);
                        return 0;
                    }
                    finally { gate.ReleaseMutex(); }
                }
            }
            catch (Exception e)
            {
                Log(e.GetType().Name + " " + e.HResult);
                if (quiet) return 7;
                return Notify(e is InvalidOperationException ? e.Message : Messages.Fail, 7);
            }
        }
    }
}
