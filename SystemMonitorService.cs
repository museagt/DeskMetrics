using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Threading;

namespace DeskMetrics
{
    public class SystemMonitorService : IDisposable
    {
        private PerformanceCounter cpuUsageCounter;
        private PerformanceCounter cpuPerfCounter;
        private PerformanceCounter diskBytesCounter;
        private PerformanceCounter diskTimeCounter;
        private bool diskUseIdleTime;
        private PerformanceCounter memFaultCounter;

        private readonly object lockObj = new object();
        private volatile bool countersReady;
        private volatile bool disposed;

        private NetworkInterface[] cachedNics;
        private DateTime lastNicRefreshUtc = DateTime.MinValue;
        private long lastNetBytes;
        private long lastNetRxBytes;
        private long lastNetTxBytes;
        private DateTime lastNetSampleUtc = DateTime.MinValue;

        private readonly MetricSeries cpuSeries = new MetricSeries();
        private readonly MetricSeries diskSeries = new MetricSeries();
        private readonly MetricSeries netSeries = new MetricSeries();
        private readonly MetricSeries memSeries = new MetricSeries();

        public SystemMonitorService()
        {
            // Seed initial zero points so charts render cleanly right away
            for (int i = 0; i < 20; i++)
            {
                cpuSeries.Push(0, 0);
                diskSeries.Push(0, 0);
                netSeries.Push(0, 0);
                memSeries.Push(0, 0);
            }

            ReadNetworkCounters(out lastNetBytes, out lastNetRxBytes, out lastNetTxBytes);
            lastNetSampleUtc = DateTime.UtcNow;

            ThreadPool.QueueUserWorkItem(InitCountersAsync);
        }

        private void InitCountersAsync(object state)
        {
            if (disposed) return;

            PerformanceCounter cCpu = null;
            PerformanceCounter cFreq = null;
            PerformanceCounter cDiskB = null;
            PerformanceCounter cDiskT = null;
            PerformanceCounter cMemF = null;

            try
            {
                cCpu = TryCreateCounter("Processor Information", "% Processor Utility", "_Total");
                if (cCpu == null) cCpu = TryCreateCounter("Processor", "% Processor Time", "_Total");
                if (cCpu != null) { try { cCpu.NextValue(); } catch { } }
            }
            catch { }

            try
            {
                cFreq = TryCreateCounter("Processor Information", "% of Maximum Frequency", "_Total");
                if (cFreq == null) cFreq = TryCreateCounter("Processor Information", "% Processor Performance", "_Total");
                if (cFreq != null) { try { cFreq.NextValue(); } catch { } }
            }
            catch { }

            try
            {
                cDiskB = TryCreateCounter("PhysicalDisk", "Disk Bytes/sec", "_Total");
                if (cDiskB != null) { try { cDiskB.NextValue(); } catch { } }
            }
            catch { }

            bool useIdle = false;
            try
            {
                cDiskT = TryCreateCounter("PhysicalDisk", "% Idle Time", "_Total");
                if (cDiskT != null)
                {
                    useIdle = true;
                    try { cDiskT.NextValue(); } catch { }
                }
                else
                {
                    cDiskT = TryCreateCounter("PhysicalDisk", "% Disk Time", "_Total");
                    if (cDiskT != null) { try { cDiskT.NextValue(); } catch { } }
                }
            }
            catch { }

            try
            {
                cMemF = TryCreateCounter("Memory", "Pages Input/sec", null);
                if (cMemF == null) cMemF = TryCreateCounter("Memory", "Page Faults/sec", null);
                if (cMemF != null) { try { cMemF.NextValue(); } catch { } }
            }
            catch { }

            lock (lockObj)
            {
                if (disposed)
                {
                    DisposeCounter(cCpu);
                    DisposeCounter(cFreq);
                    DisposeCounter(cDiskB);
                    DisposeCounter(cDiskT);
                    DisposeCounter(cMemF);
                    return;
                }
                cpuUsageCounter = cCpu;
                cpuPerfCounter = cFreq;
                diskBytesCounter = cDiskB;
                diskTimeCounter = cDiskT;
                diskUseIdleTime = useIdle;
                memFaultCounter = cMemF;
                countersReady = true;
            }
        }

