namespace Buzz.OrchardCore.LiquidHelper.Models;

public sealed class LiquidTagInfo
{
    /// <summary>Tag name, e.g. "for", "if", "assign", "cache", "shape".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Short description.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Usage syntax with block structure if applicable.</summary>
    public string Syntax { get; set; } = string.Empty;

    /// <summary>Example with sample values.</summary>
    public string Example { get; set; } = string.Empty;

    /// <summary>
    /// Category: "Control Flow", "Iteration", "Variable",
    /// "OrchardCore", "Other".
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>Source module.</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>Whether this is a block tag (has an end tag).</summary>
    public bool IsBlock { get; set; }
}
