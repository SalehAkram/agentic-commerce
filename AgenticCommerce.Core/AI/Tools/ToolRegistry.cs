
using AgenticCommerce.Core.Contracts.AI;

namespace AgenticCommerce.Core.AI.Tools;

public sealed class ToolRegistry(IEnumerable<IToolAdapter> adapters)
{
    private readonly Dictionary<string, IToolAdapter> _tools =
        adapters.ToDictionary(adapter => adapter.Definition.Name, StringComparer.Ordinal);

    public IToolAdapter Get(string name)
    {
        return _tools[name];
    }

}
