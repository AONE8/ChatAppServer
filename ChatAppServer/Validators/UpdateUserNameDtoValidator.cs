using ChatAppServer.Models.Dtos;
using FluentValidation;

namespace ChatAppServer.Validators;

public class UpdateUserNameDtoValidator : AbstractValidator<UpdateUserNameDto>
{
    public UpdateUserNameDtoValidator()
    {
        RuleFor(dto => dto.Username)
             .NotEmpty().WithMessage("Username is required")
             .MinimumLength(3).WithMessage("Username must be at least 3 characters")
             .MaximumLength(20).WithMessage("Username must be at most 30 characters");
    }
}
