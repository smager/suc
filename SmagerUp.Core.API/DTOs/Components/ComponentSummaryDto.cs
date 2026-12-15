namespace SmagerUp.Core.API.DTOs.Components;

public sealed class ComponentSummaryDto
{
    public Guid ComponentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ComponentType { get; set; } = string.Empty;
    public int Version { get; set; }
    public int ResourceCount { get; set; }
    public int IncludeCount { get; set; }
    public DateTime CreatedAt { get; set; }
}
