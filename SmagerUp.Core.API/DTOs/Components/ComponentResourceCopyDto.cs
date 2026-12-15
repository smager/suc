namespace SmagerUp.Core.API.DTOs.Components;

public sealed class ComponentResourceCopyDto
{
    public Guid ResourceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int ResourceVersion { get; set; }
    public string ResourceBody { get; set; } = string.Empty;
}
