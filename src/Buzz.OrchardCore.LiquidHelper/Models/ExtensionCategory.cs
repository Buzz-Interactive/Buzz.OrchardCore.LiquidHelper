namespace Buzz.OrchardCore.LiquidHelper.Models;

/// <summary>
/// Represents a category contributed by an extension provider.
/// </summary>
public sealed class ExtensionCategory
{
    /// <summary>
    /// Category name (e.g., "Forms", "Widgets").
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Parent category name, or null for top-level categories.
    /// </summary>
    public string ParentCategory { get; set; }

    /// <summary>
    /// Sort order within the parent category.
    /// </summary>
    public int Order { get; set; }

    /// <summary>
    /// Number of items in this category.
    /// </summary>
    public int ItemCount { get; set; }
}
