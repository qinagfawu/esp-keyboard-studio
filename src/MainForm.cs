using System;
using System.Drawing;
using System.Windows.Forms;

namespace EspKeyboardStudio
{
    public sealed partial class MainForm : Form
    {
        private readonly AppSettings _settings;
        private readonly SpectrumAnalyzer _analyzer;
        private readonly WasapiLoopback _loopback;
        private readonly EffectEngine _engine;

        private ComboBox _effectCombo;
        private ComboBox _themeCombo;
        private Button _customColorButton;
        private Panel _customSwatch;
        private Label _textLabel;
        private TextBox _textBox;
        private TrackBar _brightnessBar;
        private TrackBar _speedBar;
        private TrackBar _sensitivityBar;
        private TrackBar _smoothingBar;
        private Label _brightnessValue;
        private Label _speedValue;
        private Label _sensitivityValue;
        private Label _smoothingValue;
        private CheckBox _flipCheck;
        private CheckBox _minimizeCheck;
        private Button _reconnectButton;
        private Button _lightingSettingsButton;
        private Button _exitButton;
        private Label _hintLabel;
        private KeyboardPreviewControl _preview;
        private SpectrumPreviewControl _spectrum;
        private Label _deviceStatusLabel;
        private Label _controlStatusLabel;
        private Label _audioStatusLabel;
        private Label _packageStatusLabel;
        private Label _fpsLabel;
        private KeySinkControl _keySink;

        private System.Windows.Forms.Timer _uiTimer;
        private System.Windows.Forms.Timer _saveTimer;
        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;
        private ToolTip _toolTip;

