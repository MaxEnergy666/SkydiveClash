namespace SkydiveClash
{
    internal static class Messages
    {
        internal const string Title = "SkydiveClash";
        internal const string Description = "Launch Skydive through Clash Verge on Windows";
        internal const string Existing = " is already configured for another proxy. SkydiveClash will leave it unchanged.";
        internal const string Changed = "Proxy settings changed before launch. Please retry.";
        internal const string Interrupted = "Startup was interrupted or settings changed.";
        internal const string Concurrent = "Another app changed the proxy. Please retry.";
        internal const string Unverified = "Could not verify the temporary proxy.";
        internal const string Applied = "Temporary proxy set on port {0}.";
        internal const string BadFile = "Unexpected recovery file.";
        internal const string Clean = "Temporary proxy removed. Other values preserved.";
        internal const string Retry = "Recovery needs attention. ";
        internal const string Duplicate = "A recovery shortcut with the same name already exists. Check the Windows Startup folder.";
        internal const string NoRecovery = "Windows could not prepare recovery. No proxy was set.";
        internal const string StartClash = "Starting Clash Verge.";
        internal const string Activate = "Requested Skydive from Windows.";
        internal const string Recovery = "Could not finish cleanup. Keep this file in place and run it again with --recover. Check launch.log in %LOCALAPPDATA%\\SkydiveClash.";
        internal const string Guard = "The cleanup helper did not start. No proxy was set.";
        internal const string MissingClash = "Clash Verge is not listening on 127.0.0.1:{0}. Start Clash Verge and check its mixed port. You can pass --port followed by your port number.";
        internal const string Already = "Skydive is already running. Reusing the current session without changing proxy settings.";
        internal const string NoLaunch = "Skydive did not open. Open ChatGPT, sign in and check whether Skydive is available in the sidebar. Then retry with this launcher.";
        internal const string Success = "Verified a local connection from Skydive to Clash.";
        internal const string NoConnection = "No connection from Skydive to Clash was detected. If Skydive is unresponsive, fully quit Skydive from the taskbar, then run this launcher again.";
        internal const string Start = "Launch requested.";
        internal const string Fail = "Could not open Skydive. Check that the ChatGPT desktop app and Clash Verge are installed. See %LOCALAPPDATA%\\SkydiveClash\\launch.log.";
        internal const string Help = "Open this file to start Skydive through Clash Verge. The default mixed port is 7897.\n\n--port 8080   Use a different mixed port\n--recover   Retry cleanup without launching Skydive\n--check   Check Clash without changing settings\n--help   Show this message";
    }
}
