internal readonly record struct RemoteFile(long Length, DateTime LastWriteTimeUtc);

internal interface IRemoteStore : IDisposable
{
    void Connect();
    string WorkingDirectory { get; }
    RemoteFile? GetFile(string path);
    IReadOnlyList<RemoteEntry> List(string path);
    void DeleteFile(string path);
    void DeleteDirectory(string path);
    void Upload(string localPath, string remotePath, DateTime lastWriteTimeUtc, Action<long> progress);
}

internal readonly record struct RemoteEntry(string Path, bool IsDirectory);

internal static class FileUploader
{
    public static (int Uploaded, int Skipped) Upload(IReadOnlyList<UploadFile> files, IRemoteStore remote, SyncMode mode = SyncMode.AddAndOverwrite, IReadOnlyList<DirectoryMapping>? directories = null, bool? interactive = null, Action<int, int, int>? progress = null)
    {
        if (mode == SyncMode.MirrorLocal && directories is { Count: > 0 })
        {
            // FTP and SFTP both list absolute names, even when given a relative directory.
            string? workingDirectory = null;
            string Absolute(string path)
            {
                if (!path.StartsWith('/')) path = (workingDirectory ??= remote.WorkingDirectory) + "/" + path;
                return NormalizeRemotePath(path);
            }

            directories = directories.Select(dir => dir with { RemotePath = Absolute(dir.RemotePath) }).ToArray();
            files = files.Select(file => file with { RemotePath = Absolute(file.RemotePath) }).ToArray();
        }

        var uploaded = 0;
        var skipped = 0;
        var showUpdates = interactive ?? !Console.IsOutputRedirected;
        var digits = files.Count.ToString().Length;
        var lastCount = -1;
        var lastPercent = -1;
        var lastLine = "";

        void UpdateProgress(int completed, double currentFileProgress)
        {
            var percent = files.Count == 0 ? 100 : (int)((completed + currentFileProgress) * 100 / files.Count);
            if (completed < files.Count) percent = Math.Min(percent, 99);
            if (completed == lastCount && percent == lastPercent) return;
            lastCount = completed;
            lastPercent = percent;
            progress?.Invoke(completed, files.Count, percent);
            var filled = percent / 5;
            lastLine = $"[{completed.ToString().PadLeft(digits)}/{files.Count}] [{new string('#', filled)}{new string('-', 20 - filled)}] {percent,3}%";
            if (showUpdates) Console.Write("\r" + lastLine);
        }

        UpdateProgress(0, 0);
        try
        {
            for (var i = 0; i < files.Count; i++)
            {
                var file = files[i];
                try
                {
                    var local = new FileInfo(file.LocalPath);
                    var existing = remote.GetFile(file.RemotePath);
                    if (mode == SyncMode.AddOnly && existing is not null)
                    {
                        skipped++;
                        UpdateProgress(i + 1, 0);
                        continue;
                    }
                    if (existing is { } info && info.Length == local.Length &&
                        info.LastWriteTimeUtc.Ticks / TimeSpan.TicksPerSecond == local.LastWriteTimeUtc.Ticks / TimeSpan.TicksPerSecond)
                    {
                        skipped++;
                        UpdateProgress(i + 1, 0);
                        continue;
                    }

                    var progressLock = new object();
                    var finished = false;
                    long lastBytes = -1;
                    try
                    {
                        remote.Upload(file.LocalPath, file.RemotePath, local.LastWriteTimeUtc, bytes =>
                        {
                            lock (progressLock)
                            {
                                if (finished || bytes <= lastBytes) return;
                                lastBytes = bytes;
                                var current = local.Length == 0 ? 0 : Math.Clamp((double)bytes / local.Length, 0, 1);
                                UpdateProgress(i, current);
                            }
                        });
                    }
                    finally
                    {
                        lock (progressLock) finished = true;
                    }
                    uploaded++;
                    UpdateProgress(i + 1, 0);
                }
                catch (Exception ex)
                {
                    throw new IOException($"文件处理失败：{file.LocalPath} -> {file.RemotePath}。{ex.Message}", ex);
                }
            }
            if (mode == SyncMode.MirrorLocal) Mirror(files, directories ?? Array.Empty<DirectoryMapping>(), remote);
            return (uploaded, skipped);
        }
        finally
        {
            if (!showUpdates) Console.Write(lastLine);
            Console.WriteLine();
        }
    }

    private static void Mirror(IReadOnlyList<UploadFile> files, IReadOnlyList<DirectoryMapping> directories, IRemoteStore remote)
    {
        var localFiles = files.Select(file => file.RemotePath).ToHashSet(StringComparer.Ordinal);
        var localDirectories = new HashSet<string>(StringComparer.Ordinal);
        foreach (var mapping in directories)
        {
            localDirectories.Add(mapping.RemotePath);
            foreach (var path in Directory.EnumerateDirectories(mapping.LocalPath, "*", SearchOption.AllDirectories))
                localDirectories.Add(CombineRemote(mapping.RemotePath, Path.GetRelativePath(mapping.LocalPath, path).Replace('\\', '/')));
        }
        // Single-file and nested mappings may share a parent with a mirrored directory.
        foreach (var path in localFiles.Concat(directories.Select(dir => dir.RemotePath)))
            for (int i = path.LastIndexOf('/'); i > 0; i = path.LastIndexOf('/', i - 1))
                localDirectories.Add(path[..i]);

        foreach (var mapping in directories)
        {
            var entries = remote.List(mapping.RemotePath)
                .Select(entry => entry with { Path = NormalizeRemotePath(entry.Path) }).ToArray();
            var prefix = mapping.RemotePath.TrimEnd('/') + "/";
            if (entries.Any(entry => entry.Path == mapping.RemotePath || !entry.Path.StartsWith(prefix, StringComparison.Ordinal)))
                throw new IOException($"Remote listing does not match mirror directory {mapping.RemotePath}.");
            foreach (var entry in entries.Where(entry => !entry.IsDirectory && !localFiles.Contains(entry.Path))) remote.DeleteFile(entry.Path);
            foreach (var entry in entries.Where(entry => entry.IsDirectory && !localDirectories.Contains(entry.Path)).OrderByDescending(entry => entry.Path.Length)) remote.DeleteDirectory(entry.Path);
        }
    }

    private static string NormalizeRemotePath(string path)
    {
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (!path.StartsWith('/') || parts.Contains(".."))
            throw new ArgumentException($"Cannot resolve mirror path: {path}");
        return "/" + string.Join("/", parts.Where(part => part != "."));
    }

    private static string CombineRemote(string directory, string relative) => directory.TrimEnd('/') + "/" + relative;
}
