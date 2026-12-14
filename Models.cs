using System;
using System.Collections.Generic;

namespace DeskMetrics
{
    public enum ThemeMode
    {
        System = 0,
        Dark = 1,
        Light = 2
    }

    public class WidgetConfig
    {
        public int ConfigVersion { get; set; }
        public double Left { get; set; }
        public double Top { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public double Opacity { get; set; }
        public bool PinnedTopMost { get; set; }
        public bool CompactMode { get; set; }
        public bool ClickThrough { get; set; }
        public ThemeMode Theme { get; set; }
        public int RefreshIntervalMs { get; set; }
        public bool AutoStartWithWindows { get; set; }

        public bool ShowCpu { get; set; }
        public bool ShowDisk { get; set; }
        public bool ShowNetwork { get; set; }
        public bool ShowMemory { get; set; }

        public WidgetConfig()
        {
            ConfigVersion = 2;
            Left = -1;
            Top = 48;
            Width = 340;
            Height = 0;
            Opacity = 0.92;
            PinnedTopMost = true;
            CompactMode = true;
            ClickThrough = false;
            Theme = ThemeMode.System;
            RefreshIntervalMs = 1000;
            AutoStartWithWindows = false;

            ShowCpu = true;
            ShowDisk = true;
            ShowNetwork = true;
            ShowMemory = true;
        }
    }

    public class MetricSeries
    {
        public const int MaxPoints = 60;
        public List<double> Primary { get; private set; }
        public List<double> Secondary { get; private set; }

        public MetricSeries()
        {
            Primary = new List<double>(MaxPoints);
            Secondary = new List<double>(MaxPoints);
        }

        public void Push(double primaryVal, double secondaryVal)
        {
            Primary.Add(primaryVal);
            Secondary.Add(secondaryVal);
            while (Primary.Count > MaxPoints) Primary.RemoveAt(0);
            while (Secondary.Count > MaxPoints) Secondary.RemoveAt(0);
        }
    }

    public class SystemMetricsSnapshot
    {
        public double CpuUsagePercent { get; set; }
        public double CpuMaxFreqPercent { get; set; }

        public double DiskBytesPerSec { get; set; }
        public double DiskActivePercent { get; set; }
        public double DiskScaleCeilingBytes { get; set; }
        public string DiskScaleLabel { get; set; }

        public double NetworkBitsPerSec { get; set; }
        public double NetworkRxBitsPerSec { get; set; }
        public double NetworkTxBitsPerSec { get; set; }
        public double NetworkUsagePercent { get; set; }
        public double NetworkScaleCeilingBits { get; set; }
        public string NetworkScaleLabel { get; set; }

        public double MemoryHardFaultsPerSec { get; set; }
        public double MemoryUsedPercent { get; set; }
        public double MemoryUsedGb { get; set; }
        public double MemoryTotalGb { get; set; }
        public double MemoryFaultScaleCeiling { get; set; }
        public string MemoryFaultScaleLabel { get; set; }

        public List<double> CpuUsageHistory { get; set; }
        public List<double> CpuFreqHistory { get; set; }
        public List<double> DiskIoHistory { get; set; }
        public List<double> DiskActiveHistory { get; set; }
        public List<double> NetIoHistory { get; set; }
        public List<double> NetUsageHistory { get; set; }
        public List<double> MemFaultHistory { get; set; }
        public List<double> MemUsedHistory { get; set; }

        public SystemMetricsSnapshot()
        {
            DiskScaleCeilingBytes = 1024.0 * 1024.0;
            DiskScaleLabel = "1 MB/秒";
            NetworkScaleCeilingBits = 100.0 * 1000.0;
            NetworkScaleLabel = "100 Kbps";
            MemoryFaultScaleCeiling = 100.0;
            MemoryFaultScaleLabel = "100 /秒";

            CpuUsageHistory = new List<double>();
            CpuFreqHistory = new List<double>();
            DiskIoHistory = new List<double>();
            DiskActiveHistory = new List<double>();
            NetIoHistory = new List<double>();
            NetUsageHistory = new List<double>();
            MemFaultHistory = new List<double>();
            MemUsedHistory = new List<double>();
        }
    }
}
