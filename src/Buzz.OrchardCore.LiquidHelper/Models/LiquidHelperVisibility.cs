namespace Buzz.OrchardCore.LiquidHelper.Models;

public sealed class LiquidHelperVisibility
{
    public bool ShowFilters { get; set; } = true;
    public bool ShowTags { get; set; } = true;
    public bool ShowContentFields { get; set; } = true;
    public bool ShowExtensions { get; set; } = true;
    public bool ShowUndocumented { get; set; } = true;
}
