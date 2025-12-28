using ChatAppServer.Validators.Attributes;
using System.ComponentModel.DataAnnotations;

namespace ChatAppServer.Models.Dtos.User;

public class AddContactDto
{
    [Display(Name = "ContactId")]
    [ObjectId]
    public string ContactId { get; set; } = string.Empty;
}
