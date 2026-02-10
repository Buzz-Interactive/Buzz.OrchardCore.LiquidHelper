using System.Collections.Generic;

namespace Buzz.OrchardCore.LiquidHelper.Models;

public sealed class LiquidHelperApiResponse
{
    public IReadOnlyList<LiquidFilterInfo> Filters { get; set; } = [];

    public IReadOnlyList<LiquidTagInfo> Tags { get; set; } = [];

    public IReadOnlyList<ContentTypeFieldPath> ContentFields { get; set; } = [];

    /// <summary>
    /// Items contributed by ILiquidHelperItemProvider implementations.
    /// </summary>
    public IReadOnlyList<LiquidHelperItem> ExtensionItems { get; set; } = [];

    /// <summary>
    /// Categories from extension providers, with hierarchy and ordering info.
    /// </summary>
    public IReadOnlyList<ExtensionCategory> ExtensionCategories { get; set; } = [];

    /// <summary>
    /// Visibility flags from site settings, so the frontend can hide disabled sections.
    /// </summary>
    public LiquidHelperVisibility Visibility { get; set; } = new();
}
