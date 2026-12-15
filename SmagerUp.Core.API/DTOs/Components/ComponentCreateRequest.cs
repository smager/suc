using System.ComponentModel.DataAnnotations;

namespace SmagerUp.Core.API.DTOs.Components;

public sealed class ComponentCreateRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string ComponentType { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Version { get; set; } = 1;

    [Range(typeof(decimal), "0", "999999999999")]
    public decimal Price { get; set; }

    [MinLength(1, ErrorMessage = "At least one resource is required.")]
    public List<ComponentResourceRequest> Resources { get; set; } = new();

    public List<ComponentIncludeRequest> Includes { get; set; } = new();
}

public sealed class ComponentResourceRequest
{
    public Guid? ResourceId { get; set; }

    public Guid? CopyFromResourceId { get; set; }

    [StringLength(30)]
    public string? UnshareConfirmationName { get; set; }

    [Required, StringLength(30, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(5, MinimumLength = 1)]
    public string Type { get; set; } = string.Empty;

    [Required(AllowEmptyStrings = true)]
    public string ResourceBody { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int ResourceVersion { get; set; } = 1;

    public bool IsShared { get; set; }
}

public sealed class ComponentIncludeRequest
{
    [Required]
    public string Kind { get; set; } = string.Empty;

    public string? Url { get; set; }

    public string? ResourceName { get; set; }

    public string? ExternalType { get; set; }
}
