using FluentValidation;

namespace Orders.API.Application.Commands.Validators;

public class AcceptOrderCommandValidator : AbstractValidator<AcceptOrderCommand>
{
    public AcceptOrderCommandValidator()
    {
        RuleFor(x => x.OrderId)
            .NotEmpty().WithMessage("Order ID is required");

        RuleFor(x => x.ProviderId)
            .NotEmpty().WithMessage("Provider ID is required");
    }
}
