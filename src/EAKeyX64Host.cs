/*
 * EAKeyX64Host - EA-Key3.1 64 位兼容宿主
 * Copyright (C) 2026 zgs7157
 *
 * 本程序是自由软件：你可以依据自由软件基金会发布的 GNU 通用公共许可证
 * 第 3 版（或你选择的任何更新版本）的条款重新分发和/或修改它。
 *
 * 本程序按"现状"分发，不提供任何明示或默示的担保，包括但不限于
 * 适销性或特定用途适用性的担保。详见 GNU 通用公共许可证。
 *
 * 你应当已随本程序收到一份 GNU 通用公共许可证副本；
 * 如果没有，请见 <https://www.gnu.org/licenses/>。
 *
 * 项目地址：https://github.com/zgs7157/EAKey-X64-Compat
 */

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace EAKeyX64Host
{
    /// <summary>
    /// EA-Key3.1 x86 右键宿主
    /// 64 位资源管理器无法加载 32 位 shell 扩展（PSFSafe.dll），
    /// 本程序以 32 位进程启动，通过 Shell COM 枚举并调用该扩展的原生动词，
    /// 从而恢复「EA-Key3.1 加密 / 解密」的右键功能，并额外提供定时自动解密。
    /// </summary>
    internal static class Program
    {
        private const string EncryptVerb = "EA-Key3.1 加密";
        private const string DecryptVerb = "EA-Key3.1 解密";

        // 加密对话框：密码 / 确认密码；解密对话框：密码
        private const int EditEncPwd = 206;
        private const int EditEncPwd2 = 207;
        private const int EditDecPwd = 209;
        private const int ButtonOk = 1;

        private const string AppTitle = "EA-Key3.1 64 位兼容版";

        [STAThread]
        private static int Main(string[] args)
        {
            string action = null;
            var files = new List<string>();

            foreach (string arg in args)
            {
                string a = arg;
                if (a.Equals("--encrypt", StringComparison.OrdinalIgnoreCase) || a == "-e" || a.Equals("/encrypt", StringComparison.OrdinalIgnoreCase))
                {
                    action = "encrypt";
                }
                else if (a.Equals("--decrypt", StringComparison.OrdinalIgnoreCase) || a == "-d" || a.Equals("/decrypt", StringComparison.OrdinalIgnoreCase))
                {
                    action = "decrypt";
                }
                else if (a.Equals("--temp", StringComparison.OrdinalIgnoreCase) || a.Equals("/temp", StringComparison.OrdinalIgnoreCase))
                {
                    action = "temp";
                }
                else if (a.Equals("--temp-decrypt", StringComparison.OrdinalIgnoreCase) || a.Equals("/tempdecrypt", StringComparison.OrdinalIgnoreCase))
                {
                    action = "tempdecrypt";
                }
                else if (a.Equals("--temp-decrypt-silent", StringComparison.OrdinalIgnoreCase))
                {
                    action = "tempdecryptsilent";
                }
                else if (a.Equals("--temp-silent", StringComparison.OrdinalIgnoreCase))
                {
                    action = "tempsilent";
                }
                else if (a.Equals("--watch", StringComparison.OrdinalIgnoreCase))
                {
                    action = "watch";
                }
                else if (a.Equals("--auto-decrypt", StringComparison.OrdinalIgnoreCase))
                {
                    action = "autodecrypt";
                }
                else if (!a.StartsWith("--", StringComparison.Ordinal))
                {
                    files.Add(a.Trim('"'));
                }
            }

            if (action == null || files.Count == 0)
            {
                MessageBox.Show(
                    "EA-Key3.1 x86 右键宿主\r\n\r\n" +
                    "用法：\r\n" +
                    "  EAKeyX64Host.exe --encrypt \"文件路径\"\r\n" +
                    "  EAKeyX64Host.exe --decrypt \"文件.ENC\"\r\n" +
                    "  EAKeyX64Host.exe --temp \"文件路径\"\r\n\r\n" +
                    "本程序由安装程序自动注册到右键菜单，通常无需手动运行。",
                    AppTitle,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return 2;
            }

            if (action == "watch")
            {
                return WatchJob(files[0]);
            }

            if (action == "autodecrypt")
            {
                return RunJob(files[0], false);
            }

            if (action == "temp")
            {
                return TempEncrypt(files[0]);
            }

            if (action == "tempdecrypt")
            {
                return TempDecrypt(files[0]);
            }

            if (action == "tempdecryptsilent")
            {
                if (files.Count < 4)
                {
                    ShowError("用法：EAKeyX64Host.exe --temp-decrypt-silent \"文件.ENC\" 时长 单位(秒|分钟|小时) 密码");
                    return 2;
                }

                int amount;
                if (!int.TryParse(files[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out amount) || amount <= 0)
                {
                    ShowError("时长必须是正整数。");
                    return 2;
                }

                string u = files[2];
                if (u == "秒" || u.Equals("s", StringComparison.OrdinalIgnoreCase) || u.Equals("sec", StringComparison.OrdinalIgnoreCase))
                {
                    u = "秒";
                }
                else if (u == "分钟" || u == "分" || u.Equals("m", StringComparison.OrdinalIgnoreCase) || u.Equals("min", StringComparison.OrdinalIgnoreCase))
                {
                    u = "分钟";
                }
                else if (u == "小时" || u == "时" || u.Equals("h", StringComparison.OrdinalIgnoreCase) || u.Equals("hour", StringComparison.OrdinalIgnoreCase))
                {
                    u = "小时";
                }
                else
                {
                    ShowError("单位只支持 秒 / 分钟 / 小时。");
                    return 2;
                }

                return TempDecryptCore(files[0], amount, u, files[3], true);
            }

            if (action == "tempsilent")
            {
                if (files.Count < 3)
                {
                    ShowError("用法：EAKeyX64Host.exe --temp-silent \"文件\" 时长 单位(秒|分钟|小时) [密码]\r\n\r\n" +
                              "示例：EAKeyX64Host.exe --temp-silent \"D:\\a.pdf\" 30 分钟 MyPass123");
                    return 2;
                }

                int amount;
                if (!int.TryParse(files[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out amount) || amount <= 0)
                {
                    ShowError("时长必须是正整数。");
                    return 2;
                }

                string u = files[2];
                if (u == "秒" || u.Equals("s", StringComparison.OrdinalIgnoreCase) || u.Equals("sec", StringComparison.OrdinalIgnoreCase))
                {
                    u = "秒";
                }
                else if (u == "分钟" || u == "分" || u.Equals("m", StringComparison.OrdinalIgnoreCase) || u.Equals("min", StringComparison.OrdinalIgnoreCase))
                {
                    u = "分钟";
                }
                else if (u == "小时" || u == "时" || u.Equals("h", StringComparison.OrdinalIgnoreCase) || u.Equals("hour", StringComparison.OrdinalIgnoreCase))
                {
                    u = "小时";
                }
                else
                {
                    ShowError("单位只支持 秒 / 分钟 / 小时。");
                    return 2;
                }

                string pwd = files.Count >= 4 ? files[3] : RandomPassword(16);
                return TempEncryptCore(files[0], amount, u, pwd, true);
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
                    if (string.IsNullOrEmpty(dir))
                    {
                        dir = Directory.GetCurrentDirectory();
                    }

                    // 先快照目录，事后核对这次操作到底有没有落地
                    var beforeEnc = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (string f in Directory.GetFiles(dir, "*.ENC"))
                    {
                        beforeEnc.Add(f);
                    }

                    var beforeAll = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (string f in Directory.GetFiles(dir))
                    {
                        beforeAll.Add(f);
                    }

                    if (!RunVerb(path, targetVerb, IntPtr.Zero, null, 0, null))
                    {
                        ShowError("未找到「" + targetVerb + "」菜单项。\r\n\r\n" +
                                  "请确认 PSFSafe.dll 已通过 32 位 regsvr32 正确注册，" +
                                  "或重新运行安装程序修复。");
                        failures++;
                        continue;
                    }

                    if (action == "encrypt")
                    {
                        string newEnc = null;
                        foreach (string f in Directory.GetFiles(dir, "*.ENC"))
                        {
                            if (!beforeEnc.Contains(f))
                            {
                                newEnc = f;
                            }
                        }

                        if (newEnc == null)
                        {
                            ShowError(
                                "这次加密没有生成 .ENC 文件，原文件仍是明文。\r\n\r\n" +
                                "文件：" + Path.GetFileName(path) + "\r\n\r\n" +
                                "常见原因：\r\n" +
                                "· 密码框里两次密码不一致，或密码太短被 EA-Key 拒绝\r\n" +
                                "· 文件正被其它程序占用（先关掉再试）\r\n" +
                                "· 目录没有写权限，或文件是只读属性\r\n" +
                                "· 路径太长 / 含特殊字符\r\n\r\n" +
                                "如果只是想试试效果，请用「EA-Key3.1 临时加密」，它会在到点后自动解密。");
                            failures++;
                        }
                        else
                        {
                            Log("manual-encrypt: " + path + " -> " + newEnc);
                        }
                    }
                    else
                    {
                        string plain = GuessPlainName(path);
                        bool restored = plain != null && File.Exists(plain) && !beforeAll.Contains(plain);
                        if (!restored)
                        {
                            bool anyNew = false;
                            foreach (string f in Directory.GetFiles(dir))
                            {
                                if (!beforeAll.Contains(f) && !f.EndsWith(".ENC", StringComparison.OrdinalIgnoreCase))
                                {
                                    anyNew = true;
                                    break;
                                }
                            }
                            restored = anyNew;
                        }

                        if (!restored)
                        {
                            ShowError(
                                "这次解密没有还原出明文文件。\r\n\r\n" +
                                "文件：" + Path.GetFileName(path) + "\r\n\r\n" +
                                "常见原因：\r\n" +
                                "· 密码不正确\r\n" +
                                "· 该文件不是 EA-Key 加密出来的 .ENC\r\n" +
                                "· 目标明文已存在同名文件，EA-Key 拒绝覆盖");
                            failures++;
                        }
                        else
                        {
                            Log("manual-decrypt: " + path);
                        }
                    }
                }
                catch (Exception ex)
                {
                    ShowError("调用 EA-Key 失败：\r\n" + ex.Message);
                    failures++;
                }
            }

            return failures == 0 ? 0 : 1;
        }

        // ------------------------------------------------------------------
        // 临时加密（定时自动解密）
        // ------------------------------------------------------------------

        private static int TempEncrypt(string path)
        {
            path = (path ?? string.Empty).Trim('"').Trim();
            if (!File.Exists(path))
            {
                ShowError("找不到文件：\r\n" + path);
                return 2;
            }

            string password;
            int amount;
            string unit;
            if (!AskDuration(path, out password, out amount, out unit))
            {
                return 0;
            }

            return TempEncryptCore(path, amount, unit, password, false);
        }

        private static int TempEncryptCore(string path, int amount, string unit, string password, bool quiet)
        {
            path = (path ?? string.Empty).Trim('"').Trim();
            if (!File.Exists(path))
            {
                Fail(quiet, "找不到文件：" + path);
                return 2;
            }

            TimeSpan span;
            if (unit == "秒")
            {
                span = TimeSpan.FromSeconds(amount);
            }
            else if (unit == "分钟")
            {
                span = TimeSpan.FromMinutes(amount);
            }
            else
            {
                span = TimeSpan.FromHours(amount);
            }

            if (span.TotalSeconds < 5)
            {
                Fail(quiet, "时长至少 5 秒。");
                return 2;
            }

            string dir = Path.GetDirectoryName(path);
            if (string.IsNullOrEmpty(dir))
            {
                dir = Directory.GetCurrentDirectory();
            }

            // 记录加密前的 .ENC 列表，用于事后定位新生成的文件
            var before = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string f in Directory.GetFiles(dir, "*.ENC"))
            {
                before.Add(f);
            }

            DateTime started = DateTime.Now;
            bool ok = RunVerb(path, EncryptVerb, IntPtr.Zero, password, EditEncPwd, new int[] { EditEncPwd, EditEncPwd2 });
            if (!ok)
            {
                Fail(quiet, "加密失败或超时：EA-Key 的密码框没有成功填写，文件未加密。");
                return 1;
            }

            string encFile = null;
            foreach (string f in Directory.GetFiles(dir, "*.ENC"))
            {
                if (!before.Contains(f))
                {
                    encFile = f;
                }
            }

            if (encFile == null)
            {
                // 兜底：按 EA-Key 的命名规则推断 x.txt -> x_txt.ENC
                string baseName = Path.GetFileNameWithoutExtension(path);
                string ext = Path.GetExtension(path).TrimStart('.');
                string guess = Path.Combine(dir, (ext.Length > 0 ? baseName + "_" + ext : baseName) + ".ENC");
                if (File.Exists(guess))
                {
                    encFile = guess;
                }
            }

            if (encFile == null)
            {
                Fail(quiet, "已调用加密，但未找到生成的 .ENC 文件。请检查目录：" + dir);
                return 1;
            }

            DateTime due = DateTime.Now.Add(span);
            string job = CreateJob("decrypt", encFile, path, password, due);

            StartWatcher(job);
            CreateBackupTask(job, due);

            Log("temp-encrypt: " + path + " -> " + encFile + "，到期 " + due.ToString("yyyy-MM-dd HH:mm:ss") + "（" + amount + unit + "）");

            if (quiet)
            {
                Console.WriteLine("OK " + encFile + " " + due.ToString("yyyy-MM-dd HH:mm:ss"));
                return 0;
            }

            MessageBox.Show(
                "已加密封装完成。\r\n\r\n" +
                "加密结果：" + Path.GetFileName(encFile) + "\r\n" +
                "自动解密时间：" + due.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" +
                "剩余：" + FormatSpan(span) + "\r\n\r\n" +
                "到点后会在本机自动解密（需保持登录状态；若中途重启，计划任务会补上）。\r\n" +
                "解密密码由 Windows 当前用户凭据（DPAPI）保护，仅本机本账户可用。",
                AppTitle,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            return 0;
        }

        // ------------------------------------------------------------------
        // 临时解密（到期自动重新加密并删除明文）
        // ------------------------------------------------------------------

        private static int TempDecrypt(string path)
        {
            path = (path ?? string.Empty).Trim('"').Trim();
            if (!File.Exists(path))
            {
                ShowError("找不到文件：\r\n" + path);
                return 2;
            }

            string password;
            int amount;
            string unit;
            if (!AskDecryptDuration(path, out password, out amount, out unit))
            {
                return 0;
            }

            return TempDecryptCore(path, amount, unit, password, false);
        }

        private static int TempDecryptCore(string path, int amount, string unit, string password, bool quiet)
        {
            path = (path ?? string.Empty).Trim('"').Trim();
            if (!File.Exists(path))
            {
                Fail(quiet, "找不到文件：" + path);
                return 2;
            }

            TimeSpan span;
            if (unit == "秒")
            {
                span = TimeSpan.FromSeconds(amount);
            }
            else if (unit == "分钟")
            {
                span = TimeSpan.FromMinutes(amount);
            }
            else
            {
                span = TimeSpan.FromHours(amount);
            }

            if (span.TotalSeconds < 5)
            {
                Fail(quiet, "时长至少 5 秒。");
                return 2;
            }

            string dir = Path.GetDirectoryName(path);
            if (string.IsNullOrEmpty(dir))
            {
                dir = Directory.GetCurrentDirectory();
            }

            var before = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string f in Directory.GetFiles(dir))
            {
                before.Add(f);
            }

            bool ok = RunVerb(path, DecryptVerb, IntPtr.Zero, password, EditDecPwd, new int[] { EditDecPwd });
            if (!ok)
            {
                Fail(quiet, "解密失败或超时：EA-Key 的密码框没有成功填写，文件未解密。");
                return 1;
            }

            // 定位还原出来的明文：优先按命名规则逆推（x_txt.ENC → x.txt），再看目录新增
            string plain = GuessPlainName(path);
            if (plain == null || !File.Exists(plain))
            {
                plain = null;
                foreach (string f in Directory.GetFiles(dir))
                {
                    if (!before.Contains(f) &&
                        !f.EndsWith(".ENC", StringComparison.OrdinalIgnoreCase) &&
                        !f.EndsWith(".job", StringComparison.OrdinalIgnoreCase))
                    {
                        plain = f;
                        break;
                    }
                }
            }

            if (plain == null)
            {
                Fail(quiet, "已调用解密，但没有定位到还原出来的明文文件。请检查目录：" + dir);
                return 1;
            }

            DateTime due = DateTime.Now.Add(span);
            string job = CreateJob("reencrypt", path, plain, password, due);
            StartWatcher(job);
            CreateBackupTask(job, due);

            Log("temp-decrypt: " + path + " -> " + plain + "，到期重新加密 " + due.ToString("yyyy-MM-dd HH:mm:ss") + "（" + amount + unit + "）");

            MessageBox.Show(
                "已解密，明文已还原。\r\n\r\n" +
                "明文文件：" + Path.GetFileName(plain) + "\r\n" +
                "自动重新加密时间：" + due.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" +
                "剩余：" + FormatSpan(span) + "\r\n\r\n" +
                "到点后会重新加密成 .ENC 并删除磁盘上的明文（需保持登录状态；若中途重启，计划任务会补上）。\r\n" +
                "提醒：这段时间明文是真实落盘的，别把电脑借给别人。",
                AppTitle,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            return 0;
        }

        /// <summary>
        /// 按 EA-Key 的命名规则反推明文名：x.txt → x_txt.ENC，所以 x_txt.ENC → x.txt。
        /// </summary>
        private static string GuessPlainName(string encPath)
        {
            string dir = Path.GetDirectoryName(encPath);
            string name = Path.GetFileName(encPath);
            if (string.IsNullOrEmpty(dir))
            {
                dir = Directory.GetCurrentDirectory();
            }

            if (!name.EndsWith(".ENC", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            string stem = name.Substring(0, name.Length - 4);
            int cut = stem.LastIndexOf('_');
            if (cut <= 0)
            {
                return null;
            }

            string candidate = Path.Combine(dir, stem.Substring(0, cut) + "." + stem.Substring(cut + 1));
            return candidate;
        }

        private static string FormatSpan(TimeSpan s)
        {
            if (s.TotalHours >= 1)
            {
                return ((int)s.TotalHours) + " 小时 " + s.Minutes + " 分";
            }
            if (s.TotalMinutes >= 1)
            {
                return ((int)s.TotalMinutes) + " 分 " + s.Seconds + " 秒";
            }
            return ((int)s.TotalSeconds) + " 秒";
        }

        private static bool AskDuration(string path, out string password, out int amount, out string unit)
        {
            password = null;
            amount = 10;
            unit = "分钟";

            using (var form = new Form())
            {
                form.Text = "临时加密 — EA-Key3.1 64 位兼容版";
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.StartPosition = FormStartPosition.CenterScreen;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.ClientSize = new Size(430, 218);
                form.Font = new Font("Microsoft YaHei UI", 9f);

                var lblFile = new Label();
                lblFile.Text = "文件：" + Path.GetFileName(path);
                lblFile.SetBounds(16, 14, 398, 20);
                lblFile.AutoEllipsis = true;
                form.Controls.Add(lblFile);

                var lblTime = new Label();
                lblTime.Text = "到期后自动解密，时长：";
                lblTime.SetBounds(16, 52, 170, 20);
                form.Controls.Add(lblTime);

                var num = new NumericUpDown();
                num.Minimum = 1;
                num.Maximum = 100000;
                num.Value = 10;
                num.SetBounds(186, 49, 90, 24);
                form.Controls.Add(num);

                var cmb = new ComboBox();
                cmb.DropDownStyle = ComboBoxStyle.DropDownList;
                cmb.Items.AddRange(new object[] { "秒", "分钟", "小时" });
                cmb.SelectedIndex = 1;
                cmb.SetBounds(284, 49, 80, 24);
                form.Controls.Add(cmb);

                var lblPwd = new Label();
                lblPwd.Text = "解密密码：";
                lblPwd.SetBounds(16, 92, 80, 20);
                form.Controls.Add(lblPwd);

                var txtPwd = new TextBox();
                txtPwd.SetBounds(98, 89, 200, 24);
                txtPwd.Text = RandomPassword(16);
                form.Controls.Add(txtPwd);

                var btnGen = new Button();
                btnGen.Text = "重新生成";
                btnGen.SetBounds(306, 88, 84, 26);
                btnGen.Click += delegate { txtPwd.Text = RandomPassword(16); };
                form.Controls.Add(btnGen);

                var lblTip = new Label();
                lblTip.Text = "密码仅以当前 Windows 用户凭据加密后存盘，用于到点自动解密。\r\n如手动接手：请自行记下上面的密码。";
                lblTip.SetBounds(16, 124, 398, 36);
                lblTip.ForeColor = Color.DimGray;
                form.Controls.Add(lblTip);

                var btnOk = new Button();
                btnOk.Text = "开始加密";
                btnOk.SetBounds(228, 172, 88, 30);
                btnOk.DialogResult = DialogResult.OK;
                form.Controls.Add(btnOk);
                form.AcceptButton = btnOk;

                var btnCancel = new Button();
                btnCancel.Text = "取消";
                btnCancel.SetBounds(326, 172, 88, 30);
                btnCancel.DialogResult = DialogResult.Cancel;
                form.Controls.Add(btnCancel);
                form.CancelButton = btnCancel;

                if (form.ShowDialog() != DialogResult.OK)
                {
                    return false;
                }

                if (txtPwd.Text.Length == 0)
                {
                    MessageBox.Show("密码不能为空。", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }

                password = txtPwd.Text;
                amount = (int)num.Value;
                unit = Convert.ToString(cmb.SelectedItem);
                return true;
            }
        }

        private static bool AskDecryptDuration(string path, out string password, out int amount, out string unit)
        {
            password = null;
            amount = 10;
            unit = "分钟";

            using (var form = new Form())
            {
                form.Text = "临时解密 — EA-Key3.1 64 位兼容版";
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.StartPosition = FormStartPosition.CenterScreen;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.ClientSize = new Size(430, 258);
                form.Font = new Font("Microsoft YaHei UI", 9f);

                var lblFile = new Label();
                lblFile.Text = "文件：" + Path.GetFileName(path);
                lblFile.SetBounds(16, 14, 398, 20);
                lblFile.AutoEllipsis = true;
                form.Controls.Add(lblFile);

                var lblTime = new Label();
                lblTime.Text = "解密后保持明文的时长：";
                lblTime.SetBounds(16, 52, 180, 20);
                form.Controls.Add(lblTime);

                var num = new NumericUpDown();
                num.Minimum = 1;
                num.Maximum = 100000;
                num.Value = 10;
                num.SetBounds(196, 49, 90, 24);
                form.Controls.Add(num);

                var cmb = new ComboBox();
                cmb.DropDownStyle = ComboBoxStyle.DropDownList;
                cmb.Items.AddRange(new object[] { "秒", "分钟", "小时" });
                cmb.SelectedIndex = 1;
                cmb.SetBounds(294, 49, 80, 24);
                form.Controls.Add(cmb);

                var lblPwd = new Label();
                lblPwd.Text = "该文件的密码：";
                lblPwd.SetBounds(16, 92, 100, 20);
                form.Controls.Add(lblPwd);

                var txtPwd = new TextBox();
                txtPwd.SetBounds(118, 89, 300, 24);
                form.Controls.Add(txtPwd);

                var lblTip = new Label();
                lblTip.Text = "密码仅以 Windows 当前用户凭据加密存盘，到期自动重新加密。\r\n明文这段时间真实落盘，到期后加密并删除明文。";
                lblTip.SetBounds(16, 124, 398, 62);
                lblTip.ForeColor = Color.DimGray;
                form.Controls.Add(lblTip);

                var btnOk = new Button();
                btnOk.Text = "解密并计时";
                btnOk.SetBounds(216, 204, 100, 30);
                btnOk.DialogResult = DialogResult.OK;
                form.Controls.Add(btnOk);
                form.AcceptButton = btnOk;

                var btnCancel = new Button();
                btnCancel.Text = "取消";
                btnCancel.SetBounds(326, 204, 88, 30);
                btnCancel.DialogResult = DialogResult.Cancel;
                form.Controls.Add(btnCancel);
                form.CancelButton = btnCancel;

                if (form.ShowDialog() != DialogResult.OK)
                {
                    return false;
                }

                if (txtPwd.Text.Length == 0)
                {
                    MessageBox.Show("请输入该 .ENC 文件的密码，否则无法自动重新加密。", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }

                password = txtPwd.Text;
                amount = (int)num.Value;
                unit = Convert.ToString(cmb.SelectedItem);
                return true;
            }
        }

        private static string RandomPassword(int len)
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@#$%^&*";
            var bytes = new byte[len];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }
            var sb = new StringBuilder(len);
            for (int i = 0; i < len; i++)
            {
                sb.Append(chars[bytes[i] % chars.Length]);
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------
        // 任务文件
        // ------------------------------------------------------------------

        private static string JobDir
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "EAKeyX64",
                    "jobs");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        private static string CreateJob(string type, string encFile, string originFile, string password, DateTime due)
        {
            string id = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + "_" +
                        Guid.NewGuid().ToString("N").Substring(0, 6);
            string jobPath = Path.Combine(JobDir, id + ".job");

            var lines = new List<string>();
            lines.Add("id=" + id);
            lines.Add("type=" + type);
            lines.Add("enc=" + encFile);
            lines.Add("origin=" + originFile);
            lines.Add("pwd=" + ProtectString(password));
            lines.Add("due=" + due.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture));
            File.WriteAllLines(jobPath, lines.ToArray(), new UTF8Encoding(false));
            return jobPath;
        }

        private static Dictionary<string, string> ReadJob(string jobPath)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in File.ReadAllLines(jobPath))
            {
                int i = line.IndexOf('=');
                if (i <= 0)
                {
                    continue;
                }
                map[line.Substring(0, i)] = line.Substring(i + 1);
            }
            return map;
        }

        private static string ProtectString(string value)
        {
            byte[] data = ProtectedData.Protect(
                Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(data);
        }

        private static string UnprotectString(string value)
        {
            byte[] data = ProtectedData.Unprotect(
                Convert.FromBase64String(value), null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(data);
        }

        // ------------------------------------------------------------------
        // 守护进程 / 计划任务
        // ------------------------------------------------------------------

        private static string ExePath
        {
            get { return Assembly.GetExecutingAssembly().Location; }
        }

        private static void StartWatcher(string jobPath)
        {
            try
            {
                var psi = new ProcessStartInfo(ExePath, "--watch \"" + jobPath + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                Log("start-watcher-failed: " + ex.Message);
            }
        }

        private static string TaskName(string jobPath)
        {
            return "EAKeyX64Temp\\" + Path.GetFileNameWithoutExtension(jobPath);
        }

        private static void CreateBackupTask(string jobPath, DateTime due)
        {
            // 计划任务精度只到分钟，作为重启后的兜底；活着的守护进程负责秒级精度
            if ((due - DateTime.Now).TotalSeconds < 90)
            {
                return;
            }

            string tr = "\"" + ExePath + "\" --auto-decrypt \"" + jobPath + "\"";
            string args = string.Format(
                CultureInfo.InvariantCulture,
                "/Create /TN \"{0}\" /TR \"{1}\" /SC ONCE /SD {2} /ST {3} /IT /F",
                TaskName(jobPath),
                tr.Replace("\"", "\\\""),
                due.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture),
                due.ToString("HH:mm", CultureInfo.InvariantCulture));

            RunQuiet("schtasks.exe", args);
        }

        private static void DeleteTask(string jobPath)
        {
            RunQuiet("schtasks.exe", "/Delete /TN \"" + TaskName(jobPath) + "\" /F");
        }

        private static void RunQuiet(string exe, string args)
        {
            try
            {
                var psi = new ProcessStartInfo(exe, args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (var p = Process.Start(psi))
                {
                    string output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                    p.WaitForExit(15000);
                    Log("schtasks [" + args + "] => " + output.Trim());
                }
            }
            catch (Exception ex)
            {
                Log("schtasks-failed: " + ex.Message);
            }
        }

        private static int WatchJob(string jobPath)
        {
            try
            {
                if (!File.Exists(jobPath))
                {
                    return 0;
                }

                var job = ReadJob(jobPath);
                DateTime due;
                if (!job.ContainsKey("due") ||
                    !DateTime.TryParse(job["due"], CultureInfo.InvariantCulture, DateTimeStyles.None, out due))
                {
                    Log("watch-bad-job: " + jobPath);
                    return 1;
                }

                while (DateTime.Now < due)
                {
                    if (!File.Exists(jobPath))
                    {
                        return 0;
                    }
                    double remaining = (due - DateTime.Now).TotalSeconds;
                    Thread.Sleep((int)Math.Max(200, Math.Min(15000, remaining * 1000)));
                }

                return RunJob(jobPath, true);
            }
            catch (Exception ex)
            {
                Log("watch-failed: " + ex.Message);
                return 1;
            }
        }

        private static int RunJob(string jobPath, bool fromWatcher)
        {
            if (!File.Exists(jobPath))
            {
                return 0;
            }

            try
            {
                var job = ReadJob(jobPath);
                DateTime due;
                if (job.ContainsKey("due") &&
                    DateTime.TryParse(job["due"], CultureInfo.InvariantCulture, DateTimeStyles.None, out due) &&
                    DateTime.Now < due)
                {
                    // 计划任务提前一分钟触发时不提前解密
                    Thread.Sleep((int)Math.Max(500, (due - DateTime.Now).TotalMilliseconds) + 500);
                }

                string enc = job.ContainsKey("enc") ? job["enc"] : null;
                string plain = job.ContainsKey("origin") ? job["origin"] : null;
                string pwd = job.ContainsKey("pwd") ? UnprotectString(job["pwd"]) : null;
                string type = job.ContainsKey("type") ? job["type"] : "decrypt";

                if (type == "reencrypt")
                {
                    return ReEncryptJob(jobPath, plain, enc, pwd, fromWatcher);
                }

                if (enc == null || pwd == null || !File.Exists(enc))
                {
                    Log("job-missing-file: " + jobPath + " enc=" + enc);
                    Cleanup(jobPath);
                    return 0;
                }

                bool ok = RunVerb(enc, DecryptVerb, IntPtr.Zero, pwd, EditDecPwd, new int[] { EditDecPwd });
                Log("auto-decrypt " + (ok ? "OK" : "FAILED") + ": " + enc + (fromWatcher ? " (watcher)" : " (task)"));

                if (ok)
                {
                    Cleanup(jobPath);
                    return 0;
                }

                return 1;
            }
            catch (Exception ex)
            {
                Log("run-job-failed: " + ex.Message);
                return 1;
            }
        }

        /// <summary>
        /// 临时解密到期：把明文重新加密成 .ENC，然后删除磁盘上的明文。
        /// </summary>
        private static int ReEncryptJob(string jobPath, string plain, string encHint, string pwd, bool fromWatcher)
        {
            if (plain == null || pwd == null)
            {
                Log("reencrypt-bad-job: " + jobPath);
                Cleanup(jobPath);
                return 1;
            }

            if (!File.Exists(plain))
            {
                // 明文已被用户自己挪走/删掉，没什么可做的
                Log("reencrypt-no-plain: " + plain);
                Cleanup(jobPath);
                return 0;
            }

            bool ok = RunVerb(plain, EncryptVerb, IntPtr.Zero, pwd, EditEncPwd, new int[] { EditEncPwd, EditEncPwd2 });
            Log("auto-reencrypt " + (ok ? "OK" : "FAILED") + ": " + plain + (fromWatcher ? " (watcher)" : " (task)"));

            if (!ok)
            {
                return 1;
            }

            // EA-Key 加密后会移除原文件；若仍存在则主动删除，避免明文留在磁盘
            try
            {
                if (File.Exists(plain))
                {
                    File.Delete(plain);
                    Log("reencrypt-removed-plain: " + plain);
                }
            }
            catch (Exception ex)
            {
                Log("reencrypt-delete-failed: " + ex.Message);
                return 1;
            }

            Cleanup(jobPath);
            return 0;
        }

        private static void Cleanup(string jobPath)
        {
            try
            {
                DeleteTask(jobPath);
                if (File.Exists(jobPath))
                {
                    File.Delete(jobPath);
                }
            }
            catch (Exception ex)
            {
                Log("cleanup-failed: " + ex.Message);
            }
        }

        private static void Log(string message)
        {
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "EAKeyX64",
                    "logs");
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".log");
                File.AppendAllText(
                    file,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + message + "\r\n",
                    new UTF8Encoding(false));
            }
            catch
            {
                // 日志失败不影响主流程
            }
        }

        // ------------------------------------------------------------------
        // Shell 动词调用（可选自动填密码）
        // ------------------------------------------------------------------

        private static bool RunVerb(string file, string verbName, IntPtr unused, string password, int primaryEdit, int[] editIds)
        {
            string dir = Path.GetDirectoryName(file);
            string name = Path.GetFileName(file);
            if (string.IsNullOrEmpty(dir))
            {
                dir = Directory.GetCurrentDirectory();
            }

            object shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            object folder = Invoke(shell, "NameSpace", dir);
            if (folder == null)
            {
                throw new InvalidOperationException("无法打开目录：" + dir);
            }

            object item = Invoke(folder, "ParseName", name);
            if (item == null)
            {
                throw new InvalidOperationException("无法解析项目：" + name);
            }

            object verbs = Invoke(item, "Verbs");
            object hit = FindVerb(verbs, verbName);
            if (hit == null)
            {
                return false;
            }

            if (password == null)
            {
                // 手动模式：DoIt() 阻塞到对话框关闭，由用户自己输入
                Invoke(hit, "DoIt");
                return true;
            }

            // 关键：DoIt() 必须留在主线程执行。32 位 in-proc 扩展在这个线程上弹出模态框，
            // 换个后台线程调用时对话框不会正常创建；因此由后台线程负责填密码。
            bool filled = false;
            var filler = new Thread(delegate ()
            {
                filled = AutoFillDialog(password, editIds, 30000);
            });
            filler.IsBackground = true;
            filler.Start();

            Log("autofill-begin: " + file + " edits=" + string.Join(",", Array.ConvertAll(editIds, delegate (int v) { return v.ToString(); })));

            Invoke(hit, "DoIt");

            Log("doit-returned: " + file);
            filler.Join(5000);

            if (!filled)
            {
                // 自动化没成功时不吞掉用户的请求：对话框仍开着，用户可手动输入
                Log("autofill-timeout: " + file);
            }

            return filled;
        }

        private static bool AutoFillDialog(string password, int[] editIds, int timeoutMs)
        {
            int waited = 0;
            while (waited < timeoutMs)
            {
                IntPtr dlg = FindPasswordWindow(editIds);
                if (dlg != IntPtr.Zero)
                {
                    Log("dialog-found: " + dlg + " waited=" + waited);
                    if (TryFill(dlg, password, editIds))
                    {
                        Log("autofill-done");
                        return true;
                    }
                }
                Thread.Sleep(200);
                waited += 200;
            }
            return false;
        }

        private static bool TryFill(IntPtr dlg, string password, int[] editIds)
        {
            var edits = new Dictionary<int, IntPtr>();
            var buttons = new Dictionary<int, IntPtr>();

            EnumChildWindows(dlg, delegate (IntPtr h, IntPtr l)
            {
                int id = GetDlgCtrlID(h);
                var cls = new StringBuilder(64);
                GetClassName(h, cls, cls.Capacity);
                string cn = cls.ToString();
                if (cn.StartsWith("Edit", StringComparison.OrdinalIgnoreCase) && !edits.ContainsKey(id))
                {
                    edits[id] = h;
                }
                else if (cn.StartsWith("Button", StringComparison.OrdinalIgnoreCase) && !buttons.ContainsKey(id))
                {
                    buttons[id] = h;
                }
                return true;
            }, IntPtr.Zero);

            foreach (int want in editIds)
            {
                if (!edits.ContainsKey(want))
                {
                    return false;
                }
            }

            foreach (int want in editIds)
            {
                SetWindowText(edits[want], password);
                Thread.Sleep(60);
            }

            IntPtr ok = IntPtr.Zero;
            if (buttons.ContainsKey(ButtonOk))
            {
                ok = buttons[ButtonOk];
            }
            else if (buttons.Count > 0)
            {
                foreach (var kv in buttons)
                {
                    ok = kv.Value;
                    break;
                }
            }

            if (ok == IntPtr.Zero)
            {
                return false;
            }

            SendMessage(ok, BM_CLICK, IntPtr.Zero, IntPtr.Zero);
            Thread.Sleep(400);
            return true;
        }

        private static IntPtr FindPasswordWindow(int[] editIds)
        {
            IntPtr found = IntPtr.Zero;

            EnumWindows(delegate (IntPtr h, IntPtr l)
            {
                if (!IsWindowVisible(h))
                {
                    return true;
                }

                int pid;
                GetWindowThreadProcessId(h, out pid);
                if (!IsEAKeyProcess(pid))
                {
                    return true;
                }

                bool has = false;
                EnumChildWindows(h, delegate (IntPtr c, IntPtr l2)
                {
                    int id = GetDlgCtrlID(c);
                    foreach (int want in editIds)
                    {
                        if (id == want)
                        {
                            var cls = new StringBuilder(64);
                            GetClassName(c, cls, cls.Capacity);
                            if (cls.ToString().StartsWith("Edit", StringComparison.OrdinalIgnoreCase))
                            {
                                has = true;
                                return false;
                            }
                        }
                    }
                    return true;
                }, IntPtr.Zero);

                if (has)
                {
                    found = h;
                    return false;
                }

                return true;
            }, IntPtr.Zero);

            return found;
        }

        private static bool IsEAKeyProcess(int pid)
        {
            // 32 位 in-proc shell 扩展会在本进程内弹出密码框，因此先认自己
            if (pid == Process.GetCurrentProcess().Id)
            {
                return true;
            }

            try
            {
                var p = Process.GetProcessById(pid);
                return p.ProcessName.StartsWith("EA-Key", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        // ------------------------------------------------------------------
        // 基础工具
        // ------------------------------------------------------------------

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
            MessageBox.Show(message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private static void Fail(bool quiet, string message)
        {
            Log("error: " + message);
            if (!quiet)
            {
                ShowError(message);
            }
        }

        // ------------------------------------------------------------------
        // Win32
        // ------------------------------------------------------------------

        private const int BM_CLICK = 0x00F5;

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumChildWindows(IntPtr parent, EnumWindowsProc callback, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int GetWindowThreadProcessId(IntPtr hWnd, out int pid);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder name, int maxCount);

        [DllImport("user32.dll")]
        private static extern int GetDlgCtrlID(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool SetWindowText(IntPtr hWnd, string text);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    }
}
