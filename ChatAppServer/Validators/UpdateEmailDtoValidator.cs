using ChatAppServer.Models.Dtos;
using FluentValidation;

namespace ChatAppServer.Validators;

public class UpdateEmailDtoValidator : AbstractValidator<UpdateEmailDto>
{
    public UpdateEmailDtoValidator()
    {
        RuleFor(dto => dto.Email)
            .NotEmpty().WithMessage("E-mail is required")
            .EmailAddress().WithMessage("Invalid e-mail");
    }
}
