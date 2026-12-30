using Microsoft.CodeAnalysis;
using System.Linq;

namespace EasyFramework.UnityRoslyn
{
    public class WindowUIHandler : IInterfaceHandler
    {
        public void Execute(GeneratorExecutionContext context, INamedTypeSymbol classSymbol)
        {
            var contracts = classSymbol.Interfaces.Where(i => i.Matches("IWindowUI")).ToArray();
            if (contracts.Length == 0 || contracts.All(classSymbol.HasImplementation)) return;
            if (contracts.Length > 1)
            {
                Helper.Report(context, classSymbol, "A window can generate only one UI binding.");
                return;
            }

            var type = contracts[0].TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            Helper.AddPartial(context, classSymbol, "WindowUI", $@"
    public {type} UI {{ get; private set; }} = new();

    public void InitializeUI(global::UnityEngine.GameObject uiObject)
    {{
        global::EasyFramework.UnityHelper.AutoSetComponents(UI, uiObject);
    }}");
        }
    }
}
