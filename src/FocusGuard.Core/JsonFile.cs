using System.Text.Json;
using System.Text.Json.Serialization;

namespace FocusGuard.Core;

/// <summary>Loads and saves one settings object as a JSON file.</summary>
public static class JsonFile
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>The settings folder: %APPDATA%\&lt;app&gt; on Windows.</summary>
    public static string DefaultFolder(string appName) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), appName);

    /// <summary>Returns the saved object, or a new one when the file is missing.
    /// A file that cannot be read is kept as *.bad so nothing the user wrote is lost.</summary>
    public static T Load<T>(string path) where T : new()
    {
        if (!File.Exists(path)) return new T();
        try
        {
            var text = File.ReadAllText(path);
            return JsonSerializer.Deserialize<T>(text, Options) ?? new T();
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            File.Copy(path, path + ".bad", overwrite: true);
            return new T();
        }
    }

    /// <summary>Writes to a temp file first, so a crash never leaves half a file.</summary>
    public static void Save<T>(string path, T value)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(value, Options));
        File.Move(tmp, path, overwrite: true);
    }
}
