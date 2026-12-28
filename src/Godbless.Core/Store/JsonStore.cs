using System.Text;
using System.Text.Json;

namespace Godbless.Core.Store;

public sealed record StoreReadResult(string? Json, bool RestoredFromBackup);

// Ayarlar, profiller, kurallar ve ertelemeler icin anahtar basina bir JSON dosyasi.
// Yazma atomiktir (gecici dosya + yer degistirme) ve her yazmada bir onceki surum .bak olarak kalir.
// Kopru uzerinden yalnizca AllowedKeys yazilabilir; cekirdege ozel dosyalar (kisayollar) ayri bir ornekle, kendi anahtar
// listesiyle tutulur ki arayuz onlara yazamasin (spec 9: kisayollar yalnizca kimlikle calisir).
public sealed class JsonStore(string rootDirectory, int maxBytes = JsonStore.MaxFileBytes, IReadOnlyList<string>? keys = null)
{
    // 300 uzun not ve cop kutusu sigsin.
    public const int MaxFileBytes = 4 * 1_048_576;

    public static IReadOnlyList<string> AllowedKeys { get; } = ["settings", "profiles", "rules", "snoozes", "cards", "timer", "themes", "habits", "repeats", "history"];

    private readonly IReadOnlyList<string> _keys = keys ?? AllowedKeys;

    public StoreReadResult Read(string key)
    {
        EnsureAllowed(key);
        var main = PathFor(key);
        if (!File.Exists(main)) return new StoreReadResult(null, false);

        if (TryReadValid(main, out var json)) return new StoreReadResult(json, false);
        if (TryReadValid(main + ".bak", out var backup)) return new StoreReadResult(backup, true);
        return new StoreReadResult(null, false);
    }

    public void Write(string key, string json)
    {
        EnsureAllowed(key);
        if (Encoding.UTF8.GetByteCount(json) > maxBytes)
            throw new ArgumentException($"Veri {maxBytes} bayt sinirini asiyor.", nameof(json));
        if (!IsValidJson(json))
            throw new ArgumentException("Gecersiz JSON.", nameof(json));

        Directory.CreateDirectory(rootDirectory);
        var target = PathFor(key);
        var temp = target + ".tmp";
        File.WriteAllText(temp, json, new UTF8Encoding(false));

        if (File.Exists(target)) File.Replace(temp, target, target + ".bak");
        else File.Move(temp, target);
    }

    private string PathFor(string key) => Path.Combine(rootDirectory, key + ".json");

    private void EnsureAllowed(string key)
    {
        if (!_keys.Contains(key)) throw new ArgumentException($"Bilinmeyen anahtar: {key}", nameof(key));
    }

    private static bool TryReadValid(string path, out string? json)
    {
        json = null;
        if (!File.Exists(path)) return false;
        var text = File.ReadAllText(path, Encoding.UTF8);
        if (!IsValidJson(text)) return false;
        json = text;
        return true;
    }

    private static bool IsValidJson(string text)
    {
        try
        {
            using var _ = JsonDocument.Parse(text);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
