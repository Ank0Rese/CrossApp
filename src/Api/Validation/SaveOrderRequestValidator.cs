using Contracts.Orders;
using FluentValidation;

namespace Api.Validation;

public sealed class SaveOrderLineRequestValidator : AbstractValidator<SaveOrderLineRequest>
{
    public SaveOrderLineRequestValidator()
    {
        RuleFor(x => x.ProductId)
            .NotEmpty().WithMessage("Ідентифікатор товару обов'язковий.")
            .MaximumLength(50).WithMessage("Ідентифікатор товару не може перевищувати 50 символів.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Назва товару обов'язкова.")
            .MaximumLength(200).WithMessage("Назва товару не може перевищувати 200 символів.");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Ціна має бути додатною.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Кількість має бути більшою за 0.");
    }
}

public sealed class SaveOrderRequestValidator : AbstractValidator<SaveOrderRequest>
{
    public SaveOrderRequestValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("Ідентифікатор клієнта обов'язковий.")
            .MaximumLength(50).WithMessage("Ідентифікатор клієнта не може перевищувати 50 символів.");

        RuleFor(x => x.Lines)
            .NotNull().WithMessage("Список позицій обов'язковий.")
            .NotEmpty().WithMessage("Замовлення має містити щонайменше одну позицію.");

        RuleForEach(x => x.Lines).SetValidator(new SaveOrderLineRequestValidator());
    }
}