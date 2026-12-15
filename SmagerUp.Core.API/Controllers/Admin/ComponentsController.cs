using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmagerUp.Core.API.Controllers;
using SmagerUp.Core.API.Data.Components;
using SmagerUp.Core.API.DTOs.Components;

namespace SmagerUp.Core.API.Controllers.Core;

[ApiController]
[Route("admin/components")]
[Authorize(Roles = "SUC")]
public sealed class ComponentsController : SucController
{
    private readonly ComponentRepository _components;

    public ComponentsController(ComponentRepository components)
    {
        _components = components;
    }

    [HttpGet]
    public async Task<IActionResult> List()
        => this.Success(await _components.ListCoreAsync());

    [HttpGet("resources")]
    public async Task<IActionResult> ListResources()
        => this.Success(await _components.ListCoreResourcesAsync());

    [HttpGet("resources/{resourceId:guid}")]
    public async Task<IActionResult> GetSharedResourceForCopy(Guid resourceId)
    {
        var resource = await _components.GetCoreSharedResourceForCopyAsync(resourceId);
        return resource is null
            ? NotFound(new { ok = false, msg = "Shared resource not found." })
            : this.Success(resource);
    }

    [HttpGet("{componentId:guid}")]
    public async Task<IActionResult> Get(Guid componentId)
    {
        var component = await _components.GetCoreAsync(componentId);
        return component is null ? NotFound(new { ok = false, msg = "Component not found." }) : this.Success(component);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ComponentCreateRequest request)
    {
        try
        {
            var component = await _components.CreateCoreAsync(UserId, request);
            return this.Success(component, "Component created.");
        }
        catch (ComponentConflictException ex)
        {
            return Conflict(new { ok = false, msg = ex.Message });
        }
        catch (ComponentRequestException ex)
        {
            return BadRequest(new { ok = false, msg = ex.Message });
        }
    }

    [HttpPut("{componentId:guid}")]
    public async Task<IActionResult> Update(Guid componentId, [FromBody] ComponentCreateRequest request)
    {
        try
        {
            var component = await _components.UpdateCoreAsync(componentId, UserId, request);
            return component is null
                ? NotFound(new { ok = false, msg = "Component not found." })
                : this.Success(component, "Component updated.");
        }
        catch (ComponentConflictException ex)
        {
            return Conflict(new { ok = false, msg = ex.Message });
        }
        catch (ComponentRequestException ex)
        {
            return BadRequest(new { ok = false, msg = ex.Message });
        }
    }

    [HttpDelete("{componentId:guid}")]
    public async Task<IActionResult> Delete(Guid componentId, [FromBody] ComponentDeleteRequest request)
    {
        try
        {
            var deleted = await _components.DeleteCoreAsync(componentId, UserId, request.Name);
            return deleted
                ? this.Success(new { componentId }, "Component deleted.")
                : NotFound(new { ok = false, msg = "Component not found." });
        }
        catch (ComponentRequestException ex)
        {
            return BadRequest(new { ok = false, msg = ex.Message });
        }
    }
}
