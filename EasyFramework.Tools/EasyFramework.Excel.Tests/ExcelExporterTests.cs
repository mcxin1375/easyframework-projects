using System.Text;
using ClosedXML.Excel;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Newtonsoft.Json.Linq;
using Xunit;

public sealed class ExcelExporterTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "EasyFramework.Excel.Tests", Guid.NewGuid().ToString("N"));

    [Theory]
    [InlineData("json", "ConfigData", "ConfigData.json")]
    [InlineData("json", "配置数据.bytes", "配置数据.json")]
    [InlineData("binary", "ConfigData.json", "ConfigData.bytes")]
    [InlineData("BINARY", "配置数据", "配置数据.bytes")]
    [InlineData("JsOn", "ConfigData.v1.bytes", "ConfigData.v1.json")]
    [InlineData("JsOn", "ConfigData.v1", "ConfigData.v1.json")]
    [InlineData("binary", "ConfigData.v1", "ConfigData.v1.bytes")]
    [InlineData("json", "ConfigData.BIN", "ConfigData.json")]
    public void Export_UsesFormatExtensionAndOverwritesOnlyGeneratedFiles(string format, string configuredName, string expectedName)
    {
        var configPath = CreateInput(format, configuredName);
        var code = Path.Combine(_root, "code");
        var data = Path.Combine(_root, "data");
        Directory.CreateDirectory(Path.Combine(code, "nested"));
        Directory.CreateDirectory(Path.Combine(data, "nested"));
        File.WriteAllText(Path.Combine(code, "Table.Loader.g.cs"), "old loader");
        File.WriteAllText(Path.Combine(code, "Table.Loader.g.cs.meta"), "loader guid");
        File.WriteAllText(Path.Combine(code, "TableLoader.g.cs"), "old name to migrate");
        File.WriteAllText(Path.Combine(code, "nested", "keep.txt"), "keep code");
        File.WriteAllText(Path.Combine(data, expectedName), "old data");
        File.WriteAllText(Path.Combine(data, expectedName + ".meta"), "data guid");
        var otherFormat = Path.ChangeExtension(expectedName, format.Equals("binary", StringComparison.OrdinalIgnoreCase) ? ".json" : ".bytes");
        File.WriteAllText(Path.Combine(data, otherFormat), "other format");
        File.WriteAllText(Path.Combine(data, "nested", "keep.txt"), "keep data");

        Assert.Equal(0, ExcelExporterApp.Run(["--config", configPath]));

        var source = File.ReadAllText(Path.Combine(code, "Table.Loader.g.cs"));
        Assert.StartsWith("#nullable enable annotations", source);
        Assert.Contains("class TableLoader", source);
        Assert.True(File.Exists(Path.Combine(code, "Table.Class.g.cs")));
        Assert.True(File.Exists(Path.Combine(code, "Table.Enum.g.cs")));
        Assert.Equal("loader guid", File.ReadAllText(Path.Combine(code, "Table.Loader.g.cs.meta")));
        Assert.Equal("old name to migrate", File.ReadAllText(Path.Combine(code, "TableLoader.g.cs")));
        Assert.Equal("keep code", File.ReadAllText(Path.Combine(code, "nested", "keep.txt")));
        Assert.Equal("data guid", File.ReadAllText(Path.Combine(data, expectedName + ".meta")));
        Assert.Equal("other format", File.ReadAllText(Path.Combine(data, otherFormat)));
        Assert.Equal("keep data", File.ReadAllText(Path.Combine(data, "nested", "keep.txt")));

        var bytes = File.ReadAllBytes(Path.Combine(data, expectedName));
        string json;
        if (format.Equals("binary", StringComparison.OrdinalIgnoreCase))
        {
            using var reader = new BinaryReader(new MemoryStream(bytes));
            Assert.Equal("EASYEXCEL", Encoding.ASCII.GetString(reader.ReadBytes(9)));
            Assert.Equal(1, reader.ReadInt32());
            Assert.Equal(1, reader.ReadInt32());
            var length = reader.ReadInt32();
            Assert.Equal(bytes.Length - 21, length);
            json = Encoding.UTF8.GetString(reader.ReadBytes(length));
        }
        else json = Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF');

        var row = JObject.Parse(json)["MockItems"]![0]!;
        Assert.Equal(1, (int)row["Id"]!);
        Assert.Equal("Alpha", (string?)row["Name"]);
    }

    [Fact]
    public void Export_CreatesMissingOutputDirectories()
    {
        var configPath = CreateInput("json", "ConfigData");

        Assert.Equal(0, ExcelExporterApp.Run(["--config", configPath]));

        Assert.True(File.Exists(Path.Combine(_root, "code", "Table.Loader.g.cs")));
        Assert.True(File.Exists(Path.Combine(_root, "data", "ConfigData.json")));
    }

    [Fact]
    public void CorruptWorkbook_StopsBeforeReplacingPreviousOutput()
    {
        var config = CreateInput("json", "ConfigData");
        File.WriteAllText(Path.Combine(_root, "input", "broken.xlsx"), "not a valid workbook");
        var script = Path.Combine(Directory.CreateDirectory(Path.Combine(_root, "code")).FullName, "Table.Loader.g.cs");
        var data = Path.Combine(Directory.CreateDirectory(Path.Combine(_root, "data")).FullName, "ConfigData.json");
        File.WriteAllText(script, "previous code");
        File.WriteAllText(data, "previous data");

        Assert.Equal(1, ExcelExporterApp.Run(["--config", config]));
        Assert.Equal("previous code", File.ReadAllText(script));
        Assert.Equal("previous data", File.ReadAllText(data));
    }

    [Fact]
    public void GeneratedTables_CompileWithUnityCSharpVersion()
    {
        var config = CreateInput("json", "ConfigData");
        Assert.Equal(0, ExcelExporterApp.Run(["--config", config]));
        var options = new CSharpParseOptions(LanguageVersion.CSharp9);
        var sources = Directory.GetFiles(Path.Combine(_root, "code"), "*.g.cs")
            .Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), options, path));
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path));
        var assembly = CSharpCompilation.Create("MockTables", sources, references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var output = new MemoryStream();
        var result = assembly.Emit(output);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
    }

    private string CreateInput(string format, string fileName)
    {
        var input = Path.Combine(_root, "input");
        Directory.CreateDirectory(input);
        using (var workbook = new XLWorkbook())
        {
            var sheet = workbook.Worksheets.Add("Mock");
            sheet.Cell(1, 1).Value = "Identifier";
            sheet.Cell(1, 2).Value = "Name";
            sheet.Cell(2, 1).Value = "Id";
            sheet.Cell(2, 2).Value = "Name";
            sheet.Cell(3, 1).Value = "int";
            sheet.Cell(3, 2).Value = "string";
            sheet.Cell(5, 1).Value = "C";
            sheet.Cell(5, 2).Value = "C";
            sheet.Cell(6, 1).Value = 1;
            sheet.Cell(6, 2).Value = "Alpha";
            workbook.SaveAs(Path.Combine(input, "Mock.xlsx"));
        }

        var config = new JObject
        {
            ["InputExcelPath"] = input,
            ["OutputScriptPath"] = Path.Combine(_root, "code"),
            ["OutputDataPath"] = Path.Combine(_root, "data"),
            ["Namespace"] = "Test.Data",
            ["OutputDataFileName"] = fileName,
            ["OutputDataType"] = format,
            ["RowDesc"] = 1,
            ["RowKey"] = 2,
            ["RowType"] = 3,
            ["RowCS"] = 5,
            ["RowDataIndex"] = 6
        };
        var configPath = Path.Combine(_root, "export.json");
        File.WriteAllText(configPath, config.ToString());
        return configPath;
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }
}