        private static PerformanceCounter TryCreateCounter(string category, string counter, string instance)
        {
            try
            {
                if (string.IsNullOrEmpty(instance))
                    return new PerformanceCounter(category, counter, true);
                return new PerformanceCounter(category, counter, instance, true);
            }
            catch
            {
                return null;
            }
        }

        private static double SafeNextValue(PerformanceCounter counter, double fallback)
        {
            if (counter == null) return fallback;
            try
            {
                float v = counter.NextValue();
                if (float.IsNaN(v) || float.IsInfinity(v)) return fallback;
                return Math.Max(0.0, (double)v);
            }
            catch
            {
                return fallback;
            }
        }

        public SystemMetricsSnapshot Sample()
        {
            return Sample(true);
        }

        public SystemMetricsSnapshot Sample(bool includeHistories)
        {
            var snap = new SystemMetricsSnapshot();

            double cpuUsage = 0;
            double cpuFreq = 100;
            double diskBps = 0;
            double diskTime = 0;
            double memFaults = 0;

            lock (lockObj)
            {
                if (countersReady && !disposed)
                {
                    cpuUsage = Clamp(SafeNextValue(cpuUsageCounter, 0.0), 0.0, 100.0);
                    cpuFreq = Clamp(SafeNextValue(cpuPerfCounter, 100.0), 0.0, 100.0);
                    diskBps = Math.Max(0.0, SafeNextValue(diskBytesCounter, 0.0));
                    double rawDiskTime = SafeNextValue(diskTimeCounter, diskUseIdleTime ? 100.0 : 0.0);
                    diskTime = diskUseIdleTime
                        ? Clamp(100.0 - rawDiskTime, 0.0, 100.0)
                        : Clamp(rawDiskTime, 0.0, 100.0);
                    memFaults = Math.Max(0.0, SafeNextValue(memFaultCounter, 0.0));
                }
            }

            // Network delta across active physical/virtual adapters (excluding loopback/tunnel)
            long curNetTotal;
            long curRx;
            long curTx;
            long maxLinkBps = ReadNetworkCounters(out curNetTotal, out curRx, out curTx);
            DateTime nowUtc = DateTime.UtcNow;
            double elapsedSec = (nowUtc - lastNetSampleUtc).TotalSeconds;
            double netBitsPerSec = 0;
            double netRxBitsPerSec = 0;
            double netTxBitsPerSec = 0;
            if (elapsedSec > 0.05 && curNetTotal >= lastNetBytes)
            {
                netBitsPerSec = ((curNetTotal - lastNetBytes) * 8.0) / elapsedSec;
                if (curRx >= lastNetRxBytes) netRxBitsPerSec = ((curRx - lastNetRxBytes) * 8.0) / elapsedSec;
                if (curTx >= lastNetTxBytes) netTxBitsPerSec = ((curTx - lastNetTxBytes) * 8.0) / elapsedSec;
            }
            lastNetBytes = curNetTotal;
            lastNetRxBytes = curRx;
            lastNetTxBytes = curTx;
            lastNetSampleUtc = nowUtc;

            double netUtilPct = 0;
            if (maxLinkBps > 0 && netBitsPerSec > 0)
            {
                netUtilPct = Clamp((netBitsPerSec / maxLinkBps) * 100.0, 0.0, 100.0);
            }

            // Physical memory via GlobalMemoryStatusEx
            MemoryStatusInfo memInfo = Win32Interop.GetMemoryStatus();
            double totalGb = memInfo.TotalPhysicalBytes / (1024.0 * 1024.0 * 1024.0);
            double availGb = memInfo.AvailablePhysicalBytes / (1024.0 * 1024.0 * 1024.0);
            double usedGb = Math.Max(0.0, totalGb - availGb);
            double memPct = memInfo.MemoryLoadPercent;
            if (totalGb > 0 && memPct <= 0)
            {
                memPct = Clamp((usedGb / totalGb) * 100.0, 0.0, 100.0);
            }

            cpuSeries.Push(cpuUsage, Clamp(cpuFreq, 0.0, 100.0));
            diskSeries.Push(diskBps, diskTime);
            netSeries.Push(netBitsPerSec, netUtilPct);
            memSeries.Push(memFaults, memPct);

            snap.CpuUsagePercent = cpuUsage;
            snap.CpuMaxFreqPercent = cpuFreq;

            snap.DiskBytesPerSec = diskBps;
            snap.DiskActivePercent = diskTime;

            snap.NetworkBitsPerSec = netBitsPerSec;
            snap.NetworkRxBitsPerSec = netRxBitsPerSec;
            snap.NetworkTxBitsPerSec = netTxBitsPerSec;
            snap.NetworkUsagePercent = netUtilPct;

            snap.MemoryHardFaultsPerSec = memFaults;
            snap.MemoryUsedPercent = memPct;
            snap.MemoryUsedGb = usedGb;
            snap.MemoryTotalGb = totalGb;

            // Compute dynamic Resource Monitor ceilings
            double diskMax = GetMax(diskSeries.Primary);
            string diskLabel;
            snap.DiskScaleCeilingBytes = PickDiskScale(diskMax, out diskLabel);
            snap.DiskScaleLabel = diskLabel;

            double netMax = GetMax(netSeries.Primary);
            string netLabel;
            snap.NetworkScaleCeilingBits = PickNetworkScale(netMax, out netLabel);
            snap.NetworkScaleLabel = netLabel;

            double faultMax = GetMax(memSeries.Primary);
            string faultLabel;
            snap.MemoryFaultScaleCeiling = PickFaultScale(faultMax, out faultLabel);
            snap.MemoryFaultScaleLabel = faultLabel;

            // Normalize primary histories to 0..100% of current chart ceiling when graph mode is active
            if (includeHistories)
            {
                snap.CpuUsageHistory = new List<double>(cpuSeries.Primary);
                snap.CpuFreqHistory = new List<double>(cpuSeries.Secondary);

                snap.DiskIoHistory = NormalizeList(diskSeries.Primary, snap.DiskScaleCeilingBytes);
                snap.DiskActiveHistory = new List<double>(diskSeries.Secondary);

                snap.NetIoHistory = NormalizeList(netSeries.Primary, snap.NetworkScaleCeilingBits);
                snap.NetUsageHistory = new List<double>(netSeries.Secondary);

                snap.MemFaultHistory = NormalizeList(memSeries.Primary, snap.MemoryFaultScaleCeiling);
                snap.MemUsedHistory = new List<double>(memSeries.Secondary);
            }

            return snap;
        }

