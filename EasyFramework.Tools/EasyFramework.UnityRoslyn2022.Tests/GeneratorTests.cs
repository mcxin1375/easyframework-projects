using System.Reflection;
using EasyFramework;
using EasyFramework.UnityRoslyn;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

public class GeneratorTests
{
    private static readonly MetadataReference[] References =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")).Split(Path.PathSeparator)
            .Append(typeof(ITParams).Assembly.Location).Distinct()
            .Select(path => MetadataReference.CreateFromFile(path)).ToArray();

    private static Compilation Generate(string declarations, out Diagnostic[] diagnostics, ISourceGenerator generator = null)
    {
        var compilation = CSharpCompilation.Create("GeneratorTest" + Guid.NewGuid().ToString("N"),
            new[] { CSharpSyntaxTree.ParseText("using EasyFramework;\n" + declarations) }, References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        CSharpGeneratorDriver.Create(generator ?? new CodeGenerator()).RunGeneratorsAndUpdateCompilation(
            compilation, out var generated, out var errors);
        diagnostics = errors.ToArray();
        return generated;
    }

    private static Assembly Compile(string declarations)
    {
        var generated = Generate(declarations, out var diagnostics);
        Assert.Empty(diagnostics);
        using var dll = new MemoryStream();
        var result = generated.Emit(dll);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        return Assembly.Load(dll.ToArray());
    }

    [Fact]
    public void PackageAnalyzerCanCompileWindowAndParameterContracts()
    {
        var plugin = Assembly.Load(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "PackageAnalyzer.dll")));
        var generator = (ISourceGenerator)plugin.CreateInstance(typeof(CodeGenerator).FullName);
        Assert.NotNull(generator);
        var generated = Generate("""
            namespace UnityEngine { public class GameObject { } }
            namespace EasyFramework {
                public interface IWindowUI<T> { T UI { get; } void InitializeUI(UnityEngine.GameObject ui); }
                public static class UnityHelper {
                    public static void AutoSetComponents(object target, UnityEngine.GameObject ui) { }
                }
            }
            namespace Left { public partial class Dialog : IWindowUI<object>, IWindowAwaiter<int>, ITParams<int> { } }
            namespace Right {
                public sealed partial class Dialog : IWindowUI<object>, IWindowAwaiter<int>, ITParams<int>, ITParams<int, string> {
                    private int value;
                    public ref readonly int T1 => ref this.value;
                    public void SetParams(in int t1) => value = t1;
                }
            }
            """, out var diagnostics, generator);
        Assert.Empty(diagnostics);
        var result = generated.Emit(Stream.Null);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        Assert.DoesNotContain(result.Diagnostics, d => d.Id == "CS0628");
    }

    [Fact]
    public async Task SameResultTypeHasIndependentWaitersAndCanCancel()
    {
        var assembly = Compile("""
            namespace Left { public partial class Dialog : IWindowAwaiter<bool> { } }
            namespace Right { public partial class Dialog : IWindowAwaiter<bool> { } }
            """);
        var first = (IWindowAwaiter<bool>)assembly.CreateInstance("Left.Dialog");
        var second = (IWindowAwaiter<bool>)assembly.CreateInstance("Right.Dialog");
        var a = first.WaitResultAsync();
        var b = second.WaitResultAsync();
        Assert.Throws<InvalidOperationException>(() => first.WaitResultAsync());
        Assert.True(first.TrySetResult(true));
        Assert.True(await a.Result);
        Assert.False(first.TrySetResult(false));
        Assert.False(b.Result.IsCompleted);
        second.CancelWait();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => b.Result);
        var again = second.WaitResultAsync();
        Assert.True(second.TrySetResult(false));
        Assert.False(await again.Result);
    }

    [Fact]
    public void ParameterOverloadsShareStorageAndClearUnusedReferences()
    {
        var assembly = Compile("""
            namespace Left { public partial class Args : ITParams<int> { } }
            namespace Left { public partial class Args : ITParams<int, string> { } }
            namespace Right { public partial class Args : ITParams<string> { } }
            """);
        var target = (ITParams<int, string>)assembly.CreateInstance("Left.Args");
        target.SetParams(3, "previous");
        Assert.Equal("previous", target.T2);
        ((ITParams<int>)target).SetParams(9);
        Assert.Equal(9, target.T1);
        Assert.Null(target.T2);
        target.SetParams(new object[] { 99, "new" });
        target.SetParamsDefault();
        Assert.Equal(0, target.T1);
        Assert.Null(target.T2);
    }

    [Fact]
    public void ExplicitDefaultsAndHandwrittenMembersArePreserved()
    {
        var assembly = Compile("""
            public partial class Args : ITParams<int> {
                public void SetParamsDefault() => T1RW = 42;
            }
            public partial class Manual : ITParams<int> {
                private int value;
                public ref readonly int T1 => ref value;
                public void SetParams(in int t1) => value = t1;
                public void SetParams(object[] values) => value = 0;
            }
            """);
        var target = (ITParams<int>)assembly.CreateInstance("Args");
        target.SetParamsDefault();
        Assert.Equal(42, target.T1);
    }

    [Fact]
    public void ManualSingleParameterAndGeneratedPairShareTheSameField()
    {
        var assembly = Compile("""
            public partial class Args : ITParams<int>, ITParams<int, string> {
                private int t1;
                public ref readonly int T1 => ref t1;
                public void SetParams(in int number) => t1 = number + 1;
            }
            """);
        var target = (ITParams<int, string>)assembly.CreateInstance("Args");
        ((ITParams<int>)target).SetParams(2);
        Assert.Equal(3, target.T1);
        target.SetParams(7, "pair");
        Assert.Equal(7, target.T1);
        Assert.Equal("pair", target.T2);
        target.SetParams(new object[] { 8 });
        Assert.Equal(8, target.T1);
        Assert.Null(target.T2);
        target.SetParamsDefault();
        Assert.Equal(0, target.T1);
    }

    [Fact]
    public void CustomSetterAndBackingFieldAreNotGeneratedTwice()
    {
        var assembly = Compile("""
            public partial class Args : ITParams<int>, ITParams<int, string> {
                private int T1RW;
                public void SetParams(in int value) => T1RW = value + 1;
                public void SetParams(object[] values) => T1RW = -1;
            }
            """);
        var target = (ITParams<int, string>)assembly.CreateInstance("Args");
        ((ITParams<int>)target).SetParams(4);
        Assert.Equal(5, target.T1);
        target.SetParams(2, "ok");
        Assert.Equal(2, target.T1);
        target.SetParams(Array.Empty<object>());
        Assert.Equal(-1, target.T1);
    }

    [Fact]
    public void OpaqueManualGetterReportsUnsupportedMixInsteadOfDuplicatingMembers()
    {
        var generated = Generate("""
            public partial class Args : ITParams<int>, ITParams<int, string> {
                private int[] values = new int[1];
                public ref readonly int T1 => ref values[0];
                public void SetParams(in int value) => values[0] = value;
            }
            """, out var diagnostics);
        Assert.Equal("EFGEN001", Assert.Single(diagnostics).Id);
        Assert.Single(generated.SyntaxTrees);
    }

    [Fact]
    public void ExplicitPropertyCannotSilentlySplitStorageAcrossOverloads()
    {
        var generated = Generate("""
            public partial class Args : ITParams<int>, ITParams<int, string> {
                private int value;
                ref readonly int ITParams<int>.T1 => ref value;
                public void SetParams(in int number) => value = number;
            }
            """, out var diagnostics);
        Assert.Equal("EFGEN001", Assert.Single(diagnostics).Id);
        Assert.Single(generated.SyntaxTrees);
    }

    [Fact]
    public void IncompatibleParameterPositionsProduceActionableDiagnostic()
    {
        Generate("partial class Args : ITParams<int>, ITParams<string, int> { }", out var diagnostics);
        Assert.Equal("EFGEN001", Assert.Single(diagnostics).Id);
    }

    [Fact]
    public void OtherNamespacesAreNotTreatedAsFrameworkInterfaces()
    {
        Compile("""
            namespace Other {
                public interface ITParams<T> { }
                public partial class Test : ITParams<int> { }
            }
            """);
    }
}
