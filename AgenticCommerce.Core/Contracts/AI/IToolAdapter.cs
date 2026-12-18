using System.Text.Json;

namespace AgenticCommerce.Core.Contracts.AI;

public interface IToolAdapter
{
    ToolDefinition Definition { get; }

    Task<object> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken = default);
}
