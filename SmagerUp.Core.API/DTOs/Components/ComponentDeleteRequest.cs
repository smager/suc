using System.ComponentModel.DataAnnotations;

namespace SmagerUp.Core.API.DTOs.Components;

public sealed class ComponentDeleteRequest
{
    [Required]
    public string Name { get; set; } = string.Empty;
}
