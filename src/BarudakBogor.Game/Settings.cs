using System.Text.Json;
using System.Text.Json.Serialization;
using BarudakBogor.Localization;

namespace BarudakBogor.Game;

public enum Quality
{
    Hemat,
    Sedang,
    Tinggi,
}

/// <summary>Player preferences, kept next to the save file.</summary>
public sealed class Settings
{
    public Language Language { get; set; } = Language.Indonesia;

    public Quality Quality { get; set; } = OperatingSystem.IsAndroid() ? Quality.Hemat : Quality.Sedang;

    public float Volume { get; set; } = 0.8f;

    public bool Muted { get; set; }

    public bool Music { get; set; } = true;

    public bool ShowStats { get; set; }

    /// <summary>Lower the render resolution when the GPU cannot keep up, and raise it again when it can.</summary>
    public bool DynamicResolution { get; set; } = true;

    /// <summary>
    /// The highest level this platform offers. On Android only Hemat: on the Mali-G51 test tablet the
    /// renderer rebuilt for Sedang (shadows, bloom) loses its GPU device within seconds and the engine
    /// aborts the app, which a player cannot recover from.
    /// </summary>
    public static Quality MaxQuality => OperatingSystem.IsAndroid() ? Quality.Hemat : Quality.Tinggi;

    /// <summary>The level after <paramref name="quality"/>, wrapping round within <see cref="MaxQuality"/>.</summary>
    public static Quality NextQuality(Quality quality) => (Quality)(((int)quality + 1) % ((int)MaxQuality + 1));

    /// <summary>A level this platform can draw: anything above <see cref="MaxQuality"/> comes down to it.</summary>
    public static Quality Supported(Quality quality) => quality > MaxQuality ? MaxQuality : quality;

    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BarudakBogor", "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                Settings loaded = JsonSerializer.Deserialize(File.ReadAllText(FilePath), SettingsJsonContext.Default.Settings) ?? new Settings();
                loaded.Quality = Supported(loaded.Quality);
                return loaded;
            }
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            // A damaged settings file is not worth failing over: fall back to defaults.
        }

        return new Settings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, SettingsJsonContext.Default.Settings));
        }
        catch (IOException)
        {
            // Preferences are a convenience; the game carries on without them.
        }
    }
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(Settings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;
