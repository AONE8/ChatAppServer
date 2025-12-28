using ChatAppServer.Validators.Attributes;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace ChatAppServer.Models.Dtos.Group;

public class UpdateGroupDto
{
    [FromForm(Name = "groupName")]
    [Required(ErrorMessage = "Group name is required")]
    [MinLength(3, ErrorMessage = "Group name must be at least 3 characters")]
    [MaxLength(30, ErrorMessage = "Group name must be at most 30 characters")]
    public required string Name { get; set; } = null!;

    [FromForm(Name = "groupAlias")]
    [RegularExpression(@"^[a-z][a-z0-9_]*$", ErrorMessage = "Group alias must start with a letter and contain only lowercase letters, numbers, and underscores")]
    [MinLength(3, ErrorMessage = "Group alias must be at least 3 characters")]
    [MaxLength(20, ErrorMessage = "Group alias must be at most 30 characters")]
    public string? Alias { get; set; }

    [FromForm(Name = "groupDescription")]
    [MaxLength(255, ErrorMessage = "Group description must be at most 255 characters")]
    public string? Description { get; set; }

    [FromForm(Name = "groupAvatar")]
    [Display(Name = "Group Avatar")]
    [Image]
    [MaxFileSize(5 * 1024 * 1024)]
    public IFormFile? Avatar { get; set; }
}
