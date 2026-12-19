namespace Yowl.Windows;

/// <summary>
/// Where errors nobody caught are written, instead of a crash dialog a thief
/// could dismiss or an exit that silences the siren. Kept small: only the
/// most recent errors matter.
/// </summary>
internal static class ErrorLog
{
    private const long MaxBytes = 512 * 1024;
    private static string? _path;

    public static void Start(string directory) => _path = Path.Combine(directory, "errors.log");

    public static void Write(string what, Exception error)
    {
        if (_path is null) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            if (File.Exists(_path) && new FileInfo(_path).Length > MaxBytes) File.Delete(_path);
            File.AppendAllText(_path, $"{DateTimeOffset.Now:O} {what}{Environment.NewLine}{error}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}
