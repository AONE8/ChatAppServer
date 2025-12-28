using System.ComponentModel.DataAnnotations;
using ChatAppServer.Validators.Attributes;

namespace ChatAppServer.Models.Dtos.Chat;

public class CreateChatReqDto
{
    [Display(Name = "ReceiverId")]
    [ObjectId]
    public string ReceiverId { get; set; } = null!;
}
