using FluentValidation;

namespace WealthAndWheels.Api.Features.Trades.CreateBroker;

public sealed class CreateBrokerRequestValidator : AbstractValidator<CreateBrokerRequest>
{
    public CreateBrokerRequestValidator()
    {
        RuleFor(request => request.Code).IsCode();
        RuleFor(request => request.Name).IsName();
    }
}
