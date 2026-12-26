namespace Halo.Core;

/// <summary>
/// Resolves Halo's per-user data directory (<c>%LOCALAPPDATA%\Halo</c>) and the
/// paths of files inside it. The directory is created the first time a file path
/// is requested or <see cref="Ensure"/> is called, never merely by reading
/// <see cref="Root"/>.
/// </summary>
public static class AppPaths
{
    /// <summary>
    /// Full path of the Halo data directory. Reading this does not create it.
    /// </summary>
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Halo");

    private static bool _ensured;

    /// <summary>
    /// Creates the data directory if it does not exist and returns its path.
    /// </summary>
    public static string Ensure()
    {
        if (!_ensured)
        {
            Directory.CreateDirectory(Root);
            _ensured = true;
        }

        return Root;
    }

    /// <summary>
    /// Returns the full path of <paramref name="fileName"/> inside the data
    /// directory, creating the directory on first use.
    /// </summary>
    public static string GetFilePath(string fileName)
    {
        Ensure();
        return Path.Combine(Root, fileName);
    }
}
