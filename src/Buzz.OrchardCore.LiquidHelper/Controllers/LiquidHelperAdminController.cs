using System.Threading.Tasks;
using Buzz.OrchardCore.LiquidHelper.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrchardCore.Admin;

namespace Buzz.OrchardCore.LiquidHelper.Controllers;

[Admin("LiquidHelper/{action}", "LiquidHelper.{action}")]
public sealed class LiquidHelperAdminController : Controller
{
    private readonly ILiquidHelperDictionaryService _dictionaryService;
    private readonly IAuthorizationService _authorizationService;

    public LiquidHelperAdminController(
        ILiquidHelperDictionaryService dictionaryService,
        IAuthorizationService authorizationService)
    {
        _dictionaryService = dictionaryService;
        _authorizationService = authorizationService;
    }

    [HttpGet]
    public async Task<IActionResult> Dictionary([FromQuery] string scope = null)
    {
        if (!await _authorizationService.AuthorizeAsync(
                User, AdminPermissions.AccessAdminPanel))
        {
            return Forbid();
        }

        var data = await _dictionaryService.GetDictionaryAsync(scope);
        return Json(data);
    }
}
