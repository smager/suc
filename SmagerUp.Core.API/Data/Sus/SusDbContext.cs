using Dapper;
using Microsoft.Data.SqlClient;
using SmagerUp.Core.API.Data.Suc;
using SmagerUp.Core.API.Services;
using System.Data;

namespace SmagerUp.Core.API.Data.Sus;

public class SusDbContext : ISusDbResolver
{
    private readonly ILogger<SusDbContext> _log;
    private readonly SucDbContext _core;

    public SusDbContext(ILogger<SusDbContext> log, IHttpContextAccessor http, SucDbContext core)
    {
        _log = log; 
        _core = core; 
    }

    public IDbConnection CreateConnection(string ApiKey)
    {
        using var coreConn = _core.CreateConnection();

        var cs = coreConn.QuerySingleOrDefault<string>(
            "SELECT dbo.GetConnectionString(@ApiKey)", new { ApiKey });

        var _crypt = new Cryptography();
        var decryptedCS = _crypt.Decrypt(cs);  
        _crypt=null;

        if (string.IsNullOrWhiteSpace(cs))
            throw new InvalidOperationException($"Connection string not found for ApiKey {ApiKey}");

        _log.LogInformation("Resolved client connection string: {cs}", cs);
        // optional quick test
        /*
        try
        {
            using var test = new SqlConnection(cs);
            test.Open();
            test.Close();
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Failed to open client DB from resolved connection string");
            throw;
        }
        */
        return new SqlConnection(decryptedCS);
    }

}
