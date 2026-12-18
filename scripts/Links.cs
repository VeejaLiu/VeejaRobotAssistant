using System.Diagnostics;

internal static class Links
{
    private static bool Same(string? a, string b) => string.Equals(a, b,
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    public static void Create(DirectoryInfo[] projects, string folder, bool preview, string? previous)
    {
        var changes = new List<(string Path, string Source, string? Old)>();
        foreach (var project in projects)
        {
            string path = Path.Combine(folder, project.Name);
            if (File.Exists(path)) throw new IOException($"Refusing to replace {path}");
            string? old = new DirectoryInfo(path).LinkTarget == null
                ? null : Directory.ResolveLinkTarget(path, false)?.FullName;
            if (Same(old, project.FullName))
            {
                Console.WriteLine($"Already linked: {path}");
                continue;
            }
            if (old != null ? previous == null || !Same(old, Path.GetFullPath(Path.Combine(previous, project.Name)))
                            : Path.Exists(path))
                throw new IOException($"Refusing to replace {path}");
            changes.Add((path, project.FullName, old));
        }

        foreach (var (path, source, old) in changes)
        {
            Console.WriteLine($"{path} -> {source}");
            if (preview) continue;
            if (old != null)
            {
                if (!Same(Directory.ResolveLinkTarget(path, false)?.FullName, old))
                    throw new IOException($"Link changed: {path}");
                Directory.Delete(path);
            }
            try { Link(path, source); }
            catch
            {
                if (old != null && !Path.Exists(path)) Link(path, old);
                throw;
            }
        }
    }

    private static void Link(string path, string source)
    {
        if (!OperatingSystem.IsWindows())
        {
            Directory.CreateSymbolicLink(path, source);
            return;
        }
        // A Windows junction works without Developer Mode or symlink privileges.
        var start = new ProcessStartInfo("cmd.exe", "/d /v:off /c mklink /J \"%MOD_LINK%\" \"%MOD_SOURCE%\"")
            { UseShellExecute = false };
        start.Environment["MOD_LINK"] = path;
        start.Environment["MOD_SOURCE"] = source;
        using var process = Process.Start(start) ?? throw new IOException("Cannot start mklink");
        process.WaitForExit();
        if (process.ExitCode != 0) throw new IOException($"Cannot create junction: {path}");
    }
}
