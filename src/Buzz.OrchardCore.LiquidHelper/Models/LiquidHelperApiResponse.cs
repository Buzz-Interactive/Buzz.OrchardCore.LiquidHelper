using System.Collections.Generic;

namespace Buzz.OrchardCore.LiquidHelper.Models;

public sealed class LiquidHelperApiResponse
{
    public IReadOnlyList<LiquidFilterInfo> Filters { get; set; } = [];

    public IReadOnlyList<LiquidTagInfo> Tags { get; set; } = [];

    public IReadOnlyList<ContentTypeFieldPath> ContentFields { get; set; } = [];
}
