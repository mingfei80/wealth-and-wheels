using FluentValidation;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.UpdatePayment;

/// <summary>If the payment isn't set by hand, the shop rules choose its shop, type and category. The note is always saved.</summary>
public sealed record UpdatePaymentRequest(
    bool IsSetByHand, PaymentType Type = PaymentType.Spending, string? ShopName = null, Guid? CategoryId = null, string? Note = null);

public sealed class UpdatePaymentRequestValidator : AbstractValidator<UpdatePaymentRequest>
{
    public UpdatePaymentRequestValidator()
    {
        RuleFor(request => request.Type).IsInEnum();
        RuleFor(request => request.ShopName).MaximumLength(100);
        RuleFor(request => request.Note).MaximumLength(500);
        RuleFor(request => request.CategoryId)
            .Must((request, categoryId) => categoryId.HasValue == (request.Type == PaymentType.Spending))
            .When(request => request.IsSetByHand)
            .WithMessage("Choose a category for spending. The other types have none.");
    }
}
