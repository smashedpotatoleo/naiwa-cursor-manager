using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace NaiwaCursorManager
{
    public class MainForm : Form
    {
        private readonly float _dpiScale;

        private readonly NotifyIcon _trayIcon;
        private readonly ContextMenuStrip _trayMenu;
        private readonly ToolStripMenuItem _trayToggleSkinItem;
        private readonly ToolStripMenuItem _traySizeMenuItem;

        private readonly Label _skinStatusLabel;
        private readonly RoundedButton _toggleSkinButton;
        private readonly RoundedButton _downloadAssetsButton;

        private readonly Label _sizeValueLabel;
        private readonly SmoothSnapSlider _sizeSlider;
        private int _pendingSizeLevel = 1;
        private int _applyingSizeFlag;

        private readonly CheckBox _closeToTrayCheckBox;

        private bool _isUpdatingUi;
        private bool _isChangingVisibility;
        private bool _allowExit;
        private bool _trayHintShown;

        private static readonly int[] TraySizeLevels = new[] { 1, 2, 3, 4, 5, 7, 11, 15 };

        private int S(int px)
        {
            return (int)Math.Round(px * _dpiScale);
        }

        public MainForm(bool startMinimized)
        {
            using (Graphics g = CreateGraphics())
            {
                _dpiScale = g.DpiX / 96f;
            }
            if (_dpiScale < 1f) _dpiScale = 1f;

            AutoScaleMode = AutoScaleMode.None;
            Text = "奶蛙指针管理器";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(S(520), S(368));
            BackColor = Color.FromArgb(245, 247, 250);
            Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Regular);

            Icon appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
            Icon = appIcon;

            int margin = S(24);
            int cardWidth = ClientSize.Width - margin * 2;
            float btnRadius = 6f * _dpiScale;

            // Card 1: Skin Toggle
            var skinCard = CreateCardPanel(new Point(margin, S(20)), new Size(cardWidth, S(128)));
            var skinCardTitle = new Label
            {
                Text = "鼠标皮肤开关",
                Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true,
                Location = new Point(S(18), S(14))
            };

            _skinStatusLabel = new Label
            {
                Text = "当前状态：检测中...",
                Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(71, 85, 105),
                AutoSize = true,
                Location = new Point(S(18), S(44))
            };

            _toggleSkinButton = new RoundedButton
            {
                Text = "开启奶蛙皮肤",
                Size = new Size(S(260), S(38)),
                Location = new Point(S(18), S(74)),
                CornerRadius = btnRadius,
                Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold)
            };
            _toggleSkinButton.Click += OnToggleSkinClick;

            _downloadAssetsButton = new RoundedButton
            {
                Text = "下载素材",
                Size = new Size(S(120), S(38)),
                Location = new Point(S(294), S(74)),
                CornerRadius = btnRadius,
                Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular),
                Visible = false
            };
            _downloadAssetsButton.SetThemeColors(
                Color.FromArgb(241, 245, 249),
                Color.FromArgb(226, 232, 240),
                Color.FromArgb(203, 213, 225),
                Color.FromArgb(30, 41, 59),
                true,
                Color.FromArgb(203, 213, 225)
            );
            _downloadAssetsButton.Click += OnDownloadAssetsClick;

            skinCard.Controls.Add(skinCardTitle);
            skinCard.Controls.Add(_skinStatusLabel);
            skinCard.Controls.Add(_toggleSkinButton);
            skinCard.Controls.Add(_downloadAssetsButton);

            // Card 2: Cursor Size Slider
            var sizeCard = CreateCardPanel(new Point(margin, S(164)), new Size(cardWidth, S(138)));
            var sizeCardTitle = new Label
            {
                Text = "鼠标指针大小",
                Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true,
                Location = new Point(S(18), S(14))
            };

            _sizeValueLabel = new Label
            {
                Text = "1 档 (32 px)",
                Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(16, 124, 16),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(S(180), S(24)),
                Location = new Point(cardWidth - S(198), S(14))
            };

            _sizeSlider = new SmoothSnapSlider(_dpiScale)
            {
                Minimum = CursorService.MinLevel,
                Maximum = CursorService.MaxLevel,
                Location = new Point(S(14), S(44)),
                Size = new Size(cardWidth - S(28), S(40))
            };
            _sizeSlider.ValuePreviewChanged += OnSizeSliderPreviewChanged;
            _sizeSlider.ValueCommitted += OnSizeSliderCommitted;

            int[] presetLevels = new[] { 1, 2, 3, 5, 7 };
            string[] presetLabels = new[] { "默认 32", "48 px", "64 px", "96 px", "128 px" };
            int btnGap = S(10);
            int btnWidth = (cardWidth - S(36) - btnGap * (presetLevels.Length - 1)) / presetLevels.Length;
            int btnX = S(18);
            for (int i = 0; i < presetLevels.Length; i++)
            {
                int level = presetLevels[i];
                var presetBtn = new RoundedButton
                {
                    Text = presetLabels[i],
                    Size = new Size(btnWidth, S(32)),
                    Location = new Point(btnX, S(92)),
                    CornerRadius = btnRadius,
                    Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular)
                };
                presetBtn.SetThemeColors(
                    Color.FromArgb(248, 250, 252),
                    Color.FromArgb(241, 245, 249),
                    Color.FromArgb(226, 232, 240),
                    Color.FromArgb(51, 65, 85),
                    true,
                    Color.FromArgb(203, 213, 225)
                );
                presetBtn.Click += (s, e) => ApplySizeLevel(level, true);
                sizeCard.Controls.Add(presetBtn);
                btnX += btnWidth + btnGap;
            }

            sizeCard.Controls.Add(sizeCardTitle);
            sizeCard.Controls.Add(_sizeValueLabel);
            sizeCard.Controls.Add(_sizeSlider);

            // Footer controls
            _closeToTrayCheckBox = new CheckBox
            {
                Text = "关闭窗口时最小化到任务栏托盘",
                Checked = true,
                AutoSize = true,
                ForeColor = Color.FromArgb(71, 85, 105),
                Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular),
                Location = new Point(margin, S(324))
            };

            var hideToTrayButton = new RoundedButton
            {
                Text = "最小化到托盘",
                Size = new Size(S(134), S(34)),
                Location = new Point(ClientSize.Width - margin - S(134), S(318)),
                CornerRadius = btnRadius,
                Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular)
            };
            hideToTrayButton.SetThemeColors(
                Color.FromArgb(226, 232, 240),
                Color.FromArgb(203, 213, 225),
                Color.FromArgb(186, 198, 214),
                Color.FromArgb(30, 41, 59),
                false,
                Color.Transparent
            );
            hideToTrayButton.Click += (s, e) => HideToTray(false);

            Controls.Add(skinCard);
            Controls.Add(sizeCard);
            Controls.Add(_closeToTrayCheckBox);
            Controls.Add(hideToTrayButton);

            // System Tray Menu
            _trayMenu = new ContextMenuStrip();

            var openItem = new ToolStripMenuItem("打开控制面板");
            openItem.Font = new Font(openItem.Font, FontStyle.Bold);
            openItem.Click += (s, e) => ShowFromTray();

            _trayToggleSkinItem = new ToolStripMenuItem("奶蛙鼠标皮肤");
            _trayToggleSkinItem.Click += OnToggleSkinClick;

            _traySizeMenuItem = new ToolStripMenuItem("鼠标指针大小");
            foreach (int lvl in TraySizeLevels)
            {
                int capturedLevel = lvl;
                int px = CursorService.LevelToPixels(capturedLevel);
                string label = capturedLevel == 1
                    ? string.Format("{0} 档 - {1} px (默认)", capturedLevel, px)
                    : string.Format("{0} 档 - {1} px", capturedLevel, px);
                var item = new ToolStripMenuItem(label) { Tag = capturedLevel };
                item.Click += (s, e) => ApplySizeLevel(capturedLevel, true);
                _traySizeMenuItem.DropDownItems.Add(item);
            }

            var exitItem = new ToolStripMenuItem("退出程序");
            exitItem.Click += (s, e) => ExitApplication();

            _trayMenu.Items.Add(openItem);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(_trayToggleSkinItem);
            _trayMenu.Items.Add(_traySizeMenuItem);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(exitItem);
            _trayMenu.Opening += (s, e) => RefreshState();

            _trayIcon = new NotifyIcon
            {
                Icon = appIcon,
                Text = "奶蛙指针管理器",
                ContextMenuStrip = _trayMenu,
                Visible = true
            };
            _trayIcon.MouseClick += OnTrayIconMouseClick;

            RefreshState();

            if (startMinimized)
            {
                WindowState = FormWindowState.Minimized;
                ShowInTaskbar = false;
                Load += (s, e) => Hide();
            }
        }

        private RoundedPanel CreateCardPanel(Point location, Size size)
        {
            return new RoundedPanel
            {
                Location = location,
                Size = size,
                BackColor = Color.White,
                CornerRadius = 8f * _dpiScale,
                BorderColor = Color.FromArgb(226, 232, 240)
            };
        }

        public void ShowFromTray()
        {
            if (InvokeRequired)
            {
                BeginInvoke((Action)ShowFromTray);
                return;
            }
            if (_isChangingVisibility) return;

            _isChangingVisibility = true;
            try
            {
                RefreshState();
                if (!Visible) Show();
                if (WindowState == FormWindowState.Minimized)
                {
                    WindowState = FormWindowState.Normal;
                }
                if (!ShowInTaskbar) ShowInTaskbar = true;
                Activate();
                BringToFront();
            }
            finally
            {
                _isChangingVisibility = false;
            }
        }

        private void HideToTray(bool showHint)
        {
            if (_isChangingVisibility) return;

            _isChangingVisibility = true;
            try
            {
                Hide();
                if (showHint && !_trayHintShown)
                {
                    _trayHintShown = true;
                    _trayIcon.ShowBalloonTip(
                        1800,
                        "奶蛙指针管理器",
                        "程序已最小化到系统托盘，单击或右键托盘图标可快捷切换。",
                        ToolTipIcon.Info
                    );
                }
            }
            finally
            {
                _isChangingVisibility = false;
            }
        }

        private void OnTrayIconMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (Visible && WindowState != FormWindowState.Minimized)
                {
                    HideToTray(false);
                }
                else
                {
                    ShowFromTray();
                }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowExit && e.CloseReason == CloseReason.UserClosing && _closeToTrayCheckBox.Checked)
            {
                e.Cancel = true;
                HideToTray(true);
                return;
            }
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            base.OnFormClosing(e);
        }

        private void ExitApplication()
        {
            _allowExit = true;
            _trayIcon.Visible = false;
            Close();
            Application.Exit();
        }

        private void RefreshState()
        {
            _isUpdatingUi = true;
            try
            {
                bool enabled = CursorService.IsNaiwaEnabled();
                int currentPx = CursorService.GetCursorSizePixels();
                int level = CursorService.PixelsToLevel(currentPx);

                string assetStatus;
                bool hasAssets = CursorService.EnsureCursorFilesAvailable(out assetStatus);
                _downloadAssetsButton.Visible = !hasAssets;

                if (enabled)
                {
                    _skinStatusLabel.Text = "当前状态：奶蛙皮肤已开启 (NaiwaCursors)";
                    _skinStatusLabel.ForeColor = Color.FromArgb(22, 163, 74);
                    _toggleSkinButton.Text = "关闭奶蛙皮肤（恢复默认）";
                    _toggleSkinButton.SetThemeColors(
                        Color.FromArgb(239, 68, 68),
                        Color.FromArgb(220, 38, 38),
                        Color.FromArgb(185, 28, 28),
                        Color.White,
                        false,
                        Color.Transparent
                    );
                }
                else
                {
                    _skinStatusLabel.Text = "当前状态：Windows 默认指针";
                    _skinStatusLabel.ForeColor = Color.FromArgb(100, 116, 139);
                    _toggleSkinButton.Text = "开启奶蛙皮肤";
                    _toggleSkinButton.SetThemeColors(
                        Color.FromArgb(34, 197, 94),
                        Color.FromArgb(22, 163, 74),
                        Color.FromArgb(21, 128, 61),
                        Color.White,
                        false,
                        Color.Transparent
                    );
                }

                _sizeSlider.Value = level;
                _pendingSizeLevel = level;
                _sizeValueLabel.Text = string.Format("{0} 档 ({1} px)", level, currentPx);

                _trayToggleSkinItem.Checked = enabled;
                foreach (ToolStripItem item in _traySizeMenuItem.DropDownItems)
                {
                    var menuItem = item as ToolStripMenuItem;
                    if (menuItem != null && menuItem.Tag is int)
                    {
                        menuItem.Checked = ((int)menuItem.Tag == level);
                    }
                }

                _trayIcon.Text = string.Format(
                    "奶蛙指针管理器 - {0} ({1}px)",
                    enabled ? "奶蛙皮肤" : "默认指针",
                    currentPx
                );
            }
            finally
            {
                _isUpdatingUi = false;
            }
        }

        private void OnToggleSkinClick(object sender, EventArgs e)
        {
            try
            {
                bool enabled = CursorService.IsNaiwaEnabled();
                if (enabled)
                {
                    CursorService.RestoreDefaultCursors();
                }
                else
                {
                    CursorService.EnableNaiwaCursors();
                }
                RefreshState();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "切换鼠标皮肤失败：\n" + ex.Message,
                    "奶蛙指针管理器",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                RefreshState();
            }
        }

        private void OnDownloadAssetsClick(object sender, EventArgs e)
        {
            _downloadAssetsButton.Enabled = false;
            _downloadAssetsButton.Text = "下载中...";

            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    CursorService.DownloadCursorAssetsFromGitHub();
                    BeginInvoke((Action)(() =>
                    {
                        _downloadAssetsButton.Text = "下载素材";
                        _downloadAssetsButton.Enabled = true;
                        RefreshState();
                        MessageBox.Show(
                            "已从 65636/naiwa-cursor 下载完成 17 个光标文件！现在可以开启奶蛙皮肤了。",
                            "奶蛙指针管理器",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information
                        );
                    }));
                }
                catch (Exception ex)
                {
                    BeginInvoke((Action)(() =>
                    {
                        _downloadAssetsButton.Text = "下载素材";
                        _downloadAssetsButton.Enabled = true;
                        MessageBox.Show(
                            "下载素材失败：\n" + ex.Message,
                            "奶蛙指针管理器",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error
                        );
                    }));
                }
            });
        }

        private void OnSizeSliderPreviewChanged(object sender, int level)
        {
            if (_isUpdatingUi) return;
            _pendingSizeLevel = level;
            int px = CursorService.LevelToPixels(level);
            _sizeValueLabel.Text = string.Format("{0} 档 ({1} px)", level, px);
        }

        private void OnSizeSliderCommitted(object sender, int level)
        {
            if (_isUpdatingUi) return;
            _pendingSizeLevel = level;
            ApplySizeLevelAsync(level, false);
        }

        private void ApplySizeLevel(int level, bool syncSlider)
        {
            _pendingSizeLevel = level;
            if (syncSlider)
            {
                _isUpdatingUi = true;
                try
                {
                    _sizeSlider.Value = level;
                    int px = CursorService.LevelToPixels(level);
                    _sizeValueLabel.Text = string.Format("{0} 档 ({1} px)", level, px);
                }
                finally
                {
                    _isUpdatingUi = false;
                }
            }
            ApplySizeLevelAsync(level, syncSlider);
        }

        private void ApplySizeLevelAsync(int level, bool syncMenu)
        {
            int px = CursorService.LevelToPixels(level);
            _sizeValueLabel.Text = string.Format("{0} 档 ({1} px)", level, px);

            if (Interlocked.Exchange(ref _applyingSizeFlag, 1) == 1)
            {
                return;
            }

            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    while (true)
                    {
                        int targetLevel = Volatile.Read(ref _pendingSizeLevel);
                        CursorService.SetCursorSizeLevel(targetLevel);
                        if (Volatile.Read(ref _pendingSizeLevel) == targetLevel)
                        {
                            int finalPx = CursorService.LevelToPixels(targetLevel);
                            bool enabled = CursorService.IsNaiwaEnabled();
                            if (!IsDisposed && IsHandleCreated)
                            {
                                BeginInvoke((Action)(() =>
                                {
                                    _trayIcon.Text = string.Format(
                                        "奶蛙指针管理器 - {0} ({1}px)",
                                        enabled ? "奶蛙皮肤" : "默认指针",
                                        finalPx
                                    );
                                    if (syncMenu)
                                    {
                                        foreach (ToolStripItem item in _traySizeMenuItem.DropDownItems)
                                        {
                                            var menuItem = item as ToolStripMenuItem;
                                            if (menuItem != null && menuItem.Tag is int)
                                            {
                                                menuItem.Checked = ((int)menuItem.Tag == targetLevel);
                                            }
                                        }
                                    }
                                }));
                            }
                            break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((Action)(() =>
                        {
                            MessageBox.Show(
                                "修改鼠标指针大小失败：\n" + ex.Message,
                                "奶蛙指针管理器",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Error
                            );
                        }));
                    }
                }
                finally
                {
                    Interlocked.Exchange(ref _applyingSizeFlag, 0);
                }
            });
        }
    }
}
