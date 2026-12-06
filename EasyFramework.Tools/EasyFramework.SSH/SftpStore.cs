using Renci.SshNet;
using Renci.SshNet.Common;

internal sealed class SftpStore : IRemoteStore
{
    private readonly SftpClient _client;
    private readonly HashSet<string> _directories = new(StringComparer.Ordinal);

    public SftpStore(UploadSettings settings) => _client = new SftpClient(settings.Host, settings.Port == 0 ? 22 : settings.Port, settings.Username, settings.Password);
    public void Connect() => _client.Connect();

    public RemoteFile? GetFile(string path)
    {
        try
        {
            var info = _client.GetAttributes(path);
            if (info.IsDirectory) throw new IOException($"Remote path is a directory: {path}");
            return new RemoteFile(info.Size, info.LastWriteTimeUtc);
        }
        catch (SftpPathNotFoundException) { return null; }
    }

    public void Upload(string localPath, string remotePath, DateTime lastWriteTimeUtc, Action<long> progress)
    {
        var separator = remotePath.LastIndexOf('/');
        if (separator >= 0) EnsureDirectory(separator == 0 ? "/" : remotePath[..separator]);
        using var stream = File.OpenRead(localPath);
        _client.UploadFile(stream, remotePath, true, bytes => progress((long)bytes));
        _client.SetLastWriteTimeUtc(remotePath, lastWriteTimeUtc);
    }

    private void EnsureDirectory(string path)
    {
        if (_directories.Contains(path)) return;
        if (!_client.Exists(path))
        {
            var separator = path.LastIndexOf('/');
            if (separator >= 0) EnsureDirectory(separator == 0 ? "/" : path[..separator]);
            _client.CreateDirectory(path);
        }
        _directories.Add(path);
    }

    public void Dispose() => _client.Dispose();
}