        public MainForm(AppSettings settings, SpectrumAnalyzer analyzer, WasapiLoopback loopback, EffectEngine engine)
        {
            if (settings == null) throw new ArgumentNullException("settings");
            if (analyzer == null) throw new ArgumentNullException("analyzer");
            if (loopback == null) throw new ArgumentNullException("loopback");
            if (engine == null) throw new ArgumentNullException("engine");
            _settings = settings;
            _analyzer = analyzer;
            _loopback = loopback;
            _engine = engine;

            InitializeComponent();
            LoadSettingsToControls();
            SetupRuntime();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Text = "ESP-KeyBoard Studio";
            this.ClientSize = new Size(1080, 808);
            this.BackColor = Color.FromArgb(248, 250, 252);
            this.ForeColor = Color.FromArgb(15, 23, 42);
            this.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.AutoScaleMode = AutoScaleMode.None;
            this.DoubleBuffered = true;
            this.KeyPreview = true;

            Label title = new Label();
            title.Text = "ESP-KeyBoard Studio";
            title.Font = new Font(this.Font.FontFamily, 18F, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(15, 23, 42);
            title.AutoSize = true;
            title.Location = new Point(24, 12);
            this.Controls.Add(title);

            Label subtitle = new Label();
            subtitle.Text = "Windows 官方 LampArray 环境光 · 不修改键盘固件 · 与 Win11 动态灯光共存";
            subtitle.ForeColor = Color.FromArgb(100, 116, 139);
            subtitle.AutoSize = true;
            subtitle.Location = new Point(26, 56);
            this.Controls.Add(subtitle);

            GroupBox settingsGroup = new GroupBox();
            settingsGroup.Text = "灯效设置";
            settingsGroup.Location = new Point(24, 88);
            settingsGroup.Size = new Size(336, 696);
            this.Controls.Add(settingsGroup);

            Label effectLabel = new Label();
            effectLabel.Text = "效果";
            effectLabel.AutoSize = true;
            effectLabel.Location = new Point(16, 32);
            settingsGroup.Controls.Add(effectLabel);

            _effectCombo = new ComboBox();
            _effectCombo.Location = new Point(86, 28);
            _effectCombo.Size = new Size(228, 24);
            _effectCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _effectCombo.DisplayMember = "DisplayName";
            for (int i = 0; i < EffectRegistry.All.Length; i++)
                _effectCombo.Items.Add(EffectRegistry.All[i]);
            settingsGroup.Controls.Add(_effectCombo);

            Label themeLabel = new Label();
            themeLabel.Text = "主题";
            themeLabel.AutoSize = true;
            themeLabel.Location = new Point(16, 70);
            settingsGroup.Controls.Add(themeLabel);

            _themeCombo = new ComboBox();
            _themeCombo.Location = new Point(86, 66);
            _themeCombo.Size = new Size(130, 24);
            _themeCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _themeCombo.DisplayMember = "DisplayName";
            for (int i = 0; i < Themes.All.Length; i++)
                _themeCombo.Items.Add(Themes.All[i]);
            settingsGroup.Controls.Add(_themeCombo);

            _customSwatch = new Panel();
            _customSwatch.Location = new Point(224, 66);
            _customSwatch.Size = new Size(30, 24);
            _customSwatch.BorderStyle = BorderStyle.FixedSingle;
            _customSwatch.BackColor = Color.FromArgb(_settings.Custom.R, _settings.Custom.G, _settings.Custom.B);
            settingsGroup.Controls.Add(_customSwatch);

            _customColorButton = new Button();
            _customColorButton.Text = "选择自定义颜色...";
            _customColorButton.Location = new Point(86, 98);
            _customColorButton.Size = new Size(180, 28);
            settingsGroup.Controls.Add(_customColorButton);

            _textLabel = new Label();
            _textLabel.Text = "文字";
            _textLabel.AutoSize = true;
            _textLabel.Location = new Point(16, 140);
            settingsGroup.Controls.Add(_textLabel);

            _textBox = new TextBox();
            _textBox.Location = new Point(86, 136);
            _textBox.Size = new Size(228, 24);
            _textBox.MaxLength = 64;
            settingsGroup.Controls.Add(_textBox);

            Label brightnessLabel = new Label();
            brightnessLabel.Text = "亮度";
            brightnessLabel.AutoSize = true;
            brightnessLabel.Location = new Point(16, 188);
            settingsGroup.Controls.Add(brightnessLabel);

            _brightnessBar = CreateTrackBar(new Point(86, 180));
            settingsGroup.Controls.Add(_brightnessBar);
            _brightnessValue = CreateValueLabel(new Point(272, 188));
            settingsGroup.Controls.Add(_brightnessValue);

            Label speedLabel = new Label();
            speedLabel.Text = "速度";
            speedLabel.AutoSize = true;
            speedLabel.Location = new Point(16, 230);
            settingsGroup.Controls.Add(speedLabel);

            _speedBar = CreateTrackBar(new Point(86, 222));
            settingsGroup.Controls.Add(_speedBar);
            _speedValue = CreateValueLabel(new Point(272, 230));
            settingsGroup.Controls.Add(_speedValue);

            Label sensitivityLabel = new Label();
            sensitivityLabel.Text = "音频灵敏度";
            sensitivityLabel.AutoSize = true;
            sensitivityLabel.Location = new Point(16, 272);
            settingsGroup.Controls.Add(sensitivityLabel);

            _sensitivityBar = CreateTrackBar(new Point(86, 264));
            settingsGroup.Controls.Add(_sensitivityBar);
            _sensitivityValue = CreateValueLabel(new Point(272, 272));
            settingsGroup.Controls.Add(_sensitivityValue);

            Label smoothingLabel = new Label();
            smoothingLabel.Text = "平滑";
            smoothingLabel.AutoSize = true;
            smoothingLabel.Location = new Point(16, 314);
            settingsGroup.Controls.Add(smoothingLabel);

            _smoothingBar = CreateTrackBar(new Point(86, 306));
            settingsGroup.Controls.Add(_smoothingBar);
            _smoothingValue = CreateValueLabel(new Point(272, 314));
            settingsGroup.Controls.Add(_smoothingValue);

            _flipCheck = new CheckBox();
            _flipCheck.Text = "左右翻转频谱/屏幕镜像";
            _flipCheck.AutoSize = true;
            _flipCheck.Location = new Point(86, 352);
            settingsGroup.Controls.Add(_flipCheck);

            _minimizeCheck = new CheckBox();
            _minimizeCheck.Text = "最小化/关闭时隐藏到托盘";
            _minimizeCheck.AutoSize = true;
            _minimizeCheck.Location = new Point(86, 380);
            settingsGroup.Controls.Add(_minimizeCheck);

            _reconnectButton = new Button();
            _reconnectButton.Text = "重新连接键盘";
            _reconnectButton.Location = new Point(16, 422);
            _reconnectButton.Size = new Size(110, 30);
            settingsGroup.Controls.Add(_reconnectButton);

            _lightingSettingsButton = new Button();
            _lightingSettingsButton.Text = "打开动态灯光设置";
            _lightingSettingsButton.Location = new Point(134, 422);
            _lightingSettingsButton.Size = new Size(126, 30);
            settingsGroup.Controls.Add(_lightingSettingsButton);

            _exitButton = new Button();
            _exitButton.Text = "退出";
            _exitButton.Location = new Point(268, 422);
            _exitButton.Size = new Size(52, 30);
            settingsGroup.Controls.Add(_exitButton);

            _hintLabel = new Label();
            _hintLabel.Location = new Point(16, 464);
            _hintLabel.Size = new Size(304, 216);
            _hintLabel.AutoSize = false;
            _hintLabel.ForeColor = Color.FromArgb(71, 85, 105);
            _hintLabel.Font = new Font(this.Font.FontFamily, 8.5F, FontStyle.Regular);
            _hintLabel.Text = "正在初始化...";
            settingsGroup.Controls.Add(_hintLabel);

            GroupBox previewGroup = new GroupBox();
            previewGroup.Text = "键盘预览";
            previewGroup.Location = new Point(376, 88);
            previewGroup.Size = new Size(680, 300);
            this.Controls.Add(previewGroup);

            _preview = new KeyboardPreviewControl();
            _preview.Location = new Point(12, 24);
            _preview.Size = new Size(656, 264);
            previewGroup.Controls.Add(_preview);

            GroupBox spectrumGroup = new GroupBox();
            spectrumGroup.Text = "音频频谱";
            spectrumGroup.Location = new Point(376, 398);
            spectrumGroup.Size = new Size(680, 118);
            this.Controls.Add(spectrumGroup);

            _spectrum = new SpectrumPreviewControl();
            _spectrum.Location = new Point(12, 24);
            _spectrum.Size = new Size(656, 82);
            spectrumGroup.Controls.Add(_spectrum);

            GroupBox statusGroup = new GroupBox();
            statusGroup.Text = "状态";
            statusGroup.Location = new Point(376, 526);
            statusGroup.Size = new Size(680, 218);
            this.Controls.Add(statusGroup);

            _deviceStatusLabel = CreateStatusLabel(new Point(14, 30), 652);
            statusGroup.Controls.Add(_deviceStatusLabel);

            _controlStatusLabel = CreateStatusLabel(new Point(14, 58), 652);
            statusGroup.Controls.Add(_controlStatusLabel);

            _audioStatusLabel = CreateStatusLabel(new Point(14, 86), 652);
            statusGroup.Controls.Add(_audioStatusLabel);

            _packageStatusLabel = CreateStatusLabel(new Point(14, 114), 652);
            statusGroup.Controls.Add(_packageStatusLabel);

            _fpsLabel = CreateStatusLabel(new Point(14, 142), 300);
            statusGroup.Controls.Add(_fpsLabel);

            // 用于接收剩余的键盘焦点，防止空格/字母误触发下拉框或按钮。
            _keySink = new KeySinkControl();
            _keySink.Location = new Point(0, 0);
            _keySink.Size = new Size(1, 1);
            _keySink.BackColor = this.BackColor;
            this.Controls.Add(_keySink);

            this.ResumeLayout(false);
        }

        private TrackBar CreateTrackBar(Point location)
        {
            TrackBar bar = new TrackBar();
            bar.Location = location;
            bar.Size = new Size(180, 30);
            bar.Minimum = 0;
            bar.Maximum = 100;
            bar.SmallChange = 1;
            bar.LargeChange = 10;
            bar.TickFrequency = 10;
            bar.TickStyle = TickStyle.None;
            bar.AutoSize = false;
            return bar;
        }

        private Label CreateValueLabel(Point location)
        {
            Label label = new Label();
            label.Location = location;
            label.AutoSize = true;
            return label;
        }

        private Label CreateStatusLabel(Point location, int width)
        {
            Label label = new Label();
            label.Location = location;
            label.Size = new Size(width, 24);
            label.AutoSize = false;
            label.AutoEllipsis = true;
            label.ForeColor = Color.FromArgb(100, 116, 139);
            return label;
        }

        private Theme FindTheme(string id)
        {
            for (int i = 0; i < Themes.All.Length; i++)
            {
                if (Themes.All[i].Id == id)
                    return Themes.All[i];
            }
            return Themes.All[0];
        }

        private void LoadSettingsToControls()
        {
            _loading = true;
            IEffect effect = EffectRegistry.Find(_settings.EffectId);
            _effectCombo.SelectedItem = effect;
            _settings.EffectId = effect.Id;
            _themeCombo.SelectedItem = FindTheme(_settings.ThemeId);

            _brightnessBar.Value = _settings.Brightness;
            _speedBar.Value = _settings.Speed;
            _sensitivityBar.Value = _settings.Sensitivity;
            _smoothingBar.Value = _settings.Smoothing;
            _flipCheck.Checked = _settings.Flip;
            _minimizeCheck.Checked = _settings.MinimizeToTray;
            _textBox.Text = _settings.Text ?? string.Empty;

            UpdateSliderLabels();
            UpdateCustomSwatch();
            _loading = false;
        }

        private void UpdateSliderLabels()
        {
            _brightnessValue.Text = _brightnessBar.Value.ToString();
            _speedValue.Text = _speedBar.Value.ToString();
            _sensitivityValue.Text = _sensitivityBar.Value.ToString();
            _smoothingValue.Text = _smoothingBar.Value.ToString();
        }

        private void UpdateCustomSwatch()
        {
            _customSwatch.BackColor = Color.FromArgb(_settings.Custom.R, _settings.Custom.G, _settings.Custom.B);
        }
    }
}
