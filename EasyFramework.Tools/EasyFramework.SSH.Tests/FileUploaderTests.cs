using System.Text.RegularExpressions;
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
    public void Upload_AddOnlyLeavesExistingFilesUntouched()
    {
        Directory.CreateDirectory(_root);
        var local = Path.Combine(_root, "asset");
        File.WriteAllText(local, "new");
        var remote = new FakeStore();
        remote.Files["/asset"] = new RemoteFile(3, DateTime.UtcNow.AddDays(-1));
        Assert.Equal((0, 1), FileUploader.Upload(new[] { new UploadFile(local, "/asset") }, remote, SyncMode.AddOnly));
        Assert.Empty(remote.Uploaded);
    }

    [Fact]
    public void Upload_MirrorLocalDeletesRemoteFilesMissingFromLocalDirectory()
    {
        Directory.CreateDirectory(_root);
        var localDir = Path.Combine(_root, "local");
        Directory.CreateDirectory(localDir);
        File.WriteAllText(Path.Combine(localDir, "present"), "ok");
        var remote = new FakeStore();
        remote.Files["/assets/present"] = new RemoteFile(2, File.GetLastWriteTimeUtc(Path.Combine(localDir, "present")));
        remote.Files["/assets/extra"] = new RemoteFile(3, DateTime.UtcNow);
        FileUploader.Upload(new[] { new UploadFile(Path.Combine(localDir, "present"), "/assets/present") }, remote,
            SyncMode.MirrorLocal, new[] { new DirectoryMapping(localDir, "/assets") });
        Assert.Contains("/assets/present", remote.Files.Keys);
        Assert.DoesNotContain("/assets/extra", remote.Files.Keys);
    }

    [Theory]
    [InlineData("assets")]
    [InlineData("./assets/")]
    [InlineData("/home/test/assets")]
    public void Mirror_UsesServerWorkingDirectoryForRelativeMappings(string path)
    {
        Directory.CreateDirectory(_root);
        var local = Path.Combine(_root, "a.png");
        File.WriteAllText(local, "image");
        var remote = new FakeStore();
        remote.Files["/home/test/assets/extra"] = new RemoteFile(3, DateTime.UtcNow);
        var settings = Settings(new() { new() { LocalPath = _root, RemotePath = path } }, new());
        FileUploader.Upload(settings.ResolveFiles(_root), remote, SyncMode.MirrorLocal, settings.ResolveDirectories(_root));
        Assert.Equal("/home/test/assets/a.png", Assert.Single(remote.Uploaded));
        Assert.Equal("/home/test/assets/a.png", Assert.Single(remote.Files.Keys));
    }

    [Fact]
    public void Mirror_NormalizesListedDirectoryNamesBeforeDeleting()
    {
        Directory.CreateDirectory(Path.Combine(_root, "sub"));
        var remote = new FakeStore
        {
            Listing = new[] { new RemoteEntry("/assets/./sub/", true), new RemoteEntry("/assets/unused/", true) }
        };
        FileUploader.Upload(Array.Empty<UploadFile>(), remote, SyncMode.MirrorLocal, new[] { new DirectoryMapping(_root, "/assets") });
        Assert.Equal("/assets/unused", Assert.Single(remote.DeletedDirectories));
    }

    [Theory]
    [InlineData("/assets/")]
    [InlineData("/outside/file")]
    public void Mirror_InvalidListingDoesNotDeleteEarlierEntries(string invalid)
    {
        Directory.CreateDirectory(_root);
        var remote = new FakeStore
        {
            Listing = new[] { new RemoteEntry("/assets/old", true), new RemoteEntry(invalid, true) }
        };
        Assert.Throws<IOException>(() => FileUploader.Upload(Array.Empty<UploadFile>(), remote,
            SyncMode.MirrorLocal, new[] { new DirectoryMapping(_root, "/assets") }));
        Assert.Empty(remote.DeletedDirectories);
    }

    [Fact]
    public void Upload_ReportsOneProgressLineForMultipleFiles()
    {
        Directory.CreateDirectory(_root);
        var files = Enumerable.Range(0, 12).Select(i =>
        {
            var path = Path.Combine(_root, $"file-{i}.dat");
            File.WriteAllText(path, "12345678");
            return new UploadFile(path, $"/remote/file-{i}.dat");
        }).ToArray();
        var original = Console.Out;
        using var output = new StringWriter();
        try
        {
            Console.SetOut(output);
            FileUploader.Upload(files, new FakeStore(), interactive: false);
        }
        finally { Console.SetOut(original); }

        var lines = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Single(lines);
        Assert.Contains("[12/12]", lines[0]);
        Assert.Contains("[####################]", lines[0]);
        Assert.Contains("100%", lines[0]);
    }

    [Fact]
    public void Upload_UpdatesTheSameConsoleLineForUploadsAndSkips()
    {
        Directory.CreateDirectory(_root);
        var remote = new FakeStore();
        var files = Enumerable.Range(0, 12).Select(i =>
        {
            var path = Path.Combine(_root, $"file-{i}.dat");
            File.WriteAllText(path, "12345678");
            if (i % 3 == 0)
            {
                var info = new FileInfo(path);
                remote.Files[$"/remote/file-{i}.dat"] = new RemoteFile(info.Length, info.LastWriteTimeUtc);
            }
            return new UploadFile(path, $"/remote/file-{i}.dat");
        }).ToArray();
        var original = Console.Out;
        using var output = new StringWriter();
        try
        {
            Console.SetOut(output);
            Assert.Equal((8, 4), FileUploader.Upload(files, remote, interactive: true));
        }
        finally { Console.SetOut(original); }

        var text = output.ToString();
        Assert.Single(text.Split('\n', StringSplitOptions.RemoveEmptyEntries));
        Assert.DoesNotContain("file-", text);
        var frames = Regex.Matches(text, @"\[\s*(\d+)/12\] \[[#-]{20}\]\s*(\d+)%");
        Assert.True(frames.Count > 12);
        var percentages = frames.Select(frame => int.Parse(frame.Groups[2].Value)).ToArray();
        Assert.Equal(percentages.OrderBy(value => value), percentages);
        Assert.Equal("12", frames[^1].Groups[1].Value);
        Assert.Equal(100, percentages[^1]);
    }

    [Fact]
    public void Upload_FailurePreservesIncompleteProgressAndIdentifiesTheFile()
    {
        Directory.CreateDirectory(_root);
        var local = Path.Combine(_root, "failure.dat");
        File.WriteAllText(local, "12345678");
        var original = Console.Out;
        using var output = new StringWriter();
        IOException error;
        try
        {
            Console.SetOut(output);
            error = Assert.Throws<IOException>(() => FileUploader.Upload(
                new[] { new UploadFile(local, "/remote/failure.dat") },
                new FakeStore { FailDuringUpload = true }, interactive: true));
        }
        finally { Console.SetOut(original); }

        Assert.Contains("50%", output.ToString());
        Assert.DoesNotContain("100%", output.ToString());
        Assert.Contains(local, error.Message);
        Assert.Contains("/remote/failure.dat", error.Message);
    }

    [Fact]
    public void Upload_ReportsProgressDuringTransferAndAfterCompletion()
    {
        Directory.CreateDirectory(_root);
        var local = Path.Combine(_root, "progress.dat");
        File.WriteAllText(local, "12345678");
        var reports = new List<(int Completed, int Total, int Percent)>();
        FileUploader.Upload(new[] { new UploadFile(local, "/progress.dat") }, new FakeStore(), interactive: false,
            progress: (completed, total, percent) => reports.Add((completed, total, percent)));

        Assert.Contains((0, 1, 0), reports);
        Assert.Contains((0, 1, 50), reports);
        Assert.Equal((1, 1, 100), reports[^1]);
    }

    [Fact]
    public void Upload_EmptyListShowsCompletedProgress()
    {
        var original = Console.Out;
        using var output = new StringWriter();
        try
        {
            Console.SetOut(output);
            Assert.Equal((0, 0), FileUploader.Upload(Array.Empty<UploadFile>(), new FakeStore()));
        }
        finally { Console.SetOut(original); }
        Assert.Contains("[0/0]", output.ToString());
        Assert.Contains("100%", output.ToString());
    }

    [Fact]
    public void Upload_ReportsTheCurrentFileBeforeTransferCompletes()
    {
        Directory.CreateDirectory(_root);
        var local = Path.Combine(_root, "large.ab");
        File.WriteAllText(local, "contents");
        var remote = new FakeStore();
        var original = Console.Out;
        using var output = new StringWriter();
        string? duringUpload = null;
        remote.BeforeUpload = () => duringUpload = output.ToString();
        try
        {
            Console.SetOut(output);
            FileUploader.Upload(new[] { new UploadFile(local, "/assets/large.ab") }, remote, interactive: true);
        }
        finally { Console.SetOut(original); }

        Assert.NotNull(duringUpload);
        Assert.Contains("[0/1]", duringUpload);
        Assert.DoesNotContain("large.ab", output.ToString());
        Assert.Contains("50%", output.ToString());
        Assert.Contains("100%", output.ToString());
    }

    [Fact]
    public void Upload_DoesNotReportProgressBackwardsWhenCallbacksArriveOutOfOrder()
    {
        Directory.CreateDirectory(_root);
        var local = Path.Combine(_root, "large.ab");
        File.WriteAllText(local, "12345678");
        var remote = new FakeStore { ProgressSequence = new long[] { 6, 2, 8 } };
        var original = Console.Out;
        using var output = new StringWriter();
        try
        {
            Console.SetOut(output);
            FileUploader.Upload(new[] { new UploadFile(local, "/assets/large.ab") }, remote, interactive: true);
        }
        finally { Console.SetOut(original); }

        Assert.Contains("75%", output.ToString());
        Assert.DoesNotContain("25%", output.ToString());
        Assert.Contains("100%", output.ToString());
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

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    public void ReadSettings_MapsNumericSyncMode(int value, int expected)
    {
        Directory.CreateDirectory(_root);
        var path = Path.Combine(_root, "numeric-mode.json");
        File.WriteAllText(path, $"{{\"Protocol\":\"SFTP\",\"Host\":\"server\",\"Username\":\"user\",\"SyncMode\":{value},\"Directories\":[{{\"LocalPath\":\".\",\"RemotePath\":\"/assets\"}}]}}");
        Assert.Equal((SyncMode)expected, SshApp.ReadSettings(path).SyncMode);
    }

    [Fact]
    public void Run_RejectsInvalidArgumentsAndConfiguration()
    {
        Directory.CreateDirectory(_root);
        var config = Path.Combine(_root, "invalid.json");
        File.WriteAllText(config, "{\"Protocol\": \"SFTP\", \"Host\": \"\"}");
        Assert.Equal(2, SshApp.Run(new[] { "--unknown" }));
        Assert.Equal(1, SshApp.Run(new[] { "--config", config }));
        Assert.Equal(1, SshApp.Run(new[] { "--config", config, "--progress" }));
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
        public string WorkingDirectory => "/home/test";
        public readonly Dictionary<string, RemoteFile> Files = new();
        public readonly List<string> Uploaded = new();
        public RemoteEntry[]? Listing;
        public readonly List<string> DeletedDirectories = new();
        public Action? BeforeUpload;
        public long[]? ProgressSequence;
        public bool FailDuringUpload;
        public void Connect() { }
        public RemoteFile? GetFile(string path) => Files.TryGetValue(path, out var file) ? file : null;
        public IReadOnlyList<RemoteEntry> List(string path) => Listing ?? Files.Keys.Where(key => key.StartsWith(path.TrimEnd('/') + "/", StringComparison.Ordinal)).Select(key => new RemoteEntry(key, false)).ToArray();
        public void DeleteFile(string path) => Files.Remove(path);
        public void DeleteDirectory(string path) => DeletedDirectories.Add(path);
        public void Upload(string localPath, string remotePath, DateTime lastWriteTimeUtc, Action<long> progress)
        {
            BeforeUpload?.Invoke();
            var length = new FileInfo(localPath).Length;
            if (FailDuringUpload)
            {
                progress(length / 2);
                throw new IOException("transfer failed");
            }
            foreach (var bytes in ProgressSequence ?? new[] { length / 2, length }) progress(bytes);
            Uploaded.Add(remotePath);
            Files[remotePath] = new RemoteFile(length, lastWriteTimeUtc);
        }
        public void Dispose() { }
    }
}
