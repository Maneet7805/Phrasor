using System.Text.Json;

namespace Phrasor.Core.Settings;

/// <summary>Reads the key file (provider id to encrypted key) that <c>DpapiSecretStore</c> keeps. Core so a damaged file can be tested on any OS.</summary>
public static class SecretMapFile
{
    /// <summary>A missing file gives an empty map. A damaged one is copied to <c>.bad</c> first, so a later save cannot silently drop the other keys.</summary>
    public static Dictionary<string, string> Read(string path, Action<string>? log = null)
    {
        if (!File.Exists(path)) return [];
        try
        {
            var map = JsonSerializer.Deserialize<Dictionary<string, string?>>(File.ReadAllText(path)) ?? [];
            // A null value holds no key, and decoding it would throw.
            return map.Where(entry => entry.Value is not null).ToDictionary(entry => entry.Key, entry => entry.Value!);
        }
        catch (JsonException ex)
        {
            log?.Invoke($"key file unreadable ({ex.GetType().Name}); kept a .bad copy");
            try { File.Copy(path, path + ".bad", overwrite: true); } catch (IOException) { }
            return [];
        }
    }
}
