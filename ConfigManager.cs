using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace DeskMetrics
{
    public static class ConfigManager
    {
        private const string RunRegistryKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "DeskMetrics";
        private const int MaxConfigBytes = 1024 * 1024;
        private static readonly object SaveLock = new object();

        public static string GetConfigDirectory()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "DeskMetrics");
        }

        public static string GetConfigPath()
        {
            return Path.Combine(GetConfigDirectory(), "config.json");
        }

        public static WidgetConfig Load()
        {
            string path = GetConfigPath();
            WidgetConfig cfg = null;
            if (File.Exists(path))
            {
                try
                {
                    FileInfo fi = new FileInfo(path);
                    if (fi.Length > 0 && fi.Length <= MaxConfigBytes)
                    {
                        string json = File.ReadAllText(path, Encoding.UTF8);
                        var ser = new JavaScriptSerializer();
                        ser.RecursionLimit = 16;
                        cfg = ser.Deserialize<WidgetConfig>(json);
                    }
                }
                catch
                {
                    cfg = null;
                }
            }
            if (cfg == null) cfg = new WidgetConfig();
            EnsureDefaults(cfg);
            cfg.AutoStartWithWindows = IsAutoStartEnabled();
            return cfg;
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryKey, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(RunValueName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static void Save(WidgetConfig cfg)
        {
            if (cfg == null) return;
            EnsureDefaults(cfg);
            lock (SaveLock)
            {
                try
                {
                    string dir = GetConfigDirectory();
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    var ser = new JavaScriptSerializer();
                    string json = ser.Serialize(cfg);
                    string path = GetConfigPath();
                    string tmp = path + ".tmp";
                    File.WriteAllText(tmp, json, Encoding.UTF8);
                    if (File.Exists(path))
                    {
                        File.Replace(tmp, path, null);
                    }
                    else
                    {
                        File.Move(tmp, path);
                    }
                }
                catch { }
            }
        }

        public static void EnsureDefaults(WidgetConfig cfg)
        {
            if (cfg == null) return;
            if (cfg.ConfigVersion <= 0) cfg.ConfigVersion = 1;

            if (double.IsNaN(cfg.Width) || double.IsInfinity(cfg.Width)) cfg.Width = 340;
            if (cfg.Width < 240) cfg.Width = 240;
            if (cfg.Width > 640) cfg.Width = 640;

            if (double.IsNaN(cfg.Height) || double.IsInfinity(cfg.Height) || cfg.Height < 0) cfg.Height = 0;
            if (cfg.Height > 0 && cfg.Height < 80) cfg.Height = 80;
            if (cfg.Height > 900) cfg.Height = 900;

            if (double.IsNaN(cfg.Opacity) || double.IsInfinity(cfg.Opacity)) cfg.Opacity = 0.92;
            if (cfg.Opacity < 0.30) cfg.Opacity = 0.30;
            if (cfg.Opacity > 1.00) cfg.Opacity = 1.00;

            if (cfg.RefreshIntervalMs < 500) cfg.RefreshIntervalMs = 500;
            if (cfg.RefreshIntervalMs > 5000) cfg.RefreshIntervalMs = 5000;

            if (double.IsNaN(cfg.Left) || double.IsInfinity(cfg.Left)) cfg.Left = -1;
            if (double.IsNaN(cfg.Top) || double.IsInfinity(cfg.Top)) cfg.Top = 48;

            if (!Enum.IsDefined(typeof(ThemeMode), cfg.Theme))
            {
                cfg.Theme = ThemeMode.System;
            }

            if (!cfg.ShowCpu && !cfg.ShowDisk && !cfg.ShowNetwork && !cfg.ShowMemory)
            {
                cfg.ShowCpu = true;
            }
        }

        public static void ApplyAutoStart(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryKey, true))
                {
                    if (key == null) return;
                    if (enabled)
                    {
                        string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                        if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                        {
                            key.SetValue(RunValueName, "\"" + exePath + "\"");
                        }
                    }
                    else
                    {
                        if (key.GetValue(RunValueName) != null)
                        {
                            key.DeleteValue(RunValueName, false);
                        }
                    }
                }
            }
            catch { }
        }
    }
}
