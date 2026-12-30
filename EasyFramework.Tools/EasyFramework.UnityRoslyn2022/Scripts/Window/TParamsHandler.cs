using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Linq;
using System.Text;

namespace EasyFramework.UnityRoslyn
{
    public class TParamsHandler : IInterfaceHandler
    {
        public void Execute(GeneratorExecutionContext context, INamedTypeSymbol classSymbol)
        {
            var contracts = classSymbol.Interfaces.Where(i => i.Matches("ITParams"))
                .OrderByDescending(i => i.Arity).ToArray();
            if (contracts.Length == 0) return;
            var untyped = contracts[0].Interfaces.Single(i => i.Name == "ITParams" && i.Arity == 0);
            var arraySetter = untyped.GetMembers("SetParams").Single();
            bool needsArray = classSymbol.FindImplementationForInterfaceMember(arraySetter) == null;
            if (!needsArray && contracts.All(classSymbol.HasImplementation)) return;
            if (classSymbol.GetMembers().OfType<IPropertySymbol>().Any(property =>
                property.ExplicitInterfaceImplementations.Any(member => member.ContainingType.Matches("ITParams"))))
            {
                Helper.Report(context, classSymbol, "Share a public ref property across overloads or implement all ITParams members manually.");
                return;
            }

            // 同一类型的各个重载复用一套 T1..T3 存储，短重载清空其余参数。
            var args = contracts[0].TypeArguments;
            foreach (var contract in contracts)
            {
                for (int i = 0; i < contract.Arity; i++)
                {
                    if (SymbolEqualityComparer.Default.Equals(contract.TypeArguments[i], args[i])) continue;
                    Helper.Report(context, classSymbol, "ITParams overloads must share their parameter prefix or be implemented manually.");
                    return;
                }
            }

            var types = args.Select(t => t.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)).ToArray();
            var access = classSymbol.IsSealed ? "private" : "protected";
            var body = new StringBuilder();
            var fields = new string[types.Length];
            for (int i = 0; i < types.Length; i++)
            {
                var name = $"T{i + 1}";
                var property = contracts[0].GetMembers(name).Single();
                var implemented = classSymbol.FindImplementationForInterfaceMember(property) as IPropertySymbol;
                var storage = name + "RW";
                if (implemented == null && classSymbol.GetMembers(storage).IsEmpty)
                {
                    body.AppendLine($"    {access} {types[i]} {storage};");
                }
                else
                {
                    var field = implemented == null
                        ? classSymbol.GetMembers(storage).OfType<IFieldSymbol>().FirstOrDefault()
                        : GetBackingField(context.Compilation, implemented);
                    if (field == null || field.IsStatic || field.IsReadOnly ||
                        !SymbolEqualityComparer.Default.Equals(field.ContainingType, classSymbol) ||
                        !SymbolEqualityComparer.Default.Equals(field.Type, args[i]))
                    {
                        Helper.Report(context, classSymbol,
                            $"{name} must return a writable instance field by ref, or implement all ITParams members manually.");
                        return;
                    }
                    storage = field.Name;
                }
                fields[i] = "this.@" + storage;
                if (implemented == null)
                    body.AppendLine($"    public ref readonly {types[i]} {name} => ref {fields[i]};");
            }

            foreach (var contract in contracts)
            {
                if (classSymbol.FindImplementationForInterfaceMember(contract.GetMembers("SetParams").Single()) != null)
                    continue;
                var parameters = types.Take(contract.Arity).Select((t, i) => $"in {t} t{i + 1}");
                body.AppendLine($"    public void SetParams({string.Join(", ", parameters)})");
                body.AppendLine("    {");
                for (int i = 0; i < types.Length; i++)
                    body.AppendLine($"        {fields[i]} = {(i < contract.Arity ? "t" + (i + 1) : "default")};");
                body.AppendLine("    }");
            }

            if (needsArray)
            {
                body.AppendLine("    public void SetParams(object[] tObjects)");
                body.AppendLine("    {");
                for (int i = 0; i < types.Length; i++)
                    body.AppendLine($"        {fields[i]} = tObjects?.Length > {i} ? ({types[i]})tObjects[{i}] : default;");
                body.AppendLine("    }");
            }

            var reset = untyped.GetMembers("SetParamsDefault").Single();
            var implementation = classSymbol.FindImplementationForInterfaceMember(reset);
            if (implementation == null || implementation.ContainingType.TypeKind == TypeKind.Interface)
            {
                body.AppendLine("    public void SetParamsDefault()");
                body.AppendLine("    {");
                foreach (var field in fields) body.AppendLine($"        {field} = default;");
                body.AppendLine("    }");
            }

            Helper.AddPartial(context, classSymbol, "ITParams", body.ToString());
        }

        private static IFieldSymbol GetBackingField(Compilation compilation, IPropertySymbol property)
        {
            var declaration = property.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() as PropertyDeclarationSyntax;
            if (!(declaration?.ExpressionBody?.Expression is RefExpressionSyntax reference)) return null;
            var expression = reference.Expression;
            if (!(expression is IdentifierNameSyntax) &&
                !(expression is MemberAccessExpressionSyntax access && access.Expression is ThisExpressionSyntax)) return null;
            return compilation.GetSemanticModel(expression.SyntaxTree).GetSymbolInfo(expression).Symbol as IFieldSymbol;
        }
    }
}
