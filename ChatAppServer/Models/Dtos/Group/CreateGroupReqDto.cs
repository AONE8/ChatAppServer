using ChatAppServer.Validators.Attributes;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using System.ComponentModel.DataAnnotations;

namespace ChatAppServer.Models.Dtos.Group
{
    public class CreateGroupReqDto
    {
        [BindProperty(Name = "groupName")]
        [Required(ErrorMessage = "Group Name is required")]
        [MinLength(3, ErrorMessage = "Username must be at least 3 characters")]
        [MaxLength(30, ErrorMessage = "Username must be at most 30 characters")]
        public required string GroupName { get; set; }

        [BindProperty(Name = "groupAlias")]
        [RegularExpression(@"^[a-z][a-z0-9_]*$", ErrorMessage = "Alias must start with a letter and contain only lowercase letters, numbers, and underscores")]
        [MinLength(3, ErrorMessage = "Alias must be at least 3 characters")]
        [MaxLength(20, ErrorMessage = "Alias must be at most 20 characters")]
        public string? GroupAlias { get; set; }

        [BindProperty(Name = "groupAvatar")]
        [Display(Name = "Avatar")]
        [Image]
        [MaxFileSize(5 * 1024 * 1024)]
        public IFormFile? GroupAvatar { get; set; }

        [BindProperty(Name = "groupDescription")]
        [MaxLength(255, ErrorMessage = "Description must be at most 255 characters")]
        public string? GroupDescription { get; set; }

        [BindProperty(Name = "users")]
        [Required(ErrorMessage = "Users is required")]
        [Display(Name = "Group Members")]
        [ObjectIdEnumerable]
        [MinLength(1, ErrorMessage = "Users must accept at least one user")]
        public required IEnumerable<string> Users { get; set; }
    }
}
