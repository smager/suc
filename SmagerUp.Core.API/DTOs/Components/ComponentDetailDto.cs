namespace SmagerUp.Core.API.DTOs.Components;

public sealed class ComponentDetailDto
{
    public Guid ComponentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ComponentType { get; set; } = string.Empty;
    public int Version { get; set; }
    public decimal Price { get; set; }
    public List<ComponentResourceRequest> Resources { get; set; } = new();
    public List<ComponentIncludeRequest> Includes { get; set; } = new();
}
