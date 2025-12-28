using ChatAppServer.Models.Dtos;
using FluentValidation;
using MongoDB.Bson;

namespace ChatAppServer.Validators;

public class UpdateMessageValidator : AbstractValidator<UpdateMessageDto>
{
    public UpdateMessageValidator()
    {
        RuleFor(dto => dto.MessageId).NotEmpty().WithMessage("Meesage ID is required").Custom((cid, context) =>
        {
            if (!ObjectId.TryParse(cid, out _))
                context.AddFailure("Message ID must be valid Id type");
        });

        RuleFor(dto => dto.Content).NotEmpty().WithMessage("Message content is required");
    }
}
