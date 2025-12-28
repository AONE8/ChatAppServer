using ChatAppServer.Models.Dtos;
using FluentValidation;

namespace ChatAppServer.Validators;

public class UpdateAliasDtoValidator : AbstractValidator<UpdateAliasDto>
{
    public UpdateAliasDtoValidator()
    {
        RuleFor(dto => dto.Alias).NotEmpty().WithMessage("Alias is required")
            .Matches(@"^[a-z][a-z0-9_]*$").WithMessage("Alias must start with a letter and contain only lowercase letters, numbers, and underscores")
            .MinimumLength(3).WithMessage("Alias must be at least 3 characters")
            .MaximumLength(20).WithMessage("Alias must be at most 20 characters");
    }
}