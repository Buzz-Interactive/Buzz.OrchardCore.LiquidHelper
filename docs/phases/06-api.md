# Phase 6: Admin API Endpoint

## Goal
Create an admin-only controller that serves the dictionary data as JSON. The Vue app (Phase 7) calls this endpoint to populate its UI.

## Checklist
- [ ] Create `Controllers/LiquidHelperAdminController.cs`
- [ ] Endpoint returns JSON from `ILiquidHelperDictionaryService`
- [ ] Endpoint requires admin authentication
- [ ] Anti-forgery token handled correctly for GET requests

## Depends On
- Phase 5 (Dictionary Service)

## Files to Create

### 1. `Controllers/LiquidHelperAdminController.cs`

```csharp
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
    public async Task<IActionResult> Dictionary()
    {
        if (!await _authorizationService.AuthorizeAsync(
                User, OrchardCore.Admin.AdminPermissions.AccessAdminPanel))
        {
            return Forbid();
        }

        var data = await _dictionaryService.GetDictionaryAsync();
        return Json(data);
    }
}
```

**Key points**:

1. **`[Admin]` attribute** — OC's admin route attribute. This:
   - Puts the controller under the admin URL prefix (usually `/Admin/`)
   - Applies the admin theme
   - The route template `"LiquidHelper/{action}"` produces `/Admin/LiquidHelper/Dictionary`

2. **Authorization** — checks `AccessAdminPanel` permission. Only authenticated admin users can call this endpoint.

3. **GET request** — anti-forgery tokens are not validated on GET requests by default in OC, so no special handling needed.

4. **JSON response** — `Json(data)` uses the default `System.Text.Json` serializer. Property names will be camelCase by default in ASP.NET Core.

## Endpoint Details

| Property | Value |
|---|---|
| URL | `/Admin/LiquidHelper/Dictionary` |
| Method | `GET` |
| Auth | Admin users only |
| Response | `application/json` |
| Response body | `LiquidHelperApiResponse` |

## Response Shape

```json
{
  "filters": [
    {
      "name": "slugify",
      "description": "Converts a string to a URL-safe slug.",
      "syntax": "{{ value | slugify }}",
      "example": "{{ \"Hello World\" | slugify }} → hello-world",
      "category": "String",
      "source": "Fluid"
    }
  ],
  "tags": [
    {
      "name": "assign",
      "description": "Assigns a value to a variable.",
      "syntax": "{% assign variable = value %}",
      "example": "{% assign title = \"Hello\" %}",
      "category": "Variable",
      "source": "Fluid",
      "isBlock": false
    }
  ],
  "contentFields": [
    {
      "contentType": "BlogPost",
      "contentTypeDisplayName": "Blog Post",
      "partName": "BlogPost",
      "partDisplayName": "Blog Post",
      "fieldName": "Subtitle",
      "fieldDisplayName": "Subtitle",
      "fieldType": "TextField",
      "propertyName": "Text",
      "templatePath": "Model.ContentItem.Content.BlogPost.Subtitle.Text",
      "workflowPath": "ContentItem.Content.BlogPost.Subtitle.Text"
    }
  ]
}
```

## Fetching from JavaScript

The Vue app (Phase 7) will call this endpoint:

```javascript
const response = await fetch('/Admin/LiquidHelper/Dictionary', {
    headers: {
        'RequestVerificationToken': document.querySelector(
            'input[name="__RequestVerificationToken"]')?.value || ''
    }
});
const data = await response.json();
```

**Note**: Even though GET requests don't typically need anti-forgery tokens, some OC configurations may require them. Including the token defensively is good practice.

## Alternative: Hardcoded Admin Prefix

If the admin prefix is customized (not `/Admin/`), use OC's URL generation:

```javascript
// The admin prefix is available in the page
const adminPath = document.querySelector('body').dataset.adminPath || '/Admin';
const response = await fetch(`${adminPath}/LiquidHelper/Dictionary`);
```

Or pass the URL from Razor into the JS via a data attribute on the modal:

```html
<!-- In LiquidHelperNavbar.cshtml -->
<div id="liquid-helper-app"
     data-dictionary-url="@Url.Action("Dictionary", "LiquidHelperAdmin",
         new { area = "Buzz.OrchardCore.LiquidHelper" })">
</div>
```

This is the most robust approach — use it.

## Verification

1. Build and enable the module
2. Log in as admin
3. Navigate to `/Admin/LiquidHelper/Dictionary` in the browser
4. Confirm: JSON response with filters, tags, and content fields
5. Log out, try the same URL — should get a 403 or redirect to login

## Dependencies on Other Phases
- **Blocks**: Phase 7 (Vue app fetches this endpoint)
