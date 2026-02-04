namespace Buzz.OrchardCore.LiquidHelper.Models;

/// <summary>
/// Stored as part of the content type definition on each field.
/// Retrieved via field.GetSettings&lt;LiquidHelperFieldSettings&gt;().
/// </summary>
public sealed class LiquidHelperFieldSettings
{
    /// <summary>
    /// When true, this field will appear in the Liquid Helper dictionary.
    /// Defaults to false so fields must be explicitly opted in.
    /// </summary>
    public bool IncludeInHelper { get; set; }
}
