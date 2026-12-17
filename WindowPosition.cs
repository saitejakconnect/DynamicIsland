using System.Text.Json;

namespace DynamicIsland;

/// <summary>Remembers where the user last left the window (stored in %AppData%).</summary>
public static class WindowPosition
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DynamicIsland", "position.json");

    public static void Save(Point location)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(new[] { location.X, location.Y }));
        }
        catch { }
    }

    /// <summary>Returns the saved location if it is still on a connected screen.</summary>
    public static Point? Load(Size windowSize)
    {
        try
        {
            var xy = JsonSerializer.Deserialize<int[]>(File.ReadAllText(FilePath));
            if (xy is not { Length: 2 }) return null;

            var p = new Point(xy[0], xy[1]);
            var bounds = new Rectangle(p, windowSize);
            return Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(bounds)) ? p : null;
        }
        catch { return null; }
    }
}
