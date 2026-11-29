namespace Solitaire;

/// <summary>Remembers the player's options between runs in a tiny text file under %AppData%\Solitaire.</summary>
internal static class Settings
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Solitaire", "settings.txt");

    public static int LoadDrawCount()
    {
        try
        {
            if (File.Exists(FilePath)
                && int.TryParse(File.ReadAllText(FilePath).Trim(), out int value)
                && (value == 1 || value == 3))
            {
                return value;
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        return 1;
    }

    public static void SaveDrawCount(int drawCount)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, drawCount.ToString());
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
