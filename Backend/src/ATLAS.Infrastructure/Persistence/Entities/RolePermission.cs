namespace ATLAS.Infrastructure.Persistence.Entities;

public sealed class RolePermission
{
    public long RoleId { get; set; }
    public string PermissionCode { get; set; } = string.Empty;
}
