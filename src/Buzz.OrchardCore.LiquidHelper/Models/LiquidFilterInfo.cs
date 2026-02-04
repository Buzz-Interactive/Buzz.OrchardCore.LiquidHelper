namespace Buzz.OrchardCore.LiquidHelper.Models;

public sealed class LiquidFilterInfo
{
    /// <summary>Filter name, e.g. "slugify", "date", "json".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Short description of what the filter does.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Usage syntax, e.g. "{{ value | slugify }}".</summary>
    public string Syntax { get; set; } = string.Empty;

    /// <summary>Example with sample values.</summary>
    public string Example { get; set; } = string.Empty;

    /// <summary>
    /// Category for grouping: "String", "Array", "Math", "Date",
    /// "Content", "Shape", "Url", "Other".
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Source module, e.g. "Fluid", "OrchardCore.Liquid",
    /// "OrchardCore.Contents".
    /// </summary>
    public string Source { get; set; } = string.Empty;
}
