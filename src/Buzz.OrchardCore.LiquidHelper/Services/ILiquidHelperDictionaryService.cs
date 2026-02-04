using System.Threading.Tasks;
using Buzz.OrchardCore.LiquidHelper.Models;

namespace Buzz.OrchardCore.LiquidHelper.Services;

public interface ILiquidHelperDictionaryService
{
    Task<LiquidHelperApiResponse> GetDictionaryAsync();
}
