using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using System.Linq;
using System.Text;

namespace EasyFramework.UnityRoslyn
{
    internal static class Helper
    {
        private static readonly DiagnosticDescriptor Unsupported = new DiagnosticDescriptor(
            "EFGEN001", "Unsupported EasyFramework generator declaration", "{0}: {1}",
            "EasyFramework", DiagnosticSeverity.Error, true);

        public static bool Matches(this INamedTypeSymbol type, string name) =>
            type.Name == name && type.IsGenericType && type.ContainingNamespace.ToDisplayString() == "EasyFramework";

        public static bool HasImplementation(this INamedTypeSymbol type, INamedTypeSymbol contract) =>
            contract.GetMembers().Where(member => member is IPropertySymbol ||
                member is IMethodSymbol method && method.MethodKind == MethodKind.Ordinary)
                .All(member => type.FindImplementationForInterfaceMember(member) != null);

        public static void Report(GeneratorExecutionContext context, INamedTypeSymbol type, string message) =>
            context.ReportDiagnostic(Diagnostic.Create(Unsupported, type.Locations[0], type.ToDisplayString(), message));

        public static void AddPartial(GeneratorExecutionContext context, INamedTypeSymbol type, string suffix, string members)
        {
            if (type.ContainingType != null || type.IsGenericType)
            {
                Report(context, type, "Generate members on a non-generic top-level partial class or implement them manually.");
                return;
            }

            var ns = type.ContainingNamespace;
            var source = $"partial class @{type.Name}\n{{\n{members}\n}}";
            if (!ns.IsGlobalNamespace) source = $"namespace {ns.ToDisplayString()}\n{{\n{source}\n}}";
            context.AddSource(type.ToDisplayString() + "." + suffix + ".g.cs", SourceText.From(source, Encoding.UTF8));
        }
    }
}