        private long ReadNetworkCounters(out long totalBytes, out long rxBytes, out long txBytes)
        {
            totalBytes = 0;
            rxBytes = 0;
            txBytes = 0;
            long activeSpeedBps = 0;
            try
            {
                DateTime now = DateTime.UtcNow;
                if (cachedNics == null || (now - lastNicRefreshUtc).TotalSeconds > 30.0)
                {
                    cachedNics = NetworkInterface.GetAllNetworkInterfaces();
                    lastNicRefreshUtc = now;
                }
                NetworkInterface[] nics = cachedNics;
                for (int i = 0; i < nics.Length; i++)
                {
                    NetworkInterface nic = nics[i];
                    if (nic == null) continue;
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;

                    try
                    {
                        IPInterfaceStatistics stats = nic.GetIPStatistics();
                        rxBytes += stats.BytesReceived;
                        txBytes += stats.BytesSent;
                        totalBytes += stats.BytesReceived + stats.BytesSent;
                        if (nic.Speed > activeSpeedBps && nic.Speed < 1000000000000L)
                        {
                            activeSpeedBps = nic.Speed;
                        }
                    }
                    catch { }
                }
            }
            catch { }
            return activeSpeedBps > 0 ? activeSpeedBps : 1000000000L;
        }

        private static List<double> NormalizeList(List<double> raw, double ceiling)
        {
            var result = new List<double>(raw.Count);
            double div = ceiling > 0 ? ceiling : 1.0;
            for (int i = 0; i < raw.Count; i++)
            {
                result.Add(Clamp((raw[i] / div) * 100.0, 0.0, 100.0));
            }
            return result;
        }

