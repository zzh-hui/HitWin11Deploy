using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace HitWin11Deploy
{
    public class MainForm : Form
    {
        private List<AppItem> items;
        private List<CheckBox> checks;
        private string[] groups;
        private string currentGroup;

        private Panel navPanel;
        private Panel contentPanel;
        private Label lblTitle;
        private Label lblHint;
        private RichTextBox logBox;
        private ProgressBar bar;
        private Button btnDeploy, btnCancel, btnOpenDir, btnAll, btnNone;
        private Deployer deployer;
        private Thread worker;
        private string outputDir;
        private string outputDisplay;

        // 配色
        private static readonly Color BG = Color.FromArgb(245, 247, 250);
        private static readonly Color NAV = Color.FromArgb(30, 41, 59);
        private static readonly Color NAV_SEL = Color.FromArgb(59, 130, 246);
        private static readonly Color CARD = Color.White;
        private static readonly Color TEXT = Color.FromArgb(30, 41, 59);
        private static readonly Color MUTED = Color.FromArgb(100, 116, 139);
        private static readonly Color ACCENT = Color.FromArgb(37, 99, 235);

        public MainForm()
        {
            items = Catalog.Build();
            groups = new string[] { "系统图标", "常用软件", "教学软件", "实用工具", "系统设置", "驱动" };
            currentGroup = groups[0];
            outputDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "HitWin11Deploy_下载");
            outputDisplay = @"桌面\" + Path.GetFileName(outputDir);

            Text = "HitWin11Deploy · Win11 常用应用部署工具";
            Size = new Size(980, 700);
            MinimumSize = new Size(820, 560);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BG;
            Font = new Font("Microsoft YaHei UI", 9F);

            BuildUI();
            ShowGroup(currentGroup);
            AppendLog("欢迎使用 HitWin11Deploy。绿色版，建议放在桌面运行，不要放进 Program Files。");
            AppendLog("只下载你勾选的项目，不会自动安装；卸载把 Uninstall-HitWin11Deploy.bat 和 exe 放同一目录双击。");
            AppendLog("下载目录：" + outputDisplay + "（点「打开下载目录」可直接打开）");
            if (!NativeMethods.IsAdministrator())
                AppendLog("提示：系统设置 / 生成的部分脚本需要管理员权限，建议右键「以管理员身份运行」本工具。");
        }

        private void BuildUI()
        {
            // 顶部标题区
            var header = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = Color.White };
            lblTitle = new Label
            {
                Text = "HitWin11Deploy",
                Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold),
                ForeColor = TEXT, Left = 22, Top = 12, AutoSize = true
            };
            lblHint = new Label
            {
                Text = "绿色版，建议放在桌面运行 · 勾选项目后点「开始部署」，默认不勾选、不会自动下载。",
                Font = new Font("Microsoft YaHei UI", 9F),
                ForeColor = ACCENT, Left = 24, Top = 50, AutoSize = true
            };
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblHint);

            // 左侧导航
            navPanel = new Panel { Dock = DockStyle.Left, Width = 190, BackColor = NAV };
            int y = 18;
            var navLabel = new Label { Text = "分类", ForeColor = Color.FromArgb(148, 163, 184), Left = 20, Top = y, AutoSize = true, Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold) };
            navPanel.Controls.Add(navLabel);
            y += 34;
            foreach (var g in groups)
            {
                var b = new Button
                {
                    Text = "  " + g,
                    Dock = DockStyle.None,
                    Left = 10, Top = y, Width = 170, Height = 40,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = g == currentGroup ? NAV_SEL : NAV,
                    ForeColor = Color.White,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Font = new Font("Microsoft YaHei UI", 10F),
                    Cursor = Cursors.Hand,
                    Tag = g
                };
                b.FlatAppearance.BorderSize = 0;
                b.Click += Nav_Click;
                navPanel.Controls.Add(b);
                y += 46;
            }

            // 右侧内容
            contentPanel = new Panel { Dock = DockStyle.Fill, BackColor = BG, AutoScroll = true, Padding = new Padding(18, 14, 18, 14) };

            // 底部操作区
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 190, BackColor = Color.White, Padding = new Padding(14, 10, 14, 10) };

            var toolRow = new Panel { Dock = DockStyle.Top, Height = 34 };
            btnAll = MakeSmallButton("全选本页", 0);
            btnNone = MakeSmallButton("清空本页", 92);
            btnOpenDir = MakeSmallButton("打开下载目录", 184);
            btnAll.Click += (s, e) => SetPageChecked(true);
            btnNone.Click += (s, e) => SetPageChecked(false);
            btnOpenDir.Click += (s, e) => { Directory.CreateDirectory(outputDir); Process.Start(new ProcessStartInfo(outputDir) { UseShellExecute = true }); };
            toolRow.Controls.Add(btnAll); toolRow.Controls.Add(btnNone); toolRow.Controls.Add(btnOpenDir);

            bar = new ProgressBar { Dock = DockStyle.Bottom, Height = 14, Style = ProgressBarStyle.Continuous };

            logBox = new RichTextBox
            {
                Dock = DockStyle.Fill,
                WordWrap = true,
                ReadOnly = true,
                ScrollBars = RichTextBoxScrollBars.ForcedVertical,
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = TEXT,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 9F),
                DetectUrls = false
            };

            var btnRow = new Panel { Dock = DockStyle.Bottom, Height = 44 };
            btnDeploy = new Button
            {
                Text = "开始部署",
                BackColor = ACCENT, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
                Width = 130, Height = 34, Left = 0, Top = 5, Cursor = Cursors.Hand,
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold)
            };
            btnDeploy.FlatAppearance.BorderSize = 0;
            btnDeploy.Click += BtnDeploy_Click;
            btnCancel = new Button
            {
                Text = "取消", BackColor = Color.FromArgb(226, 232, 240), ForeColor = TEXT,
                FlatStyle = FlatStyle.Flat, Width = 90, Height = 34, Left = 140, Top = 5,
                Cursor = Cursors.Hand, Enabled = false
            };
            btnCancel.FlatAppearance.BorderSize = 0;
            btnCancel.Click += (s, e) => { if (deployer != null) deployer.Cancel(); };
            btnRow.Controls.Add(btnDeploy);
            btnRow.Controls.Add(btnCancel);

            bottom.Controls.Add(logBox);
            bottom.Controls.Add(btnRow);
            bottom.Controls.Add(toolRow);
            bottom.Controls.Add(bar);

            Controls.Add(contentPanel);
            Controls.Add(navPanel);
            Controls.Add(bottom);
            Controls.Add(header);
        }

        private Button MakeSmallButton(string text, int left)
        {
            var b = new Button
            {
                Text = text, Left = left, Top = 2, Width = 88, Height = 28,
                FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = TEXT, Font = new Font("Microsoft YaHei UI", 9F), Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            return b;
        }

        private void Nav_Click(object sender, EventArgs e)
        {
            var b = sender as Button;
            if (b == null) return;
            SyncChecksToState(); // 切页前先保存当前页勾选，避免丢失
            currentGroup = (string)b.Tag;
            foreach (Control c in navPanel.Controls)
            {
                var nb = c as Button;
                if (nb != null && nb.Tag != null)
                    nb.BackColor = (string)nb.Tag == currentGroup ? NAV_SEL : NAV;
            }
            ShowGroup(currentGroup);
        }

        private void ShowGroup(string group)
        {
            contentPanel.Controls.Clear();
            checks = new List<CheckBox>();
            var list = items.FindAll(i => i.Group == group);
            int top = 6;
            int cardWidth = contentPanel.ClientSize.Width - 40;
            var descFont = new Font("Microsoft YaHei UI", 9F);

            foreach (var it in list)
            {
                // 按像素宽度手动折行，卡片高度跟着行数走，避免长描述被裁掉
                string wrapped = WrapText(it.Desc, descFont, cardWidth - 110);
                int lines = 1;
                foreach (char c in wrapped) if (c == '\n') lines++;
                int descBottom = 38 + lines * 17;
                int h = descBottom + 12;
                if (it.Kind == AppKind.Driver) h = descBottom + 46;

                var card = new Panel
                {
                    Left = 0, Top = top, Width = cardWidth,
                    Height = h, BackColor = CARD,
                    BorderStyle = BorderStyle.None
                };
                card.Paint += CardPaint;

                var cb = new CheckBox
                {
                    Text = "", Left = 14, Top = 14, Width = 20, Height = 20,
                    Cursor = Cursors.Hand, Tag = it
                };
                // 默认全部不勾选；但切页回来时恢复此前勾选，避免跨页选择丢失
                bool saved;
                cb.Checked = checkedState.TryGetValue(it.Id, out saved) && saved;
                checks.Add(cb);
                card.Controls.Add(cb);

                var name = new Label
                {
                    Text = it.Name, Left = 44, Top = 12, AutoSize = true,
                    Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = TEXT
                };
                card.Controls.Add(name);

                var kindTag = new Label
                {
                    Text = KindText(it.Kind), Left = 44 + name.Width + 12, Top = 14, AutoSize = true,
                    Font = new Font("Microsoft YaHei UI", 8F), ForeColor = ACCENT, BackColor = Color.FromArgb(219, 234, 254)
                };
                card.Controls.Add(kindTag);

                var desc = new Label
                {
                    Text = wrapped, Left = 44, Top = 38,
                    AutoSize = true,
                    Font = descFont, ForeColor = MUTED
                };
                card.Controls.Add(desc);

                if (it.Kind == AppKind.Driver)
                {
                    var link = new LinkLabel
                    {
                        Text = "原帖：" + Catalog.DRIVER_POST,
                        Left = 44, Top = descBottom + 1, AutoSize = true,
                        Font = new Font("Microsoft YaHei UI", 8F)
                    };
                    link.Links.Add(0, link.Text.Length, Catalog.DRIVER_POST);
                    link.LinkClicked += (s, e) => Process.Start(new ProcessStartInfo(e.Link.LinkData.ToString()) { UseShellExecute = true });
                    card.Controls.Add(link);

                    var code = new Label
                    {
                        Text = "蓝奏云提取码：" + Catalog.DRIVER_CODE + "（已内置，部署时自动复制到剪贴板）",
                        Left = 44, Top = descBottom + 21, AutoSize = true, ForeColor = Color.FromArgb(220, 38, 38),
                        Font = new Font("Microsoft YaHei UI", 8F, FontStyle.Bold)
                    };
                    card.Controls.Add(code);
                }

                contentPanel.Controls.Add(card);
                top += h + 8;
            }

            if (list.Count == 0)
            {
                var empty = new Label { Text = "（此分类暂无项目）", Left = 10, Top = 10, AutoSize = true, ForeColor = MUTED };
                contentPanel.Controls.Add(empty);
            }
        }

        private static System.Drawing.Graphics measureG;

        private static float MeasureWidth(string s, Font f)
        {
            if (measureG == null) measureG = System.Drawing.Graphics.FromImage(new Bitmap(1, 1));
            return measureG.MeasureString(s, f).Width;
        }

        // 按像素宽度折行：不同字体/DPI 下自动换行结果不一致，长描述容易顶出卡片，这里自己算
        private static string WrapText(string text, Font font, int maxWidth)
        {
            if (string.IsNullOrEmpty(text) || maxWidth < 40) return text;
            var sb = new System.Text.StringBuilder();
            int start = 0, lastSpace = -1;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                // 只在西文单词之间断行，"0 秒" 这种数字加中文不拆开
                if (ch == ' ' && i + 1 < text.Length && text[i + 1] < 128) lastSpace = i;
                if (ch == '\n')
                {
                    sb.Append(text, start, i - start).Append('\n');
                    start = i + 1; lastSpace = -1;
                    continue;
                }
                if (i - start < 1) continue;
                if (MeasureWidth(text.Substring(start, i - start + 1), font) <= maxWidth) continue;

                int cut = (lastSpace > start) ? lastSpace : i;
                if (cut <= start) cut = i;
                sb.Append(text, start, cut - start).Append('\n');
                start = (cut < text.Length && text[cut] == ' ') ? cut + 1 : cut;
                lastSpace = -1;
                i = start - 1;
            }
            sb.Append(text, start, text.Length - start);
            return sb.ToString();
        }

        private void CardPaint(object sender, PaintEventArgs e)
        {
            var p = sender as Panel;
            if (p == null) return;
            using (var brush = new SolidBrush(Color.FromArgb(226, 232, 240)))
            using (var pen = new Pen(brush))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
            }
        }

        private string KindText(AppKind k)
        {
            switch (k)
            {
                case AppKind.Download: return " 官方直链下载 ";
                case AppKind.OpenPage: return " 打开官网手动下载 ";
                case AppKind.RegIcon: return " 系统图标开关 ";
                case AppKind.GenBat: return " 生成脚本 ";
                case AppKind.Shortcut: return " 创建快捷方式 ";
                case AppKind.FetchScript: return " 释放官方脚本到桌面 ";
                case AppKind.Driver: return " 驱动·蓝奏云 ";
                case AppKind.ToggleUpdate: return " 可选设置 ";
                default: return "";
            }
        }

        private void SetPageChecked(bool val)
        {
            if (checks == null) return;
            foreach (var cb in checks) cb.Checked = val;
            SyncChecksToState(); // 全选/清空后立刻落到全局状态，切页不丢
        }

        private List<AppItem> CollectChecked()
        {
            var result = new List<AppItem>();
            // 收集所有分组的勾选状态：当前页直接从 checks 读，其他页需要保留
            // 简化处理：用字典记录勾选状态
            foreach (var kv in checkedState)
                if (kv.Value) result.Add(items.Find(i => i.Id == kv.Key));
            result.RemoveAll(i => i == null);
            return result;
        }

        // 记录跨分组的勾选状态（CheckBox 随页面重建会丢失）
        private Dictionary<string, bool> checkedState = new Dictionary<string, bool>();

        private void SyncChecksToState()
        {
            if (checks == null) return;
            foreach (var cb in checks)
            {
                var it = cb.Tag as AppItem;
                if (it != null) checkedState[it.Id] = cb.Checked;
            }
        }

        private void BtnDeploy_Click(object sender, EventArgs e)
        {
            SyncChecksToState();
            var selected = CollectChecked();
            if (selected.Count == 0)
            {
                MessageBox.Show("你还没有勾选任何项目。\n本工具默认不勾选任何项，请先勾选需要的内容。",
                    "没有选中项目", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool hasDanger = selected.Exists(i => i.Critical);
            string names = "";
            foreach (var i in selected) names += "· " + i.Name + "\n";
            string confirm = "即将部署以下 " + selected.Count + " 项：\n\n" + names +
                "\n下载目录：" + outputDisplay +
                "\n\n注意：\n1) 「官方直链下载」会自动下载，「释放官方脚本到桌面」「创建快捷方式」会直接在桌面生成，其余会打开网页或生成脚本。\n" +
                "2) 不会自动安装任何软件，下载完请手动运行。\n" +
                "3) 驱动总裁使用吾爱破解免扫码版（蓝奏云），不使用官网版。";
            if (hasDanger)
                confirm += "\n\n⚠ 你勾选了「关闭 Windows 自动更新」——本工具只生成脚本，不会自动执行。";

            if (MessageBox.Show(confirm, "确认部署", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
                return;

            Directory.CreateDirectory(outputDir);
            btnDeploy.Enabled = false;
            btnCancel.Enabled = true;
            logBox.Clear();

            deployer = new Deployer(outputDir);
            deployer.Log += s => AppendLog(s);
            // 用字节级整体百分比驱动进度条：能实时反映下载进度，不再只有"第几个/共几个"跳变
            deployer.OverallPercent += p =>
            {
                if (bar.InvokeRequired) bar.BeginInvoke(new Action(() => SetBarPercent(p)));
                else SetBarPercent(p);
            };
            deployer.Finished += (ok, msg) =>
            {
                if (InvokeRequired) BeginInvoke(new Action(() => FinishUI(ok, msg)));
                else FinishUI(ok, msg);
            };

            worker = new Thread(() => deployer.Run(selected));
            worker.IsBackground = true;
            worker.Start();
        }

        // 进度条：显示真实字节级百分比；-1（总大小未知）时切到跑马灯，避免卡住的错觉
        private void SetBarPercent(int p)
        {
            if (p < 0)
            {
                if (bar.Style != ProgressBarStyle.Marquee)
                {
                    bar.Style = ProgressBarStyle.Marquee;
                    bar.MarqueeAnimationSpeed = 30;
                }
                return;
            }
            if (bar.Style != ProgressBarStyle.Continuous)
            {
                bar.Style = ProgressBarStyle.Continuous;
                bar.MarqueeAnimationSpeed = 0;
            }
            if (p > 100) p = 100;
            if (bar.Maximum != 100) bar.Maximum = 100;
            bar.Value = p;
        }

        private void FinishUI(bool ok, string msg)
        {
            btnDeploy.Enabled = true;
            btnCancel.Enabled = false;
            AppendLog(msg);
            MessageBox.Show(msg, ok ? "部署完成" : "部署结果",
                MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void AppendLog(string s)
        {
            if (logBox.InvokeRequired)
            {
                logBox.BeginInvoke(new Action(() => logBox.AppendText(s + Environment.NewLine)));
            }
            else
            {
                logBox.AppendText(s + Environment.NewLine);
            }
        }
    }
}
