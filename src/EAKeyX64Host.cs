using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace EAKeyX64Host
{
    /// <summary>
    /// EA-Key3.1 x86 右键宿主
    /// 64 位资源管理器无法加载 32 位 shell 扩展（PSFSafe.dll），
    /// 本程序以 32 位进程启动，通过 Shell COM 枚举并调用该扩展的原生动词，
    /// 从而恢复「EA-Key3.1 加密 / 解密」的右键功能。
    /// </summary>
    internal static class Program
    {
        private const string EncryptVerb = "EA-Key3.1 加密";
        private const string DecryptVerb = "EA-Key3.1 解密";

        [STAThread]
        private static int Main(string[] args)
        {
            string action = null;
            var files = new List<string>();

            foreach (string arg in args)
            {
                if (arg == "--encrypt" || arg == "-e" || arg.Equals("/encrypt", StringComparison.OrdinalIgnoreCase))
                {
                    action = "encrypt";
                }
                else if (arg == "--decrypt" || arg == "-d" || arg.Equals("/decrypt", StringComparison.OrdinalIgnoreCase))
                {
                    action = "decrypt";
                }
                else if (!arg.StartsWith("--", StringComparison.Ordinal))
                {
                    files.Add(arg.Trim('"'));
                }
            }

            if (action == null || files.Count == 0)
            {
                MessageBox.Show(
                    "EA-Key3.1 x86 右键宿主\r\n\r\n" +
                    "用法：\r\n" +
                    "  EAKeyX64Host.exe --encrypt \"文件路径\"\r\n" +
                    "  EAKeyX64Host.exe --decrypt \"文件.enc\"\r\n\r\n" +
                    "本程序由安装程序自动注册到右键菜单，通常无需手动运行。",
                    "EA-Key3.1 64 位兼容版",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return 2;
            }

            string targetVerb = action == "encrypt" ? EncryptVerb : DecryptVerb;
            int failures = 0;

            foreach (string raw in files)
            {
                if (string.IsNullOrWhiteSpace(raw))
                {
                    continue;
                }

                string path = raw.Trim('"').Trim();
                try
                {
                    if (!File.Exists(path))
                    {
                        ShowError("找不到文件：\r\n" + path);
                        failures++;
                        continue;
                    }

                    string dir = Path.GetDirectoryName(path);
                    string name = Path.GetFileName(path);
                    if (string.IsNullOrEmpty(dir))
                    {
                        dir = Directory.GetCurrentDirectory();
                    }

                    object shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
                    object folder = Invoke(shell, "NameSpace", dir);
                    if (folder == null)
                    {
                        ShowError("无法打开目录：\r\n" + dir);
                        failures++;
                        continue;
                    }

                    object item = Invoke(folder, "ParseName", name);
                    if (item == null)
                    {
                        ShowError("无法解析项目：\r\n" + name);
                        failures++;
                        continue;
                    }

                    object verbs = Invoke(item, "Verbs");
                    object hit = FindVerb(verbs, targetVerb);
                    if (hit == null)
                    {
                        ShowError("未找到「" + targetVerb + "」菜单项。\r\n\r\n" +
                                  "请确认 PSFSafe.dll 已通过 32 位 regsvr32 正确注册，" +
                                  "或重新运行安装程序修复。");
                        failures++;
                        continue;
                    }

                    // DoIt() 对带模态密码框的动词会阻塞到对话框关闭，进程因此保持存活
                    Invoke(hit, "DoIt");
                }
                catch (Exception ex)
                {
                    ShowError("调用 EA-Key 失败：\r\n" + ex.Message);
                    failures++;
                }
            }

            return failures == 0 ? 0 : 1;
        }

        private static object Invoke(object target, string member, params object[] cargs)
        {
            if (target == null)
            {
                return null;
            }

            return target.GetType().InvokeMember(
                member,
                BindingFlags.InvokeMethod | BindingFlags.GetProperty,
                null,
                target,
                cargs);
        }

        private static object FindVerb(object verbs, string wanted)
        {
            if (verbs == null)
            {
                return null;
            }

            int count = 0;
            try
            {
                count = Convert.ToInt32(Invoke(verbs, "Count"));
            }
            catch
            {
                return null;
            }

            for (int i = 0; i < count; i++)
            {
                try
                {
                    object verb = Invoke(verbs, "Item", i);
                    if (verb == null)
                    {
                        continue;
                    }

                    string name = Convert.ToString(Invoke(verb, "Name"));
                    if (name == wanted || name == "&" + wanted)
                    {
                        return verb;
                    }
                }
                catch
                {
                    // 单个动词读取失败不影响其它项
                }
            }

            return null;
        }

        private static void ShowError(string message)
        {
            MessageBox.Show(message, "EA-Key3.1 64 位兼容版", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
