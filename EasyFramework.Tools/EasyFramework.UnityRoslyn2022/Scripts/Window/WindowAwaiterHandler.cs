using Microsoft.CodeAnalysis;
using System.Linq;

namespace EasyFramework.UnityRoslyn
{
    public class WindowAwaiterHandler : IInterfaceHandler
    {
        public void Execute(GeneratorExecutionContext context, INamedTypeSymbol classSymbol)
        {
            var contracts = classSymbol.Interfaces.Where(i => i.Matches("IWindowAwaiter")).ToArray();
            if (contracts.Length == 0 || contracts.All(classSymbol.HasImplementation)) return;
            if (contracts.Length > 1)
            {
                Helper.Report(context, classSymbol, "A window can generate only one result type.");
                return;
            }

            var result = contracts[0].TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            Helper.AddPartial(context, classSymbol, "WindowAwaiter", $@"
    private global::EasyFramework.WindowAwaiter<{result}> _windowAwaiter;

    public bool TrySetResult(in {result} result) => _windowAwaiter.TrySetResult(in result);
    public global::EasyFramework.ETask<{result}> WaitResultAsync() => _windowAwaiter.WaitResultAsync();
    void global::EasyFramework.IWindowAwaiter.CancelWait() => _windowAwaiter.CancelWait();");
        }
    }
}
