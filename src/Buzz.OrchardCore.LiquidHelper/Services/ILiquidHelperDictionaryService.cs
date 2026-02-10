using System.Collections.Generic;
using System.Threading.Tasks;
using Buzz.OrchardCore.LiquidHelper.Models;

namespace Buzz.OrchardCore.LiquidHelper.Services;

public interface ILiquidHelperDictionaryService
{
    /// <summary>
    /// Gets the dictionary of Liquid helpers, optionally filtered by scope.
    /// </summary>
    /// <param name="scope">The current controller name for scope filtering. Null or empty returns all items.</param>
    Task<LiquidHelperApiResponse> GetDictionaryAsync(string scope = null);

    /// <summary>
    /// Gets a map of field type names to their accessible property names.
    /// </summary>
    Dictionary<string, string[]> GetFieldPropertyMap();

    /// <summary>
    /// Gets a map of part type names to their accessible property names.
    /// </summary>
    Dictionary<string, string[]> GetPartPropertyMap();
}
