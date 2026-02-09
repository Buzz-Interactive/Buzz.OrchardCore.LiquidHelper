using System.Collections.Generic;

namespace Buzz.OrchardCore.LiquidHelper.Models;

/// <summary>
/// Represents a single item in the Liquid Helper modal, contributed by an ILiquidHelperItemProvider.
/// </summary>
public sealed class LiquidHelperItem
{
    /// <summary>
    /// Technical name/identifier for the item.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Human-readable display name.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Description of what this item does or represents.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The Liquid syntax to use this item (e.g., "{{ Request.Form[\"FieldName\"] }}").
    /// </summary>
    public string Syntax { get; set; } = string.Empty;

    /// <summary>
    /// Top-level category (e.g., "Forms", "Widgets").
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Optional subcategory for grouping within the category (e.g., form name "Contact Form").
    /// </summary>
    public string Subcategory { get; set; } = string.Empty;

    /// <summary>
    /// Optional badge text (e.g., "Text", "Required", "Email").
    /// </summary>
    public string Badge { get; set; } = string.Empty;

    /// <summary>
    /// CSS class for badge styling (e.g., "bg-info", "bg-warning").
    /// </summary>
    public string BadgeClass { get; set; } = string.Empty;

    /// <summary>
    /// Extensible properties for provider-specific data.
    /// </summary>
    public IDictionary<string, string> Metadata { get; set; } = new Dictionary<string, string>();
}
