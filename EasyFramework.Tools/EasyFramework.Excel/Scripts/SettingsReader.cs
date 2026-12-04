internal sealed class Settings
{
    public string InputExcelPath { get; init; } = "";
    public string OutputScriptPath { get; init; } = "";
    public string OutputDataPath { get; init; } = "";
    public string Namespace { get; init; } = "Game";
    public string ClassPrefix { get; init; } = "";
    public string ClassSuffix { get; init; } = "";
    public string OutputDataFileName { get; init; } = "ConfigData.bytes";
    public string OutputDataType { get; init; } = "json";
    public int RowDesc { get; init; }
    public int RowKey { get; init; }
    public int RowType { get; init; }
    public int RowCS { get; init; }
    public int RowDataIndex { get; init; }
}

internal static class SettingsReader
{
    public static Settings Read(string path)
    {
        Settings settings;
        try
        {
            settings = JsonConvert.DeserializeObject<Settings>(File.ReadAllText(path))
                       ?? throw new ExportException($"{path}: configuration is empty.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new ExportException($"{path}: cannot read configuration: {ex.Message}");
        }

        if (string.IsNullOrWhiteSpace(settings.InputExcelPath) || string.IsNullOrWhiteSpace(settings.OutputScriptPath) || string.IsNullOrWhiteSpace(settings.OutputDataPath))
            throw new ExportException($"{path}: InputExcelPath, OutputScriptPath and OutputDataPath are required.");
        if (string.IsNullOrWhiteSpace(settings.Namespace))
            throw new ExportException($"{path}: Namespace is required.");
        if (string.IsNullOrWhiteSpace(settings.OutputDataFileName) || settings.OutputDataFileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || settings.OutputDataFileName is "." or "..")
            throw new ExportException($"{path}: invalid OutputDataFileName '{settings.OutputDataFileName}'.");
        if (!string.Equals(settings.OutputDataType, "json", StringComparison.OrdinalIgnoreCase) && !string.Equals(settings.OutputDataType, "binary", StringComparison.OrdinalIgnoreCase))
            throw new ExportException($"{path}: OutputDataType must be json or binary.");
        if (settings.RowDesc < 1 || settings.RowKey < 1 || settings.RowType < 1 || settings.RowCS < 1 || settings.RowDataIndex < 1)
            throw new ExportException($"{path}: row numbers must be greater than zero.");
        return settings;
    }
}
