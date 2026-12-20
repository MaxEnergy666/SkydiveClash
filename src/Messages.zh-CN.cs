namespace SkydiveClash
{
    internal static class Messages
    {
        internal const string Title = "SkydiveClash 自动代理";
        internal const string Description = "通过 Clash Verge 启动 Skydive";
        internal const string Existing = " 已有其他代理设置，已保留原值并停止启动。";
        internal const string Changed = "启动前代理设置发生了变化，请重试。";
        internal const string Interrupted = "启动中断或代理设置发生了变化。";
        internal const string Concurrent = "其他应用更改了代理设置，请重试。";
        internal const string Unverified = "无法确认临时代理是否生效。";
        internal const string Applied = "已临时使用端口 {0}。";
        internal const string BadFile = "恢复记录异常。";
        internal const string Clean = "已撤销临时代理，保留其他设置。";
        internal const string Retry = "恢复尚未完成。";
        internal const string Duplicate = "登录启动文件夹中有同名恢复快捷方式，请核对。";
        internal const string NoRecovery = "无法创建恢复快捷方式，未设置临时代理。";
        internal const string StartClash = "正在启动 Clash Verge。";
        internal const string Activate = "已请求 Windows 启动 Skydive。";
        internal const string Recovery = "未能完成恢复。请保留当前程序，使用 --recover 参数重试。日志保存在 %LOCALAPPDATA%\\SkydiveClash。";
        internal const string Guard = "未能启动自动撤销保护，未设置临时代理。";
        internal const string MissingClash = "无法连接 Clash Verge 的 127.0.0.1:{0}。请启动 Clash Verge 并检查混合端口。可以用 --port 参数指定端口号。";
        internal const string Already = "Skydive 已在运行，沿用当前会话，未更改代理。";
        internal const string NoLaunch = "Skydive 未能打开。请登录 ChatGPT，确认侧栏显示 Skydive，再用本启动器重试。";
        internal const string Success = "已确认 Skydive 连接到了本机的 Clash。";
        internal const string NoConnection = "未检测到 Skydive 连接 Clash。若 Skydive 没有响应，请从任务栏完全退出 Skydive，再用本启动器打开。";
        internal const string Start = "收到启动请求。";
        internal const string Fail = "无法打开 Skydive。请确认已安装 ChatGPT 桌面版与 Clash Verge。日志保存在 %LOCALAPPDATA%\\SkydiveClash\\launch.log。";
        internal const string Help = "双击本程序即可通过 Clash Verge 打开 Skydive。默认混合端口为 7897。\n\n--port 8080   指定其他混合端口\n--recover   仅重试撤销，不启动 Skydive\n--check   仅检查 Clash，不更改设置\n--help   显示本说明";
    }
}
