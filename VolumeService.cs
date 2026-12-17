using NAudio.CoreAudioApi;

namespace DynamicIsland;

public static class VolumeService
{
    private static MMDevice Device()
    {
        using var e = new MMDeviceEnumerator();
        return e.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
    }

    public static int Get()
    {
        try { return (int)Math.Round(Device().AudioEndpointVolume.MasterVolumeLevelScalar * 100); }
        catch { return 0; }
    }

    public static void Set(int percent)
    {
        try { Device().AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(percent, 0, 100) / 100f; }
        catch { }
    }

    public static bool GetMute()
    {
        try { return Device().AudioEndpointVolume.Mute; } catch { return false; }
    }

    public static void SetMute(bool mute)
    {
        try { Device().AudioEndpointVolume.Mute = mute; } catch { }
    }
}
