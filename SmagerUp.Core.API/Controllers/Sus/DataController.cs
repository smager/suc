using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmagerUp.Core.API.Data;
using SmagerUp.Core.API.DTOs;

namespace SmagerUp.Core.API.Controllers.Sus;

[ApiController]
[Route("sus/data")]
[Authorize(Roles = "SUS")]
public class DataController : SucController
{
    private readonly ISusDataRepository _data;

    public DataController(ISusDataRepository data){
        _data = data;
    }

    [HttpPost("execute")]
    public async Task<IActionResult> Execute([FromBody] DataRequest request) {
        return Ok(await _data.ExecuteAsync(ApiKey, UserId, request));
    }

} 
