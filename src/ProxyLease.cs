using System;
using System.IO;
using System.Text;
using System.Threading;

namespace SkydiveClash
{
    internal interface IUserSettings
    {
        string UserValue(string name);
        string MachineValue(string name);
        void Write(string name, string value);
        void ArmRecovery();
        void DisarmRecovery();
    }

    // Journal only the port and the keys we needed. Existing proxy values never go to disk.
    internal sealed class ProxyLease
    {
        internal static readonly string[] Keys = { "HTTP_PROXY", "HTTPS_PROXY" };
        private readonly IUserSettings settings;
        private readonly string pending;
        private readonly string mutex;
        private readonly Action<string> log;

        internal ProxyLease(IUserSettings settings, string state, string mutex, Action<string> log)
        {
            this.settings = settings;
            pending = Path.Combine(state, "session.pending");
            this.mutex = mutex;
            this.log = log;
        }

        internal static string Endpoint(int port)
        {
            return "http://127.0.0.1:" + port;
        }

        internal int Missing(int port)
        {
            int missing = 0;
            for (int i = 0; i < Keys.Length; ++i)
            {
                var user = settings.UserValue(Keys[i]);
                var machine = settings.MachineValue(Keys[i]);
                if ((user != null && user != Endpoint(port)) ||
                    (machine != null && machine != Endpoint(port)))
                    throw new InvalidOperationException(
                        Keys[i] + Messages.Existing);
                if (user == null && machine == null) missing |= 1 << i;
            }
            return missing;
        }

        private void Save(string token, int port, int mask)
        {
            string temp = pending + ".new";
            byte[] data = Encoding.ASCII.GetBytes(token + " " + port + " " + mask);
            using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                file.Write(data, 0, data.Length);
                file.Flush(true);
            }
            if (File.Exists(pending)) File.Replace(temp, pending, null);
            else File.Move(temp, pending);
        }

        internal void Apply(string token, int port, int expected, Func<bool> guardReady)
        {
            if (expected == 0) return;
            if (File.Exists(pending) || Missing(port) != expected)
                throw new InvalidOperationException(Messages.Changed);

            settings.ArmRecovery();
            int owned = 0;
            for (int i = 0; i < Keys.Length; ++i)
            {
                int bit = 1 << i;
                if ((expected & bit) == 0) continue;
                if (!guardReady() || settings.UserValue(Keys[i]) != null ||
                    settings.MachineValue(Keys[i]) != null)
                    throw new InvalidOperationException(Messages.Interrupted);

                // Persist each key immediately before writing it, so a failed second
                // write cannot leave the first key without recovery information.
                Save(token, port, owned | bit);
                if (settings.UserValue(Keys[i]) != null || settings.MachineValue(Keys[i]) != null)
                {
                    Save(token, port, owned);
                    throw new InvalidOperationException(Messages.Concurrent);
                }
                settings.Write(Keys[i], Endpoint(port));
                owned |= bit;
            }
            if (!guardReady() || Missing(port) != 0)
                throw new InvalidOperationException(Messages.Unverified);
            log(String.Format(Messages.Applied, port));
        }

        // A stale watchdog must never clean up a later launch.
        internal bool Restore(string expectedToken)
        {
            using (var gate = new Mutex(false, mutex))
            {
                bool acquired;
                try { acquired = gate.WaitOne(5000); }
                catch (AbandonedMutexException) { acquired = true; }
                if (!acquired) return false;
                try
                {
                    if (!File.Exists(pending))
                    {
                        if (expectedToken == null) settings.DisarmRecovery();
                        return true;
                    }

                    Guid id;
                    int port, mask;
                    string[] parts = File.ReadAllText(pending).Split(' ');
                    if (parts.Length != 3 || !Guid.TryParseExact(parts[0], "N", out id) ||
                        !int.TryParse(parts[1], out port) || port < 1 || port > 65535 ||
                        !int.TryParse(parts[2], out mask) || mask < 0 || mask > 3)
                        throw new InvalidDataException(Messages.BadFile);
                    if (expectedToken != null && expectedToken != parts[0]) return true;

                    bool clean = true;
                    for (int i = 0; i < Keys.Length; ++i)
                    {
                        if ((mask & (1 << i)) == 0) continue;
                        try
                        {
                            if (settings.UserValue(Keys[i]) == Endpoint(port))
                                settings.Write(Keys[i], null);
                            if (settings.UserValue(Keys[i]) == Endpoint(port)) clean = false;
                        }
                        catch (Exception) { clean = false; }
                    }
                    if (!clean) return false;
                    settings.DisarmRecovery();
                    File.Delete(pending);
                    log(Messages.Clean);
                    return true;
                }
                catch (Exception e)
                {
                    log(Messages.Retry + e.GetType().Name);
                    return false;
                }
                finally { gate.ReleaseMutex(); }
            }
        }
    }
}
