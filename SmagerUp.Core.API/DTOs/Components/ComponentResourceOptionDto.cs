namespace SmagerUp.Core.API.DTOs.Components;

public sealed class ComponentResourceOptionDto
{
    public Guid ResourceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int ResourceVersion { get; set; }
    public int ComponentCount { get; set; }
    public bool IsShared { get; set; }
    public bool CanUnshare { get; set; }
}
