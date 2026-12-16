using SmagerUp.Core.API.DTOs;

namespace SmagerUp.Core.API.Data;

public interface ISucDataRepository
{
    Task<object> ExecuteAsync(
        Guid userId,
        DataRequest request);
  
}