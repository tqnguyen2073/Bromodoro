using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bromodoro;

/// <summary>Loads and saves <see cref="AppData"/> as a JSON file on this computer.</summary>
public sealed class Store(string folder)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _file = Path.Combine(folder, "data.json");

    private static readonly string? TestFolder = Environment.GetEnvironmentVariable("BROMODORO_DATA") is { Length: > 0 } f ? f : null;

    /// <summary>BROMODORO_DATA is set, so this copy keeps its data away from the real one.</summary>
    public static bool IsTestCopy => TestFolder is not null;

    public static string DefaultFolder =>
        TestFolder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Bromodoro");

    public AppData Load()
    {
        AppData data = Read() ?? new AppData();
        // Explicit nulls in the file would otherwise get past the property initializers.
        data.Settings ??= new Settings();
        data.Session ??= new Session();
        data.Days ??= [];
        data.Settings.Clamp();
        return data;
    }

    public void Save(AppData data)
    {
        try
        {
            Directory.CreateDirectory(folder);
            // Write beside the real file and swap, so a crash cannot leave half a file behind.
            string temp = _file + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(data, Options));
            File.Move(temp, _file, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Disk full or file locked: keep timing; the next save tries again.
        }
    }

    private AppData? Read()
    {
        try
        {
            return JsonSerializer.Deserialize<AppData>(File.ReadAllText(_file), Options);
        }
        catch (JsonException)
        {
            // Keep the unreadable file for the user instead of overwriting it.
            try { File.Move(_file, _file + ".bad", overwrite: true); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
