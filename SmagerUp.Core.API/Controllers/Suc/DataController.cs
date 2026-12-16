using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmagerUp.Core.API.Data;
using SmagerUp.Core.API.DTOs;

namespace SmagerUp.Core.API.Controllers.Suc;

[ApiController]
[Route("suc/data")]
[Authorize(Roles = "SUC")]
public class DataController : SucController
{
    private readonly ISucDataRepository _data;

    public DataController(ISucDataRepository data){
        _data = data;
    }

    [HttpPost("execute")]
    public async Task<IActionResult> Execute([FromBody] DataRequest request){
        return Ok( await _data.ExecuteAsync(UserId,request));
    }
 
} 
