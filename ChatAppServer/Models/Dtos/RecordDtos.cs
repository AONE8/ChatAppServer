using System.ComponentModel.DataAnnotations;

using ChatAppServer.Validators.Attributes;

namespace ChatAppServer.Models.Dtos;

public record AddRemoveUsersToGroupDto(
    [Required(ErrorMessage = "Users list is required")]
    [Display(Name = "Users list")]
    [ObjectIdEnumerable]
        string[] UserIdList,
    [Required(ErrorMessage = "GroupId is required")]
    [Display(Name = "Group's Id")]
    [ObjectId]
        string GroupId);
public record AddToAdminListDto(
    [Required(ErrorMessage = "User is required")]
    [Display(Name = "User")]
    [ObjectId]
        string User,
    [Required(ErrorMessage = "GroupId is required")]
    [Display(Name = "Group's Id")]
    [ObjectId]
        string GroupId);
public record RemoveFromAdminListDto(
    [Required(ErrorMessage = "User list is required")]
    [Display(Name = "User list")]
    [ObjectIdEnumerable]
        string[] Admins,
    [Required(ErrorMessage = "GroupId is required")]
    [Display(Name = "Group's Id")]
    [ObjectId]
        string GroupId);
public record SearchUserDto(
    [MinLength(3, ErrorMessage = "Username must be at least 3 characters")]
    [MaxLength(30, ErrorMessage = "Username must be at most 30 characters")]
        string? Username,
    [RegularExpression(@"^[a-z][a-z0-9_]*$", ErrorMessage = "Alias must start with a letter and contain only lowercase letters, numbers, and underscores")]
    [MinLength(3, ErrorMessage = "Alias must be at least 3 characters")]
    [MaxLength(20, ErrorMessage = "Alias must be at most 20 characters")]
    string? Alias);

public class SendMessageDto
{
    public SendMessageDto() { }
    public string ChatId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
public class UpdateMessageDto
{
    public UpdateMessageDto() { }
    public string MessageId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
public class DeleteMessageDto
{
    public DeleteMessageDto() { }
    public string MessageId { get; set; } = string.Empty;
}
public class UpdateUserNameDto
{
    public UpdateUserNameDto() { }
    public string Username { get; set; } = string.Empty;
}
public class UpdateAliasDto
{
    public UpdateAliasDto() { }
    public string Alias { get; set; } = string.Empty;
}
public class UpdateEmailDto
{
    public UpdateEmailDto() { }
    public string Email { get; set; } = string.Empty;
}
public class UpdatePhoneNumberDto
{
    public UpdatePhoneNumberDto() { }
    public string PhoneNumber { get; set; } = string.Empty;
}