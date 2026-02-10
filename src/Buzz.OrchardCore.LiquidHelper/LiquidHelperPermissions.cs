using System.Collections.Generic;
using System.Threading.Tasks;
using OrchardCore;
using OrchardCore.Security.Permissions;

namespace Buzz.OrchardCore.LiquidHelper;

public sealed class LiquidHelperPermissions : IPermissionProvider
{
    public static readonly Permission ManageLiquidHelperSettings =
        new("ManageLiquidHelperSettings", "Manage Liquid Helper Settings");

    private readonly IEnumerable<Permission> _allPermissions =
    [
        ManageLiquidHelperSettings,
    ];

    public Task<IEnumerable<Permission>> GetPermissionsAsync()
        => Task.FromResult(_allPermissions);

    public IEnumerable<PermissionStereotype> GetDefaultStereotypes() =>
    [
        new PermissionStereotype
        {
            Name = OrchardCoreConstants.Roles.Administrator,
            Permissions = _allPermissions,
        },
    ];
}
