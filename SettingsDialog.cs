using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DeskMetrics
{
    public class SettingsDialog : Window
    {
        private readonly WidgetConfig workingConfig;
        private readonly Action<WidgetConfig> onLiveApply;
        private bool isInitializing = true;

        private CheckBox chkCpu;
        private CheckBox chkDisk;
        private CheckBox chkNetwork;
        private CheckBox chkMemory;

        private Slider sliderOpacity;
        private TextBlock lblOpacityVal;
        private ComboBox cmbTheme;
        private ComboBox cmbInterval;

        private CheckBox chkPinned;
        private CheckBox chkCompact;
        private CheckBox chkClickThrough;
        private CheckBox chkAutoStart;

        public SettingsDialog(WidgetConfig currentConfig, bool effectiveLightTheme, Action<WidgetConfig> liveApplyCallback)
        {
            workingConfig = new WidgetConfig
            {
                ConfigVersion = currentConfig.ConfigVersion,
                Left = currentConfig.Left,
                Top = currentConfig.Top,
                Width = currentConfig.Width,
                Opacity = currentConfig.Opacity,
                PinnedTopMost = currentConfig.PinnedTopMost,
                CompactMode = currentConfig.CompactMode,
                ClickThrough = currentConfig.ClickThrough,
                Theme = currentConfig.Theme,
                RefreshIntervalMs = currentConfig.RefreshIntervalMs,
                AutoStartWithWindows = currentConfig.AutoStartWithWindows,
                ShowCpu = currentConfig.ShowCpu,
                ShowDisk = currentConfig.ShowDisk,
                ShowNetwork = currentConfig.ShowNetwork,
                ShowMemory = currentConfig.ShowMemory
            };
            onLiveApply = liveApplyCallback;

            Title = "DeskMetrics 設定";
            Width = 380;
            SizeToContent = SizeToContent.Height;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Microsoft JhengHei UI, Segoe UI");
            FontSize = 12.5;
            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(exePath) && System.IO.File.Exists(exePath))
                {
                    using (var ico = System.Drawing.Icon.ExtractAssociatedIcon(exePath))
                    {
                        if (ico != null)
                        {
                            Icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                                ico.Handle,
                                Int32Rect.Empty,
                                System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                        }
                    }
                }
            }
            catch { }

            Color bg = effectiveLightTheme ? Color.FromRgb(0xF8, 0xFA, 0xFC) : Color.FromRgb(0x18, 0x1C, 0x24);
            Color fg = effectiveLightTheme ? Color.FromRgb(0x0F, 0x17, 0x2A) : Color.FromRgb(0xF1, 0xF5, 0xF9);
            Color subFg = effectiveLightTheme ? Color.FromRgb(0x47, 0x55, 0x69) : Color.FromRgb(0x94, 0xA3, 0xB8);
            Color cardBg = effectiveLightTheme ? Color.FromRgb(0xFF, 0xFF, 0xFF) : Color.FromRgb(0x21, 0x27, 0x33);
            Color borderCol = effectiveLightTheme ? Color.FromRgb(0xCB, 0xD5, 0xE1) : Color.FromRgb(0x33, 0x41, 0x55);

            Background = new SolidColorBrush(bg);
            Foreground = new SolidColorBrush(fg);

            var root = new StackPanel { Margin = new Thickness(16) };

            // 1. Metrics selection card
            root.Children.Add(MakeSectionTitle("顯示監控項目（可自選）", subFg));
            var metricsCard = MakeCard(cardBg, borderCol);
            var metricsGrid = new Grid();
            metricsGrid.ColumnDefinitions.Add(new ColumnDefinition());
            metricsGrid.ColumnDefinitions.Add(new ColumnDefinition());
            metricsGrid.RowDefinitions.Add(new RowDefinition());
            metricsGrid.RowDefinitions.Add(new RowDefinition());

            chkCpu = MakeCheck("CPU 使用率 / 頻率", workingConfig.ShowCpu, fg);
            chkDisk = MakeCheck("磁碟 I/O / 啟用時間", workingConfig.ShowDisk, fg);
            chkNetwork = MakeCheck("網路 I/O / 使用率", workingConfig.ShowNetwork, fg);
            chkMemory = MakeCheck("記憶體 錯誤 / 使用量", workingConfig.ShowMemory, fg);

            Grid.SetRow(chkCpu, 0); Grid.SetColumn(chkCpu, 0);
            Grid.SetRow(chkDisk, 0); Grid.SetColumn(chkDisk, 1);
            Grid.SetRow(chkNetwork, 1); Grid.SetColumn(chkNetwork, 0);
            Grid.SetRow(chkMemory, 1); Grid.SetColumn(chkMemory, 1);
            chkCpu.Margin = new Thickness(0, 2, 8, 6);
            chkDisk.Margin = new Thickness(0, 2, 0, 6);
            chkNetwork.Margin = new Thickness(0, 2, 8, 2);
            chkMemory.Margin = new Thickness(0, 2, 0, 2);

            metricsGrid.Children.Add(chkCpu);
            metricsGrid.Children.Add(chkDisk);
            metricsGrid.Children.Add(chkNetwork);
            metricsGrid.Children.Add(chkMemory);
            metricsCard.Child = metricsGrid;
            root.Children.Add(metricsCard);

            // 2. Appearance card
            root.Children.Add(MakeSectionTitle("外觀與主題", subFg));
            var lookCard = MakeCard(cardBg, borderCol);
            var lookStack = new StackPanel();

            var opRow = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            opRow.Children.Add(new TextBlock { Text = "視窗不透明度：", Foreground = new SolidColorBrush(fg) });
            lblOpacityVal = new TextBlock
            {
                Text = string.Format("{0:0}%", workingConfig.Opacity * 100),
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x38, 0xBD, 0xF8)),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            DockPanel.SetDock(lblOpacityVal, Dock.Right);
            opRow.Children.Add(lblOpacityVal);
            lookStack.Children.Add(opRow);

            sliderOpacity = new Slider
            {
                Minimum = 0.30,
                Maximum = 1.00,
                TickFrequency = 0.05,
                IsSnapToTickEnabled = false,
                Value = workingConfig.Opacity,
                Margin = new Thickness(0, 0, 0, 10)
            };
            lookStack.Children.Add(sliderOpacity);

            var themeRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            themeRow.Children.Add(new TextBlock
            {
                Text = "深淺色主題：",
                VerticalAlignment = VerticalAlignment.Center,
                Width = 105,
                Foreground = new SolidColorBrush(fg)
            });
            cmbTheme = new ComboBox();
            cmbTheme.Items.Add("跟隨 Windows 系統");
            cmbTheme.Items.Add("深色主題");
            cmbTheme.Items.Add("淺色主題");
            cmbTheme.SelectedIndex = (int)workingConfig.Theme;
            themeRow.Children.Add(cmbTheme);
            lookStack.Children.Add(themeRow);

            var intRow = new DockPanel();
            intRow.Children.Add(new TextBlock
            {
                Text = "更新頻率：",
                VerticalAlignment = VerticalAlignment.Center,
                Width = 105,
                Foreground = new SolidColorBrush(fg)
            });
            cmbInterval = new ComboBox();
            cmbInterval.Items.Add("0.5 秒（高靈敏）");
            cmbInterval.Items.Add("1 秒（標準）");
            cmbInterval.Items.Add("2 秒（省電）");
            if (workingConfig.RefreshIntervalMs <= 600) cmbInterval.SelectedIndex = 0;
            else if (workingConfig.RefreshIntervalMs <= 1400) cmbInterval.SelectedIndex = 1;
            else cmbInterval.SelectedIndex = 2;
            intRow.Children.Add(cmbInterval);
            lookStack.Children.Add(intRow);

            lookCard.Child = lookStack;
            root.Children.Add(lookCard);

            // 3. Behavior card
            root.Children.Add(MakeSectionTitle("視窗行為與開機啟動", subFg));
            var behCard = MakeCard(cardBg, borderCol);
            var behStack = new StackPanel();
            chkPinned = MakeCheck("釘選在最上層（不被其他視窗遮住）", workingConfig.PinnedTopMost, fg);
            chkCompact = MakeCheck("精簡數值模式（隱藏波形圖，僅顯示數值與動態圖示）", workingConfig.CompactMode, fg);
            chkClickThrough = MakeCheck("滑鼠穿透鎖定（防誤觸，可從系統匣右鍵解除）", workingConfig.ClickThrough, fg);
            chkAutoStart = MakeCheck("開機時自動啟動 DeskMetrics", workingConfig.AutoStartWithWindows, fg);
            chkPinned.Margin = new Thickness(0, 2, 0, 5);
            chkCompact.Margin = new Thickness(0, 0, 0, 5);
            chkClickThrough.Margin = new Thickness(0, 0, 0, 5);
            chkAutoStart.Margin = new Thickness(0, 0, 0, 2);
            behStack.Children.Add(chkPinned);
            behStack.Children.Add(chkCompact);
            behStack.Children.Add(chkClickThrough);
            behStack.Children.Add(chkAutoStart);
            behCard.Child = behStack;
            root.Children.Add(behCard);

            // Buttons
            var btnPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 14, 0, 0)
            };
            var btnOk = new Button
            {
                Content = "套用並儲存",
                Width = 104,
                Height = 30,
                Background = new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                IsDefault = true
            };
            btnOk.Click += (s, e) =>
            {
                PullFromControls();
                DialogResult = true;
                Close();
            };

            var btnCancel = new Button
            {
                Content = "取消",
                Width = 76,
                Height = 30,
                Margin = new Thickness(8, 0, 0, 0),
                IsCancel = true
            };
            btnPanel.Children.Add(btnOk);
            btnPanel.Children.Add(btnCancel);
            root.Children.Add(btnPanel);

            Content = root;

            RoutedEventHandler anyCheckChanged = (s, e) => OnControlChanged();
            chkCpu.Checked += anyCheckChanged;
            chkCpu.Unchecked += anyCheckChanged;
            chkDisk.Checked += anyCheckChanged;
            chkDisk.Unchecked += anyCheckChanged;
            chkNetwork.Checked += anyCheckChanged;
            chkNetwork.Unchecked += anyCheckChanged;
            chkMemory.Checked += anyCheckChanged;
            chkMemory.Unchecked += anyCheckChanged;
            chkPinned.Checked += anyCheckChanged;
            chkPinned.Unchecked += anyCheckChanged;
            chkCompact.Checked += anyCheckChanged;
            chkCompact.Unchecked += anyCheckChanged;
            chkClickThrough.Checked += anyCheckChanged;
            chkClickThrough.Unchecked += anyCheckChanged;

            sliderOpacity.ValueChanged += (s, e) =>
            {
                lblOpacityVal.Text = string.Format("{0:0}%", sliderOpacity.Value * 100);
                OnControlChanged();
            };
            cmbTheme.SelectionChanged += (s, e) => OnControlChanged();
            cmbInterval.SelectionChanged += (s, e) => OnControlChanged();

            isInitializing = false;
        }

        private void OnControlChanged()
        {
            if (isInitializing) return;
            PullFromControls();
            if (onLiveApply != null) onLiveApply(workingConfig);
        }

        private void PullFromControls()
        {
            bool c = chkCpu.IsChecked == true;
            bool d = chkDisk.IsChecked == true;
            bool n = chkNetwork.IsChecked == true;
            bool m = chkMemory.IsChecked == true;
            if (!c && !d && !n && !m)
            {
                c = true;
                chkCpu.IsChecked = true;
            }
            workingConfig.ShowCpu = c;
            workingConfig.ShowDisk = d;
            workingConfig.ShowNetwork = n;
            workingConfig.ShowMemory = m;

            workingConfig.Opacity = Math.Round(sliderOpacity.Value, 2);
            int ti = cmbTheme.SelectedIndex;
            if (ti < 0 || ti > 2) ti = 0;
            workingConfig.Theme = (ThemeMode)ti;

            int ii = cmbInterval.SelectedIndex;
            if (ii == 0) workingConfig.RefreshIntervalMs = 500;
            else if (ii == 2) workingConfig.RefreshIntervalMs = 2000;
            else workingConfig.RefreshIntervalMs = 1000;

            workingConfig.PinnedTopMost = chkPinned.IsChecked == true;
            workingConfig.CompactMode = chkCompact.IsChecked == true;
            workingConfig.ClickThrough = chkClickThrough.IsChecked == true;
            workingConfig.AutoStartWithWindows = chkAutoStart.IsChecked == true;
        }

        public WidgetConfig ResultConfig
        {
            get { return workingConfig; }
        }

        private static TextBlock MakeSectionTitle(string text, Color color)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(color),
                Margin = new Thickness(2, 6, 0, 5)
            };
        }

        private static Border MakeCard(Color bg, Color border)
        {
            return new Border
            {
                Background = new SolidColorBrush(bg),
                BorderBrush = new SolidColorBrush(border),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 4)
            };
        }

        private static CheckBox MakeCheck(string text, bool isChecked, Color fg)
        {
            return new CheckBox
            {
                Content = text,
                IsChecked = isChecked,
                Foreground = new SolidColorBrush(fg),
                VerticalContentAlignment = VerticalAlignment.Center
            };
        }
    }
}