        private static double GetMax(List<double> values)
        {
            double m = 0;
            for (int i = 0; i < values.Count; i++)
            {
                if (values[i] > m) m = values[i];
            }
            return m;
        }

        private static double PickDiskScale(double maxBytes, out string label)
        {
            if (maxBytes <= 100.0 * 1024.0) { label = "100 KB/秒"; return 100.0 * 1024.0; }
            if (maxBytes <= 1024.0 * 1024.0) { label = "1 MB/秒"; return 1024.0 * 1024.0; }
            if (maxBytes <= 10.0 * 1024.0 * 1024.0) { label = "10 MB/秒"; return 10.0 * 1024.0 * 1024.0; }
            if (maxBytes <= 100.0 * 1024.0 * 1024.0) { label = "100 MB/秒"; return 100.0 * 1024.0 * 1024.0; }
            label = "1 GB/秒";
            return 1024.0 * 1024.0 * 1024.0;
        }

        private static double PickNetworkScale(double maxBits, out string label)
        {
            if (maxBits <= 100.0 * 1000.0) { label = "100 Kbps"; return 100.0 * 1000.0; }
            if (maxBits <= 1000.0 * 1000.0) { label = "1 Mbps"; return 1000.0 * 1000.0; }
            if (maxBits <= 10.0 * 1000.0 * 1000.0) { label = "10 Mbps"; return 10.0 * 1000.0 * 1000.0; }
            if (maxBits <= 100.0 * 1000.0 * 1000.0) { label = "100 Mbps"; return 100.0 * 1000.0 * 1000.0; }
            label = "1 Gbps";
            return 1000.0 * 1000.0 * 1000.0;
        }

        private static double PickFaultScale(double maxFaults, out string label)
        {
            if (maxFaults <= 100.0) { label = "100 /秒"; return 100.0; }
            if (maxFaults <= 1000.0) { label = "1,000 /秒"; return 1000.0; }
            label = "10,000 /秒";
            return 10000.0;
        }

        public static string FormatBytesPerSec(double bytes)
        {
            if (bytes < 1024.0) return string.Format("{0:0} B/秒", bytes);
            if (bytes < 1024.0 * 1024.0) return string.Format("{0:0} KB/秒", bytes / 1024.0);
            if (bytes < 1024.0 * 1024.0 * 1024.0) return string.Format("{0:0.0} MB/秒", bytes / (1024.0 * 1024.0));
            return string.Format("{0:0.00} GB/秒", bytes / (1024.0 * 1024.0 * 1024.0));
        }

        public static string FormatBitsPerSec(double bits)
        {
            if (bits < 1000.0) return string.Format("{0:0} bps", bits);
            if (bits < 1000.0 * 1000.0) return string.Format("{0:0} Kbps", bits / 1000.0);
            if (bits < 1000.0 * 1000.0 * 1000.0) return string.Format("{0:0.0} Mbps", bits / (1000.0 * 1000.0));
            return string.Format("{0:0.00} Gbps", bits / (1000.0 * 1000.0 * 1000.0));
        }

