using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;

namespace SAMS.Application.Services;

public sealed class RoleService : IRoleService
{
    private readonly IRoleRepository _roleRepository;

    public RoleService(IRoleRepository roleRepository)
    {
        _roleRepository = roleRepository;
    }

    public async Task<IReadOnlyCollection<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        var roles = await _roleRepository.GetAllAsync(cancellationToken);
        return roles
            .Select(r => new RoleDto
            {
                RoleId = r.RoleId,
                RoleName = r.RoleName
            })
            .ToArray();
    }
}
