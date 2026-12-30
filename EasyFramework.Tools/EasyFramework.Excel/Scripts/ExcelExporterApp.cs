using ClosedXML.Excel;
using Newtonsoft.Json;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

internal static class ExcelExporterApp
{
    public static int Run(string[] args)
    {
        try
        {
            if (args.Length != 0 && (args.Length != 2 || !args[0].Equals("--config", StringComparison.OrdinalIgnoreCase)))
            {
                Console.Error.WriteLine("Usage: EasyFramework.Excel [--config <config-file>]");
                return 2;
            }
            var settingsPath = args.Length == 0 ? Path.Combine(AppContext.BaseDirectory, "EasyFramework.Excel.Config.json") : Path.GetFullPath(args[1]);
            var settings = SettingsReader.Read(settingsPath);
            var settingsDirectory = Path.GetDirectoryName(settingsPath)!;
            var inputDirectory = Path.GetFullPath(settings.InputExcelPath, settingsDirectory);
            var codeDirectory = Path.GetFullPath(settings.OutputScriptPath, settingsDirectory);
            var dataDirectory = Path.GetFullPath(settings.OutputDataPath, settingsDirectory);
            if (!Directory.Exists(inputDirectory)) throw new ExportException($"Input path does not exist: {inputDirectory}");
            if (Overlaps(inputDirectory, codeDirectory) || Overlaps(inputDirectory, dataDirectory) || Overlaps(codeDirectory, dataDirectory))
                throw new ExportException("Input, code output and data output directories must not overlap.");
            var model = new ExportModel(settings);
            var files = Directory.EnumerateFiles(inputDirectory, "*.xlsx", SearchOption.AllDirectories)
                .Where(p => !Path.GetFileName(p).StartsWith("~$", StringComparison.OrdinalIgnoreCase))
                .Where(p => !Path.GetFileName(p).StartsWith('#'))
                .Where(p => !Path.GetRelativePath(inputDirectory, p).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).SkipLast(1).Any(x => x.StartsWith('#')))
                .ToArray();
            Console.WriteLine($"Configuration: {settingsPath}");
            Console.WriteLine($"Input: {inputDirectory}");
            Console.WriteLine($"Code output: {codeDirectory}");
            Console.WriteLine($"Data output: {dataDirectory}");
            Console.WriteLine($"Excel files: {files.Length}");
            foreach (var file in files)
            {
                try
                {
                    Console.WriteLine($"Processing: {file}");
                    using var input = File.OpenRead(file);
                    using var workbook = new XLWorkbook(input);
                    EnumParser.Read(workbook, file, model);
                    TableParser.Read(workbook, file, model);
                    Console.WriteLine($"Completed: {file}");
                }
                catch (Exception ex) when (ex is not ExportException)
                {
                    throw new ExportException($"Cannot read workbook '{file}': {ex.Message}");
                }
            }
            model.Validate();
            CodeGenerator.Write(codeDirectory, model);
            DataGenerator.Write(dataDirectory, model, settings.OutputDataType.Equals("binary", StringComparison.OrdinalIgnoreCase));
            Console.WriteLine($"Exported {model.Tables.Count} tables and {model.Enums.Count} enums.");
            return 0;
        }
        catch (ExportException ex) { Console.Error.WriteLine("ERROR: " + ex.Message); return 1; }
        catch (Exception ex) { Console.Error.WriteLine("ERROR: " + ex); return 1; }
    }
    private static bool Overlaps(string first, string second)
    {
        first = first.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        second = second.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return first.Equals(second, StringComparison.OrdinalIgnoreCase)
               || first.StartsWith(second + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
               || second.StartsWith(first + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
