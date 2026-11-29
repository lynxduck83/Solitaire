using System.Globalization;

namespace Solitaire;

/// <summary>
/// Remembers the player's options between runs in a small "key=value" text file
/// under %AppData%\Solitaire.
/// </summary>
internal static class Settings
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Solitaire", "settings.txt");

    public static int LoadDrawCount() =>
        int.TryParse(Get("drawCount"), out int value) && (value == 1 || value == 3) ? value : 1;

    public static void SaveDrawCount(int drawCount) => Set("drawCount", drawCount.ToString(CultureInfo.InvariantCulture));

    public static decimal? LoadBankroll() =>
        decimal.TryParse(Get("bankroll"), NumberStyles.Number, CultureInfo.InvariantCulture, out var value) && value >= 0 ? value : null;

    public static void SaveBankroll(decimal bankroll) => Set("bankroll", bankroll.ToString(CultureInfo.InvariantCulture));

    private static string? Get(string key)
    {
        var values = ReadAll();
        return values.TryGetValue(key, out var value) ? value : null;
    }

    private static void Set(string key, string value)
    {
        var values = ReadAll();
        values[key] = value;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllLines(FilePath, values.Select(kv => $"{kv.Key}={kv.Value}"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Settings are a convenience; ignore failures.
        }
    }

    private static Dictionary<string, string> ReadAll()
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (!File.Exists(FilePath))
            {
                return values;
            }

            foreach (var line in File.ReadAllLines(FilePath))
            {
                int eq = line.IndexOf('=');
                if (eq > 0)
                {
                    values[line[..eq].Trim()] = line[(eq + 1)..].Trim();
                }
                else if (line.Trim() is "1" or "3")
                {
                    values["drawCount"] = line.Trim(); // older single-number format
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        return values;
    }
}
