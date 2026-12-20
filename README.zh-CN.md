[English](README.md)  ·  **简体中文**

# SkydiveClash <img src="assets/Skydive.png" alt="Skydive" align="right" width="88" height="88">

在 Windows 上通过 Clash Verge 启动 Skydive。双击启动器后，它会临时指定本机代理，等 Skydive 打开就撤销本次添加的设置。

**[下载中文版 Windows x64 程序 ↓](https://github.com/MaxEnergy666/SkydiveClash/releases/latest/download/SkydiveClash-zh-CN.exe)** &nbsp; · &nbsp; [版本说明](https://github.com/MaxEnergy666/SkydiveClash/releases/latest) &nbsp; · &nbsp; [文件校验值](https://github.com/MaxEnergy666/SkydiveClash/releases/latest/download/SHA256SUMS.txt)

下载一个文件就能运行。启动器本身无需安装、管理员权限或常驻后台。

## 适用场景

ChatGPT 已经能通过 Windows 系统代理正常聊天，但 Skydive 打开后，打字发送没有回复，语音一直停在启动中。[其他 Windows 用户也报告过同类问题](https://github.com/openai/codex/issues/69450)。

如果你已经在用 Clash Verge，希望关着虚拟网卡（TUN）使用 Skydive，就可以试试这个启动器。它省去了额外常驻的转发软件，也不用给 Windows 账号长期指定代理。

## 快速开始

1. **确认能使用 Skydive。** 登录 Windows 版 ChatGPT，确认[侧栏中有 Skydive](https://help.openai.com/en/articles/20001745-using-skydive-on-mac-and-windows)。启动器无法为账号开通这项功能。
2. **确认 Clash Verge 能正常联网。** 使用支持 HTTP 的混合端口，启动器默认为 `7897`。如果 Clash Verge 安装在默认位置，启动器会在需要时自动打开它。
3. **如果 Skydive 已经打开，请先从任务栏完全退出它。** ChatGPT 可以保持打开。
4. **双击 [SkydiveClash-zh-CN.exe](https://github.com/MaxEnergy666/SkydiveClash/releases/latest/download/SkydiveClash-zh-CN.exe)**，等 Skydive 浮窗出现后，试着用文字或语音问一个简单问题。使用时请保持 Clash Verge 运行。

可以将下载好的程序固定到开始菜单，或为它创建桌面快捷方式。**以后每次启动 Skydive，请点这个新图标。** ChatGPT 原有的侧栏按钮和 Windows 自带的 Skydive 图标仍会直接启动，跳过临时代理这一步。

如果你的混合端口是 `8080`，可以在快捷方式的目标末尾加上 `--port 8080`。在 PowerShell 中也可以使用相同的选项。

```powershell
.\SkydiveClash-zh-CN.exe --port 8080
```

## 电脑上的哪些设置会改变

| 阶段 | 启动器的操作 |
| --- | --- |
| 启动前 | 检查指定端口是否由 Clash Verge 使用，并确认它能响应 HTTP 请求。已有代理设置与目标不同时会停止，不覆盖原值。 |
| 启动时 | 只补充当前 Windows 用户缺少的 `HTTP_PROXY` 和 `HTTPS_PROXY`，临时指向 `http://127.0.0.1:7897` 或你指定的端口，然后请 Windows 打开已安装的 Skydive。 |
| 浮窗打开后 | 撤销本次添加且未被其他程序改动的设置，核对 Skydive 本身是否连到 Clash，随后退出。 |
| 启动失败时 | 立即尝试恢复。如果启动器意外关闭或长时间卡住，独立的临时助手会重试。 |

> [!IMPORTANT]
> 临时设置会作用于当前 Windows 用户。这几秒内新打开的其他应用也可能使用该代理，直到应用退出。启动器不会修改 Windows 系统代理、虚拟网卡设置或 Clash 配置。

为防止断电等意外，启动器会在 Windows 启动文件夹中临时放一个恢复快捷方式。正常完成后自动删除。如果意外中断导致它留下，下次登录时只执行清理。恢复完成前请不要移动程序文件。

## 常见问题

| 情况 | 处理方法 |
| --- | --- |
| Skydive 已经在运行 | 从任务栏彻底退出 Skydive，再用启动器打开。已经打开的会话会沿用之前的设置。 |
| 找不到 Clash Verge | 核对混合端口，确认 `verge-mihomo.exe` 正在运行。如果装在自定义目录，请先手动启动 Clash Verge。 |
| 浮窗打开了，但没有检测到连接 | 查看 `%LOCALAPPDATA%\SkydiveClash\launch.log`。连接到 Clash 只能确认请求到达了本机代理，能否访问 ChatGPT 仍取决于 Clash 配置。 |
| 启动意外中断 | 在程序原位置执行 `.\SkydiveClash-zh-CN.exe --recover`，只重试清理，不启动 Skydive。 |

适用于装有 .NET Framework 4.8 的 64 位 Windows。发布的程序没有数字签名，可对照[文件校验值](https://github.com/MaxEnergy666/SkydiveClash/releases/latest/download/SHA256SUMS.txt)核对下载内容，也可以自行编译。

## 编译和测试

在安装了 .NET Framework 4.8 的 Windows 上，用 PowerShell 在仓库根目录执行以下命令。

```powershell
.\build.ps1 -Test
```

脚本会生成中英文两个版本，在隔离环境中检查代理恢复和连接识别，并将程序与校验文件放入 `dist\`。如果不再使用，等清理完成后删除程序和自己创建的快捷方式即可。也可以删除本地日志目录。

SkydiveClash 是独立的社区项目，与 OpenAI 和 Clash Verge 均无隶属关系。
