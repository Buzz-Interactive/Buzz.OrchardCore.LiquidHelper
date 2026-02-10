using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Buzz.OrchardCore.LiquidHelper.Models;

namespace Buzz.OrchardCore.LiquidHelper.Services;

/// <summary>
/// Interface for modules to provide custom items to the Liquid Helper modal.
/// Implement this interface to add your own categories and items.
/// </summary>
public interface ILiquidHelperItemProvider
{
    /// <summary>
    /// Category name shown in the sidebar (e.g., "Forms", "Widgets").
    /// </summary>
    string Category { get; }

    /// <summary>
    /// Parent category for nesting (e.g., "Content" to nest under Content tab).
    /// Return null for top-level categories.
    /// </summary>
    string ParentCategory { get; }

    /// <summary>
    /// Order within the parent category. Lower values appear first.
    /// </summary>
    int Order { get; }

    /// <summary>
    /// Controller name prefixes where items should appear (e.g., "Workflow", "WorkflowType").
    /// Empty or null means items appear everywhere (global).
    /// </summary>
    IReadOnlyList<string> Scopes => Array.Empty<string>();

    /// <summary>
    /// Gather items to display in the Liquid Helper.
    /// </summary>
    Task<IReadOnlyList<LiquidHelperItem>> GetItemsAsync();
}
