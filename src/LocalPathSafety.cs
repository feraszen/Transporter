namespace Transporter;

internal static class LocalPathSafety
{
    // Only accept ordinary, fully qualified local paths selected by the user.
    // Shell identities for phones are handled separately, never as filesystem paths.
    public static string Validate(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path)
            || path.StartsWith(@"\\", StringComparison.Ordinal)
            || path.Length < 3 || path[1] != ':' || path.AsSpan(2).Contains(':'))
            throw new IOException("Choose an ordinary local file or folder, not a network or special device path.");
        string fullPath = Path.GetFullPath(path);
        var drive = new DriveInfo(Path.GetPathRoot(fullPath)!);
        if (!drive.IsReady || drive.DriveType is not (DriveType.Fixed or DriveType.Removable))
            throw new IOException("Choose an available local drive. Network paths are not supported.");
        // Avoid following directory junctions/symbolic links in the chosen local path.
        string? current = fullPath;
        while (current is not null)
        {
            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("The path contains a link or cloud placeholder. Choose a fully local copy in an ordinary folder.");
            current = Path.GetDirectoryName(current);
        }
        return fullPath;
    }
}
