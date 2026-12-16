using Microsoft.AspNetCore.DataProtection;
using SmagerUp.Core.API.Data;
using SmagerUp.Core.API.Data.Suc;
using SmagerUp.Core.API.Data.Sus;
using SmagerUp.Core.API.Services;

namespace SmagerUp.Core.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSmagerUpCore(this IServiceCollection services, IHostEnvironment environment)
    {

        //data

        services.AddScoped<SucDbContext>(); // Register SucDbContext as scoped
        services.AddScoped<ISusDbResolver, SusDbContext>();
        services.AddScoped<SusRepository>();
        services.AddScoped<SucRepository>();

        services.AddScoped<ISusDataRepository, SusDataRepository>();
        services.AddScoped<ISucDataRepository, SucDataRepository>();

        //security
        services.AddSingleton<TokenService>();

        

        services.AddSingleton<IEncryptionService, EncryptionService>();  

        var keysPath = Path.Combine(environment.ContentRootPath, "Keys");

        services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(keysPath))
            .SetApplicationName("SmagerUpCore");

        //services.AddScoped<IEncryptionService, EncryptionService>();
        services.AddScoped<IPasswordService, PasswordService>();

        //others
        services.AddScoped<SettingsRepository>();
        services.AddScoped<EmailSettingsRepository>();

        return services;
    }
}
