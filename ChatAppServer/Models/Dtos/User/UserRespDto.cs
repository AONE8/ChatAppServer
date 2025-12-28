using System.Runtime;
using System.Text.Json.Serialization;

namespace ChatAppServer.Models.Dtos.User;

public class UserRespDto
{
  public required Profile Profile { get; set; }
  public required UiSettings UiSettings { get; set; }
}

public record Profile(string Name, 
                      string? Alias,
                      string? AvatarUrl, 
                      string Email, 
                      string Language,
                      string? PhoneNumber, 
                      string? Description, 
                      bool? IsOnline,
                      IEnumerable<ContactDto> Contacts);

public record UiSettings(bool IsShownActivityStatus, 
                         bool IsShownPhoneNumber, 
                         bool IsShownEmail, 
                         bool IsShownAvatar, 
                         bool IsShownOriginalText, 
                         bool IsTranslatedDocs,
                         bool IsDarkMode);



