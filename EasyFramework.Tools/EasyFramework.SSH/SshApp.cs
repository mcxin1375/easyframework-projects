using System.Text;
using System.Text.Json;

internal static class SshApp
{
    public static int Run(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        try
        {
            if (args.Length != 0 && (args.Length != 2 || !args[0].Equals("--config", StringComparison.OrdinalIgnoreCase)))
            {
                Console.Error.WriteLine("Usage: EasyFramework.SSH [--config <config-file>]");
                return 2;
            }

            var path = args.Length == 0 ? Path.Combine(AppContext.BaseDirectory, "EasyFramework.SSH.Config.json") : Path.GetFullPath(args[1]);
            var settings = ReadSettings(path);
            var files = settings.ResolveFiles(Path.GetDirectoryName(path)!);
            using IRemoteStore remote = settings.Protocol.Equals("SFTP", StringComparison.OrdinalIgnoreCase)
                ? new SftpStore(settings) : new FtpStore(settings);
            remote.Connect();
            var (uploaded, skipped) = FileUploader.Upload(files, remote);
            Console.WriteLine($"Completed: {uploaded} uploaded, {skipped} unchanged.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("ERROR: " + ex.Message);
            return 1;
        }
    }

    internal static UploadSettings ReadSettings(string path) =>
        JsonSerializer.Deserialize<UploadSettings>(File.ReadAllText(path), new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip
        }) ?? throw new InvalidOperationException("Configuration is empty.");
}
