using ChatAppServer.Models.Dtos;
using FluentValidation;

namespace ChatAppServer.Validators;

public class UpdatePhoneNumberDtoValidator : AbstractValidator<UpdatePhoneNumberDto>
{
    public UpdatePhoneNumberDtoValidator()
    {
        RuleFor(dto => dto.PhoneNumber)
            .NotEmpty().WithMessage("Phone Number is required")
            .Matches(@"^\+?[\d\s\-\(\)]+$").WithMessage("Invalid phone number");
    }
}
