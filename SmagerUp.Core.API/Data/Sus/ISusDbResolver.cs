using System.Data;
namespace SmagerUp.Core.API.Data.Sus; 
public interface ISusDbResolver
{
    IDbConnection CreateConnection(string ApiKey);
}

