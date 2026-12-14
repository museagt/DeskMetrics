using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DeskMetrics
{
    public class WidgetWindow : Window
    {
        private readonly WidgetConfig config;
        private readonly Action onSaveConfig;
        private readonly Action onOpenSettings;
        private readonly Action onRefreshIntervalChanged;

        private HwndSource hwndSource;
        private bool effectiveLightTheme;
        private bool isDragging;
        public bool AllowClose { get; set; }
        public bool IsClosed { get; private set; }

        private Border outerBorder;
        private Border headerBorder;
        private Ellipse statusDot;
        private TextBlock headerTitle;
        private Button btnPin;
        private Button btnCompact;
        private Button btnSettings;
        private Button btnClose;

        private Grid bodyGrid;
        private RowDefinition cpuRow;
        private RowDefinition diskRow;
        private RowDefinition netRow;
        private RowDefinition memRow;

        private Border cpuCard;
        private MiniMeterIcon cpuPrimaryIcon;
        private TextBlock cpuPrimaryText;
        private MiniMeterIcon cpuSecondaryIcon;
        private TextBlock cpuSecondaryText;
        private ResourceGraphControl cpuGraph;

        private Border diskCard;
        private MiniMeterIcon diskPrimaryIcon;
        private TextBlock diskPrimaryText;
        private MiniMeterIcon diskSecondaryIcon;
        private TextBlock diskSecondaryText;
        private ResourceGraphControl diskGraph;

        private Border netCard;
        private MiniMeterIcon netPrimaryIcon;
        private TextBlock netPrimaryText;
        private MiniMeterIcon netSecondaryIcon;
        private TextBlock netSecondaryText;
        private ResourceGraphControl netGraph;

        private Border memCard;
        private MiniMeterIcon memPrimaryIcon;
        private TextBlock memPrimaryText;
        private MiniMeterIcon memSecondaryIcon;
        private TextBlock memSecondaryText;
        private ResourceGraphControl memGraph;

        private SystemMetricsSnapshot lastSnapshot;

        public WidgetWindow(WidgetConfig cfg, Action saveConfigCb, Action openSettingsCb, Action refreshIntervalCb)
        {
            config = cfg;
            onSaveConfig = saveConfigCb;
            onOpenSettings = openSettingsCb;
            onRefreshIntervalChanged = refreshIntervalCb;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.Height;
            FontFamily = new FontFamily("Microsoft JhengHei UI, Segoe UI");

            if (config.Left < 0 || IsOffVirtualScreen(config.Left, config.Top, config.Width))
            {
                Rect wa = SystemParameters.WorkArea;
                config.Left = Math.Max(16, wa.Right - config.Width - 20);
                config.Top = Math.Max(16, wa.Top + 24);
            }
            Left = config.Left;
            Top = config.Top;
            Width = config.Width;

            BuildUi();
            ApplyConfigAndTheme();
            UpdateMetrics(new SystemMetricsSnapshot());
        }

        private static bool IsOffVirtualScreen(double x, double y, double w)
        {
            double vsLeft = SystemParameters.VirtualScreenLeft;
            double vsTop = SystemParameters.VirtualScreenTop;
            double vsRight = vsLeft + SystemParameters.VirtualScreenWidth;
            double vsBottom = vsTop + SystemParameters.VirtualScreenHeight;
            return (x + w < vsLeft + 40) || (x > vsRight - 40) || (y + 32 < vsTop + 10) || (y > vsBottom - 32);
        }

        private void BuildUi()
        {
            var mainGrid = new Grid();

            outerBorder = new Border
            {
                CornerRadius = new CornerRadius(0),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(0)
            };

            var rootDock = new DockPanel { LastChildFill = true };

            // Header bar (draggable)
            headerBorder = new Border
            {
                CornerRadius = new CornerRadius(0),
                Padding = new Thickness(10, 6, 6, 6),
                Cursor = Cursors.SizeAll
            };
            headerBorder.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    isDragging = true;
                    try
                    {
                        DragMove();
                        config.Left = Left;
                        config.Top = Top;
                        if (onSaveConfig != null) onSaveConfig();
                    }
                    catch { }
                    finally
                    {
                        isDragging = false;
                    }
                }
            };
            DockPanel.SetDock(headerBorder, Dock.Top);

            var headerDock = new DockPanel();

            var btnStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(btnStack, Dock.Right);

            btnPin = MakeHeaderBtn("📌", "釘選最上層 / 貼齊桌面");
            btnPin.Click += (s, e) =>
            {
                config.PinnedTopMost = !config.PinnedTopMost;
                ApplyConfigAndTheme();
                if (onSaveConfig != null) onSaveConfig();
            };

            btnCompact = MakeHeaderBtn("▤", "切換「圖表模式 / 精簡數值模式」");
            btnCompact.Click += (s, e) =>
            {
                config.CompactMode = !config.CompactMode;
                config.Height = 0;
                ApplyConfigAndTheme();
                if (onSaveConfig != null) onSaveConfig();
            };

            btnSettings = MakeHeaderBtn("⚙", "設定顯示項目與外觀");
            btnSettings.Click += (s, e) =>
            {
                if (onOpenSettings != null) onOpenSettings();
            };

            btnClose = MakeHeaderBtn("✕", "隱藏至右下角系統匣");
            btnClose.Click += (s, e) => Hide();

            btnStack.Children.Add(btnPin);
            btnStack.Children.Add(btnCompact);
            btnStack.Children.Add(btnSettings);
            btnStack.Children.Add(btnClose);
            headerDock.Children.Add(btnStack);

            var titleStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            statusDot = new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = new SolidColorBrush(Color.FromRgb(0x22, 0xC5, 0x5E)),
                Margin = new Thickness(0, 0, 7, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            headerTitle = new TextBlock
            {
                Text = "DeskMetrics 系統資源",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            titleStack.Children.Add(statusDot);
            titleStack.Children.Add(headerTitle);
            headerDock.Children.Add(titleStack);

            headerBorder.Child = headerDock;
            rootDock.Children.Add(headerBorder);

            // Body grid containing the 4 metric sections (supports proportional vertical resize)
            bodyGrid = new Grid { Margin = new Thickness(8, 6, 8, 8) };
            cpuRow = new RowDefinition { Height = new GridLength(1, GridUnitType.Star) };
            diskRow = new RowDefinition { Height = new GridLength(1, GridUnitType.Star) };
            netRow = new RowDefinition { Height = new GridLength(1, GridUnitType.Star) };
            memRow = new RowDefinition { Height = new GridLength(1, GridUnitType.Star) };
            bodyGrid.RowDefinitions.Add(cpuRow);
            bodyGrid.RowDefinitions.Add(diskRow);
            bodyGrid.RowDefinitions.Add(netRow);
            bodyGrid.RowDefinitions.Add(memRow);

            cpuCard = BuildMetricSection("CPU", out cpuPrimaryIcon, out cpuPrimaryText, out cpuSecondaryIcon, out cpuSecondaryText, out cpuGraph);
            diskCard = BuildMetricSection("磁碟", out diskPrimaryIcon, out diskPrimaryText, out diskSecondaryIcon, out diskSecondaryText, out diskGraph);
            netCard = BuildMetricSection("網路", out netPrimaryIcon, out netPrimaryText, out netSecondaryIcon, out netSecondaryText, out netGraph);
            memCard = BuildMetricSection("記憶體", out memPrimaryIcon, out memPrimaryText, out memSecondaryIcon, out memSecondaryText, out memGraph);

            Grid.SetRow(cpuCard, 0);
            Grid.SetRow(diskCard, 1);
            Grid.SetRow(netCard, 2);
            Grid.SetRow(memCard, 3);

            bodyGrid.Children.Add(cpuCard);
            bodyGrid.Children.Add(diskCard);
            bodyGrid.Children.Add(netCard);
            bodyGrid.Children.Add(memCard);

            rootDock.Children.Add(bodyGrid);
            outerBorder.Child = rootDock;
            mainGrid.Children.Add(outerBorder);

            AddResizeThumbs(mainGrid);

            Content = mainGrid;
            SetupContextMenu();
        }

        private void AddResizeThumbs(Grid mainGrid)
        {
            var thumbTemplate = new ControlTemplate(typeof(Thumb));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            thumbTemplate.VisualTree = borderFactory;

            // 4 edges
            Thumb leftThumb = MakeThumb(thumbTemplate, 5, double.NaN, HorizontalAlignment.Left, VerticalAlignment.Stretch, Cursors.SizeWE);
            leftThumb.DragDelta += (s, e) => ResizeHorizontal(true, e.HorizontalChange);

            Thumb rightThumb = MakeThumb(thumbTemplate, 5, double.NaN, HorizontalAlignment.Right, VerticalAlignment.Stretch, Cursors.SizeWE);
            rightThumb.DragDelta += (s, e) => ResizeHorizontal(false, e.HorizontalChange);

            Thumb topThumb = MakeThumb(thumbTemplate, double.NaN, 4, HorizontalAlignment.Stretch, VerticalAlignment.Top, Cursors.SizeNS);
            topThumb.DragDelta += (s, e) => ResizeVertical(true, e.VerticalChange);

            Thumb bottomThumb = MakeThumb(thumbTemplate, double.NaN, 5, HorizontalAlignment.Stretch, VerticalAlignment.Bottom, Cursors.SizeNS);
            bottomThumb.DragDelta += (s, e) => ResizeVertical(false, e.VerticalChange);

            // 4 corners
            Thumb topLeftThumb = MakeThumb(thumbTemplate, 7, 7, HorizontalAlignment.Left, VerticalAlignment.Top, Cursors.SizeNWSE);
            topLeftThumb.DragDelta += (s, e) => { ResizeHorizontal(true, e.HorizontalChange); ResizeVertical(true, e.VerticalChange); };

            Thumb topRightThumb = MakeThumb(thumbTemplate, 7, 7, HorizontalAlignment.Right, VerticalAlignment.Top, Cursors.SizeNESW);
            topRightThumb.DragDelta += (s, e) => { ResizeHorizontal(false, e.HorizontalChange); ResizeVertical(true, e.VerticalChange); };

            Thumb bottomLeftThumb = MakeThumb(thumbTemplate, 7, 7, HorizontalAlignment.Left, VerticalAlignment.Bottom, Cursors.SizeNESW);
            bottomLeftThumb.DragDelta += (s, e) => { ResizeHorizontal(true, e.HorizontalChange); ResizeVertical(false, e.VerticalChange); };

            Thumb bottomRightThumb = MakeThumb(thumbTemplate, 7, 7, HorizontalAlignment.Right, VerticalAlignment.Bottom, Cursors.SizeNWSE);
            bottomRightThumb.DragDelta += (s, e) => { ResizeHorizontal(false, e.HorizontalChange); ResizeVertical(false, e.VerticalChange); };

            Thumb[] all = { leftThumb, rightThumb, topThumb, bottomThumb, topLeftThumb, topRightThumb, bottomLeftThumb, bottomRightThumb };
            for (int i = 0; i < all.Length; i++)
            {
                all[i].DragStarted += (s, e) => { isDragging = true; };
                all[i].DragCompleted += (s, e) =>
                {
                    isDragging = false;
                    config.Left = Left;
                    config.Top = Top;
                    config.Width = Width;
                    if (SizeToContent == SizeToContent.Manual)
                    {
                        config.Height = Height;
                    }
                    if (onSaveConfig != null) onSaveConfig();
                };
                mainGrid.Children.Add(all[i]);
            }
        }

        private static Thumb MakeThumb(ControlTemplate template, double width, double height,
            HorizontalAlignment hAlign, VerticalAlignment vAlign, Cursor cursor)
        {
            var t = new Thumb
            {
                HorizontalAlignment = hAlign,
                VerticalAlignment = vAlign,
                Background = Brushes.Transparent,
                Template = template,
                Cursor = cursor
            };
            if (!double.IsNaN(width)) t.Width = width;
            if (!double.IsNaN(height)) t.Height = height;
            return t;
        }

        private void ResizeHorizontal(bool fromLeft, double delta)
        {
            double curW = ActualWidth > 0 ? ActualWidth : Width;
            if (fromLeft)
            {
                double nextW = Clamp(curW - delta, 240.0, 640.0);
                double diff = curW - nextW;
                Left += diff;
                Width = nextW;
            }
            else
            {
                Width = Clamp(curW + delta, 240.0, 640.0);
            }
            config.Left = Left;
            config.Width = Width;
        }

        private void ResizeVertical(bool fromTop, double delta)
        {
            double minH = ComputeMinHeight();
            double curH = ActualHeight > 0 ? ActualHeight : minH;
            if (SizeToContent != SizeToContent.Manual)
            {
                SizeToContent = SizeToContent.Manual;
                Height = curH;
            }

            if (fromTop)
            {
                double nextH = Clamp(curH - delta, minH, 900.0);
                double diff = curH - nextH;
                Top += diff;
                Height = nextH;
            }
            else
            {
                Height = Clamp(curH + delta, minH, 900.0);
            }
            config.Top = Top;
            config.Height = Height;
        }

        private double ComputeMinHeight()
        {
            int count = 0;
            if (config.ShowCpu) count++;
            if (config.ShowDisk) count++;
            if (config.ShowNetwork) count++;
            if (config.ShowMemory) count++;
            if (count == 0) count = 1;

            double perRow = config.CompactMode ? 28.0 : 66.0;
            return 34.0 + 14.0 + count * perRow;
        }

        private static double Clamp(double val, double min, double max)
        {
            if (double.IsNaN(val) || double.IsInfinity(val)) return min;
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }

        private Border BuildMetricSection(
            string title,
            out MiniMeterIcon icon1,
            out TextBlock txt1,
            out MiniMeterIcon icon2,
            out TextBlock txt2,
            out ResourceGraphControl graph)
        {
            var card = new Border
            {
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(2, 4, 2, 6),
                Margin = new Thickness(0, 0, 0, 2)
            };

            var cardDock = new DockPanel { LastChildFill = true };

            // Row 1: Title + dual live metric values with mini icons
            var topGrid = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var lblTitle = new TextBlock
            {
                Text = title,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(lblTitle, 0);
            topGrid.Children.Add(lblTitle);

            var pair1 = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 4, 0)
            };
            icon1 = new MiniMeterIcon { Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center };
            txt1 = new TextBlock { FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
            pair1.Children.Add(icon1);
            pair1.Children.Add(txt1);
            Grid.SetColumn(pair1, 1);
            topGrid.Children.Add(pair1);

            var pair2 = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(8, 0, 0, 0)
            };
            icon2 = new MiniMeterIcon { Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center };
            txt2 = new TextBlock { FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
            pair2.Children.Add(icon2);
            pair2.Children.Add(txt2);
            Grid.SetColumn(pair2, 2);
            topGrid.Children.Add(pair2);

            DockPanel.SetDock(topGrid, Dock.Top);
            cardDock.Children.Add(topGrid);

            graph = new ResourceGraphControl { MinHeight = 32, Height = double.NaN };
            cardDock.Children.Add(graph);

            card.Child = cardDock;
            return card;
        }

        private static Button MakeHeaderBtn(string symbol, string tip)
        {
            return new Button
            {
                Content = symbol,
                ToolTip = tip,
                Width = 22,
                Height = 20,
                FontSize = 11,
                Margin = new Thickness(2, 0, 0, 0),
                Padding = new Thickness(0),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
        }

        private void SetupContextMenu()
        {
            var cm = new ContextMenu();
            cm.Opened += (s, e) => RebuildContextMenu(cm);
            ContextMenu = cm;
        }

        private void RebuildContextMenu(ContextMenu cm)
        {
            cm.Items.Clear();

            var miPin = new MenuItem { Header = config.PinnedTopMost ? "✓ 釘選在最上層（點擊改為貼齊桌面）" : "釘選在最上層" };
            miPin.Click += (s, e) => { config.PinnedTopMost = !config.PinnedTopMost; ApplyConfigAndTheme(); if (onSaveConfig != null) onSaveConfig(); };
            cm.Items.Add(miPin);

            var miCompact = new MenuItem { Header = config.CompactMode ? "✓ 精簡數值模式" : "精簡數值模式（隱藏波形圖）" };
            miCompact.Click += (s, e) =>
            {
                config.CompactMode = !config.CompactMode;
                config.Height = 0;
                ApplyConfigAndTheme();
                if (onSaveConfig != null) onSaveConfig();
            };
            cm.Items.Add(miCompact);

            var miClick = new MenuItem { Header = "滑鼠穿透鎖定（防誤觸）", IsChecked = config.ClickThrough };
            miClick.Click += (s, e) => { config.ClickThrough = !config.ClickThrough; ApplyConfigAndTheme(); if (onSaveConfig != null) onSaveConfig(); };
            cm.Items.Add(miClick);

            cm.Items.Add(new Separator());

            cm.Items.Add(MakeToggleMetricMenu("顯示 CPU", config.ShowCpu, v => config.ShowCpu = v));
            cm.Items.Add(MakeToggleMetricMenu("顯示 磁碟", config.ShowDisk, v => config.ShowDisk = v));
            cm.Items.Add(MakeToggleMetricMenu("顯示 網路", config.ShowNetwork, v => config.ShowNetwork = v));
            cm.Items.Add(MakeToggleMetricMenu("顯示 記憶體", config.ShowMemory, v => config.ShowMemory = v));

            cm.Items.Add(new Separator());

            var miOpacity = new MenuItem { Header = string.Format("不透明度 ({0:0}%)", config.Opacity * 100) };
            double[] presets = { 1.0, 0.92, 0.80, 0.65, 0.45 };
            for (int i = 0; i < presets.Length; i++)
            {
                double val = presets[i];
                var sub = new MenuItem
                {
                    Header = string.Format("{0:0}%", val * 100),
                    IsChecked = Math.Abs(config.Opacity - val) < 0.03
                };
                sub.Click += (s, e) => { config.Opacity = val; ApplyConfigAndTheme(); if (onSaveConfig != null) onSaveConfig(); };
                miOpacity.Items.Add(sub);
            }
            cm.Items.Add(miOpacity);

            var miSettings = new MenuItem { Header = "開啟詳細設定..." };
            miSettings.Click += (s, e) => { if (onOpenSettings != null) onOpenSettings(); };
            cm.Items.Add(miSettings);

            var miAutoStart = new MenuItem { Header = "開機時自動啟動", IsChecked = config.AutoStartWithWindows };
            miAutoStart.Click += (s, e) =>
            {
                config.AutoStartWithWindows = !config.AutoStartWithWindows;
                ConfigManager.ApplyAutoStart(config.AutoStartWithWindows);
                if (onSaveConfig != null) onSaveConfig();
            };
            cm.Items.Add(miAutoStart);

            var miHide = new MenuItem { Header = "隱藏至系統匣" };
            miHide.Click += (s, e) => Hide();
            cm.Items.Add(miHide);
        }

        private MenuItem MakeToggleMetricMenu(string label, bool current, Action<bool> setter)
        {
            var mi = new MenuItem { Header = label, IsChecked = current };
            mi.Click += (s, e) =>
            {
                setter(!current);
                config.Height = 0;
                ConfigManager.EnsureDefaults(config);
                ApplyConfigAndTheme();
                if (onSaveConfig != null) onSaveConfig();
            };
            return mi;
        }

        public bool ResolveEffectiveLightTheme()
        {
            if (config.Theme == ThemeMode.Light) return true;
            if (config.Theme == ThemeMode.Dark) return false;
            return Win32Interop.GetSystemUsesLightTheme();
        }

        public void ApplyConfigAndTheme()
        {
            ConfigManager.EnsureDefaults(config);
            effectiveLightTheme = ResolveEffectiveLightTheme();
            Width = config.Width;

            byte alpha = (byte)Math.Round(config.Opacity * 255.0);
            Color bodyBg = effectiveLightTheme
                ? Color.FromArgb(alpha, 0xF8, 0xFA, 0xFC)
                : Color.FromArgb(alpha, 0x14, 0x18, 0x21);
            Color headerBg = effectiveLightTheme
                ? Color.FromArgb(alpha, 0xE2, 0xE8, 0xF0)
                : Color.FromArgb(alpha, 0x1E, 0x24, 0x31);
            Color borderCol = effectiveLightTheme
                ? Color.FromRgb(0xCB, 0xD5, 0xE1)
                : Color.FromRgb(0x33, 0x41, 0x55);
            Color dividerCol = effectiveLightTheme
                ? Color.FromArgb(140, 0xCB, 0xD5, 0xE1)
                : Color.FromArgb(120, 0x33, 0x41, 0x55);
            Color titleFg = effectiveLightTheme
                ? Color.FromRgb(0x0F, 0x17, 0x2A)
                : Color.FromRgb(0xF1, 0xF5, 0xF9);
            Color textFg = effectiveLightTheme
                ? Color.FromRgb(0x1E, 0x29, 0x3B)
                : Color.FromRgb(0xE2, 0xE8, 0xF0);

            outerBorder.Background = new SolidColorBrush(bodyBg);
            outerBorder.BorderBrush = new SolidColorBrush(borderCol);
            headerBorder.Background = new SolidColorBrush(headerBg);
            headerTitle.Foreground = new SolidColorBrush(titleFg);

            btnPin.Foreground = new SolidColorBrush(config.PinnedTopMost
                ? Color.FromRgb(0x3B, 0x82, 0xF6)
                : titleFg);
            btnPin.Opacity = config.PinnedTopMost ? 1.0 : 0.65;
            btnCompact.Foreground = new SolidColorBrush(titleFg);
            btnSettings.Foreground = new SolidColorBrush(titleFg);
            btnClose.Foreground = new SolidColorBrush(titleFg);

            ApplyCardTheme(cpuCard, dividerCol, textFg);
            ApplyCardTheme(diskCard, dividerCol, textFg);
            ApplyCardTheme(netCard, dividerCol, textFg);
            ApplyCardTheme(memCard, dividerCol, textFg);

            cpuCard.Visibility = config.ShowCpu ? Visibility.Visible : Visibility.Collapsed;
            diskCard.Visibility = config.ShowDisk ? Visibility.Visible : Visibility.Collapsed;
            netCard.Visibility = config.ShowNetwork ? Visibility.Visible : Visibility.Collapsed;
            memCard.Visibility = config.ShowMemory ? Visibility.Visible : Visibility.Collapsed;

            cpuRow.Height = config.ShowCpu ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            diskRow.Height = config.ShowDisk ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            netRow.Height = config.ShowNetwork ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            memRow.Height = config.ShowMemory ? new GridLength(1, GridUnitType.Star) : new GridLength(0);

            Visibility graphVis = config.CompactMode ? Visibility.Collapsed : Visibility.Visible;
            cpuGraph.Visibility = graphVis;
            diskGraph.Visibility = graphVis;
            netGraph.Visibility = graphVis;
            memGraph.Visibility = graphVis;

            // Remove bottom border from the last visible card
            Border[] cards = { cpuCard, diskCard, netCard, memCard };
            Border lastVisible = null;
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i].Visibility == Visibility.Visible)
                {
                    cards[i].BorderThickness = new Thickness(0, 0, 0, 1);
                    lastVisible = cards[i];
                }
            }
            if (lastVisible != null)
            {
                lastVisible.BorderThickness = new Thickness(0);
            }

            if (config.Height > 0)
            {
                SizeToContent = SizeToContent.Manual;
                Height = Math.Max(ComputeMinHeight(), config.Height);
            }
            else
            {
                SizeToContent = SizeToContent.Height;
            }

            Topmost = config.PinnedTopMost;
            if (hwndSource != null && hwndSource.Handle != IntPtr.Zero)
            {
                Win32Interop.SetWindowZOrderAndExStyle(hwndSource.Handle, config.PinnedTopMost, config.ClickThrough);
            }

            if (lastSnapshot != null)
            {
                UpdateMetrics(lastSnapshot);
            }
            if (onRefreshIntervalChanged != null) onRefreshIntervalChanged();
        }

        private static void ApplyCardTheme(Border card, Color dividerCol, Color textFg)
        {
            card.BorderBrush = new SolidColorBrush(dividerCol);
            var dock = card.Child as DockPanel;
            if (dock != null && dock.Children.Count > 0)
            {
                var topGrid = dock.Children[0] as Grid;
                if (topGrid != null)
                {
                    foreach (UIElement child in topGrid.Children)
                    {
                        var tb = child as TextBlock;
                        if (tb != null) tb.Foreground = new SolidColorBrush(textFg);
                        var sp = child as StackPanel;
                        if (sp != null)
                        {
                            foreach (UIElement inner in sp.Children)
                            {
                                var innerTb = inner as TextBlock;
                                if (innerTb != null) innerTb.Foreground = new SolidColorBrush(textFg);
                            }
                        }
                    }
                }
            }
        }

        public void UpdateMetrics(SystemMetricsSnapshot snap)
        {
            if (snap == null) return;
            lastSnapshot = snap;

            Color greenCol = Color.FromRgb(0x22, 0xE5, 0x5A);
            Color blueCol = Color.FromRgb(0x38, 0xBD, 0xF8);

            // Pulse status dot slightly on each update
            statusDot.Opacity = statusDot.Opacity > 0.8 ? 0.55 : 1.0;

            // 1. CPU
            cpuPrimaryText.Text = string.Format("{0:0}% 使用率", snap.CpuUsagePercent);
            cpuSecondaryText.Text = string.Format("{0:0}% 最大頻率", snap.CpuMaxFreqPercent);
            cpuPrimaryIcon.Update(snap.CpuUsagePercent, greenCol, effectiveLightTheme);
            cpuSecondaryIcon.Update(Math.Min(100.0, snap.CpuMaxFreqPercent), blueCol, effectiveLightTheme);
            cpuGraph.Update(snap.CpuUsageHistory, snap.CpuFreqHistory, "100%", effectiveLightTheme);

            // 2. Disk
            diskPrimaryText.Text = SystemMonitorService.FormatBytesPerSec(snap.DiskBytesPerSec);
            diskSecondaryText.Text = string.Format("{0:0}% 啟用時間", snap.DiskActivePercent);
            double diskPct = snap.DiskScaleCeilingBytes > 0
                ? Math.Min(100.0, (snap.DiskBytesPerSec / snap.DiskScaleCeilingBytes) * 100.0)
                : 0.0;
            diskPrimaryIcon.Update(diskPct, greenCol, effectiveLightTheme);
            diskSecondaryIcon.Update(snap.DiskActivePercent, blueCol, effectiveLightTheme);
            diskGraph.Update(snap.DiskIoHistory, snap.DiskActiveHistory, snap.DiskScaleLabel, effectiveLightTheme);

            // 3. Network
            netPrimaryText.Text = SystemMonitorService.FormatBitsPerSec(snap.NetworkBitsPerSec);
            netSecondaryText.Text = string.Format("{0:0}% 網路使用率", snap.NetworkUsagePercent);
            double netPct = snap.NetworkScaleCeilingBits > 0
                ? Math.Min(100.0, (snap.NetworkBitsPerSec / snap.NetworkScaleCeilingBits) * 100.0)
                : 0.0;
            netPrimaryIcon.Update(netPct, greenCol, effectiveLightTheme);
            netSecondaryIcon.Update(snap.NetworkUsagePercent, blueCol, effectiveLightTheme);
            netGraph.Update(snap.NetIoHistory, snap.NetUsageHistory, snap.NetworkScaleLabel, effectiveLightTheme);
            netCard.ToolTip = string.Format("下載 ↓ {0}   |   上傳 ↑ {1}",
                SystemMonitorService.FormatBitsPerSec(snap.NetworkRxBitsPerSec),
                SystemMonitorService.FormatBitsPerSec(snap.NetworkTxBitsPerSec));

            // 4. Memory
            memPrimaryText.Text = string.Format("{0:0} 硬性錯誤/秒", snap.MemoryHardFaultsPerSec);
            memSecondaryText.Text = snap.MemoryTotalGb > 0
                ? string.Format("{0:0}% ({1:0.0}/{2:0.0}GB)", snap.MemoryUsedPercent, snap.MemoryUsedGb, snap.MemoryTotalGb)
                : string.Format("{0:0}% 記憶體", snap.MemoryUsedPercent);
            double faultPct = snap.MemoryFaultScaleCeiling > 0
                ? Math.Min(100.0, (snap.MemoryHardFaultsPerSec / snap.MemoryFaultScaleCeiling) * 100.0)
                : 0.0;
            memPrimaryIcon.Update(faultPct, greenCol, effectiveLightTheme);
            memSecondaryIcon.Update(snap.MemoryUsedPercent, blueCol, effectiveLightTheme);
            memGraph.Update(snap.MemFaultHistory, snap.MemUsedHistory, snap.MemoryFaultScaleLabel, effectiveLightTheme);
        }

        public void ResetToTopRight()
        {
            Rect wa = SystemParameters.WorkArea;
            Left = Math.Max(16, wa.Right - Width - 20);
            Top = Math.Max(16, wa.Top + 24);
            config.Left = Left;
            config.Top = Top;
            if (onSaveConfig != null) onSaveConfig();
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (!AllowClose)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnClosing(e);
        }

        protected override void OnClosed(EventArgs e)
        {
            IsClosed = true;
            if (hwndSource != null)
            {
                try { hwndSource.RemoveHook(WndProc); } catch { }
                hwndSource = null;
            }
            base.OnClosed(e);
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            hwndSource = PresentationSource.FromVisual(this) as HwndSource;
            if (hwndSource != null)
            {
                hwndSource.AddHook(WndProc);
                Win32Interop.SetWindowZOrderAndExStyle(hwndSource.Handle, config.PinnedTopMost, config.ClickThrough);
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            try
            {
                if (msg == Win32Interop.WM_WINDOWPOSCHANGING && lParam != IntPtr.Zero && !isDragging)
                {
                    var pos = (Win32Interop.WINDOWPOS)System.Runtime.InteropServices.Marshal.PtrToStructure(
                        lParam, typeof(Win32Interop.WINDOWPOS));
                    if ((pos.flags & Win32Interop.SWP_NOZORDER) == 0)
                    {
                        pos.hwndInsertAfter = config.PinnedTopMost ? Win32Interop.HWND_TOPMOST : Win32Interop.HWND_BOTTOM;
                        System.Runtime.InteropServices.Marshal.StructureToPtr(pos, lParam, false);
                    }
                }
                else if (msg == Win32Interop.WM_SYSCOMMAND)
                {
                    int cmd = unchecked((int)wParam.ToInt64()) & 0xFFF0;
                    if (cmd == Win32Interop.SC_MINIMIZE)
                    {
                        handled = true;
                        return IntPtr.Zero;
                    }
                }
            }
            catch { }
            return IntPtr.Zero;
        }
    }
}
