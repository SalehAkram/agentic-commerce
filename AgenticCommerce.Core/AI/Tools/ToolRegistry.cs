
using AgenticCommerce.Core.Contracts.AI;
using System.Diagnostics.CodeAnalysis;

namespace AgenticCommerce.Core.AI.Tools;

public sealed class ToolRegistry(IEnumerable<IToolAdapter> adapters)
{
    private readonly Dictionary<string, IToolAdapter> _tools =
        adapters.ToDictionary(adapter => adapter.Definition.Name, StringComparer.Ordinal);

    public IReadOnlyList<ToolDefinition> GetDefinitions()
    {
        return _tools.Values.Select(adapter => adapter.Definition).ToArray();
    }

    public IToolAdapter Get(string name)
    {
        return _tools[name];
    }

    public bool TryGet(string name, [NotNullWhen(true)] out IToolAdapter? adapter)
    {
        return _tools.TryGetValue(name, out adapter);
    }
}
