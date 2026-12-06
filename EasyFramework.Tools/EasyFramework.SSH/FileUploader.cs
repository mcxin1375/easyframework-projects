internal readonly record struct RemoteFile(long Length, DateTime LastWriteTimeUtc);

internal interface IRemoteStore : IDisposable
{
    void Connect();
    RemoteFile? GetFile(string path);
    void Upload(string localPath, string remotePath, DateTime lastWriteTimeUtc);
}

internal static class FileUploader
{
    public static (int Uploaded, int Skipped) Upload(IEnumerable<UploadFile> files, IRemoteStore remote)
    {
        var uploaded = 0;
        var skipped = 0;
        foreach (var file in files)
        {
            var local = new FileInfo(file.LocalPath);
            var existing = remote.GetFile(file.RemotePath);
            if (existing is { } info && info.Length == local.Length &&
                info.LastWriteTimeUtc.Ticks / TimeSpan.TicksPerSecond == local.LastWriteTimeUtc.Ticks / TimeSpan.TicksPerSecond)
            {
                skipped++;
                Console.WriteLine($"Unchanged: {file.RemotePath}");
                continue;
            }
            remote.Upload(file.LocalPath, file.RemotePath, local.LastWriteTimeUtc);
            uploaded++;
            Console.WriteLine($"Uploaded: {file.LocalPath} -> {file.RemotePath}");
        }
        return (uploaded, skipped);
    }
}
