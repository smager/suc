 
using Dapper;
using System.Data;
using SmagerUp.Core.API.Models;

namespace SmagerUp.Core.API.Data.Sus;
public class SusRepository
{
    private readonly ISusDbResolver _resolver;

    public SusRepository(ISusDbResolver resolver) => _resolver = resolver;

     public async Task<User?> GetUserByUserNameAsync(string ApiKey, string UserName)
    {
        using var con = _resolver.CreateConnection(ApiKey);
        return await con.QueryFirstOrDefaultAsync<User>("su_Users_sel", new { UserName }, commandType: CommandType.StoredProcedure);

    }


    public async Task<User?> GetUserByIdAsync(string ApiKey, Guid UserId)
    {
        using var con = _resolver.CreateConnection(ApiKey);
        return await con.QueryFirstOrDefaultAsync<User>("su_Users_sel", new { UserId}, commandType: CommandType.StoredProcedure);
    }
      
}


 