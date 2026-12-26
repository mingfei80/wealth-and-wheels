using FluentValidation;

namespace WealthAndWheels.Api.Features.Trades.UpdateBroker;

public sealed class UpdateBrokerRequestValidator : AbstractValidator<UpdateBrokerRequest>
{
    public UpdateBrokerRequestValidator()
    {
        RuleFor(request => request.Code).IsCode();
        RuleFor(request => request.Name).IsName();
    }
}
