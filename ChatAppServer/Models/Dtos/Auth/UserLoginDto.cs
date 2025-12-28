using System.ComponentModel.DataAnnotations;

namespace ChatAppServer.Models.Dtos.Auth;

public class UserLoginDto
{
    [Required(ErrorMessage = "E-mail is required")]
    [EmailAddress(ErrorMessage = "Invalid e-mail")]
    public required string Email { get; set; } = null!;

    [Required(ErrorMessage = "Password is required")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters")]
    [MaxLength(30, ErrorMessage = "Password must be at most 30 characters")]
    public required string Password { get; set; } = null!;
   
}
