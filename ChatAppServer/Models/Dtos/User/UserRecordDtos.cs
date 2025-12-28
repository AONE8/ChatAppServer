namespace ChatAppServer.Models.Dtos.User;

public record UpdLangDto(string Lang);
public record SearchUserBodyDto(string[] Exceptions);
public record UpdateAvatarDto(IFormFile Avatar);
public record ConfirmDeletingUserDto(string Password);
public record SearchUserResponse(IEnumerable<ContactDto> Users);
public record AddContactResponse(string Message, IEnumerable<ContactDto> Contacts);
public record struct UpdateAvatarResponse(string Message, string? AvatarUrl);