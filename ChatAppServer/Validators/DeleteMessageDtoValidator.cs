using ChatAppServer.Models.Dtos;
using FluentValidation;
using MongoDB.Bson;

namespace ChatAppServer.Validators;

public class DeleteMessageDtoValidator : AbstractValidator<DeleteMessageDto>
{
    public DeleteMessageDtoValidator()
    {
        RuleFor(dto => dto.MessageId).NotEmpty().WithMessage("Message ID is required").Custom((mid, context) =>
        {
            if (!ObjectId.TryParse(mid, out _))
            {
                context.AddFailure("Message Id must be a valid identity string");
            }
        });
    }
}
