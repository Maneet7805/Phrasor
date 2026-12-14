using System.Text.Json;
using Phrasor.Core.History;
using System.Text.Json.Serialization;
using Phrasor.Core.Llm;
using Phrasor.Core.Optimization;
using Phrasor.Core.Theme;

namespace Phrasor.Core.Settings;

public sealed class EndpointSettings
{
    public string Provider { get; set; } = ProviderPresets.Groq.Id;
    public string Model { get; set; } = ProviderPresets.Groq.DefaultModel;

    /// <summary>Only used by the "custom" and "ollama" providers; others use the preset URL.</summary>
    public string? BaseUrl { get; set; }

    public bool Enabled { get; set; } = true;
}

public sealed class HotkeySettings
{
    /// <summary>Selects all text in the focused field, optimises it, replaces it on accept.</summary>
    public string Optimize { get; set; } = "Ctrl+Alt+P";

    /// <summary>Optimises only the current selection; for documents and editors where select-all is too much.</summary>
    public string OptimizeSelection { get; set; } = "Ctrl+Alt+Shift+P";

    /// <summary>Tap to start/stop dictation, or hold to talk and release to finish.</summary>
    public string Voice { get; set; } = "Ctrl+Alt+D";
}

public sealed class VoiceSettings
{
    public bool Enabled { get; set; } = true;
    public string Provider { get; set; } = ProviderPresets.Groq.Id;
    public string Model { get; set; } = ProviderPresets.Groq.DefaultTranscriptionModel!;
    public string? BaseUrl { get; set; }

    /// <summary>ISO-639-1 code such as "en"; empty lets the model detect the language.</summary>
    public string Language { get; set; } = "";

    /// <summary>Send the transcript straight to the optimiser and review it, instead of typing it in.</summary>
    public bool AutoOptimize { get; set; }

    public int MaxSeconds { get; set; } = 120;
}

/// <summary>Reads a theme name; anything unknown or of the wrong type becomes System instead of failing the whole file.</summary>
public sealed class LenientThemeModeConverter : JsonConverter<ThemeMode>
{
    public override ThemeMode Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
        reader.Skip();
        return Enum.TryParse(value, ignoreCase: true, out ThemeMode mode) && Enum.IsDefined(mode) ? mode : ThemeMode.System;
    }

    public override void Write(Utf8JsonWriter writer, ThemeMode value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}

public sealed class UiSettings
{
    [JsonConverter(typeof(LenientThemeModeConverter))]
    public ThemeMode Theme { get; set; } = ThemeMode.System;
}

public sealed class HistorySettings
{
    /// <summary>Saved items older than this many days are removed. 0 keeps them until deleted. Only 0, 30 and 90 are accepted.</summary>
    public int RetentionDays { get; set; }
}

public sealed class AppSettings
{
    public int Version { get; set; } = 1;
    public EndpointSettings Primary { get; set; } = new();
    public EndpointSettings Fallback { get; set; } = new() { Model = ProviderPresets.Groq.DefaultFallbackModel };

    /// <summary>
    /// The model that grades rewrites in the quality check. A different provider from the optimiser,
    /// so the judge isn't grading its own model family. Uses the API key saved for that provider.
    /// </summary>
    public EndpointSettings Judge { get; set; } = new() { Provider = ProviderPresets.Gemini.Id, Model = ProviderPresets.Gemini.DefaultModel };
    public OptimizeMode DefaultMode { get; set; } = OptimizeMode.Standard;

    /// <summary>When false, accepted results replace the text immediately (still never sends it).</summary>
    public bool ReviewBeforeReplace { get; set; } = true;

    /// <summary>Optional standing background, e.g. "Year 3 CS student; I mostly use C#, Java and Python."</summary>
    public string PersonalContext { get; set; } = "";

    /// <summary>
    /// The user's own requirements per task type, keyed by <see cref="TaskType"/> name (e.g. "Coding").
    /// Added word for word to rewrites of that type; never sent to the model.
    /// </summary>
    public Dictionary<string, string> StandingRequirements { get; set; } = [];

    /// <summary>Tell the model which kind of app the draft came from (e.g. "Claude (browser)").</summary>
    public bool SendAppHint { get; set; } = true;

    public bool RepairDroppedDetails { get; set; } = true;

    /// <summary>Check GitHub Releases for a newer version once a day. Sends no prompt text, settings or keys.</summary>
    public bool CheckForUpdates { get; set; } = true;

    /// <summary>When the last automatic update check ran, so restarts don't check again within a day.</summary>
    public DateTime? LastUpdateCheckUtc { get; set; }
    public int TimeoutSeconds { get; set; } = 45;
    public HotkeySettings Hotkeys { get; set; } = new();
    public VoiceSettings Voice { get; set; } = new();
    public UiSettings Ui { get; set; } = new();
    public HistorySettings History { get; set; } = new();
    public bool FirstRunComplete { get; set; }
}

public static class SettingsStore
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Loads settings; a missing file gives defaults, a corrupt one is kept aside as .bad and replaced by defaults.</summary>
    public static AppSettings Load(string path, Action<string>? log = null)
    {
        if (!File.Exists(path)) return new AppSettings();
        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions) ?? new AppSettings();
            settings.Primary ??= new EndpointSettings();
            settings.Fallback ??= new EndpointSettings { Enabled = false };
            settings.Hotkeys ??= new HotkeySettings();
            settings.Voice ??= new VoiceSettings();
            settings.Ui ??= new UiSettings();
            settings.History ??= new HistorySettings();
            settings.History.RetentionDays = HistoryRetention.Normalise(settings.History.RetentionDays);
            settings.Judge ??= new AppSettings().Judge;
            settings.StandingRequirements ??= [];
            // A null value holds no requirement, and reading its length would throw.
            settings.StandingRequirements = settings.StandingRequirements.Where(entry => entry.Value is not null).ToDictionary();
            return settings;
        }
        catch (Exception ex) when (ex is JsonException or IOException or NotSupportedException)
        {
            log?.Invoke($"settings file unreadable ({ex.GetType().Name}); using defaults");
            try { File.Copy(path, path + ".bad", overwrite: true); } catch (IOException) { }
            return new AppSettings();
        }
    }

    /// <summary>An independent copy, so a change can be checked and applied as a whole or dropped.</summary>
    public static AppSettings Clone(AppSettings s) =>
        JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(s, JsonOptions), JsonOptions)!;

    public static void Save(string path, AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.Delete(temp); // a stale one from an earlier failed save
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(temp, path, overwrite: true);
        }
        catch
        {
            try { File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            throw;
        }
    }
}
