namespace ChatAppServer.Models.Dtos.Group;

public record struct GetGroupResponse(
    string Name,
    string? Description,
    string? Alias,
    string? AvatarUrl,
    IEnumerable<UserGroupItemDto> Members,
    string ChatId);

public record struct CreateGroupResponse(string Messsage, string GroupId);
