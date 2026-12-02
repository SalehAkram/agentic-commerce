using AgenticCommerce.Core.Commands;
using AgenticCommerce.Core.Contracts;

namespace AgenticCommerce.Core.Validators;

public sealed class CheckoutBasketCommandValidator : IRequestValidator<CheckoutBasketCommand>
{
    public IDictionary<string, string[]> Validate(CheckoutBasketCommand request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.CustomerId == Guid.Empty)
        {
            errors[nameof(request.CustomerId)] = ["Customer ID is required."];
        }

        if (request.BasketId < 1)
        {
            errors[nameof(request.BasketId)] = ["Basket ID must be at least 1."];
        }

        if (request.IdempotencyKey == Guid.Empty)
        {
            errors[nameof(request.IdempotencyKey)] = ["Idempotency key is required and must not be empty."];
        }

        return errors;
    }
}
