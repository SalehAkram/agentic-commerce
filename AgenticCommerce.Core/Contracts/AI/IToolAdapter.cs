using System.Text.Json;

namespace AgenticCommerce.Core.Contracts.AI;

public interface IToolAdapter
{
    ToolDefinition Definition { get; }

    bool IsWriteOperation { get; }

    Task<object> ExecuteAsync(JsonElement arguments, ToolExecutionContext context, CancellationToken cancellationToken = default);
}
