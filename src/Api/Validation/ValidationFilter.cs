using FluentValidation;

namespace Api.Validation;

public sealed class ValidationFilter<TRequest> : IEndpointFilter where TRequest : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var model = context.Arguments.OfType<TRequest>().FirstOrDefault();
        if (model is null)
        {
            return TypedResults.Problem(
                title: "Тіло запиту відсутнє або має некоректний формат.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var validator = context.HttpContext.RequestServices.GetRequiredService<IValidator<TRequest>>();
        var validation = await validator.ValidateAsync(model, context.HttpContext.RequestAborted);
        if (!validation.IsValid)
            return TypedResults.ValidationProblem(validation.ToDictionary());

        return await next(context);
    }
}