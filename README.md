# EA-Key3.1 64 位兼容版

给忆捷（EAGET）**EA-Key3.1** 补一个 64 位系统能用的右键菜单，并额外加上**定时自动解密**。

## 为什么需要它

EA-Key3.1 是忆捷出品的文件加密工具，加密后文件变成 `xxx_yyy.ENC`（AES-256）。它的加密/解密入口是一个 **32 位 shell 扩展**（`PSFSafe.dll`），而 Windows 从 Vista 起就禁止 64 位资源管理器加载 32 位 shell 扩展。

结果就是在 64 位系统上：

- 点「安装右键菜单」会提示**安装成功**
- 但右键菜单**永远不出现**（注册表只写进了 `Wow6432Node`）
- 只剩「双击临时解密」，拿不到明文

本项目的做法：写一个 **x86 宿主程序**，以 32 位进程启动，通过 Shell COM 枚举并调用 `PSFSafe.dll` 注册的原生菜单动词，再把这条命令挂进 64 位资源管理器能读到 `*\shell` 里。功能与原版一致，普通加密/解密的密码框还是 EA-Key 原来的那个。

## 效果

| 操作 | 菜单项 |
|---|---|
| 任意文件 / 文件夹右键 | **EA-Key3.1 加密（永久，只留 .ENC）** |
| 任意文件 / 文件夹右键 | **EA-Key3.1 临时加密（到点自动解密）** |
| `.ENC` 文件右键 | **EA-Key3.1 解密（永久）** |
| `.ENC` 文件右键 | **EA-Key3.1 临时解密（到点自动回加密）** |
| 双击 `.ENC` | 临时解密（原版行为，关闭后自动回加密） |

## 临时加密：设定时间，到点自动解密

右键 →「EA-Key3.1 临时加密」→ 填时长（**秒 / 分钟 / 小时**三种单位）→ 密码默认自动生成一串 16 位强密码，也可以自己改。

点「开始加密」后：

1. 文件立刻被 EA-Key 加密成 `xxx_yyy.ENC`（密码由程序自动填入，不用手打）；
2. 弹窗告诉你**加密结果文件名**和**准确的自动解密时间**；
3. 起一个静默守护进程干等，到点自动调用 EA-Key 解密、把明文还原、清掉任务；
4. 同时写一个**计划任务兜底**（精度到分钟）：万一中途重启、守护进程没了，任务会在到点后补上解密。

到点自动解密的密码用 Windows **DPAPI（当前用户凭据）**加密后存在 `%LOCALAPPDATA%\EAKeyX64\jobs\*.job`，只有本机本账户能解开；解密成功后任务文件立即删除。

> 需要说清楚的一点：能自动解密，就意味着密码必须在**你当前 Windows 账户下**可自动取回。所以它挡得住"文件被随手拷走/发出去"，挡不住"别人登录你的 Windows 账户"。真要连自己都打不开，请用普通的「加密（永久）」并自己记密码。

## 临时解密：给你看 N 分钟，到点自动回加密

反过来的一套：右键 `.ENC` →「EA-Key3.1 临时解密（到点自动回加密）」→ 填时长和**这个文件原来的密码** → 明文被还原出来，可以正常打开、编辑、另存；到点后程序自动重新加密成 `.ENC`，并把磁盘上的明文删掉。

适合"我要用一下，但不想让明文长期留在硬盘上"的场景（临时解密期间明文是真实落盘的，这点别自欺欺人）。

命令行：

```bat
EAKeyX64Host.exe --temp-decrypt-silent "D:\资料\合同_docx.ENC" 10 分钟 MyPass123!
```

## 两个「加密」别点错

| 菜单 | 结果 |
|---|---|
| **加密（永久，只留 .ENC）** | 原文件被加密，磁盘上只剩 `.ENC`，以后打开必须输密码 |
| **临时加密（到点自动解密）** | 到点自动还原成明文——**试验效果请用这个，别用永久加密** |

