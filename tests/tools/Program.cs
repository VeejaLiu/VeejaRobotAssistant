using System.Diagnostics;

string root = Directory.GetCurrentDirectory();
if (!File.Exists(Path.Combine(root, "scripts", "ModTools.csproj")))
    throw new IOException("Run from the collection root.");

void Run(bool success, params string[] args)
{
    var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
    start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "ModTools.dll"));
    foreach (var arg in args) start.ArgumentList.Add(arg);
    using var child = Process.Start(start)!;
    var output = child.StandardOutput.ReadToEndAsync();
    var errors = child.StandardError.ReadToEndAsync();
    child.WaitForExit();
    if (success != (child.ExitCode == 0))
        throw new Exception($"{string.Join(' ', args)}: {output.Result} {errors.Result}");
}

string temp = Directory.CreateTempSubdirectory("mod tools ").FullName;
try
{
    string targets = Path.Combine(temp, "tModLoader.targets");
    File.WriteAllText(targets, "<Project/>");
    string id = "KeepRunning";
    string link = Path.Combine(temp, id);
    Run(true, "check");
    Run(false, "check", "--packages", "--dev");
    Run(false, "link", "--dev", "--dry-run");
    Run(false, "build", "--dev", "--dev");
    Run(false, "check", "--mod", "not-a-project");
    Run(false, "build", "--targets", "ModSources/tModLoader.targets");
    Run(false, "link", "--targets", targets, "--invalid");
    Run(true, "link", "--targets", targets, "--dry-run");
    if (Directory.Exists(link)) throw new Exception("Dry run made changes");

    Directory.CreateDirectory(link);
    Run(false, "link", "--targets", targets);
    if (Directory.GetFileSystemEntries(temp).Length != 2 || !Directory.Exists(link))
        throw new Exception("Conflict caused a partial update");
    Directory.Delete(link);

    Run(true, "link", "--targets", targets, "--mod", id);
    Run(true, "link", "--targets", targets, "--mod", id);
    if (Directory.ResolveLinkTarget(link, true)?.FullName != Path.Combine(root, "ModSources", id))
        throw new Exception("Incorrect target");
    Console.WriteLine("PASS source checks, option validation, dry run, conflict protection and idempotent linking");
}
finally
{
    Directory.Delete(temp, true);
}
