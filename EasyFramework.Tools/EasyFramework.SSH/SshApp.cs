using System.Text;
using System.Text.Json;

internal static class SshApp
{
    public static int Run(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        var pauseOnExit = args.Length > 0 && args[^1].Equals("--pause", StringComparison.OrdinalIgnoreCase);
        var argumentCount = pauseOnExit ? args.Length - 1 : args.Length;
        var reportProgress = (argumentCount == 1 || argumentCount == 3) && args[argumentCount - 1].Equals("--progress", StringComparison.OrdinalIgnoreCase);
        if (reportProgress) argumentCount--;
        try
        {
            if (argumentCount != 0 && (argumentCount != 2 || !args[0].Equals("--config", StringComparison.OrdinalIgnoreCase)))
            {
                Console.Error.WriteLine("Usage: EasyFramework.SSH [--config <config-file>] [--progress] [--pause]");
                return 2;
            }

            var path = argumentCount == 0 ? Path.Combine(AppContext.BaseDirectory, "EasyFramework.SSH.Config.json") : Path.GetFullPath(args[1]);
            Console.WriteLine($"读取配置：{path}");
            var settings = ReadSettings(path);
            if (!Enum.IsDefined(settings.SyncMode)) throw new ArgumentException("SyncMode must be AddOnly, AddAndOverwrite, or MirrorLocal.");
            Console.WriteLine("正在扫描本地文件...");
            var files = settings.ResolveFiles(Path.GetDirectoryName(path)!);
            var directories = settings.ResolveDirectories(Path.GetDirectoryName(path)!);
            Console.WriteLine($"待检查文件：{files.Count}");
            Console.WriteLine($"同步方式：{settings.SyncMode}");
            using IRemoteStore remote = settings.Protocol.Equals("SFTP", StringComparison.OrdinalIgnoreCase)
                ? new SftpStore(settings) : new FtpStore(settings);
            Console.WriteLine($"正在连接 {settings.Protocol} 服务器 {settings.Host}...");
            remote.Connect();
            Console.WriteLine("服务器连接成功。");
            var configDirectory = Path.GetDirectoryName(path)!;
            foreach (var mapping in settings.Directories.Concat(settings.Files))
            {
                Console.WriteLine($"LocalPath : {Path.GetFullPath(mapping.LocalPath, configDirectory)}");
                Console.WriteLine($"RemotePath: {mapping.RemotePath}");
            }
            var lastReportedPercent = -1;
            Action<int, int, int>? progress = reportProgress ? (completed, total, percent) =>
            {
                if (percent == lastReportedPercent) return;
                lastReportedPercent = percent;
                Console.WriteLine($"EASYFRAMEWORK_SSH_PROGRESS {completed}/{total} {percent}");
            } : null;
            var (uploaded, skipped) = FileUploader.Upload(files, remote, settings.SyncMode, directories, reportProgress ? false : null, progress);
            Console.WriteLine($"Completed: {uploaded} uploaded, {skipped} unchanged.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("ERROR: " + ex.Message);
            return 1;
        }
        finally
        {
            if (pauseOnExit && !Console.IsInputRedirected)
            {
                Console.WriteLine("执行结束，按任意键关闭窗口。");
                Console.ReadKey(true);
            }
        }
    }

    internal static UploadSettings ReadSettings(string path) =>
        JsonSerializer.Deserialize<UploadSettings>(File.ReadAllText(path), new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip
        }) ?? throw new InvalidOperationException("Configuration is empty.");
}