        public static SystemMetricsSnapshot CreatePreviewSnapshot()
        {
            var snap = new SystemMetricsSnapshot();
            snap.CpuUsagePercent = 42;
            snap.CpuMaxFreqPercent = 100;
            snap.DiskBytesPerSec = 1.8 * 1024.0 * 1024.0;
            snap.DiskActivePercent = 14;
            snap.DiskScaleCeilingBytes = 10.0 * 1024.0 * 1024.0;
            snap.DiskScaleLabel = "10 MB/秒";

            snap.NetworkBitsPerSec = 4.2 * 1000.0 * 1000.0;
            snap.NetworkRxBitsPerSec = 3.5 * 1000.0 * 1000.0;
            snap.NetworkTxBitsPerSec = 0.7 * 1000.0 * 1000.0;
            snap.NetworkUsagePercent = 4;
            snap.NetworkScaleCeilingBits = 10.0 * 1000.0 * 1000.0;
            snap.NetworkScaleLabel = "10 Mbps";

            snap.MemoryHardFaultsPerSec = 18;
            snap.MemoryUsedPercent = 54;
            snap.MemoryUsedGb = 17.3;
            snap.MemoryTotalGb = 32.0;
            snap.MemoryFaultScaleCeiling = 100.0;
            snap.MemoryFaultScaleLabel = "100 /秒";

            double[] cpuWave = { 28, 35, 52, 48, 63, 71, 58, 44, 39, 46, 51, 66, 74, 62, 55, 48, 38, 42, 47, 42 };
            double[] cpuFreq = { 92, 95, 98, 100, 100, 100, 99, 97, 96, 98, 100, 100, 100, 100, 98, 97, 96, 98, 100, 100 };
            double[] diskWave = { 6, 12, 45, 22, 8, 5, 19, 64, 32, 14, 9, 4, 28, 52, 36, 16, 10, 8, 22, 18 };
            double[] diskAct = { 4, 8, 24, 15, 6, 3, 12, 38, 20, 9, 5, 2, 18, 30, 21, 10, 6, 5, 16, 14 };
            double[] netWave = { 12, 18, 25, 42, 38, 61, 49, 30, 22, 19, 28, 55, 72, 64, 48, 35, 29, 37, 44, 42 };
            double[] netUtil = { 1, 2, 2, 4, 3, 6, 5, 3, 2, 2, 3, 5, 7, 6, 5, 3, 3, 4, 4, 4 };
            double[] memFault = { 4, 8, 12, 6, 3, 15, 29, 44, 19, 10, 7, 5, 11, 24, 31, 16, 9, 12, 21, 18 };
            double[] memUsed = { 51, 51, 52, 52, 52, 53, 53, 53, 53, 54, 54, 54, 54, 54, 54, 54, 54, 54, 54, 54 };

            for (int rep = 0; rep < 3; rep++)
            {
                for (int i = 0; i < 20; i++)
                {
                    snap.CpuUsageHistory.Add(cpuWave[i]);
                    snap.CpuFreqHistory.Add(cpuFreq[i]);
                    snap.DiskIoHistory.Add(diskWave[i]);
                    snap.DiskActiveHistory.Add(diskAct[i]);
                    snap.NetIoHistory.Add(netWave[i]);
                    snap.NetUsageHistory.Add(netUtil[i]);
                    snap.MemFaultHistory.Add(memFault[i]);
                    snap.MemUsedHistory.Add(memUsed[i]);
                }
            }

            return snap;
        }

        private static double Clamp(double val, double min, double max)
        {
            if (double.IsNaN(val) || double.IsInfinity(val)) return min;
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }

        private static void DisposeCounter(PerformanceCounter c)
        {
            if (c != null)
            {
                try { c.Dispose(); } catch { }
            }
        }

        public void Dispose()
        {
            disposed = true;
            lock (lockObj)
            {
                DisposeCounter(cpuUsageCounter); cpuUsageCounter = null;
                DisposeCounter(cpuPerfCounter); cpuPerfCounter = null;
                DisposeCounter(diskBytesCounter); diskBytesCounter = null;
                DisposeCounter(diskTimeCounter); diskTimeCounter = null;
                DisposeCounter(memFaultCounter); memFaultCounter = null;
            }
        }
    }
}
