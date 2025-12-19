namespace Flaggy.Models;

public class FeatureFlag
{
    public required string Key { get; set; }
    public bool IsEnabled { get; set; }
    public string? Value { get; set; }
    public string? Description { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
