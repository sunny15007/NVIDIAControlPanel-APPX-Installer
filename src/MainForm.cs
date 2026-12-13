using System;
using System.Drawing;
using System.Drawing.Text;
using System.Reflection;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NvidiaPanelTool
{
    public class MainForm : Form
    {
        private readonly Logger _logger = new Logger();
        private EnvResult _env;

        private GroupBox _grpEnv;
        private readonly string[] _nameText = new string[4];
        private readonly string[] _valText = new string[4];
        private readonly Color[] _valColor = new Color[4];

        private GroupBox _grpOps;
        private Button _btnCheck, _btnInstall, _btnFwOn, _btnFwOff, _btnNvOn, _btnNvOff;

        private GroupBox _grpLog;
        private TextBox _txtLog;

        private Button _btnLang;
        private LinkLabel _lnkHelp, _lnkAbout;

        private readonly StringBuilder _logBuffer = new StringBuilder();
        private string _viewMode = "log";

        private static readonly Color CBlue = Color.FromArgb(0, 120, 215);       // [颜色] 检测按钮
        private static readonly Color CGreen = Color.FromArgb(46, 160, 67);      // [颜色] 安装按钮
        private static readonly Color CGray = Color.FromArgb(168, 168, 168);     // [颜色] 按钮禁用
        private static readonly Color COk = Color.FromArgb(30, 123, 30);         // [颜色] 正常状态
        private static readonly Color CBad = Color.FromArgb(176, 0, 32);         // [颜色] 异常状态
        private static readonly Color CUnknown = Color.FromArgb(128, 128, 128);  // [颜色] 未检测
        private static readonly Color CLink = Color.FromArgb(0, 120, 215);       // [颜色] 链接文字

        private const string FontName = "Microsoft YaHei";                       // [字体] 界面字体
        private const float FontSize = 9F;                                       // [字体] 正文字号
        private const int WinWidth = 360;                                        // [尺寸] 客户区宽
        private const int WinHeight = 470;                                       // [尺寸] 客户区高

        public MainForm()
        {
            BuildUi();
            ApplyLanguage();
            SetInitialState();

            _logger.LineWritten += OnLogLine;
            _logger.Write(Lang.T("LogStart", AppVersion));
            _logger.Write(Lang.T("HintCheckFirst"));
        }

        private static string AppVersion
        {
            get
            {
                try
                {
                    var v = Assembly.GetExecutingAssembly().GetName().Version;
                    return v.Major + "." + v.Minor + "." + v.Build;
                }
                catch { return "1.0.2"; }
            }
        }

        private void BuildUi()
        {
            SuspendLayout();

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(WinWidth, WinHeight);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimumSize = new Size(376, 508);                                // [尺寸] 窗口最小尺寸
            DoubleBuffered = true;
            Font = new Font(FontName, FontSize);
            Text = "NVIDIA Control Panel APPX Installer";
            LoadAppIcon();

            _grpEnv = new GroupBox();
            _grpEnv.Location = new Point(10, 10);
            _grpEnv.Size = new Size(340, 130);                               // [尺寸] 环境状态组
            _grpEnv.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _grpEnv.Paint += GrpEnv_Paint;
            Controls.Add(_grpEnv);

            _grpOps = new GroupBox();
            _grpOps.Location = new Point(10, 146);
            _grpOps.Size = new Size(340, 140);                               // [尺寸] 操作组
            _grpOps.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_grpOps);

            _btnCheck = NewOpButton(BtnCheck_Click);
            StyleColorButton(_btnCheck, CBlue);
            _btnInstall = NewOpButton(BtnInstall_Click);
            StyleColorButton(_btnInstall, CGreen);
            _btnFwOn = NewOpButton(BtnFwOn_Click);
            _btnFwOff = NewOpButton(BtnFwOff_Click);
            _btnNvOn = NewOpButton(BtnNvOn_Click);
            _btnNvOff = NewOpButton(BtnNvOff_Click);

            _grpOps.Controls.AddRange(new Control[] {
                _btnCheck, _btnInstall, _btnFwOn, _btnFwOff, _btnNvOn, _btnNvOff });

            _grpLog = new GroupBox();
            _grpLog.Location = new Point(10, 292);
            _grpLog.Size = new Size(340, 130);                               // [尺寸] 日志组
            _grpLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_grpLog);

            _txtLog = new TextBox();
            _txtLog.Location = new Point(8, 20);
            _txtLog.Size = new Size(324, 102);                               // [尺寸] 日志框
            _txtLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _txtLog.Multiline = true;
            _txtLog.ReadOnly = true;
            _txtLog.ScrollBars = ScrollBars.Vertical;
            _txtLog.BackColor = Color.White;
            _txtLog.Font = new Font("Consolas", 8F);                         // [字体] 日志字体
            _grpLog.Controls.Add(_txtLog);

            _btnLang = new Button();
            _btnLang.Location = new Point(10, 432);
            _btnLang.Size = new Size(100, 26);                               // [尺寸] 语言按钮
            _btnLang.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _btnLang.Click += BtnLang_Click;
            Controls.Add(_btnLang);

            _lnkHelp = new LinkLabel();
            _lnkHelp.Location = new Point(240, 436);
            _lnkHelp.AutoSize = true;
            _lnkHelp.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _lnkHelp.LinkColor = CLink;
            _lnkHelp.ActiveLinkColor = Darken(CLink);
            _lnkHelp.LinkBehavior = LinkBehavior.HoverUnderline;
            _lnkHelp.Cursor = Cursors.Hand;
            _lnkHelp.Click += BtnHelp_Click;
            Controls.Add(_lnkHelp);

            _lnkAbout = new LinkLabel();
            _lnkAbout.Location = new Point(292, 436);
            _lnkAbout.AutoSize = true;
            _lnkAbout.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _lnkAbout.LinkColor = CLink;
            _lnkAbout.ActiveLinkColor = Darken(CLink);
            _lnkAbout.LinkBehavior = LinkBehavior.HoverUnderline;
            _lnkAbout.Cursor = Cursors.Hand;
            _lnkAbout.Click += BtnAbout_Click;
            Controls.Add(_lnkAbout);

            ResumeLayout(false);
        }

        private static Button NewOpButton(EventHandler handler)
        {
            var b = new Button();
            b.Size = new Size(100, 28);                                      // [尺寸] 操作按钮
            b.Click += handler;
            return b;
        }

        /// <summary>按文字实测宽度设定按钮宽度，不再统一拉长。</summary>
        private static void FitButtonWidth(Button b, int minWidth)
        {
            var sz = TextRenderer.MeasureText(b.Text, b.Font);
            b.Width = Math.Max(sz.Width + 26, minWidth);
        }

        private void RelayoutButtons()
        {
            LayoutRow(24, _btnCheck, _btnInstall);
            LayoutRow(62, _btnFwOn, _btnFwOff);
            LayoutRow(100, _btnNvOn, _btnNvOff);
        }

        private static void LayoutRow(int y, Button left, Button right)
        {
            int x = 10;
            FitButtonWidth(left, 80);
            left.Location = new Point(x, y);
            x += left.Width + 8;
            FitButtonWidth(right, 80);
            right.Location = new Point(x, y);
        }

        /// <summary>状态区自绘：位置由代码指定，不经 Label 的布局与对齐逻辑。</summary>
        private void GrpEnv_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            float s = g.DpiX / 96f;

            // 按名称实际宽度决定值列起点，避免中英文切换后重叠
            float nameWidth = 0;
            for (int i = 0; i < 4; i++)
            {
                if (string.IsNullOrEmpty(_nameText[i])) continue;
                var sz = g.MeasureString(_nameText[i], Font);
                if (sz.Width > nameWidth) nameWidth = sz.Width;
            }

            float nameX = 12 * s;
            float valX = nameX + nameWidth + 10 * s;

            for (int i = 0; i < 4; i++)
            {
                float y = (24 + i * 28) * s;
                if (!string.IsNullOrEmpty(_nameText[i]))
                    g.DrawString(_nameText[i], Font, SystemBrushes.ControlText, nameX, y);

                if (!string.IsNullOrEmpty(_valText[i]))
                {
                    using (var br = new SolidBrush(_valColor[i]))
                        g.DrawString(_valText[i], Font, br, valX, y);
                }
            }
        }

        private static Color Darken(Color c)
        {
            return Color.FromArgb(c.R * 3 / 4, c.G * 3 / 4, c.B * 3 / 4);
        }

        private static void StyleColorButton(Button b, Color baseColor)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.UseVisualStyleBackColor = false;
            b.BackColor = baseColor;
            b.ForeColor = Color.White;
            b.FlatAppearance.MouseOverBackColor = baseColor;
            b.FlatAppearance.MouseDownBackColor = Darken(baseColor);
            b.Tag = baseColor;
        }

        private static void SetColorButton(Button b, bool enabled)
        {
            b.Enabled = enabled;
            var baseColor = (Color)b.Tag;
            b.BackColor = enabled ? baseColor : CGray;
            b.ForeColor = Color.White;
        }

        private void LoadAppIcon()
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                foreach (var name in asm.GetManifestResourceNames())
                {
                    if (name.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
                    {
                        using (var s = asm.GetManifestResourceStream(name))
                        {
                            if (s != null) Icon = new Icon(s);
                        }
                        break;
                    }
                }
            }
            catch { }
        }

        // ---------------- 语言与状态 ----------------

        private void ApplyLanguage()
        {
            Text = Lang.T("AppTitle", AppVersion);

            _grpEnv.Text = Lang.T("GroupEnv");
            _grpOps.Text = Lang.T("GroupOps");
            _grpLog.Text = Lang.T("GroupLog");

            _nameText[0] = Lang.T("LblDriver");
            _nameText[1] = Lang.T("LblNvSvc");
            _nameText[2] = Lang.T("LblFirewall");
            _nameText[3] = Lang.T("LblPanel");

            _btnCheck.Text = (_env == null) ? Lang.T("BtnCheck") : Lang.T("BtnRecheck");
            bool installed = _env != null && _env.PanelInstalled;
            _btnInstall.Text = installed ? Lang.T("BtnReinstall") : Lang.T("BtnInstall");
            _btnFwOn.Text = Lang.T("BtnFwOn");
            _btnFwOff.Text = Lang.T("BtnFwOff");
            _btnNvOn.Text = Lang.T("BtnNvOn");
            _btnNvOff.Text = Lang.T("BtnNvOff");

            _btnLang.Text = Lang.T("LangSwitch");
            _lnkHelp.Text = Lang.T("BtnHelp");
            _lnkAbout.Text = Lang.T("BtnAbout");

            RelayoutButtons();

            if (_env == null) SetInitialState();
            else ApplyResult(_env);

            _grpEnv.Invalidate();
        }

        private void SetInitialState()
        {
            for (int i = 0; i < 4; i++)
            {
                _valText[i] = Lang.T("Unknown");
                _valColor[i] = CUnknown;
            }
            _grpEnv.Invalidate();

            SetColorButton(_btnCheck, true);
            SetColorButton(_btnInstall, false);
            _btnFwOn.Enabled = false;
            _btnFwOff.Enabled = false;
            _btnNvOn.Enabled = false;
            _btnNvOff.Enabled = false;
        }

        private void ApplyResult(EnvResult r)
        {
            if (r == null) return;

            bool fwRun = r.FwStatus == ServiceControllerStatus.Running;
            bool nvRun = r.NvStatus == ServiceControllerStatus.Running;
            bool nvExists = r.NvStatus != null;

            if (r.HasNvidiaGpu)
            {
                _valText[0] = r.GpuShortName + "  ·  " + r.GpuDriver;
                _valColor[0] = COk;
            }
            else
            {
                _valText[0] = Lang.T("NotNvidia");
                _valColor[0] = CBad;
            }

            _valText[1] = nvRun ? Lang.T("Running") : Lang.T("NotRunning");
            _valColor[1] = nvRun ? COk : CBad;

            _valText[2] = fwRun ? Lang.T("Running") : Lang.T("NotRunning");
            _valColor[2] = fwRun ? COk : CBad;

            _valText[3] = r.PanelInstalled
                ? Lang.T("Installed") + "  ·  " + r.PanelVersion
                : Lang.T("NotInstalled");
            _valColor[3] = r.PanelInstalled ? COk : CUnknown;

            _grpEnv.Invalidate();

            _btnCheck.Text = Lang.T("BtnRecheck");
            _btnInstall.Text = r.PanelInstalled ? Lang.T("BtnReinstall") : Lang.T("BtnInstall");
            SetColorButton(_btnInstall, r.CanInstall);
            RelayoutButtons();

            _btnFwOn.Enabled = !fwRun;
            _btnFwOff.Enabled = fwRun;
            _btnNvOn.Enabled = nvExists && !nvRun;
            _btnNvOff.Enabled = nvExists && nvRun;
        }

        private void SetBusy(bool busy)
        {
            if (busy)
            {
                _btnCheck.Enabled = false;
                SetColorButton(_btnInstall, false);
                _btnFwOn.Enabled = false;
                _btnFwOff.Enabled = false;
                _btnNvOn.Enabled = false;
                _btnNvOff.Enabled = false;
            }
            else
            {
                SetColorButton(_btnCheck, true);
                ApplyResult(_env);
            }
        }

        private void OnLogLine(string line)
        {
            _logBuffer.AppendLine(line);
            if (_viewMode != "log") return;

            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string>(AppendLogLine), line); } catch { }
                return;
            }
            AppendLogLine(line);
        }

        private void AppendLogLine(string line)
        {
            _txtLog.AppendText(line + Environment.NewLine);
            _txtLog.SelectionStart = _txtLog.TextLength;
            _txtLog.ScrollToCaret();
        }

        private void ShowLog()
        {
            _viewMode = "log";
            _txtLog.Text = _logBuffer.ToString();
            _txtLog.SelectionStart = _txtLog.TextLength;
            _txtLog.ScrollToCaret();
        }

        // ---------------- 事件 ----------------

        private async void BtnCheck_Click(object sender, EventArgs e)
        {
            SetBusy(true);
            ShowLog();
            _txtLog.Clear();
            _logBuffer.Clear();
            try
            {
                _env = await Task.Run(() => EnvironmentChecker.Check(_logger));
                ApplyResult(_env);
            }
            catch (Exception ex)
            {
                _logger.Write(ex.Message);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async void BtnInstall_Click(object sender, EventArgs e)
        {
            if (_env == null || !_env.CanInstall) return;

            SetBusy(true);
            ShowLog();
            _logger.Write(Lang.T("LogInstallBegin"));
            bool ok = false;
            string error = null;
            try
            {
                await Task.Run(() =>
                {
                    string err;
                    ok = PackageInstaller.Install(_logger, out err);
                    error = err;
                });

                _env = await Task.Run(() => EnvironmentChecker.Check(_logger, true));
                ApplyResult(_env);

                if (ok)
                    MessageBox.Show(Lang.T("MsgInstallOk", _env.PanelVersion), Lang.T("MsgTitle"),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    MessageBox.Show(Lang.T("MsgInstallFail", error ?? "unknown"), Lang.T("MsgTitle"),
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                _logger.Write(Lang.T("LogInstallFail", ex.Message));
                MessageBox.Show(Lang.T("MsgInstallFail", ex.Message), Lang.T("MsgTitle"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async void BtnFwOn_Click(object sender, EventArgs e)
        {
            SetBusy(true);
            ShowLog();
            _logger.Write(Lang.T("LogFwOn"));
            bool ok = false;
            string error = null;
            try
            {
                await Task.Run(() => { ok = EnableFirewall(out error); });
                _env = await Task.Run(() => EnvironmentChecker.Check(_logger, true));
                ApplyResult(_env);

                if (ok)
                    MessageBox.Show(Lang.T("MsgFwEnabled"), Lang.T("MsgTitle"),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    MessageBox.Show(Lang.T("MsgSetFail", error ?? "unknown"), Lang.T("MsgTitle"),
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { SetBusy(false); }
        }

        private async void BtnFwOff_Click(object sender, EventArgs e)
        {
            var r = MessageBox.Show(
                Lang.T("LogConfirmOff", Lang.T("LblFirewall")) + Environment.NewLine +
                Lang.T("MsgFwOffConfirm"),
                Lang.T("ConfirmTitle"), MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
            if (r != DialogResult.OK) return;

            SetBusy(true);
            ShowLog();
            _logger.Write(Lang.T("LogFwOff"));
            bool ok = false;
            string error = null;
            try
            {
                await Task.Run(() => { ok = DisableFirewall(out error); });
                _env = await Task.Run(() => EnvironmentChecker.Check(_logger, true));
                ApplyResult(_env);

                if (ok)
                    MessageBox.Show(Lang.T("MsgFwDisabled"), Lang.T("MsgTitle"),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    MessageBox.Show(Lang.T("MsgSetFail", error ?? "unknown"), Lang.T("MsgTitle"),
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { SetBusy(false); }
        }

        private async void BtnNvOn_Click(object sender, EventArgs e)
        {
            SetBusy(true);
            ShowLog();
            _logger.Write(Lang.T("LogNvOn"));
            bool ok = false;
            try
            {
                await Task.Run(() =>
                {
                    string err;
                    bool a = ServiceManager.SetStartValue(ServiceManager.NvDisplay, 2, out err);
                    bool b = false;
                    if (a) b = ServiceManager.Start(ServiceManager.NvDisplay, out err);
                    if (!b)
                    {
                        // 未能即时生效，写注册表兜底，重启后按自动启动拉起
                        ServiceManager.SetStartValueDirect(ServiceManager.NvDisplay, 2, out err);
                    }
                    ok = b;
                });
                _env = await Task.Run(() => EnvironmentChecker.Check(_logger, true));
                ApplyResult(_env);

                if (ok)
                    MessageBox.Show(Lang.T("MsgNvStartOk"), Lang.T("MsgTitle"),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    MessageBox.Show(Lang.T("MsgNvStartFail"), Lang.T("MsgTitle"),
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { SetBusy(false); }
        }

        private async void BtnNvOff_Click(object sender, EventArgs e)
        {
            SetBusy(true);
            ShowLog();
            _logger.Write(Lang.T("LogNvOff"));
            bool ok = false;
            try
            {
                await Task.Run(() =>
                {
                    string err;
                    bool a = ServiceManager.Stop(ServiceManager.NvDisplay, out err);
                    bool b = false;
                    if (a) b = ServiceManager.SetStartValue(ServiceManager.NvDisplay, 3, out err);
                    if (!(a && b))
                    {
                        // 停止或改启动类型未能即时生效，写注册表兜底，重启后生效
                        ServiceManager.SetStartValueDirect(ServiceManager.NvDisplay, 3, out err);
                    }
                    ok = a && b;
                });
                _env = await Task.Run(() => EnvironmentChecker.Check(_logger, true));
                ApplyResult(_env);

                if (ok)
                    MessageBox.Show(Lang.T("MsgNvStopOk"), Lang.T("MsgTitle"),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    MessageBox.Show(Lang.T("MsgNvStopFail"), Lang.T("MsgTitle"),
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { SetBusy(false); }
        }

        private async void BtnLang_Click(object sender, EventArgs e)
        {
            Lang.Current = Lang.IsZh ? "en" : "zh";
            ApplyLanguage();

            // 日志区整体换成新语言：清空后重写启动行与提示行
            _logBuffer.Clear();
            _txtLog.Clear();
            _logger.Write(Lang.T("LogStart", AppVersion));
            _logger.Write(Lang.T("HintCheckFirst"));

            // 已检测过则重跑一次，让检测记录也用新语言输出
            if (_env != null)
            {
                SetBusy(true);
                try
                {
                    _env = await Task.Run(() => EnvironmentChecker.Check(_logger, false));
                    ApplyResult(_env);
                }
                finally { SetBusy(false); }
            }
        }

        private void BtnHelp_Click(object sender, EventArgs e)
        {
            MessageBox.Show(Lang.T("MsgHelp"), Lang.T("BtnHelp"),
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnAbout_Click(object sender, EventArgs e)
        {
            MessageBox.Show(Lang.T("MsgAbout", AppVersion), Lang.T("BtnAbout"),
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // ---------------- 服务操作 ----------------

        private bool EnableFirewall(out string error)
        {
            error = null;
            string err;

            if (ServiceManager.GetStatus(ServiceManager.Bfe) != ServiceControllerStatus.Running)
            {
                _logger.Write(Lang.T("LogBfeFirst"));
                ServiceManager.SetStartValueDirect(ServiceManager.Bfe, 2, out err);
                ServiceManager.Start(ServiceManager.Bfe, out err);
            }

            if (!ServiceManager.SetStartValueDirect(ServiceManager.Mpssvc, 2, out err))
            {
                error = err ?? "unknown";
                _logger.Write(Lang.T("LogSetFail", error));
                return false;
            }
            _logger.Write(Lang.T("LogFwNeedRestart"));
            return true;
        }

        private bool DisableFirewall(out string error)
        {
            error = null;
            string err;
            if (!ServiceManager.SetStartValueDirect(ServiceManager.Mpssvc, 4, out err))
            {
                error = err ?? "unknown";
                _logger.Write(Lang.T("LogSetFail", error));
                return false;
            }
            _logger.Write(Lang.T("LogFwDisabledOk"));
            return true;
        }
    }
}
