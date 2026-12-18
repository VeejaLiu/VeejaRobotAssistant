using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Xml.Linq;

internal static class Program
{
    private const string Help = """
        dotnet run --project scripts -- <command> [options]
          check [--packages]       Check sources, optionally packages and translations
          check-localization       Validate all runtime and pending translations
          build [--dev]            Build to .artifacts/Mods (--dev: .artifacts/dev/Mods)
          link [--dry-run] [--previous-root PATH]   Link projects for in-game development
        Options: --mod ID (default: all), --targets FILE (or TMLTargets)
        Localization: --hjson FILE (or HJSON_DLL)
        """;

    private static readonly string Root = RepositoryRoot();

    private static string RepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "scripts", "ModTools.csproj")))
                return dir.FullName;
        throw new DirectoryNotFoundException("Run the tool from a repository checkout.");
    }

    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 0 || args[0] is "--help" or "-h" or "help")
            {
                Console.WriteLine(Help);
                return 0;
            }

            string command = args[0];
            if (command is not ("check" or "check-localization" or "build" or "link"))
                throw new ArgumentException(Help);
            var options = new Dictionary<string, string>();
            for (int i = 1; i < args.Length; i++)
            {
                string key = args[i];
                bool flag = key == "--dev" && command == "build" ||
                    key == "--dry-run" && command == "link" || key == "--packages" && command == "check";
                if (flag)
                    options.Add(key, "");
                else if ((key is "--targets" or "--mod" || key == "--previous-root" && command == "link" ||
                          key == "--hjson" && command.StartsWith("check")) &&
                         ++i < args.Length && !args[i].StartsWith("--") && !string.IsNullOrWhiteSpace(args[i]))
                    options.Add(key, args[i]);
                else
                    throw new ArgumentException($"Invalid or incomplete option: {key}\n{Help}");
            }

            string? id = options.GetValueOrDefault("--mod");
            var projects = new DirectoryInfo(Path.Combine(Root, "ModSources")).GetDirectories()
                .Where(p => id == null || p.Name == id).OrderBy(p => p.Name).ToArray();
            if (projects.Length == 0)
                throw new ArgumentException($"No matching project: {id}");

            string targets = Path.GetFullPath(options.GetValueOrDefault("--targets") ??
                Environment.GetEnvironmentVariable("TMLTargets") ?? DefaultTargets());
            bool packages = options.ContainsKey("--packages");
            if (command == "check")
                Checks.Sources(Root, projects, packages);
            if (command == "check-localization" || packages)
            {
                string? dll = options.GetValueOrDefault("--hjson") ?? Environment.GetEnvironmentVariable("HJSON_DLL");
                Localization.Check(projects, dll ?? FindHjson(GameDirectory(targets)));
            }
            if (command == "link")
            {
                CheckTargets(targets);
                Links.Create(projects, Path.GetDirectoryName(targets)!, options.ContainsKey("--dry-run"),
                    options.GetValueOrDefault("--previous-root"));
            }
            if (command == "build")
            {
                string game = GameDirectory(targets);
                foreach (var project in projects)
                    Build(project, targets, game, options.ContainsKey("--dev"));
            }
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine($"ERROR: {e.GetBaseException().Message}");
            return 1;
        }
    }

    private static string DefaultTargets()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string data = OperatingSystem.IsWindows()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games")
            : OperatingSystem.IsMacOS() ? Path.Combine(home, "Library", "Application Support")
            : Environment.GetEnvironmentVariable("XDG_DATA_HOME") ?? Path.Combine(home, ".local", "share");
        return Path.Combine(data, "Terraria", "tModLoader", "ModSources", "tModLoader.targets");
    }

    private static void CheckTargets(string path)
    {
        if (!File.Exists(path) || path == Path.Combine(Root, "ModSources", "tModLoader.targets"))
            throw new IOException($"Use --targets with the game-generated tModLoader.targets. Checked {path}");
    }

    private static string GameDirectory(string targets)
    {
        CheckTargets(targets);
        string? import = XDocument.Load(targets).Descendants()
            .Where(e => e.Name.LocalName == "Import").Select(e => (string?)e.Attribute("Project"))
            .FirstOrDefault(s => s?.EndsWith("tMLMod.targets", StringComparison.OrdinalIgnoreCase) == true);
        if (import == null) throw new IOException($"No tMLMod.targets import in {targets}");
        string path = Path.GetFullPath(import, Path.GetDirectoryName(targets)!);
        if (!File.Exists(path)) throw new FileNotFoundException($"Missing {path}");
        return Path.GetDirectoryName(path)!;
    }

    private static string FindHjson(string game) =>
        Directory.EnumerateFiles(Path.Combine(game, "Libraries", "hjson"), "Hjson.dll", SearchOption.AllDirectories)
            .OrderDescending().FirstOrDefault() ?? throw new IOException("Set HJSON_DLL to the game's Hjson.dll.");

    private static void Build(DirectoryInfo project, string targets, string game, bool developer)
    {
        string output = Path.Combine(Root, ".artifacts", developer ? "dev" : "");
        string id = project.Name;
        Directory.CreateDirectory(Path.Combine(output, "Mods"));
        var start = new ProcessStartInfo("dotnet") { WorkingDirectory = Root, UseShellExecute = false };
        // Keep the package source path consistent with the in-game Develop Mods entry.
        var linked = new DirectoryInfo(Path.Combine(Path.GetDirectoryName(targets)!, id));
        string source = linked.LinkTarget != null && linked.ResolveLinkTarget(true)?.FullName == project.FullName
            ? linked.FullName : project.FullName;
        foreach (string arg in new[] { "build", Path.Combine(source, id + ".csproj"),
            "-p:TMLTargets=" + targets, "-p:VeejaDev=" + developer,
            developer ? "-c:Debug" : "-c:Release", $"-p:ExtraBuildModFlags=-tmlsavedirectory %22{output}%22", "-v:q" })
            start.ArgumentList.Add(arg);

        // tML ships versioned native libraries. Resolve the short import name for this build only.
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            bool mac = OperatingSystem.IsMacOS();
            string platform = mac ? "OSX" : RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "Linux-arm64" : "Linux";
            string native = Path.Combine(game, "Libraries", "Native", platform);
            string key = mac ? "DYLD_LIBRARY_PATH" : "LD_LIBRARY_PATH";
            string library = Path.Combine(native, mac ? "libFNA3D.0.dylib" : "libFNA3D.so.0");
            string aliases = Directory.CreateDirectory(Path.Combine(output, "native", platform)).FullName;
            string alias = Path.Combine(aliases, mac ? "libFNA3D.dylib" : "libFNA3D.so");
            if (File.Exists(library) && new FileInfo(alias).LinkTarget != library)
            {
                if (new FileInfo(alias).LinkTarget != null) File.Delete(alias);
                File.CreateSymbolicLink(alias, library);
            }
            start.Environment[key] = string.Join(Path.PathSeparator, new[] { aliases, native, Environment.GetEnvironmentVariable(key) }
                .Where(s => !string.IsNullOrEmpty(s)));
        }
        Console.WriteLine($"Building {id} ({(developer ? "developer" : "standard")})");
        using var process = Process.Start(start) ?? throw new IOException("Cannot launch dotnet");
        process.WaitForExit();
        if (process.ExitCode != 0) throw new IOException($"Build failed: {id}");
        string package = Path.Combine(output, "Mods", id + ".tmod");
        if (new FileInfo(package).Length == 0) throw new IOException($"Empty package: {package}");
        if (id == "VeejaRobotAssistant")
            Checks.RobotPackage(package, project, developer);
        Console.WriteLine(package);
    }
}
