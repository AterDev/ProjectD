using SystemMod.Managers;
using SystemMod.Models;

namespace SystemMod.Controllers;

[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Authorize(Policy = WebConst.AdminUser)]
[Route("api/systemrole")]
public class SystemRoleController(
    Localizer localizer,
    SystemRoleManager manager,
    IUserContext user,
    ILogger<SystemRoleController> logger
) : RestControllerBase<SystemRoleManager>(localizer, manager, user, logger)
{
    [HttpGet]
    public async Task<ActionResult<PageList<SystemRoleDto>>> List(
        [FromQuery] SystemRoleFilter filter,
        CancellationToken cancellationToken
    )
    {
        return await _manager.ListAsync(filter, cancellationToken);
    }

    [HttpPost]
    public async Task<ActionResult<SystemRoleDto>> Create(
        SystemRoleCreateDto dto,
        CancellationToken cancellationToken
    )
    {
        var role = await _manager.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(List), new { id = role.Id }, role);
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        SystemRoleUpdateDto dto,
        CancellationToken cancellationToken
    )
    {
        await _manager.UpdateAsync(id, dto, cancellationToken);
        return NoContent();
    }
}
