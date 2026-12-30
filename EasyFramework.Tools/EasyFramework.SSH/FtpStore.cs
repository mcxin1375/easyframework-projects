using FluentFTP;

internal sealed class FtpStore : IRemoteStore
{
    private readonly FtpClient _client;
    private readonly HashSet<string> _directories = new(StringComparer.Ordinal);

    public FtpStore(UploadSettings settings)
    {
        _client = new FtpClient(settings.Host, settings.Username, settings.Password, settings.Port == 0 ? 21 : settings.Port);
        _client.Config.TimeConversion = FtpDate.UTC;
    }
    public void Connect() => _client.Connect();
    public string WorkingDirectory => _client.GetWorkingDirectory();

    public RemoteFile? GetFile(string path)
    {
        if (!_client.FileExists(path)) return null;
        return new RemoteFile(_client.GetFileSize(path), _client.GetModifiedTime(path));
    }

    public IReadOnlyList<RemoteEntry> List(string path) => _client.GetListing(path, FtpListOption.Recursive)
        .Where(item => item.Type is FtpObjectType.File or FtpObjectType.Directory)
        .Select(item => new RemoteEntry(item.FullName, item.Type == FtpObjectType.Directory)).ToArray();
    public void DeleteFile(string path) => _client.DeleteFile(path);
    public void DeleteDirectory(string path) => _client.DeleteDirectory(path);

    public void Upload(string localPath, string remotePath, DateTime lastWriteTimeUtc, Action<long> progress)
    {
        var separator = remotePath.LastIndexOf('/');
        if (separator >= 0)
        {
            var directory = separator == 0 ? "/" : remotePath[..separator];
            if (_directories.Add(directory)) _client.CreateDirectory(directory, true);
        }
        if (_client.UploadFile(localPath, remotePath, FtpRemoteExists.Overwrite, progress: status => progress(status.TransferredBytes)) != FtpStatus.Success)
            throw new IOException($"FTP upload failed: {remotePath}");
        _client.SetModifiedTime(remotePath, lastWriteTimeUtc);
    }

    public void Dispose() => _client.Dispose();
}
