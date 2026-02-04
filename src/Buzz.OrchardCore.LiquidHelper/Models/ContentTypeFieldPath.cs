namespace Buzz.OrchardCore.LiquidHelper.Models;

public sealed class ContentTypeFieldPath
{
    /// <summary>Content type technical name, e.g. "BlogPost".</summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>Content type display name, e.g. "Blog Post".</summary>
    public string ContentTypeDisplayName { get; set; } = string.Empty;

    /// <summary>Part technical name, e.g. "BlogPost" (named part) or "TitlePart".</summary>
    public string PartName { get; set; } = string.Empty;

    /// <summary>Part display name.</summary>
    public string PartDisplayName { get; set; } = string.Empty;

    /// <summary>Field technical name, e.g. "Subtitle".</summary>
    public string FieldName { get; set; } = string.Empty;

    /// <summary>Field display name.</summary>
    public string FieldDisplayName { get; set; } = string.Empty;

    /// <summary>Field type, e.g. "TextField", "HtmlField", "NumericField".</summary>
    public string FieldType { get; set; } = string.Empty;

    /// <summary>The property to access on the field, e.g. "Text", "Html", "Value".</summary>
    public string PropertyName { get; set; } = string.Empty;

    /// <summary>
    /// Full Liquid path for Template context.
    /// e.g. "Model.ContentItem.Content.BlogPost.Subtitle.Text"
    /// </summary>
    public string TemplatePath { get; set; } = string.Empty;

    /// <summary>
    /// Full Liquid path for Workflow context.
    /// e.g. "ContentItem.Content.BlogPost.Subtitle.Text"
    /// </summary>
    public string WorkflowPath { get; set; } = string.Empty;
}
