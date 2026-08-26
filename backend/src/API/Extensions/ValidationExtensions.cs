using System.Reflection;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SmartTaskManagement.Application.Common;

namespace SmartTaskManagement.API.Extensions;

/// <summary>
/// Runs FluentValidation validators (if one is registered for the action's body
/// parameter type) before the action executes, and short-circuits with a 400 +
/// consistent ApiResponse envelope on failure.
/// </summary>
public class ValidationFilter : IAsyncActionFilter
{
    private readonly IServiceProvider _serviceProvider;

    public ValidationFilter(IServiceProvider serviceProvider) => _serviceProvider = serviceProvider;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null) continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (_serviceProvider.GetService(validatorType) is IValidator validator)
            {
                var validationContext = new ValidationContext<object>(argument);
                var result = await validator.ValidateAsync(validationContext);
                if (!result.IsValid)
                {
                    var errors = result.Errors.Select(e => e.ErrorMessage).ToList();
                    context.Result = new BadRequestObjectResult(ApiResponse<object>.Fail("Validation failed", errors));
                    return;
                }
            }
        }

        await next();
    }
}

public static class ValidationServiceExtensions
{
    public static IServiceCollection AddAppValidation(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(Assembly.Load("SmartTaskManagement.Application"));
        services.AddScoped<ValidationFilter>();
        return services;
    }
}
