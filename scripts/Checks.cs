using System.Buffers.Binary;
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;

internal static class Checks
{
    public static void Sources(string root, DirectoryInfo[] projects, bool packages)
    {
        Png(Path.Combine(root, "branding", "gold-frame.png"), 512);
        Png(Path.Combine(root, "branding", "mini-frame.png"), 30);
        foreach (var project in projects)
        {
            string id = project.Name;
            string FilePath(string file) => Path.Combine(project.FullName, file);
            foreach (string required in new[] { "build.txt", "README.md", "description.txt", id + ".csproj",
                $"Localization/en-US_Mods.{id}.hjson", $"Localization/zh-Hans_Mods.{id}.hjson" })
                if (!File.Exists(FilePath(required))) throw new IOException($"Missing {id}/{required}");
            var fields = BuildFields(project);
            string title = fields["displayName"];
            if (!title.EndsWith(" by Veeja", StringComparison.Ordinal) || fields["author"] != "Veeja")
                throw new InvalidDataException($"Check title and author for {id}");
            Png(FilePath("icon.png"), 80);
            Png(FilePath("icon_small.png"), 30);
            Png(FilePath("icon_workshop.png"), 512);
            if (packages)
            {
                string package = Path.Combine(root, ".artifacts", "Mods", id + ".tmod");
                var entries = ReadPackage(package, id, fields["version"], title);
                var translations = Directory.GetFiles(FilePath("Localization"), "*.hjson")
                    .Select(path => "Localization/" + Path.GetFileName(path));
                foreach (string file in new[] { id + ".dll", "Info", "icon.png", "icon_small.png", "description.txt" }.Concat(translations))
                    if (!entries.Contains(file)) throw new InvalidDataException($"Missing {file} in {package}");
            }
            Console.WriteLine($"PASS {id}" + (packages ? " + package" : ""));
        }
    }

    private static void Png(string path, int size)
    {
        using var stream = File.OpenRead(path);
        Span<byte> header = stackalloc byte[24];
        stream.ReadExactly(header);
        if (Convert.ToHexString(header[..8]) != "89504E470D0A1A0A" ||
            BinaryPrimitives.ReadInt32BigEndian(header[16..]) != size ||
            BinaryPrimitives.ReadInt32BigEndian(header[20..]) != size)
            throw new InvalidDataException($"Expected a {size}×{size} PNG: {path}");
    }

    private static Dictionary<string, string> BuildFields(DirectoryInfo project) =>
        File.ReadLines(Path.Combine(project.FullName, "build.txt")).Select(line => line.Split('=', 2))
            .Where(pair => pair.Length == 2).ToDictionary(pair => pair[0].Trim(), pair => pair[1].Trim());

    // Inspect the archive without loading the mod assembly.
    internal static void RobotPackage(string path, DirectoryInfo project, bool developer)
    {
        var fields = BuildFields(project);
        ReadPackage(path, project.Name, fields["version"], fields["displayName"], developer);
    }

    private static void VerifyRobotAssembly(byte[] assembly, bool developer)
    {
        using var pe = new PEReader(new MemoryStream(assembly));
        var metadata = pe.GetMetadataReader();
        var names = metadata.TypeDefinitions.Select(h => metadata.GetString(metadata.GetTypeDefinition(h).Name)).ToHashSet();
        foreach (string name in new[] { "DeveloperConfig", "TestKits", "CombatSentinelGrant" })
            if (names.Contains(name) != developer)
                throw new InvalidDataException($"Wrong build variant for {name} (developer={developer})");
        var methods = metadata.MethodDefinitions.Select(h => metadata.GetString(metadata.GetMethodDefinition(h).Name)).ToHashSet();
        foreach (string name in new[] { "TestSupply", "LogOnce", "get_EnableDebugLogging", "get_MiningLogging",
            "get_FastMiningTest", "get_UnlimitedSupplies" })
            if (methods.Contains(name) != developer)
                throw new InvalidDataException($"Unexpected build variant for {name} (developer={developer})");
    }

    private static HashSet<string> ReadPackage(string path, string id, string version, string title, bool developer = false)
    {
        using var stream = File.OpenRead(path);
        using var reader = new BinaryReader(stream);
        if (!reader.ReadBytes(4).AsSpan().SequenceEqual("TMOD"u8)) throw new InvalidDataException(path);
        reader.ReadString();
        stream.Position += 20 + 256 + 4; // SHA-1, signature and payload length
        if (reader.ReadString() != id || reader.ReadString() != version)
            throw new InvalidDataException($"Wrong mod ID or version: {path}");
        int count = reader.ReadInt32();
        if (count is < 1 or > 100000) throw new InvalidDataException($"Invalid index: {path}");
        var entries = new HashSet<string>();
        long offset = 0, infoOffset = -1;
        int length = 0, stored = 0;
        (long Offset, int Size, int Packed) dll = (-1, 0, 0);
        for (int i = 0; i < count; i++)
        {
            string name = reader.ReadString().Replace('\\', '/');
            int original = reader.ReadInt32(), packed = reader.ReadInt32();
            if (original < 0 || packed < 0 || !entries.Add(name) ||
                Regex.IsMatch(name, @"(^|/)(docs|tools|branding|bin|obj|Properties|\.git|node_modules)/|\.(md|log|wld|plr|gif|ps1|mjs|py)$|^(description_workshop|changelog)\.txt$", RegexOptions.IgnoreCase))
                throw new InvalidDataException($"Invalid or unexpected entry {name} in {path}");
            if (name == "Info") (infoOffset, length, stored) = (offset, original, packed);
            if (name == id + ".dll") dll = (offset, original, packed);
            offset += packed;
        }
        if (infoOffset < 0 || stream.Position + offset != stream.Length || Math.Max(length, stored) > 16 * 1024 * 1024)
            throw new InvalidDataException($"Invalid metadata or incomplete package: {path}");
        long dataStart = stream.Position;
        byte[] Extract(long position, int size, int compressed)
        {
            if (position < 0 || Math.Max(size, compressed) > 16 * 1024 * 1024)
                throw new InvalidDataException($"Missing or oversized package entry in {path}");
            stream.Position = dataStart + position;
            byte[] bytes = reader.ReadBytes(compressed);
            if (compressed == size) return bytes;
            using var inflate = new DeflateStream(new MemoryStream(bytes), CompressionMode.Decompress);
            bytes = new byte[size];
            inflate.ReadExactly(bytes);
            return bytes;
        }
        if (id == "VeejaRobotAssistant")
            VerifyRobotAssembly(Extract(dll.Offset, dll.Size, dll.Packed), developer);
        byte[] info = Extract(infoOffset, length, stored);
        using var marker = new MemoryStream();
        using var writer = new BinaryWriter(marker);
        writer.Write("displayName");
        writer.Write(title);
        if (info.AsSpan().IndexOf(marker.ToArray()) < 0)
            throw new InvalidDataException($"Stale display name in {path}");
        return entries;
    }
}
