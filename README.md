# EA-Key3.1 64 位兼容版

给忆捷（EAGET）**EA-Key3.1** 补一个 64 位系统能用的右键菜单。

## 为什么需要它

EA-Key3.1 是忆捷出品的文件加密工具，加密后文件变成 `xxx_yyy.ENC`（AES-256）。它的加密/解密入口是一个 **32 位 shell 扩展**（`PSFSafe.dll`），而 Windows 从 Vista 起就禁止 64 位资源管理器加载 32 位 shell 扩展。

结果就是在 64 位系统上：

- 点「安装右键菜单」会提示**安装成功**
- 但右键菜单**永远不出现**（注册表只写进了 `Wow6432Node`）
- 只剩「双击临时解密」，拿不到明文

本项目的做法：写一个 **x86 宿主程序**，以 32 位进程启动，通过 Shell COM 枚举并调用 `PSFSafe.dll` 注册的原生菜单动词，再把这条命令挂进 64 位资源管理器能读到 `*\shell` 里。功能与原版一致，密码框还是 EA-Key 原来的那个。

## 效果

| 操作 | 菜单项 |
|---|---|
| 任意文件 / 文件夹右键 | **EA-Key3.1 加密（永久）** |
| `.ENC` 文件右键 | **EA-Key3.1 解密（永久）** |
| 双击 `.ENC` | 临时解密（原版行为，关闭后自动回加密） |

## 下载与安装

直接下载：**[EAKeyX64Compat_Setup_v1.1.0.exe](https://github.com/zgs7157/EAKey-X64-Compat/releases/download/v1.1.0/EAKeyX64Compat_Setup_v1.1.0.exe)**（约 2.2 MB，[Releases](https://github.com/zgs7157/EAKey-X64-Compat/releases) 页还有便携版 zip）

**安装包内同时包含两份内容**：

1. 忆捷 EA-Key3.1 原版程序（`EA-Key3.1.exe` / `PSFSafe.dll` / `EALogo.jpg`）
2. 本项目的 32 位右键宿主（`EAKeyX64Host.exe`）

安装过程会：

- 释放文件到 `D:\EA`（无 D 盘时落到 `Program Files\EAKeyX64`）
- 用 `SysWOW64\regsvr32.exe` 注册 `PSFSafe.dll`
- 写入 `*\shell\EAKeyEncrypt` 与 `SystemFileAssociations\.enc\shell\EAKeyDecrypt` 两条菜单
- 不创建任何桌面 / 开始菜单快捷方式
- 自带卸载程序，会注销 DLL 并清除菜单

## 从源码构建

```bat
:: 1) 编译 32 位宿主（需要 .NET Framework 4.0 的 csc.exe）
C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /target:winexe /platform:x86 ^
  /win32icon:src\app.ico /out:out\EAKeyX64Host.exe ^
  /reference:System.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll ^
  /reference:Microsoft.CSharp.dll src\EAKeyX64Host.cs

:: 2) 编译安装包（需要 Inno Setup 6）
"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" setup.iss
```

## 命令行用法

```
EAKeyX64Host.exe --encrypt "D:\资料\报告.docx"
EAKeyX64Host.exe --decrypt "D:\资料\报告_docx.ENC"
```

不带参数运行会弹出帮助说明。

## 注意事项

- **密码丢失无法恢复**（AES-256，无后门、无恢复机制），加密前务必记牢。
- 加密大文件耗时较长，属正常现象。
- 一次处理一个文件（右键菜单传 `%1`）；批量请分批操作。

## 许可

本项目的代码（`EAKeyX64Host.cs`、`setup.iss`、文档）采用 **MIT** 许可，见 [LICENSE](LICENSE)。

`EA-Key3.1.exe`、`PSFSafe.dll`、`EALogo.jpg` 版权归**忆捷（EAGET）**所有，此处仅原样附带以便用户取回自己已有的 `.ENC` 数据，本项目不对其主张任何权利，与忆捷官方无关。
