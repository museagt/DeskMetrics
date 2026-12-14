using System;
using System.Drawing;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace DeskMetrics
{
    public class App : Application
    {
        private static Mutex singleInstanceMutex;

        private WidgetConfig config;
        private WidgetWindow widgetWindow;
        private SystemMonitorService monitorService;
        private DispatcherTimer sampleTimer;
        private Forms.NotifyIcon trayIcon;
        private Icon trayIconImage;
        private IntPtr trayHIcon;
        private SettingsDialog openSettings;
        private int unhandledGuard;
        private bool isShuttingDown;

        [STAThread]
        public static int Main(string[] args)
        {
            Win32Interop.HardenDllSearchOrder();

            if (args != null && args.Length >= 2 && args[0].Equals("--render-preview", StringComparison.OrdinalIgnoreCase))
            {
                return RunRenderPreview(args[1]);
            }

            string mutexName = BuildPerUserMutexName();
            bool createdNew;
            singleInstanceMutex = new Mutex(true, mutexName, out createdNew);
            if (!createdNew)
            {
                singleInstanceMutex.Dispose();
                singleInstanceMutex = null;
                MessageBox.Show(
                    "DeskMetrics 已經在背景執行中，請於右下角系統匣找到圖示。",
                    "DeskMetrics",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return 0;
            }

            try
            {
                var app = new App();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                app.DispatcherUnhandledException += (s, e) =>
                {
                    e.Handled = true;
                    if (Interlocked.Exchange(ref app.unhandledGuard, 1) != 0)
                    {
                        return;
                    }
                    if (app.sampleTimer != null)
                    {
                        try { app.sampleTimer.Stop(); } catch { }
                    }
                    string logPath = WriteCrashLog(e.Exception);
                    MessageBox.Show(
                        "DeskMetrics 發生未預期錯誤，已儲存紀錄至：\n" + logPath,
                        "DeskMetrics",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    app.CleanupAndShutdown(1);
                };

                app.Startup += (s, e) => app.OnAppStartup();
                app.Exit += (s, e) => app.CleanupResources();
                return app.Run();
            }
            finally
            {
                if (singleInstanceMutex != null)
                {
                    try { singleInstanceMutex.ReleaseMutex(); } catch { }
                    singleInstanceMutex.Dispose();
                    singleInstanceMutex = null;
                }
            }
        }

        private void OnAppStartup()
        {
            config = ConfigManager.Load();
            monitorService = new SystemMonitorService();

            widgetWindow = new WidgetWindow(
                config,
                () => ConfigManager.Save(config),
                OpenSettingsDialog,
                UpdateTimerInterval);

            SetupTrayIcon();
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

            sampleTimer = new DispatcherTimer();
            sampleTimer.Interval = TimeSpan.FromMilliseconds(config.RefreshIntervalMs);
            sampleTimer.Tick += (s, e) =>
            {
                if (monitorService != null && widgetWindow != null && !widgetWindow.IsClosed)
                {
                    lastMetricsSnapshot = monitorService.Sample(!config.CompactMode);
                    widgetWindow.UpdateMetrics(lastMetricsSnapshot);
                }
            };
            sampleTimer.Start();

            widgetWindow.Show();
            lastMetricsSnapshot = monitorService.Sample(!config.CompactMode);
            widgetWindow.UpdateMetrics(lastMetricsSnapshot);
        }

        private void UpdateTimerInterval()
        {
            if (sampleTimer != null && config != null)
            {
                sampleTimer.Interval = TimeSpan.FromMilliseconds(config.RefreshIntervalMs);
            }
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category == UserPreferenceCategory.General || e.Category == UserPreferenceCategory.Color)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (widgetWindow != null && config.Theme == ThemeMode.System)
                    {
                        widgetWindow.ApplyConfigAndTheme();
                    }
                }));
            }
        }

        private void OpenSettingsDialog()
        {
            if (openSettings != null)
            {
                openSettings.Activate();
                return;
            }

            WidgetConfig snapshotBackup = new WidgetConfig
            {
                ConfigVersion = config.ConfigVersion,
                Left = config.Left,
                Top = config.Top,
                Width = config.Width,
                Opacity = config.Opacity,
                PinnedTopMost = config.PinnedTopMost,
                CompactMode = config.CompactMode,
                ClickThrough = config.ClickThrough,
                Theme = config.Theme,
                RefreshIntervalMs = config.RefreshIntervalMs,
                AutoStartWithWindows = config.AutoStartWithWindows,
                ShowCpu = config.ShowCpu,
                ShowDisk = config.ShowDisk,
                ShowNetwork = config.ShowNetwork,
                ShowMemory = config.ShowMemory
            };

            openSettings = new SettingsDialog(
                config,
                widgetWindow.ResolveEffectiveLightTheme(),
                liveCfg =>
                {
                    CopySettings(liveCfg, config);
                    widgetWindow.ApplyConfigAndTheme();
                });

            bool? ok = openSettings.ShowDialog();
            if (!isShuttingDown)
            {
                if (ok == true)
                {
                    CopySettings(openSettings.ResultConfig, config);
                    ConfigManager.ApplyAutoStart(config.AutoStartWithWindows);
                    ConfigManager.Save(config);
                }
                else
                {
                    CopySettings(snapshotBackup, config);
                }
                if (widgetWindow != null && !widgetWindow.IsClosed)
                {
                    widgetWindow.ApplyConfigAndTheme();
                }
            }
            openSettings = null;
        }

        private static void CopySettings(WidgetConfig src, WidgetConfig dst)
        {
            dst.Opacity = src.Opacity;
            dst.PinnedTopMost = src.PinnedTopMost;
            dst.CompactMode = src.CompactMode;
            dst.ClickThrough = src.ClickThrough;
            dst.Theme = src.Theme;
            dst.RefreshIntervalMs = src.RefreshIntervalMs;
            dst.AutoStartWithWindows = src.AutoStartWithWindows;
            dst.ShowCpu = src.ShowCpu;
            dst.ShowDisk = src.ShowDisk;
            dst.ShowNetwork = src.ShowNetwork;
            dst.ShowMemory = src.ShowMemory;
        }

        private void EnsureWidgetVisible()
        {
            if (widgetWindow == null || widgetWindow.IsClosed)
            {
                widgetWindow = new WidgetWindow(
                    config,
                    () => ConfigManager.Save(config),
                    OpenSettingsDialog,
                    UpdateTimerInterval);
                if (lastMetricsSnapshot != null) widgetWindow.UpdateMetrics(lastMetricsSnapshot);
            }
            widgetWindow.Show();
        }

        private SystemMetricsSnapshot lastMetricsSnapshot;

        private void SetupTrayIcon()
        {
            trayIcon = new Forms.NotifyIcon();
            trayIcon.Text = "DeskMetrics 桌面系統資源";
            trayIconImage = CreateTrayIconBitmap();
            trayIcon.Icon = trayIconImage;
            trayIcon.Visible = true;

            var menu = new Forms.ContextMenuStrip();
            trayIcon.ContextMenuStrip = menu;

            menu.Opening += (s, e) =>
            {
                menu.Items.Clear();
                bool settingsBusy = (openSettings != null);

                bool isVis = widgetWindow != null && !widgetWindow.IsClosed && widgetWindow.IsVisible;
                var miToggleVis = new Forms.ToolStripMenuItem(isVis ? "隱藏 Widget" : "顯示 Widget");
                miToggleVis.Click += (s2, e2) =>
                {
                    if (widgetWindow != null && !widgetWindow.IsClosed && widgetWindow.IsVisible)
                        widgetWindow.Hide();
                    else
                        EnsureWidgetVisible();
                };
                menu.Items.Add(miToggleVis);

                var miPin = new Forms.ToolStripMenuItem("釘選在最上層") { Checked = config.PinnedTopMost, Enabled = !settingsBusy };
                miPin.Click += (s2, e2) =>
                {
                    config.PinnedTopMost = !config.PinnedTopMost;
                    EnsureWidgetVisible();
                    widgetWindow.ApplyConfigAndTheme();
                    ConfigManager.Save(config);
                };
                menu.Items.Add(miPin);

                var miCompact = new Forms.ToolStripMenuItem("精簡數值模式") { Checked = config.CompactMode, Enabled = !settingsBusy };
                miCompact.Click += (s2, e2) =>
                {
                    config.CompactMode = !config.CompactMode;
                    config.Height = 0;
                    EnsureWidgetVisible();
                    widgetWindow.ApplyConfigAndTheme();
                    ConfigManager.Save(config);
                };
                menu.Items.Add(miCompact);

                var miClickThrough = new Forms.ToolStripMenuItem("滑鼠穿透鎖定") { Checked = config.ClickThrough, Enabled = !settingsBusy };
                miClickThrough.Click += (s2, e2) =>
                {
                    config.ClickThrough = !config.ClickThrough;
                    EnsureWidgetVisible();
                    widgetWindow.ApplyConfigAndTheme();
                    ConfigManager.Save(config);
                };
                menu.Items.Add(miClickThrough);

                menu.Items.Add(new Forms.ToolStripSeparator());

                var miResetPos = new Forms.ToolStripMenuItem("重設位置至桌面右上角");
                miResetPos.Click += (s2, e2) =>
                {
                    EnsureWidgetVisible();
                    widgetWindow.ResetToTopRight();
                };
                menu.Items.Add(miResetPos);

                var miSettings = new Forms.ToolStripMenuItem("設定...");
                miSettings.Click += (s2, e2) => OpenSettingsDialog();
                menu.Items.Add(miSettings);

                var miAutoStart = new Forms.ToolStripMenuItem("開機時自動啟動") { Checked = config.AutoStartWithWindows, Enabled = !settingsBusy };
                miAutoStart.Click += (s2, e2) =>
                {
                    config.AutoStartWithWindows = !config.AutoStartWithWindows;
                    ConfigManager.ApplyAutoStart(config.AutoStartWithWindows);
                    ConfigManager.Save(config);
                };
                menu.Items.Add(miAutoStart);

                menu.Items.Add(new Forms.ToolStripSeparator());

                var miExit = new Forms.ToolStripMenuItem("結束 DeskMetrics");
                miExit.Click += (s2, e2) => CleanupAndShutdown(0);
                menu.Items.Add(miExit);
            };

            trayIcon.DoubleClick += (s, e) =>
            {
                if (widgetWindow != null && !widgetWindow.IsClosed && widgetWindow.IsVisible)
                    widgetWindow.Hide();
                else
                    EnsureWidgetVisible();
            };
        }

        private Icon CreateTrayIconBitmap()
        {
            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    Icon assoc = Icon.ExtractAssociatedIcon(exePath);
                    if (assoc != null) return assoc;
                }
            }
            catch { }

            using (var bmp = new Bitmap(16, 16))
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(System.Drawing.Color.FromArgb(20, 26, 36));
                using (var pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(56, 189, 248)))
                {
                    g.DrawRectangle(pen, 0, 0, 15, 15);
                }
                using (var green = new SolidBrush(System.Drawing.Color.FromArgb(34, 229, 90)))
                {
                    g.FillRectangle(green, 3, 9, 2, 4);
                    g.FillRectangle(green, 7, 5, 2, 8);
                    g.FillRectangle(green, 11, 3, 2, 10);
                }
                trayHIcon = bmp.GetHicon();
                return Icon.FromHandle(trayHIcon);
            }
        }

        private void CleanupAndShutdown(int code)
        {
            isShuttingDown = true;
            CleanupResources();
            Shutdown(code);
        }

        private void CleanupResources()
        {
            isShuttingDown = true;
            try { SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged; } catch { }
            if (sampleTimer != null)
            {
                try { sampleTimer.Stop(); } catch { }
                sampleTimer = null;
            }
            if (widgetWindow != null && !widgetWindow.IsClosed)
            {
                try
                {
                    widgetWindow.AllowClose = true;
                    widgetWindow.Close();
                }
                catch { }
            }
            if (monitorService != null)
            {
                monitorService.Dispose();
                monitorService = null;
            }
            if (trayIcon != null)
            {
                try
                {
                    trayIcon.Visible = false;
                    trayIcon.Dispose();
                }
                catch { }
                trayIcon = null;
            }
            if (trayIconImage != null)
            {
                try { trayIconImage.Dispose(); } catch { }
                trayIconImage = null;
            }
            if (trayHIcon != IntPtr.Zero)
            {
                Win32Interop.SafeDestroyIcon(trayHIcon);
                trayHIcon = IntPtr.Zero;
            }
        }

        private static string BuildPerUserMutexName()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                {
                    if (id != null && id.User != null)
                    {
                        return @"Local\DeskMetrics_SingleInstance_" + id.User.Value;
                    }
                }
            }
            catch { }
            return @"Local\DeskMetrics_SingleInstance_Default";
        }

        private static string WriteCrashLog(Exception ex)
        {
            string logPath = Path.Combine(ConfigManager.GetConfigDirectory(), "crash.log");
            try
            {
                string dir = ConfigManager.GetConfigDirectory();
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string entry = string.Format("[{0:yyyy-MM-dd HH:mm:ss}] {1}\r\n\r\n",
                    DateTime.Now, ex != null ? ex.ToString() : "Unknown error");
                File.AppendAllText(logPath, entry, Encoding.UTF8);
            }
            catch { }
            return logPath;
        }

        private static int RunRenderPreview(string outDir)
        {
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

            var app = new App();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            app.Startup += (s, e) =>
            {
                try
                {
                    SystemMetricsSnapshot previewSnap = SystemMonitorService.CreatePreviewSnapshot();

                    // 1. Dark theme full graph mode
                    var cfgDark = new WidgetConfig
                    {
                        Theme = ThemeMode.Dark,
                        Opacity = 0.94,
                        Width = 340,
                        Left = -3000,
                        Top = -3000,
                        PinnedTopMost = true,
                        CompactMode = false
                    };
                    var wDark = new WidgetWindow(cfgDark, null, null, null);
                    wDark.UpdateMetrics(previewSnap);
                    wDark.Show();
                    RenderWindowToPng(wDark, Path.Combine(outDir, "widget_dark_full.png"));
                    wDark.Close();

                    // 2. Light theme full graph mode
                    var cfgLight = new WidgetConfig
                    {
                        Theme = ThemeMode.Light,
                        Opacity = 0.96,
                        Width = 340,
                        Left = -3000,
                        Top = -3000,
                        PinnedTopMost = false,
                        CompactMode = false
                    };
                    var wLight = new WidgetWindow(cfgLight, null, null, null);
                    wLight.UpdateMetrics(previewSnap);
                    wLight.Show();
                    RenderWindowToPng(wLight, Path.Combine(outDir, "widget_light_full.png"));
                    wLight.Close();

                    // 3. Dark theme compact mode
                    var cfgCompact = new WidgetConfig
                    {
                        Theme = ThemeMode.Dark,
                        Opacity = 0.94,
                        Width = 340,
                        Left = -3000,
                        Top = -3000,
                        PinnedTopMost = true,
                        CompactMode = true
                    };
                    var wCompact = new WidgetWindow(cfgCompact, null, null, null);
                    wCompact.UpdateMetrics(previewSnap);
                    wCompact.Show();
                    RenderWindowToPng(wCompact, Path.Combine(outDir, "widget_dark_compact.png"));
                    wCompact.Close();

                    // 4. Settings dialog
                    var dlg = new SettingsDialog(cfgDark, false, null);
                    dlg.WindowStartupLocation = WindowStartupLocation.Manual;
                    dlg.Left = -3000;
                    dlg.Top = -3000;
                    dlg.Show();
                    RenderWindowToPng(dlg, Path.Combine(outDir, "settings_dialog.png"));
                    dlg.Close();
                }
                finally
                {
                    app.Shutdown(0);
                }
            };

            return app.Run();
        }

        private static void RenderWindowToPng(Window win, string filePath)
        {
            win.UpdateLayout();
            var fe = win.Content as FrameworkElement;
            if (fe != null) fe.UpdateLayout();

            int w = Math.Max(1, (int)Math.Ceiling(win.ActualWidth));
            int h = Math.Max(1, (int)Math.Ceiling(win.ActualHeight));

            var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            Visual targetVisual = (win.Content as Visual) ?? (Visual)win;
            rtb.Render(targetVisual);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(rtb));
            using (var fs = File.Create(filePath))
            {
                encoder.Save(fs);
            }
        }
    }
}
