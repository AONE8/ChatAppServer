using ChatAppServer.Models.Dtos;
using FluentValidation;
using MongoDB.Bson;

namespace ChatAppServer.Validators;

public class SendMessageDtoValidator : AbstractValidator<SendMessageDto>
{
    public SendMessageDtoValidator()
    {
        RuleFor(dto => dto.ChatId).NotEmpty().WithMessage("Chat ID is required").Custom((cid, context) =>
        {
            if (!ObjectId.TryParse(cid, out _))
                context.AddFailure("Chat ID must be valid Id type");
        });

        RuleFor(dto => dto.Content).NotEmpty().WithMessage("Message content is required");
    }
}