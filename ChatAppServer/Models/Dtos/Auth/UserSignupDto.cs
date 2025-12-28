using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using ChatAppServer.Validators.Attributes;

namespace ChatAppServer.Models.Dtos.Auth;

public class UserSignupDto
{
    [BindProperty(Name = "username")]
    [Required(ErrorMessage = "Username is  required")]
    [MinLength(3, ErrorMessage = "Username must be at least 3 characters")]
    [MaxLength(30, ErrorMessage = "Username must be at most 30 characters")]
    public required string UserName { get; set; } = null!;

    [BindProperty(Name = "email")]
    [Required(ErrorMessage = "E-mail is required")]
    [EmailAddress(ErrorMessage = "Invalid e-mail")]
    public required string Email { get; set; } = null!;

    [BindProperty(Name = "password")]
    [Required(ErrorMessage = "Password is required")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters")]
    [MaxLength(30, ErrorMessage = "Password must be at most 30 characters")]
    public required string Password { get; set; } = null!;

    [BindProperty(Name = "passwordConfirmation")]
    [Required(ErrorMessage = "Password Confirmation is required")]
    [Compare(nameof(Password), ErrorMessage = "Password do not match")]
    public required string PasswordConfirmation { get; set; } = null!;
    public required string Language { get; set; } = LanguageType.EN;

    [BindProperty(Name = "alias")]
    [RegularExpression(@"^[a-z][a-z0-9_]*$", ErrorMessage = "Alias must start with a letter and contain only lowercase letters, numbers, and underscores")]
    [MinLength(3, ErrorMessage = "Alias must be at least 3 characters")]
    [MaxLength(20, ErrorMessage = "Alias must be at most 20 characters")]
    public string? Alias { get; set; }

    [BindProperty(Name = "phoneNmber")]
    [Phone(ErrorMessage = "Invalid phone number")]
    public string? PhoneNumber { get; set; }

    [BindProperty(Name = "avatar")]
    [Display(Name = "Avatar")]
    [Image]
    [MaxFileSize(5 * 1024 * 1024)]
    public IFormFile? Avatar { get; set; }

    [BindProperty(Name = "description")]
    [MaxLength(255, ErrorMessage = "Description must be at most 255 characters")]
    public string? Description { get; set; }
}
