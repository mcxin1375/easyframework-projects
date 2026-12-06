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

    public RemoteFile? GetFile(string path)
    {
        if (!_client.FileExists(path)) return null;
        return new RemoteFile(_client.GetFileSize(path), _client.GetModifiedTime(path));
    }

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
