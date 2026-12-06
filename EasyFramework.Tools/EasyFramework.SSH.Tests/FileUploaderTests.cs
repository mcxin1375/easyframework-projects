using Xunit;

public sealed class FileUploaderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "EasyFramework.SSH.Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void Upload_OnlyTransfersMissingOrChangedFilesAndPreservesRemoteExtras()
    {
        Directory.CreateDirectory(_root);
        var time = new DateTime(2026, 1, 2, 3, 4, 5, 456, DateTimeKind.Utc);
        var files = new[] { "same", "size", "time", "new" }.Select(name =>
        {
            var local = Path.Combine(_root, name);
            File.WriteAllText(local, "abc");
            File.SetLastWriteTimeUtc(local, time);
            return new UploadFile(local, "/assets/" + name);
        }).ToArray();
        var remote = new FakeStore();
        remote.Files["/assets/same"] = new RemoteFile(3, time.AddMilliseconds(-300));
        remote.Files["/assets/size"] = new RemoteFile(2, time);
        remote.Files["/assets/time"] = new RemoteFile(3, time.AddSeconds(-1));
        remote.Files["/assets/extra"] = new RemoteFile(99, time);

        Assert.Equal((3, 1), FileUploader.Upload(files, remote));
        Assert.Equal(new[] { "/assets/size", "/assets/time", "/assets/new" }, remote.Uploaded);
        Assert.True(remote.Files.ContainsKey("/assets/extra"));
        remote.Uploaded.Clear();
        Assert.Equal((0, 4), FileUploader.Upload(files, remote));
        Assert.Empty(remote.Uploaded);
    }

    [Fact]
    public void ResolveFiles_UsesConfigRelativePathsAndMapsNestedAndIndividualFiles()
    {
        var directory = Path.Combine(_root, "资源 文件");
        Directory.CreateDirectory(Path.Combine(directory, "子目录"));
        File.WriteAllText(Path.Combine(directory, "子目录", "a.ab"), "a");
        File.WriteAllText(Path.Combine(_root, "单文件.txt"), "b");
        var settings = Settings(new() { new PathMapping { LocalPath = "资源 文件", RemotePath = "/assets/" } },
            new() { new PathMapping { LocalPath = "单文件.txt", RemotePath = "/version.json" } });

        var files = settings.ResolveFiles(_root);
        Assert.Equal(2, files.Count);
        Assert.Contains(files, file => file.RemotePath == "/assets/子目录/a.ab" && file.LocalPath == Path.Combine(directory, "子目录", "a.ab"));
        Assert.Contains(files, file => file.RemotePath == "/version.json");
    }

    [Fact]
    public void ResolveFiles_RejectsMissingSourcesBeforeUploading()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Path.Combine(_root, "present"), "ok");
        var settings = Settings(new(), new()
        {
            new PathMapping { LocalPath = "present", RemotePath = "/present" },
            new PathMapping { LocalPath = "missing", RemotePath = "/missing" }
        });
        Assert.Throws<FileNotFoundException>(() => settings.ResolveFiles(_root));
    }

    [Fact]
    public void ReadSettings_ParsesTheCommentedDefaultAndExampleConfigs()
    {
        var defaultConfig = Path.Combine(AppContext.BaseDirectory, "EasyFramework.SSH.Config.json");
        var exampleConfig = Path.Combine(AppContext.BaseDirectory, "EasyFramework.SSH.Config.example.json");
        var defaults = SshApp.ReadSettings(defaultConfig);
        var example = SshApp.ReadSettings(exampleConfig);

        Assert.Equal("", defaults.Host);
        Assert.Empty(defaults.Directories);
        Assert.Equal("SFTP", example.Protocol);
        Assert.Equal("192.168.1.100", example.Host);
        Assert.Equal("../../Build/DLC", Assert.Single(example.Directories).LocalPath);
        Assert.Equal("/uploads/version.json", Assert.Single(example.Files).RemotePath);
    }

    [Fact]
    public void ReadSettings_ParsesInlineCommentsWithoutChangingStringValues()
    {
        Directory.CreateDirectory(_root);
        var path = Path.Combine(_root, "comments.json");
        File.WriteAllText(path, """
            /* Example { } */
            {
              // The slashes in this value are part of the path.
              "Host": "server",
              "Username": "user",
              "Directories": [ /* example */ { "LocalPath": "a//b", "RemotePath": "/upload" } ],
              "Files": []
            }
            """);
        var settings = SshApp.ReadSettings(path);
        Assert.Equal("a//b", Assert.Single(settings.Directories).LocalPath);
    }

    [Fact]
    public void Run_RejectsInvalidArgumentsAndConfiguration()
    {
        Directory.CreateDirectory(_root);
        var config = Path.Combine(_root, "invalid.json");
        File.WriteAllText(config, "{\"Protocol\": \"SFTP\", \"Host\": \"\"}");
        Assert.Equal(2, SshApp.Run(new[] { "--unknown" }));
        Assert.Equal(1, SshApp.Run(new[] { "--config", config }));
    }

    private static UploadSettings Settings(List<PathMapping> directories, List<PathMapping> files) => new()
    {
        Host = "example", Username = "user", Directories = directories, Files = files
    };

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    private sealed class FakeStore : IRemoteStore
    {
        public readonly Dictionary<string, RemoteFile> Files = new();
        public readonly List<string> Uploaded = new();
        public void Connect() { }
        public RemoteFile? GetFile(string path) => Files.TryGetValue(path, out var file) ? file : null;
        public void Upload(string localPath, string remotePath, DateTime lastWriteTimeUtc)
        {
            Uploaded.Add(remotePath);
            Files[remotePath] = new RemoteFile(new FileInfo(localPath).Length, lastWriteTimeUtc);
        }
        public void Dispose() { }
    }
}
