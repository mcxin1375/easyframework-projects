internal sealed class UploadSettings
{
    public SyncMode SyncMode { get; init; } = SyncMode.AddAndOverwrite;
    public string Protocol { get; init; } = "SFTP";
    public string Host { get; init; } = "";
    public int Port { get; init; }
    public string Username { get; init; } = "";
    public string Password { get; init; } = "";
    public List<PathMapping> Directories { get; init; } = new();
    public List<PathMapping> Files { get; init; } = new();

    public List<UploadFile> ResolveFiles(string configDirectory)
    {
        if (string.IsNullOrWhiteSpace(Protocol) || (!Protocol.Equals("SFTP", StringComparison.OrdinalIgnoreCase) && !Protocol.Equals("FTP", StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Protocol must be SFTP or FTP.");
        if (string.IsNullOrWhiteSpace(Host) || string.IsNullOrWhiteSpace(Username))
            throw new ArgumentException("Host and Username are required.");
        if (Port < 0 || Port > 65535) throw new ArgumentException("Port must be between 0 and 65535.");
        if (Directories == null || Files == null || Directories.Count + Files.Count == 0)
            throw new ArgumentException("At least one directory or file mapping is required.");

        var result = new List<UploadFile>();
        foreach (var mapping in Directories)
        {
            ValidateMapping(mapping);
            var local = Path.GetFullPath(mapping.LocalPath, configDirectory);
            if (!Directory.Exists(local)) throw new DirectoryNotFoundException($"Local directory does not exist: {local}");
            foreach (var file in Directory.EnumerateFiles(local, "*", SearchOption.AllDirectories).OrderBy(path => path, StringComparer.Ordinal))
            {
                var relative = Path.GetRelativePath(local, file).Replace('\\', '/');
                result.Add(new UploadFile(file, mapping.RemotePath.TrimEnd('/') + "/" + relative));
            }
        }
        foreach (var mapping in Files)
        {
            ValidateMapping(mapping);
            var local = Path.GetFullPath(mapping.LocalPath, configDirectory);
            if (!File.Exists(local)) throw new FileNotFoundException("Local file does not exist.", local);
            if (mapping.RemotePath.EndsWith('/')) throw new ArgumentException("A file mapping must name the remote file.");
            result.Add(new UploadFile(local, mapping.RemotePath));
        }
        return result;
    }

    public List<DirectoryMapping> ResolveDirectories(string configDirectory) => Directories.Select(mapping =>
    {
        ValidateMapping(mapping);
        var local = Path.GetFullPath(mapping.LocalPath, configDirectory);
        if (!Directory.Exists(local)) throw new DirectoryNotFoundException($"Local directory does not exist: {local}");
        var remote = mapping.RemotePath.TrimEnd('/');
        return new DirectoryMapping(local, remote.Length == 0 ? "/" : remote);
    }).ToList();

    private static void ValidateMapping(PathMapping mapping)
    {
        if (mapping == null || string.IsNullOrWhiteSpace(mapping.LocalPath) || string.IsNullOrWhiteSpace(mapping.RemotePath))
            throw new ArgumentException("Every mapping requires LocalPath and RemotePath.");
        if (mapping.RemotePath.Contains('\\')) throw new ArgumentException("RemotePath must use / as the separator.");
    }
}

internal sealed class PathMapping
{
    public string LocalPath { get; init; } = "";
    public string RemotePath { get; init; } = "";
}

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<SyncMode>))]
internal enum SyncMode { AddOnly, AddAndOverwrite, MirrorLocal }
internal readonly record struct DirectoryMapping(string LocalPath, string RemotePath);

internal readonly record struct UploadFile(string LocalPath, string RemotePath);
