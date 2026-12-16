using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace EspKeyboardStudio
{
    public sealed partial class MainForm
    {
        private bool _loading;
        private bool _started;
        private bool _reallyExit;
        private bool _cleanupDone;
        private bool _trayTipShown;
        private bool _hidePending;
        private bool _packageIdentity;
        private string _audioError = string.Empty;
        private string _lastDeviceTooltip = string.Empty;
        private string _lastAudioTooltip = string.Empty;
        private readonly RgbColor[] _previewColors = new RgbColor[KeyboardLayout.ExpectedLampCount];
        private readonly float[] _bandsBuffer = new float[SpectrumAnalyzer.BandCount];

        private void SetupRuntime()
        {
            try
            {
                Icon exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (exeIcon != null) this.Icon = exeIcon;
            }
            catch
            {
            }
            if (this.Icon == null) this.Icon = SystemIcons.Application;

            _packageIdentity = AppIdentity.HasPackageIdentity;

            _toolTip = new ToolTip();
            _toolTip.AutoPopDelay = 8000;
            _toolTip.InitialDelay = 300;
            _toolTip.ReshowDelay = 100;

            _uiTimer = new System.Windows.Forms.Timer();
            _uiTimer.Interval = 16;
            _uiTimer.Tick += delegate { UiTick(); };
            _toolTip.SetToolTip(_speedBar, "控制彩虹波浪、呼吸、低音节拍、打字涟漪、自定义文字滚动等动态效果的动画速度。");
            _toolTip.SetToolTip(_textBox, "自定义文字效果的内容。支持英文、数字和常用符号；超过键盘宽度会自动滚动。");
            _toolTip.SetToolTip(_fpsLabel, "渲染循环帧率。实际写入键盘的速率还受键盘硬件刷新率和 Windows 动态灯光服务的限制。");
            _toolTip.SetToolTip(_exitButton, "完全退出程序并释放键盘控制权。点击窗口右上角关闭按钮则只会隐藏到托盘。");

            _saveTimer = new System.Windows.Forms.Timer();
            _saveTimer.Interval = 800;
            _saveTimer.Tick += delegate { _saveTimer.Stop(); SaveSettingsNow(); };

            _loopback.SamplesAvailable += _analyzer.Process;

            _trayMenu = new ContextMenuStrip();
            _trayMenu.Items.Add("显示主窗口", null, delegate
            {
                Program.Log("tray menu show");
                ShowMainWindow();
            });
            _trayMenu.Items.Add("重新连接键盘", null, delegate { _engine.RequestReconnect(); });
            _trayMenu.Items.Add("打开动态灯光设置", null, delegate { OpenLightingSettings(); });
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add("退出", null, delegate { ExitApplication(); });

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = this.Icon;
            _trayIcon.Text = "ESP-KeyBoard Studio";
            _trayIcon.ContextMenuStrip = _trayMenu;
            _trayIcon.DoubleClick += delegate
            {
                Program.Log("tray double click");
                ShowMainWindow();
            };
            _trayIcon.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    Program.Log("tray left click");
                    ShowMainWindow();
                }
            };

            WireEvents();
        }

        private void WireEvents()
        {
            _effectCombo.SelectedIndexChanged += delegate { OnOptionChanged(); };
            _themeCombo.SelectedIndexChanged += delegate { OnOptionChanged(); };
            _textBox.TextChanged += delegate { OnTextChanged(); };
            _effectCombo.DropDownClosed += delegate { FocusKeySink(); };
            _themeCombo.DropDownClosed += delegate { FocusKeySink(); };
            _brightnessBar.ValueChanged += delegate { OnSliderChanged(); };
            _speedBar.ValueChanged += delegate { OnSliderChanged(); };
            _sensitivityBar.ValueChanged += delegate { OnSliderChanged(); };
            _smoothingBar.ValueChanged += delegate { OnSliderChanged(); };
            _brightnessBar.MouseUp += delegate { FocusKeySink(); };
            _speedBar.MouseUp += delegate { FocusKeySink(); };
            _sensitivityBar.MouseUp += delegate { FocusKeySink(); };
            _smoothingBar.MouseUp += delegate { FocusKeySink(); };
            _flipCheck.CheckedChanged += delegate { OnCheckChanged(); };
            _minimizeCheck.CheckedChanged += delegate { OnCheckChanged(); };
            _flipCheck.MouseUp += delegate { FocusKeySink(); };
            _minimizeCheck.MouseUp += delegate { FocusKeySink(); };
            _customColorButton.Click += delegate { ChooseCustomColor(); FocusKeySink(); };
            _reconnectButton.Click += delegate { _engine.RequestReconnect(); FocusKeySink(); };
            _lightingSettingsButton.Click += delegate { OpenLightingSettings(); FocusKeySink(); };
            _exitButton.Click += delegate { ExitApplication(); };
        }

        private void FocusKeySink()
        {
            if (_keySink != null && !_keySink.IsDisposed)
                _keySink.Focus();
        }

        private bool IsTextInputFocused()
        {
            Control c = this;
            while (c is ContainerControl)
            {
                ContainerControl cc = (ContainerControl)c;
                if (cc.ActiveControl == null || ReferenceEquals(cc.ActiveControl, c))
                    break;
                c = cc.ActiveControl;
            }
            return c is TextBoxBase;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            // 程序在前台时，空格只用于打字涟漪，不触发当前获得焦点的下拉框/按钮。
            // 正在自定义文字输入框里编辑时保留空格输入。
            if (e.KeyCode == Keys.Space && !IsTextInputFocused())
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                FocusKeySink();
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_started) return;
            _started = true;

            // 等主窗口真正显示后再向 Shell 注册托盘图标。
            // 之前在主窗口句柄尚未创建时设置 Visible，部分 Windows 11 环境里图标不会注册。
            if (_trayIcon != null)
            {
                _trayIcon.Visible = true;
                Program.Log("tray visible=" + _trayIcon.Visible);
            }

            StartAudio();
            _engine.Start();
            _uiTimer.Start();
            UpdateStatus();
            Activate();
            FocusKeySink();
        }

        private void StartAudio()
        {
            try
            {
                _loopback.Start();
                _analyzer.Configure(_loopback.SampleRate);
                _audioError = string.Empty;
            }
            catch (Exception ex)
            {
                _audioError = UnwrapMessage(ex);
            }
        }

        private void OnOptionChanged()
        {
            if (_loading) return;
            IEffect effect = _effectCombo.SelectedItem as IEffect;
            Theme theme = _themeCombo.SelectedItem as Theme;
            lock (_settings)
            {
                if (effect != null) _settings.EffectId = effect.Id;
                if (theme != null) _settings.ThemeId = theme.Id;
            }
            ScheduleSave();
        }

        private void OnTextChanged()
        {
            if (_loading) return;
            lock (_settings)
            {
                _settings.Text = _textBox.Text ?? string.Empty;
            }
            ScheduleSave();
        }

        private void OnSliderChanged()
        {
            if (_loading) return;
            lock (_settings)
            {
                _settings.Brightness = _brightnessBar.Value;
                _settings.Speed = _speedBar.Value;
                _settings.Sensitivity = _sensitivityBar.Value;
                _settings.Smoothing = _smoothingBar.Value;
            }
            UpdateSliderLabels();
            ScheduleSave();
        }

        private void OnCheckChanged()
        {
            if (_loading) return;
            lock (_settings)
            {
                _settings.Flip = _flipCheck.Checked;
                _settings.MinimizeToTray = _minimizeCheck.Checked;
            }
            ScheduleSave();
        }

        private void ChooseCustomColor()
        {
            using (ColorDialog dialog = new ColorDialog())
            {
                dialog.FullOpen = true;
                dialog.Color = Color.FromArgb(_settings.Custom.R, _settings.Custom.G, _settings.Custom.B);
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                Color chosen = dialog.Color;
                _loading = true;
                _themeCombo.SelectedItem = FindTheme("custom");
                _loading = false;

                lock (_settings)
                {
                    _settings.Custom = new RgbColor(chosen.R, chosen.G, chosen.B);
                    _settings.ThemeId = "custom";
                }
                UpdateCustomSwatch();
                ScheduleSave();
            }
        }

        private void ScheduleSave()
        {
            if (_saveTimer == null) return;
            _saveTimer.Stop();
            _saveTimer.Start();
        }

        private void SaveSettingsNow()
        {
            _settings.Save(AppSettings.GetDefaultPath());
        }

        private void UiTick()
        {
            if (!Visible || WindowState == FormWindowState.Minimized)
                return;

            float bass, overall, beat;
            _analyzer.Snapshot(_bandsBuffer, out bass, out overall, out beat);
            _spectrum.SetTheme(_engine.CurrentTheme);
            _spectrum.SetBands(_bandsBuffer);

            _engine.CopyPreviewColors(_previewColors);
            _preview.SetFrame(_engine.Layout, _previewColors);
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            Color green = Color.FromArgb(21, 128, 61);
            Color orange = Color.FromArgb(180, 83, 9);
            Color red = Color.FromArgb(185, 28, 28);
            Color gray = Color.FromArgb(100, 116, 139);

            bool connected = _engine.IsConnected;
            bool available = _engine.IsAvailable;
            bool foreground = WindowUtil.IsCurrentProcessForeground();

            if (connected)
            {
                string name = string.IsNullOrEmpty(_engine.DeviceName) ? "ESP-KeyBoard" : _engine.DeviceName;
                int count = _engine.Layout != null ? _engine.Layout.LedCount : 0;
                SetLabelText(_deviceStatusLabel, "键盘：已连接（" + name + "，" + count + " 灯）", green);
            }
            else
            {
                SetLabelText(_deviceStatusLabel, "键盘：未连接", gray);
            }

            if (connected)
            {
                if (available)
                    SetLabelText(_controlStatusLabel, foreground ? "控制权：已获得（前台）" : "控制权：已获得（后台）", green);
                else
                    SetLabelText(_controlStatusLabel, "控制权：未获得", orange);
            }
            else
            {
                SetLabelText(_controlStatusLabel, "控制权：—", gray);
            }

            if (_loopback.IsRunning)
            {
                SetLabelText(_audioStatusLabel, "音频：运行中（" + _loopback.FormatDescription + " 回环）", green);
            }
            else if (!string.IsNullOrEmpty(_audioError))
            {
                SetLabelText(_audioStatusLabel, "音频：启动失败", orange);
            }
            else if (!string.IsNullOrEmpty(_loopback.LastError))
            {
                SetLabelText(_audioStatusLabel, "音频：失败（" + _loopback.LastError + "）", orange);
            }
            else
            {
                SetLabelText(_audioStatusLabel, "音频：未启动", gray);
            }

            if (_packageIdentity)
                SetLabelText(_packageStatusLabel, "包身份：已注册（后台环境光可用）", green);
            else
                SetLabelText(_packageStatusLabel, "包身份：未获得（请从开始菜单启动）", red);

            string fpsText = "渲染：" + _engine.Fps + " fps";
            int deviceMax = _engine.DeviceMaxFps;
            if (deviceMax > 0)
                fpsText += "（键盘写入 " + _engine.DeviceUpdateFpsLimit + "Hz / 硬件上限 " + deviceMax + "Hz）";
            SetLabelText(_fpsLabel, fpsText, gray);

            string hint;
            if (!_packageIdentity)
            {
                hint = "当前不是以 MSIX 包身份运行，Windows 不会把后台灯光控制权交给本程序。请从开始菜单启动 ESP-KeyBoard Studio，不要直接双击 exe。";
            }
            else if (!connected)
            {
                hint = "键盘未连接。请确认 USB 已连接，并在键盘上切到 Win11 灯效模式（ESP-KeyBoard：FN+END），再点“重新连接键盘”。";
                if (!string.IsNullOrEmpty(_engine.DeviceError))
                    hint += "\r\n\r\n" + _engine.DeviceError;
            }
            else if (!available)
            {
                hint = "本程序尚未被 Windows 选为这个键盘的控制者。请点击“打开动态灯光设置”：在“背景灯光控制”中把 ESP-KeyBoard Studio 拖到最上面；同时关闭“前台中的兼容应用始终控制光效”，并保持动态灯光总开关开启。";
                if (!string.IsNullOrEmpty(_engine.DeviceError))
                    hint += "\r\n\r\n" + _engine.DeviceError;
            }
            else
            {
                bool minimize;
                lock (_settings) { minimize = _settings.MinimizeToTray; }
                if (foreground)
                {
                    if (minimize)
                        hint = "已获得前台控制权。失去焦点后可能由其他前台兼容应用或背景优先级接管：请确认已在“背景灯光控制”中把本程序置顶，并关闭“前台中的兼容应用始终控制光效”。";
                    else
                        hint = "已获得前台控制权。后台稳定控制需置顶本程序的背景优先级并关闭“前台中的兼容应用始终控制光效”；关闭窗口或点“退出”会完全停止本程序灯效。";
                }
                else
                {
                    hint = "已获得后台控制权：Windows 当前把这个键盘的灯光控制权交给了本程序。关闭本程序或更改背景灯光优先级后，Windows 会接管/切换。";
                }
                if (!string.IsNullOrEmpty(_engine.DeviceError))
                    hint += "\r\n\r\n" + _engine.DeviceError;
            }

            if (!_loopback.IsRunning)
            {
                string audioError = !string.IsNullOrEmpty(_audioError) ? _audioError : _loopback.LastError;
                if (!string.IsNullOrEmpty(audioError))
                    hint += "\r\n\r\n音频启动失败：" + audioError;
            }

            if (_hintLabel.Text != hint) _hintLabel.Text = hint;
            string deviceTip = _engine.DeviceError ?? string.Empty;
            if (deviceTip != _lastDeviceTooltip)
            {
                _lastDeviceTooltip = deviceTip;
                _toolTip.SetToolTip(_deviceStatusLabel, deviceTip);
            }
            string audioTip = !string.IsNullOrEmpty(_audioError) ? _audioError : (_loopback.LastError ?? string.Empty);
            if (audioTip != _lastAudioTooltip)
            {
                _lastAudioTooltip = audioTip;
                _toolTip.SetToolTip(_audioStatusLabel, audioTip);
            }
        }

        private static void SetLabelText(Label label, string text, Color color)
        {
            if (label.Text != text) label.Text = text;
            if (label.ForeColor.ToArgb() != color.ToArgb()) label.ForeColor = color;
        }

        private void OpenLightingSettings()
        {
            try
            {
                Process.Start("ms-settings:personalization-lighting");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法打开 Windows 设置：" + ex.Message, "ESP-KeyBoard Studio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        internal void ShowMainWindow()
        {
            Program.Log("showMainWindow begin visible=" + Visible + " state=" + WindowState + " foreground=" + WindowUtil.IsCurrentProcessForeground());
            Show();
            ShowInTaskbar = true;
            if (WindowState != FormWindowState.Normal)
                WindowState = FormWindowState.Normal;
            // WinForms 在窗口已隐藏时修改 WindowState 可能不生效；先 Show，再用 Win32 SW_RESTORE 兜底。
            WindowUtil.RestoreWindow(Handle);
            if (WindowState != FormWindowState.Normal)
                WindowState = FormWindowState.Normal;
            // 先临时置顶，保证不会被其他前台窗口盖住，再恢复普通窗口层级。
            TopMost = true;
            TopMost = false;
            Activate();
            BringToFront();
            try
            {
                WindowUtil.ForceForeground(Handle);
            }
            catch (Exception ex)
            {
                Program.Log("showMainWindow ForceForeground error: " + ex.Message);
            }
            Program.Log("showMainWindow end visible=" + Visible + " state=" + WindowState + " foreground=" + WindowUtil.IsCurrentProcessForeground());
        }

        private void HideToTray()
        {
            if (!Visible) return;
            Hide();
            if (!_trayTipShown && _trayIcon != null)
            {
                _trayTipShown = true;
                try
                {
                    string tip = _engine.IsAvailable
                        ? "已隐藏到托盘，后台控制继续运行。单击或双击托盘图标可重新打开窗口，右键托盘图标可退出程序。"
                        : "已隐藏到托盘。要在后台继续控制，请在动态灯光设置中把本程序置顶并关闭“前台中的兼容应用始终控制光效”；单击或双击托盘图标可重新打开窗口。";
                    _trayIcon.ShowBalloonTip(2500, "ESP-KeyBoard Studio", tip, ToolTipIcon.Info);
                }
                catch
                {
                }
            }
        }

        private void ExitApplication()
        {
            _reallyExit = true;
            Close();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (!_started || !Visible || WindowState != FormWindowState.Minimized || _hidePending)
                return;
            bool minimize;
            lock (_settings) { minimize = _settings.MinimizeToTray; }
            if (!minimize) return;
            _hidePending = true;
            BeginInvoke(new MethodInvoker(delegate
            {
                _hidePending = false;
                if (WindowState == FormWindowState.Minimized)
                    HideToTray();
            }));
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            bool minimize;
            lock (_settings) { minimize = _settings.MinimizeToTray; }
            if (e.CloseReason == CloseReason.UserClosing && !_reallyExit && minimize)
            {
                e.Cancel = true;
                HideToTray();
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (_cleanupDone) return;
            _cleanupDone = true;

            if (_uiTimer != null) _uiTimer.Stop();
            if (_saveTimer != null) _saveTimer.Stop();

            try { _engine.Stop(); } catch { }
            try
            {
                _loopback.SamplesAvailable -= _analyzer.Process;
                _loopback.Stop();
                _loopback.Dispose();
            }
            catch
            {
            }

            SaveSettingsNow();

            if (_trayIcon != null)
            {
                try
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                }
                catch
                {
                }
                _trayIcon = null;
            }
            if (_trayMenu != null)
            {
                _trayMenu.Dispose();
                _trayMenu = null;
            }
            if (_uiTimer != null) { _uiTimer.Dispose(); _uiTimer = null; }
            if (_saveTimer != null) { _saveTimer.Dispose(); _saveTimer = null; }
            if (_toolTip != null) { _toolTip.Dispose(); _toolTip = null; }
        }

        private static string UnwrapMessage(Exception ex)
        {
            while (ex is System.Reflection.TargetInvocationException && ex.InnerException != null)
                ex = ex.InnerException;
            if (ex is AggregateException && ex.InnerException != null)
                ex = ex.InnerException;
            return ex.Message;
        }
    }
}
