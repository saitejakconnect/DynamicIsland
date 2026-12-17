using System.Management;
using System.Runtime.InteropServices;

namespace DynamicIsland;

/// <summary>Controls brightness of the laptop panel (WMI) and external monitors (DDC/CI).</summary>
public static class BrightnessService
{
    public static bool IsSupported => GetInternal() != null || ExternalMonitors().Any();

    public static int? Get()
    {
        var internalValue = GetInternal();
        if (internalValue != null) return internalValue;
        return ExternalMonitors().Select(m => (int?)m.Current).FirstOrDefault();
    }

    public static void Set(int percent)
    {
        percent = Math.Clamp(percent, 0, 100);
        SetInternal(percent);
        SetExternal(percent);
    }

    // ---- Laptop panel (WMI) ----
    private static int? GetInternal()
    {
        try
        {
            using var s = new ManagementObjectSearcher("root\\WMI", "SELECT CurrentBrightness FROM WmiMonitorBrightness");
            foreach (ManagementObject o in s.Get()) return Convert.ToInt32(o["CurrentBrightness"]);
        }
        catch { }
        return null;
    }

    private static void SetInternal(int percent)
    {
        try
        {
            using var s = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM WmiMonitorBrightnessMethods");
            foreach (ManagementObject o in s.Get())
                o.InvokeMethod("WmiSetBrightness", new object[] { 1u, (byte)percent });
        }
        catch { }
    }

    // ---- External monitors (DDC/CI via dxva2) ----
    private record struct Monitor(int Min, int Current, int Max);

    private static IEnumerable<Monitor> ExternalMonitors()
    {
        var result = new List<Monitor>();
        ForEachPhysicalMonitor(h =>
        {
            if (GetMonitorBrightness(h, out uint min, out uint cur, out uint max))
                result.Add(new Monitor((int)min, (int)cur, (int)max));
        });
        return result.Select(m => new Monitor(0, m.Max == m.Min ? 0 : (m.Current - m.Min) * 100 / (m.Max - m.Min), 100));
    }

    private static void SetExternal(int percent)
    {
        ForEachPhysicalMonitor(h =>
        {
            if (GetMonitorBrightness(h, out uint min, out _, out uint max))
                SetMonitorBrightness(h, (uint)(min + (max - min) * percent / 100));
        });
    }

    private static void ForEachPhysicalMonitor(Action<IntPtr> action)
    {
        var handles = new List<IntPtr>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr h, IntPtr _, ref RECT _, IntPtr _) =>
        {
            handles.Add(h);
            return true;
        }, IntPtr.Zero);

        foreach (var hMon in handles)
        {
            if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out uint count) || count == 0) continue;
            var arr = new PHYSICAL_MONITOR[count];
            if (!GetPhysicalMonitorsFromHMONITOR(hMon, count, arr)) continue;
            try { foreach (var pm in arr) action(pm.hPhysicalMonitor); }
            finally { DestroyPhysicalMonitors(count, arr); }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PHYSICAL_MONITOR
    {
        public IntPtr hPhysicalMonitor;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szPhysicalMonitorDescription;
    }

    private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdc, ref RECT rect, IntPtr data);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc proc, IntPtr data);

    [DllImport("dxva2.dll")]
    private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, out uint count);

    [DllImport("dxva2.dll")]
    private static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, uint count, [Out] PHYSICAL_MONITOR[] monitors);

    [DllImport("dxva2.dll")]
    private static extern bool DestroyPhysicalMonitors(uint count, PHYSICAL_MONITOR[] monitors);

    [DllImport("dxva2.dll")]
    private static extern bool GetMonitorBrightness(IntPtr h, out uint min, out uint cur, out uint max);

    [DllImport("dxva2.dll")]
    private static extern bool SetMonitorBrightness(IntPtr h, uint value);
}
