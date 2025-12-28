using ChatAppServer.Models.Dtos;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.SignalR;
using System.Reflection;

namespace ChatAppServer.HubFilters;

public class ValidationHubFilter : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext, 
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        Type? dtoType = GetDtoTypeForMethod(invocationContext.HubMethod.Name);

        if (dtoType != null)
        {
            object dtoInstance = MapArgumentsToDto(invocationContext.HubMethod, invocationContext.HubMethodArguments, dtoType);

            Type validatorType = typeof(IValidator<>).MakeGenericType(dtoType);
            if (invocationContext.ServiceProvider.GetService(validatorType) is IValidator validator)
            {
                ValidationResult validationResult = await validator.ValidateAsync(new ValidationContext<object>(dtoInstance));

                if (!validationResult.IsValid)
                {
                    string errors = string.Join("; ", validationResult.Errors.Select(e => $"[{e.PropertyName}] {e.ErrorMessage}"));
                    throw new HubException($"Validation Failed: {errors}");
                }
            }
        }

        return await next(invocationContext);
    }

    private object MapArgumentsToDto(MethodInfo methodInfo, IReadOnlyList<object?> arguments, Type dtoType)
    {
        var dtoInstance = Activator.CreateInstance(dtoType)!;
        var parameters = methodInfo.GetParameters();

        for (int i = 0; i < parameters.Length; i++)
        {
            var property = dtoType.GetProperty(parameters[i].Name!, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);
            if (property != null)
            {
                property.SetValue(dtoInstance, arguments[i]);
            }
        }
        return dtoInstance;
    }

    private Type? GetDtoTypeForMethod(string methodName)
    {
        return methodName switch
        {
            "SendMessage" => typeof(SendMessageDto),
            "UpdateMessage" => typeof(UpdateMessageDto),
            "DeleteMessage" => typeof(DeleteMessageDto),
            "UpdateUserName" => typeof(UpdateUserNameDto),
            "UpdateAlias" => typeof(UpdateAliasDto),
            "UpdateEmail" => typeof(UpdateEmailDto),
            "UpdatePhoneNumber" => typeof(UpdatePhoneNumberDto),
            _ => null,
        };
    }
}
