
using AgenticCommerce.Core.Contracts;
using AgenticCommerce.Core.Queries;

namespace AgenticCommerce.Core.Validators;

public sealed class ChatQueryValidator : IRequestValidator<ChatQuery>
{
    public IDictionary<string, string[]> Validate(ChatQuery request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Prompt))
        {
            errors[nameof(request.Prompt)] = ["Prompt is required."];
        }
        else if (request.Prompt.Length > 4000)
        {
            errors[nameof(request.Prompt)] = ["Prompt must be at most 4000 characters."];
        }
        return errors;
    }
}