如果永久加密后你发现文件还是明文、还能直接打开，程序现在会直接弹窗告诉你"这次加密没有生成 .ENC"并列出常见原因（密码两次不一致、文件被占用、目录没写权限等），不会默默什么都不做。

### 命令行等价写法

```bat
:: 30 分钟，密码自动生成
EAKeyX64Host.exe --temp-silent "D:\资料\合同.docx" 30 分钟

:: 90 秒，指定密码（脚本批量用）
EAKeyX64Host.exe --temp-silent "D:\资料\合同.docx" 90 秒 MyPass123!

:: 2 小时，单位可写 s / m / h
EAKeyX64Host.exe --temp-silent "D:\资料\合同.docx" 2 h

:: 临时解密：还原明文 10 分钟，到点自动回加密并删明文
EAKeyX64Host.exe --temp-decrypt-silent "D:\资料\合同_docx.ENC" 10 分钟 MyPass123!
```

运行日志在 `%LOCALAPPDATA%\EAKeyX64\logs\`（按天一个文件），出错时先看它。

## 下载与安装

直接下载：**[EAKeyX64Compat_Setup_v1.3.0.exe](https://github.com/zgs7157/EAKey-X64-Compat/releases/download/v1.3.0/EAKeyX64Compat_Setup_v1.3.0.exe)**（[Releases](https://github.com/zgs7157/EAKey-X64-Compat/releases) 页还有便携版 zip 与 `SHA256SUMS.txt`）

**安装包内同时包含两份内容**：

1. 忆捷 EA-Key3.1 原版程序（`EA-Key3.1.exe` / `PSFSafe.dll` / `EALogo.jpg`）
2. 本项目的 32 位右键宿主（`EAKeyX64Host.exe`）

安装过程会：

- 释放文件到 `D:\EA`（无 D 盘时落到 `Program Files\EAKeyX64`）
- 用 `SysWOW64\regsvr32.exe` 注册 `PSFSafe.dll`
- 写入加密 / 临时加密 / 解密三条右键菜单
- 不创建任何桌面 / 开始菜单快捷方式
- 自带卸载程序，会注销 DLL 并清除菜单（未到期的定时任务文件会保留，不会误删你的加密数据）

## 校验下载是否被篡改

每个 Release 都附 `SHA256SUMS.txt`，下载后核对：

```powershell
Get-FileHash .\EAKeyX64Compat_Setup_v1.3.0.exe -Algorithm SHA256
```

哈希不一致就不要运行。更多见 [SECURITY.md](SECURITY.md)。

## 从源码构建

```bat
:: 1) 编译 32 位宿主（需要 .NET Framework 4.0 的 csc.exe）
C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /target:winexe /platform:x86 ^
  /win32icon:src\app.ico /out:out\EAKeyX64Host.exe ^
  /reference:System.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll ^
  /reference:System.Security.dll /reference:Microsoft.CSharp.dll src\EAKeyX64Host.cs

:: 2) 编译安装包（需要 Inno Setup 6）
"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" setup.iss
```

## 注意事项

- **密码丢失无法恢复**（AES-256，无后门、无恢复机制）。临时加密请记住弹窗里显示的密码，或至少别中途把你自己的 Windows 账户注销掉。
- 加密大文件耗时较长，属正常现象。
- 一次处理一个文件（右键菜单传 `%1`）；批量请分批操作或用 `--temp-silent` 写脚本。

## 许可与第三方

本项目自身代码（`src/EAKeyX64Host.cs`、`setup.iss`、文档）采用 **GNU GPL v3**，见 [LICENSE](LICENSE)。

`EA-Key3.1.exe`、`PSFSafe.dll`、`EALogo.jpg` 版权归**忆捷（EAGET）**所有，**不适用 GPL**，此处按 GPL-3.0 第 5 条的"聚合体"方式原样随包附带，只为让已有 `.ENC` 的用户能把数据取回来。详见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。

本项目与忆捷官方无关，属第三方兼容层。
