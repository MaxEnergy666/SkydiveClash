using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace SkydiveClash
{
    // Run with /main:SkydiveClash.Tests. No real proxy, network or Startup
    // folder is used. Only the optional shortcut test creates a .lnk file.
    internal static class Tests
    {
        private const int Port = 17897;
        private const string Url = "http://127.0.0.1:17897";
        private const string Http = "HTTP_PROXY";
        private const string Https = "HTTPS_PROXY";
        private const string Other = "http://private.example.invalid:1234";
        private static int passed;

        private sealed class Fake : IUserSettings
        {
            internal readonly Dictionary<string, string> User = new Dictionary<string, string>();
            internal readonly Dictionary<string, string> Machine = new Dictionary<string, string>();
            internal bool Armed, FailArm, FailDisarm;
            internal int Writes;
            internal Action<string> OnRead;
            internal Action<string, string> BeforeWrite, AfterWrite;

            public string UserValue(string key)
            {
                if (OnRead != null) OnRead(key);
                return User.ContainsKey(key) ? User[key] : null;
            }
            public string MachineValue(string key)
            {
                return Machine.ContainsKey(key) ? Machine[key] : null;
            }
            public void Write(string key, string value)
            {
                Check(Armed, "writing without a recovery link");
                if (BeforeWrite != null) BeforeWrite(key, value);
                ++Writes;
                if (value == null) User.Remove(key);
                else User[key] = value;
                if (AfterWrite != null) AfterWrite(key, value);
            }
            public void ArmRecovery()
            {
                if (FailArm) throw new IOException("simulated shortcut collision");
                Armed = true;
            }
            public void DisarmRecovery()
            {
                if (FailDisarm) throw new IOException("simulated cleanup failure");
                Armed = false;
            }
        }

        private sealed class Fixture : IDisposable
        {
            internal readonly Fake Settings = new Fake();
            internal readonly List<string> Log = new List<string>();
            internal readonly string Token = Guid.NewGuid().ToString("N");
            internal readonly string Folder, Pending;
            internal readonly ProxyLease Lease;
            internal Fixture()
            {
                Folder = Path.Combine(Path.GetTempPath(), "SkydiveClash.Tests-" + Token);
                Directory.CreateDirectory(Folder);
                Pending = Path.Combine(Folder, "session.pending");
                Lease = NewLease();
            }
            internal ProxyLease NewLease()
            {
                return new ProxyLease(Settings, Folder, @"Local\SkydiveClash.Tests." + Token, Log.Add);
            }
            internal void Apply()
            {
                Lease.Apply(Token, Port, Lease.Missing(Port), () => true);
            }
            internal void Restored()
            {
                Check(!Settings.Armed && !File.Exists(Pending) && !File.Exists(Pending + ".new"),
                    "recovery artifacts remain");
            }
            public void Dispose()
            {
                File.Delete(Pending);
                File.Delete(Pending + ".new");
                foreach (var link in Directory.GetFiles(Folder, "*.lnk")) File.Delete(link);
                Directory.Delete(Folder);
            }
        }

        private static void Check(bool ok, string reason)
        {
            if (!ok) throw new Exception(reason);
        }
        private static void Throws<T>(Action action) where T : Exception
        {
            try { action(); }
            catch (T) { return; }
            throw new Exception("Expected " + typeof(T).Name);
        }
        private static void Run(string name, Action<Fixture> test)
        {
            using (var f = new Fixture()) test(f);
            ++passed;
            Console.WriteLine("PASS " + name);
        }

        private static void TestLeases()
        {
            Run("both keys, custom port and idempotent cleanup", f =>
            {
                Check(f.Lease.Missing(Port) == 3, "missing keys");
                f.Apply();
                Check(f.Settings.UserValue(Http) == Url && f.Settings.UserValue(Https) == Url,
                    "wrong endpoint");
                Check(f.Settings.Armed && File.Exists(f.Pending), "missing recovery record");
                Check(f.Lease.Restore(f.Token) && f.Lease.Restore(null), "cleanup failed");
                Check(f.Settings.User.Count == 0 && f.Settings.Writes == 4, "unexpected writes");
                f.Restored();
            });
            Run("matching user and machine proxies need no changes", f =>
            {
                f.Settings.User[Http] = Url;
                f.Settings.Machine[Https] = Url;
                f.Apply();
                Check(f.Settings.Writes == 0 && f.Settings.User.Count == 1, "wrote existing values");
                f.Restored();
            });
            foreach (string key in new[] { Http, Https })
            {
                Run("preserve existing " + key, f =>
                {
                    f.Settings.User[key] = Url;
                    Check(f.Lease.Missing(Port) == (key == Http ? 2 : 1), "wrong ownership");
                    f.Apply();
                    Check(f.Lease.Restore(f.Token), "cleanup failed");
                    Check(f.Settings.User.Count == 1 && f.Settings.User[key] == Url &&
                        f.Settings.Writes == 2, "lost an existing key");
                    f.Restored();
                });
            }
            Run("reject conflicting user and machine values without disclosing them", f =>
            {
                foreach (var target in new[] { f.Settings.User, f.Settings.Machine })
                {
                    target[Https] = Other;
                    Throws<InvalidOperationException>(() => f.Lease.Apply(f.Token, Port, 3, () => true));
                    Check(target[Https] == Other && f.Settings.Writes == 0, "overwrote another proxy");
                    target.Clear();
                }
                Check(!String.Join(" ", f.Log).Contains(Other), "logged a private value");
                f.Restored();
            });
            Run("concurrent replacement and deletion", f =>
            {
                f.Apply();
                f.Settings.User[Http] = Other;
                f.Settings.User.Remove(Https);
                Check(f.Lease.Restore(f.Token), "cleanup failed");
                Check(f.Settings.UserValue(Http) == Other && f.Settings.UserValue(Https) == null &&
                    f.Settings.Writes == 2, "overrode a user change");
                Check(!String.Join(" ", f.Log).Contains(Other), "logged a private value");
                f.Restored();
            });
            Run("same-value race after journaling, before second write", f =>
            {
                f.Settings.OnRead = key =>
                {
                    if (key == Https && File.Exists(f.Pending) && File.ReadAllText(f.Pending).EndsWith(" 3"))
                        f.Settings.User[key] = Url;
                };
                Throws<InvalidOperationException>(f.Apply);
                f.Settings.OnRead = null;
                Check(f.Lease.Restore(f.Token), "cleanup failed");
                Check(f.Settings.UserValue(Http) == null && f.Settings.UserValue(Https) == Url,
                    "claimed a concurrent value");
                f.Restored();
            });
            Run("stale guard and overlapping launch", f =>
            {
                f.Apply();
                string stale = Guid.NewGuid().ToString("N");
                Throws<InvalidOperationException>(() => f.NewLease().Apply(stale, Port, 3, () => true));
                Check(f.NewLease().Restore(stale) && f.Settings.Armed && File.Exists(f.Pending) &&
                    f.Settings.User.Count == 2, "stale guard cleared an active launch");
                Check(f.Lease.Restore(f.Token), "owner could not recover");
                f.Restored();
            });
        }

        private static void TestFailures()
        {
            Run("guard lost before second write", f =>
            {
                int checks = 0;
                Throws<InvalidOperationException>(() => f.Lease.Apply(f.Token, Port, 3, () => ++checks == 1));
                Check(f.Settings.Writes == 1 && f.NewLease().Restore(null) && f.Settings.User.Count == 0,
                    "guard failure left a key");
                f.Restored();
            });
            Run("shortcut setup failure blocks writes", f =>
            {
                f.Settings.FailArm = true;
                Throws<IOException>(f.Apply);
                Check(f.Settings.Writes == 0, "changed settings despite failure");
                f.Restored();
            });
            Run("restart after simulated interruption immediately after a write", f =>
            {
                f.Settings.AfterWrite = (key, value) => { throw new IOException("interrupted"); };
                Throws<IOException>(f.Apply);
                f.Settings.AfterWrite = null;
                Check(f.Settings.User.Count == 1 && File.Exists(f.Pending), "write not journaled");
                Check(f.NewLease().Restore(null) && f.Settings.User.Count == 0, "restart recovery failed");
                f.Restored();
            });
            Run("one cleanup failure does not prevent clearing the other key", f =>
            {
                f.Apply();
                f.Settings.BeforeWrite = (key, value) =>
                {
                    if (key == Http && value == null) throw new UnauthorizedAccessException();
                };
                Check(!f.Lease.Restore(f.Token) && File.Exists(f.Pending) && f.Settings.Armed,
                    "prematurely reported success");
                Check(f.Settings.UserValue(Https) == null && f.Settings.UserValue(Http) == Url,
                    "cleanup did not make partial progress");
                f.Settings.BeforeWrite = null;
                Check(f.NewLease().Restore(null) && f.Settings.User.Count == 0, "retry failed");
                f.Restored();
            });
            Run("retry after recovery link removal fails", f =>
            {
                f.Apply();
                f.Settings.FailDisarm = true;
                Check(!f.Lease.Restore(f.Token) && File.Exists(f.Pending), "lost recovery record");
                f.Settings.FailDisarm = false;
                Check(f.NewLease().Restore(null), "could not finish cleanup");
                f.Restored();
            });
            Run("reject malformed records without changing anything", f =>
            {
                f.Settings.User[Http] = Url;
                f.Settings.Armed = true;
                foreach (var bad in new[] { "", "x 17897 3", f.Token + " 17897", f.Token + " 0 3",
                    f.Token + " 65536 3", f.Token + " 17897 4", f.Token + " 17897 -1", f.Token + " 17897 3 extra" })
                {
                    File.WriteAllText(f.Pending, bad);
                    Check(!f.Lease.Restore(null) && File.ReadAllText(f.Pending) == bad &&
                        f.Settings.Armed && f.Settings.Writes == 0, "accepted an invalid journal");
                }
            });
        }

        private static void TestSockets(Fixture unused)
        {
            int[] owners = { 42, 87 };
            string good = "TCP\t127.0.0.1:60990  127.0.0.1:17897 ESTABLISHED 87\r\n";
            Check(WindowsHost.SocketMatch("header\r\n" + good, owners, Port, false), "missed connection");
            Check(!WindowsHost.SocketMatch(good, new[] { 42 }, Port, false), "wrong owner");
            Check(!WindowsHost.SocketMatch(good, owners, 7897, false), "wrong port");
            Check(!WindowsHost.SocketMatch(good, owners, Port, true), "expected listener");
            foreach (string bad in new[] { "TCP", good.Replace("ESTABLISHED", "SYN_SENT"),
                good.Replace("TCP", "UDP"), good.Replace("127.0.0.1:17897", "192.0.2.1:17897"),
                good.Replace(" 87", " unknown"), good.Replace(" 87", " 87 extra") })
                Check(!WindowsHost.SocketMatch(bad, owners, Port, false), "false positive");
            foreach (string ip in new[] { "127.0.0.1", "0.0.0.0", "[::]" })
            {
                string line = "TCP " + ip + ":17897 0.0.0.0:0 LISTENING 42";
                Check(WindowsHost.SocketMatch(line, owners, Port, true), "missed listener " + ip);
                Check(!WindowsHost.SocketMatch(line, owners, Port, false), "listener as client");
                Check(!WindowsHost.SocketMatch(line, new[] { 87 }, Port, true), "wrong listener owner");
            }
        }

        private static void TestShortcut(Fixture f)
        {
            // These two methods only manage links inside the supplied test folder.
            var exe = Assembly.GetExecutingAssembly().Location;
            var owner = new WindowsSettings(exe, f.Folder);
            owner.ArmRecovery();
            var links = Directory.GetFiles(f.Folder, "*.lnk");
            Check(links.Length == 1, "missing local test link");
            Throws<InvalidOperationException>(owner.ArmRecovery);
            new WindowsSettings(exe + ".other", f.Folder).DisarmRecovery();
            Check(File.Exists(links[0]), "removed a different target");
            owner.DisarmRecovery();
            Check(!File.Exists(links[0]), "link left behind");
        }

        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                TestLeases();
                TestFailures();
                Run("synthetic client and listener records", TestSockets);
                if (Array.IndexOf(args, "--skip-shortcut") < 0)
                    Run("isolated recovery shortcut and collision", TestShortcut);
                Console.WriteLine("{0} tests passed.", passed);
                return 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("FAIL " + e);
                return 1;
            }
        }
    }
}
