using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Generic;
using System.Linq;

namespace EasyFramework.UnityRoslyn
{
    [Generator]
    public class CodeGenerator : ISourceGenerator
    {
        private static readonly IInterfaceHandler[] Handlers =
        {
            new WindowAwaiterHandler(), new WindowUIHandler(), new TParamsHandler()
        };

        private static readonly ReflectionAttributeHandler ReflectionAttributeHandler = new ReflectionAttributeHandler();

        public void Initialize(GeneratorInitializationContext context)
        {
            context.RegisterForSyntaxNotifications(() => new CodeSyntaxReceiver());
        }

        public void Execute(GeneratorExecutionContext context)
        {
            if (!(context.SyntaxReceiver is CodeSyntaxReceiver receiver)) return;

            ReflectionAttributeHandler.Execute(context, receiver);
            var seen = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
            foreach (var declaration in receiver.CandidateClasses)
            {
                if (!declaration.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword))) continue;
                var model = context.Compilation.GetSemanticModel(declaration.SyntaxTree);
                if (!(model.GetDeclaredSymbol(declaration) is INamedTypeSymbol type) || !seen.Add(type)) continue;

                foreach (var handler in Handlers) handler.Execute(context, type);
            }
        }
    }
}
