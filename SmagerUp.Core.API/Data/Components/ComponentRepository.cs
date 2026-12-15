using Dapper;
using Microsoft.Data.SqlClient;
using SmagerUp.Core.API.Data.Admin;
using SmagerUp.Core.API.Data.Client;
using SmagerUp.Core.API.DTOs.Components;
using System.Data;

namespace SmagerUp.Core.API.Data.Components;

public sealed class ComponentRepository
{
    private static readonly string[] SupportedTypes = { "Page", "Template", "Plugin" };
    private static readonly string[] SupportedResourceTypes = { "html", "js", "css", "json", "xml", "txt" };
    private static readonly string[] SupportedExternalTypes = { "css", "js", "json", "xml" };

    private static readonly ComponentTables ClientTables = new(
        "su_Components", "su_ComponentTypes", "su_Resources", "su_ComponentResources",
        "su_Includes", "su_ComponentIncludes", false);

    private static readonly ComponentTables CoreTables = new(
        "Components", "ComponentTypes", "Resources", "ComponentResources",
        "Includes", "ComponentIncludes", true);

    private readonly AdminDbContext _core;
    private readonly IClientDbResolver _client;

    public ComponentRepository(AdminDbContext core, IClientDbResolver client)
    {
        _core = core;
        _client = client;
    }

    public Task<IReadOnlyList<ComponentSummaryDto>> ListClientAsync(string apiKey)
        => ListAsync(_client.CreateConnection(apiKey), ClientTables);

    public Task<IReadOnlyList<ComponentSummaryDto>> ListCoreAsync()
        => ListAsync(_core.CreateConnection(), CoreTables);

    public Task<IReadOnlyList<ComponentResourceOptionDto>> ListClientResourcesAsync(
        string apiKey, Guid userId)
        => ListResourcesAsync(_client.CreateConnection(apiKey), ClientTables, userId);

    public Task<IReadOnlyList<ComponentResourceOptionDto>> ListCoreResourcesAsync()
        => ListResourcesAsync(_core.CreateConnection(), CoreTables, Guid.Empty);

    public Task<ComponentResourceCopyDto?> GetClientSharedResourceForCopyAsync(
        string apiKey, Guid resourceId)
        => GetSharedResourceForCopyAsync(_client.CreateConnection(apiKey), ClientTables, resourceId);

    public Task<ComponentResourceCopyDto?> GetCoreSharedResourceForCopyAsync(Guid resourceId)
        => GetSharedResourceForCopyAsync(_core.CreateConnection(), CoreTables, resourceId);

    public Task<ComponentDetailDto?> GetClientAsync(string apiKey, Guid componentId)
        => GetAsync(_client.CreateConnection(apiKey), ClientTables, componentId);

    public Task<ComponentDetailDto?> GetCoreAsync(Guid componentId)
        => GetAsync(_core.CreateConnection(), CoreTables, componentId);

    public Task<ComponentSummaryDto> CreateClientAsync(
        string apiKey, Guid userId, ComponentCreateRequest request)
        => CreateAsync(_client.CreateConnection(apiKey), ClientTables, userId, request);

    public Task<ComponentSummaryDto> CreateCoreAsync(
        Guid userId, ComponentCreateRequest request)
        => CreateAsync(_core.CreateConnection(), CoreTables, userId, request);

    public Task<ComponentSummaryDto?> UpdateClientAsync(
        string apiKey, Guid componentId, Guid userId, ComponentCreateRequest request)
        => UpdateAsync(_client.CreateConnection(apiKey), ClientTables, componentId, userId, request);

    public Task<ComponentSummaryDto?> UpdateCoreAsync(
        Guid componentId, Guid userId, ComponentCreateRequest request)
        => UpdateAsync(_core.CreateConnection(), CoreTables, componentId, userId, request);

    public Task<bool> DeleteClientAsync(string apiKey, Guid componentId, Guid userId, string confirmationName)
        => DeleteAsync(_client.CreateConnection(apiKey), ClientTables, componentId, userId, confirmationName);

    public Task<bool> DeleteCoreAsync(Guid componentId, Guid userId, string confirmationName)
        => DeleteAsync(_core.CreateConnection(), CoreTables, componentId, userId, confirmationName);

    private static async Task<IReadOnlyList<ComponentResourceOptionDto>> ListResourcesAsync(
        IDbConnection connection, ComponentTables tables, Guid userId)
    {
        using (connection)
        {
            connection.Open();
            var resources = await connection.QueryAsync<ComponentResourceOptionDto>(
                $@"SELECT r.ResourceId, r.ResourceName AS Name, r.ResourceType AS Type,
                          r.Version AS ResourceVersion, r.IsShared,
                          CAST(CASE WHEN @CanUnshareAny = 1 OR r.CreatedBy = @UserId
                                    THEN 1 ELSE 0 END AS bit) AS CanUnshare,
                          COUNT(DISTINCT cr.ComponentId) AS ComponentCount
                   FROM dbo.{tables.Resources} r
                   INNER JOIN dbo.{tables.ComponentResources} cr ON cr.ResourceId = r.ResourceId
                   INNER JOIN dbo.{tables.Components} c ON c.ComponentId = cr.ComponentId
                   WHERE r.IsActive = 1 AND r.IsDeleted = 0
                     AND r.IsShared = 1
                     AND cr.IsActive = 1 AND cr.IsDeleted = 0
                     AND c.IsActive = 1 AND c.IsDeleted = 0
                   GROUP BY r.ResourceId, r.ResourceName, r.ResourceType, r.Version,
                            r.IsShared, r.CreatedBy
                   ORDER BY r.ResourceType, r.ResourceName, r.Version DESC",
                new { CanUnshareAny = tables.HasPrice, UserId = userId });

            return resources.ToList();
        }
    }

    private static async Task<ComponentResourceCopyDto?> GetSharedResourceForCopyAsync(
        IDbConnection connection, ComponentTables tables, Guid resourceId)
    {
        using (connection)
        {
            connection.Open();
            return await connection.QuerySingleOrDefaultAsync<ComponentResourceCopyDto>(
                $@"SELECT ResourceId, ResourceName AS Name, ResourceType AS Type,
                          Version AS ResourceVersion, ResourceBody
                   FROM dbo.{tables.Resources}
                   WHERE ResourceId = @ResourceId
                     AND IsShared = 1 AND IsActive = 1 AND IsDeleted = 0",
                new { ResourceId = resourceId });
        }
    }

    private static async Task<IReadOnlyList<ComponentSummaryDto>> ListAsync(
        IDbConnection connection, ComponentTables tables)
    {
        using (connection)
        {
            connection.Open();
            var components = await connection.QueryAsync<ComponentSummaryDto>(
                $@"SELECT TOP (100)
                       c.ComponentId,
                       c.Name,
                       t.ComponentTypeName AS ComponentType,
                       c.Version,
                       c.CreatedAt,
                       (SELECT COUNT(*) FROM dbo.{tables.ComponentResources} cr
                        WHERE cr.ComponentId = c.ComponentId AND cr.IsActive = 1 AND cr.IsDeleted = 0) AS ResourceCount,
                       (SELECT COUNT(*) FROM dbo.{tables.ComponentIncludes} ci
                        WHERE ci.ComponentId = c.ComponentId AND ci.IsActive = 1 AND ci.IsDeleted = 0) AS IncludeCount
                   FROM dbo.{tables.Components} c
                   INNER JOIN dbo.{tables.ComponentTypes} t
                       ON t.ComponentTypeId = c.ComponentTypeId
                   WHERE c.IsActive = 1 AND c.IsDeleted = 0
                   ORDER BY c.CreatedAt DESC");

            return components.ToList();
        }
    }

    private static async Task<ComponentDetailDto?> GetAsync(
        IDbConnection connection, ComponentTables tables, Guid componentId)
    {
        using (connection)
        {
            connection.Open();
            var priceColumn = tables.HasPrice ? "c.Price" : "CAST(0 AS decimal(10, 2))";
            var component = await connection.QuerySingleOrDefaultAsync<ComponentDetailDto>(
                $@"SELECT c.ComponentId, c.Name, t.ComponentTypeName AS ComponentType,
                          c.Version, {priceColumn} AS Price
                   FROM dbo.{tables.Components} c
                   INNER JOIN dbo.{tables.ComponentTypes} t
                       ON t.ComponentTypeId = c.ComponentTypeId
                   WHERE c.ComponentId = @ComponentId
                     AND c.IsActive = 1 AND c.IsDeleted = 0",
                new { ComponentId = componentId });

            if (component is null)
                return null;

            var resources = await connection.QueryAsync<ComponentResourceRequest>(
                $@"SELECT r.ResourceId, r.ResourceName AS Name, r.ResourceType AS Type, r.ResourceBody,
                          r.Version AS ResourceVersion, r.IsShared
                   FROM dbo.{tables.ComponentResources} cr
                   INNER JOIN dbo.{tables.Resources} r ON r.ResourceId = cr.ResourceId
                   WHERE cr.ComponentId = @ComponentId
                     AND cr.IsActive = 1 AND cr.IsDeleted = 0
                     AND r.IsActive = 1 AND r.IsDeleted = 0
                   ORDER BY r.CreatedAt",
                new { ComponentId = componentId });

            var includes = await connection.QueryAsync<ComponentIncludeRequest>(
                $@"SELECT CASE WHEN i.IsExternal = 1 THEN 'external' ELSE 'resource' END AS Kind,
                          i.URL AS Url, r.ResourceName, i.ExternalType
                   FROM dbo.{tables.ComponentIncludes} ci
                   INNER JOIN dbo.{tables.Includes} i ON i.IncludeId = ci.IncludeId
                   LEFT JOIN dbo.{tables.Resources} r ON r.ResourceId = i.ResourceId
                   WHERE ci.ComponentId = @ComponentId
                     AND ci.IsActive = 1 AND ci.IsDeleted = 0
                     AND i.IsActive = 1 AND i.IsDeleted = 0
                   ORDER BY i.CreatedAt",
                new { ComponentId = componentId });

            component.Resources = resources.ToList();
            component.Includes = includes.ToList();
            return component;
        }
    }

    private static async Task<ComponentSummaryDto> CreateAsync(
        IDbConnection connection,
        ComponentTables tables,
        Guid userId,
        ComponentCreateRequest request)
    {
        var componentType = NormalizeComponentType(request.ComponentType);
        var resources = NormalizeResources(request.Resources);
        var includes = NormalizeIncludes(request.Includes, resources);
        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length == 0 || name.Length > 100)
            throw new ComponentRequestException("Component names must contain 1 to 100 characters.");
        if (request.Version < 1)
            throw new ComponentRequestException("Component version must be at least 1.");
        if (request.Price < 0)
            throw new ComponentRequestException("Component price cannot be negative.");

        using (connection)
        {
            connection.Open();
            using var transaction = connection.BeginTransaction();

            var componentTypeId = await GetOrCreateComponentTypeAsync(
                connection, transaction, tables, componentType, userId);

            var existingComponentId = await connection.QuerySingleOrDefaultAsync<Guid?>(
                $@"SELECT TOP (1) ComponentId
                   FROM dbo.{tables.Components} WITH (UPDLOCK, HOLDLOCK)
                   WHERE Name = @Name
                     AND Version = @Version
                     AND ComponentTypeId = @ComponentTypeId",
                new
                {
                    Name = name,
                    request.Version,
                    ComponentTypeId = componentTypeId
                },
                transaction);

            if (existingComponentId.HasValue)
                throw new ComponentConflictException(
                    "A component with this name, version, and type already exists. Choose a different name or version.");

            var componentId = Guid.NewGuid();
            try
            {
                if (tables.HasPrice)
                {
                    await connection.ExecuteAsync(
                        $@"INSERT INTO dbo.{tables.Components}
                            (ComponentId, Name, Version, ComponentTypeId, LicenseTypeId, Price,
                             IsActive, IsDeleted, CreatedAt, CreatedBy)
                           VALUES
                            (@ComponentId, @Name, @Version, @ComponentTypeId, NULL, @Price,
                             1, 0, GETDATE(), @UserId)",
                        new
                        {
                            ComponentId = componentId,
                            Name = name,
                            request.Version,
                            ComponentTypeId = componentTypeId,
                            request.Price,
                            UserId = userId
                        },
                        transaction);
                }
                else
                {
                    await connection.ExecuteAsync(
                        $@"INSERT INTO dbo.{tables.Components}
                            (ComponentId, Name, Version, ComponentTypeId, LicenseTypeId,
                             IsActive, IsDeleted, CreatedAt, CreatedBy)
                           VALUES
                            (@ComponentId, @Name, @Version, @ComponentTypeId, NULL,
                             1, 0, GETDATE(), @UserId)",
                        new
                        {
                            ComponentId = componentId,
                            Name = name,
                            request.Version,
                            ComponentTypeId = componentTypeId,
                            UserId = userId
                        },
                        transaction);
                }
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                throw new ComponentConflictException(
                    "A component with this name, version, and type already exists. Choose a different name or version.",
                    ex);
            }

            await InsertResourcesAndIncludesAsync(
                connection, transaction, tables, componentId, userId, resources, includes);

            transaction.Commit();

            return new ComponentSummaryDto
            {
                ComponentId = componentId,
                Name = name,
                ComponentType = componentType,
                Version = request.Version,
                ResourceCount = resources.Count,
                IncludeCount = includes.Count,
                CreatedAt = DateTime.UtcNow
            };
        }
    }

    private static async Task<ComponentSummaryDto?> UpdateAsync(
        IDbConnection connection,
        ComponentTables tables,
        Guid componentId,
        Guid userId,
        ComponentCreateRequest request)
    {
        var componentType = NormalizeComponentType(request.ComponentType);
        var resources = NormalizeResources(request.Resources);
        var includes = NormalizeIncludes(request.Includes, resources);
        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length == 0 || name.Length > 100)
            throw new ComponentRequestException("Component names must contain 1 to 100 characters.");
        if (request.Version < 1)
            throw new ComponentRequestException("Component version must be at least 1.");
        if (request.Price < 0)
            throw new ComponentRequestException("Component price cannot be negative.");

        using (connection)
        {
            connection.Open();
            using var transaction = connection.BeginTransaction();

            var createdAt = await connection.QuerySingleOrDefaultAsync<DateTime?>(
                $@"SELECT CreatedAt
                   FROM dbo.{tables.Components} WITH (UPDLOCK, HOLDLOCK)
                   WHERE ComponentId = @ComponentId
                     AND IsActive = 1 AND IsDeleted = 0",
                new { ComponentId = componentId },
                transaction);

            if (!createdAt.HasValue)
                return null;

            var componentTypeId = await GetOrCreateComponentTypeAsync(
                connection, transaction, tables, componentType, userId);

            var duplicateComponentId = await connection.QuerySingleOrDefaultAsync<Guid?>(
                $@"SELECT TOP (1) ComponentId
                   FROM dbo.{tables.Components} WITH (UPDLOCK, HOLDLOCK)
                   WHERE Name = @Name
                     AND Version = @Version
                     AND ComponentTypeId = @ComponentTypeId
                     AND ComponentId <> @ComponentId
                     AND IsDeleted = 0",
                new
                {
                    Name = name,
                    request.Version,
                    ComponentTypeId = componentTypeId,
                    ComponentId = componentId
                },
                transaction);

            if (duplicateComponentId.HasValue)
                throw new ComponentConflictException(
                    "A component with this name, version, and type already exists. Choose a different name or version.");

            try
            {
                var priceUpdate = tables.HasPrice ? ", Price = @Price" : string.Empty;
                await connection.ExecuteAsync(
                    $@"UPDATE dbo.{tables.Components}
                       SET Name = @Name, Version = @Version, ComponentTypeId = @ComponentTypeId
                           {priceUpdate}, UpdatedAt = GETDATE(), UpdatedBy = @UserId
                       WHERE ComponentId = @ComponentId",
                    new
                    {
                        ComponentId = componentId,
                        Name = name,
                        request.Version,
                        ComponentTypeId = componentTypeId,
                        request.Price,
                        UserId = userId
                    },
                    transaction);
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                throw new ComponentConflictException(
                    "A component with this name, version, and type already exists. Choose a different name or version.",
                    ex);
            }

            await connection.ExecuteAsync(
                $@"UPDATE dbo.{tables.ComponentResources}
                   SET IsActive = 0, IsDeleted = 1, DeletedAt = GETDATE(), DeletedBy = @UserId,
                       UpdatedAt = GETDATE(), UpdatedBy = @UserId
                   WHERE ComponentId = @ComponentId AND IsActive = 1 AND IsDeleted = 0;

                   UPDATE dbo.{tables.ComponentIncludes}
                   SET IsActive = 0, IsDeleted = 1, DeletedAt = GETDATE(), DeletedBy = @UserId,
                       UpdatedAt = GETDATE(), UpdatedBy = @UserId
                   WHERE ComponentId = @ComponentId AND IsActive = 1 AND IsDeleted = 0;",
                new { ComponentId = componentId, UserId = userId },
                transaction);

            await InsertResourcesAndIncludesAsync(
                connection, transaction, tables, componentId, userId, resources, includes);

            transaction.Commit();

            return new ComponentSummaryDto
            {
                ComponentId = componentId,
                Name = name,
                ComponentType = componentType,
                Version = request.Version,
                ResourceCount = resources.Count,
                IncludeCount = includes.Count,
                CreatedAt = createdAt.Value
            };
        }
    }

    private static async Task InsertResourcesAndIncludesAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        ComponentTables tables,
        Guid componentId,
        Guid userId,
        IReadOnlyCollection<ComponentResourceRequest> resources,
        IReadOnlyCollection<ComponentIncludeRequest> includes)
    {
        var resourceIds = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var resource in resources)
        {
            Guid resourceId;
            if (resource.ResourceId.HasValue)
            {
                resourceId = await ResolveExistingResourceAsync(
                    connection, transaction, tables, componentId, userId, resource);
            }
            else if (resource.CopyFromResourceId.HasValue)
            {
                resourceId = await InsertSharedResourceCopyAsync(
                    connection, transaction, tables, userId, resource);
            }
            else if (tables.HasPrice)
            {
                resourceId = await GetOrCreateCoreResourceAsync(
                    connection, transaction, tables, componentId, userId, resource);
            }
            else
            {
                resourceId = Guid.NewGuid();
                await InsertResourceAsync(
                    connection, transaction, tables, resourceId, userId, resource);
            }

            resourceIds.Add(resource.Name, resourceId);

            await LinkResourceToComponentAsync(
                connection, transaction, tables, componentId, resourceId, userId);
        }

        foreach (var include in includes)
        {
            var includeId = Guid.NewGuid();
            var isExternal = include.Kind == "external";
            Guid? includedResourceId = null;
            if (!isExternal)
            {
                if (!resourceIds.TryGetValue(include.ResourceName ?? string.Empty, out var localResourceId))
                    throw new ComponentRequestException(
                        "Each local include must reference a resource in this component.");
                includedResourceId = localResourceId;
            }

            await connection.ExecuteAsync(
                $@"INSERT INTO dbo.{tables.Includes}
                    (IncludeId, ResourceId, URL, IsExternal, ExternalType, IsActive, IsDeleted, CreatedAt, CreatedBy)
                   VALUES
                    (@IncludeId, @ResourceId, @Url, @IsExternal, @ExternalType, 1, 0, GETDATE(), @UserId)",
                new
                {
                    IncludeId = includeId,
                    ResourceId = includedResourceId,
                    Url = isExternal ? include.Url : null,
                    IsExternal = isExternal,
                    ExternalType = isExternal ? include.ExternalType : null,
                    UserId = userId
                },
                transaction);

            await connection.ExecuteAsync(
                $@"INSERT INTO dbo.{tables.ComponentIncludes}
                    (ComponentIncludeId, ComponentId, IncludeId, IsActive,
                     IsDeleted, CreatedAt, CreatedBy)
                   VALUES
                    (@Id, @ComponentId, @IncludeId, 1, 0, GETDATE(), @UserId)",
                new
                {
                    Id = Guid.NewGuid(),
                    ComponentId = componentId,
                    IncludeId = includeId,
                    UserId = userId
                },
                transaction);
        }
    }

    private static async Task<Guid> InsertSharedResourceCopyAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        ComponentTables tables,
        Guid userId,
        ComponentResourceRequest resource)
    {
        var sourceIsShared = await connection.QuerySingleOrDefaultAsync<bool?>(
            $@"SELECT IsShared
               FROM dbo.{tables.Resources} WITH (UPDLOCK, HOLDLOCK)
               WHERE ResourceId = @ResourceId
                 AND IsActive = 1 AND IsDeleted = 0",
            new { ResourceId = resource.CopyFromResourceId },
            transaction);

        if (sourceIsShared != true)
            throw new ComponentRequestException(
                "The resource to copy is no longer available as a shared resource. Refresh the resource list and try again.");

        if (tables.HasPrice)
        {
            var duplicateResourceId = await connection.QuerySingleOrDefaultAsync<Guid?>(
                $@"SELECT TOP (1) ResourceId
                   FROM dbo.{tables.Resources} WITH (UPDLOCK, HOLDLOCK)
                   WHERE ResourceName = @Name
                     AND ResourceType = @Type
                     AND Version = @ResourceVersion",
                new
                {
                    resource.Name,
                    resource.Type,
                    resource.ResourceVersion
                },
                transaction);

            if (duplicateResourceId.HasValue)
                throw new ComponentConflictException(
                    $"A resource named '{resource.Name}' with this type and resource version already exists. Change the copy name or version.");
        }

        var resourceId = Guid.NewGuid();
        await InsertResourceAsync(
            connection, transaction, tables, resourceId, userId, resource);
        return resourceId;
    }

    private static async Task<Guid> ResolveExistingResourceAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        ComponentTables tables,
        Guid componentId,
        Guid userId,
        ComponentResourceRequest resource)
    {
        var existingResource = await connection.QuerySingleOrDefaultAsync<ComponentResourceRequest>(
            $@"SELECT ResourceId, ResourceName AS Name, ResourceType AS Type, ResourceBody,
                      Version AS ResourceVersion, IsShared
               FROM dbo.{tables.Resources} WITH (UPDLOCK, HOLDLOCK)
               WHERE ResourceId = @ResourceId
                 AND IsActive = 1 AND IsDeleted = 0",
            new { ResourceId = resource.ResourceId!.Value },
            transaction);

        if (existingResource is null)
            throw new ComponentRequestException(
                $"Selected resource '{resource.Name}' is no longer available. Refresh the resource list and try again.");

        if (existingResource.IsShared)
        {
            if (resource.IsShared)
            {
                if (!string.Equals(existingResource.Name, resource.Name, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(existingResource.Type, resource.Type, StringComparison.OrdinalIgnoreCase) ||
                    existingResource.ResourceVersion != resource.ResourceVersion)
                {
                    throw new ComponentRequestException(
                        "Shared resources must be attached without changing their name, type, or version. Create a private resource to make changes.");
                }

                return existingResource.ResourceId!.Value;
            }

            if (!string.Equals(
                    existingResource.Name,
                    resource.UnshareConfirmationName,
                    StringComparison.Ordinal))
            {
                throw new ComponentRequestException(
                    "Type the exact resource name to confirm that it should stop being shared.");
            }

            if (!tables.HasPrice)
            {
                var resourceOwnerId = await connection.QuerySingleOrDefaultAsync<Guid?>(
                    $@"SELECT CreatedBy
                       FROM dbo.{tables.Resources}
                       WHERE ResourceId = @ResourceId",
                    new { ResourceId = existingResource.ResourceId },
                    transaction);

                if (resourceOwnerId != userId)
                    throw new ComponentRequestException(
                        "Only the resource creator can stop sharing this resource in SUS.");
            }

            await RemoveResourceLinksElsewhereAsync(
                connection, transaction, tables, componentId, userId, existingResource.ResourceId!.Value);
            await UpdatePrivateResourceAsync(
                connection, transaction, tables, componentId, userId, existingResource, resource);
            return existingResource.ResourceId!.Value;
        }

        var isAttachedToComponent = await connection.QuerySingleAsync<bool>(
            $@"SELECT CAST(CASE WHEN EXISTS (
                   SELECT 1
                   FROM dbo.{tables.ComponentResources}
                   WHERE ComponentId = @ComponentId AND ResourceId = @ResourceId
               ) THEN 1 ELSE 0 END AS bit)",
            new { ComponentId = componentId, ResourceId = existingResource.ResourceId },
            transaction);

        if (!isAttachedToComponent)
            throw new ComponentRequestException(
                "Only shared resources can be used by another component.");

        await UpdatePrivateResourceAsync(
            connection, transaction, tables, componentId, userId, existingResource, resource);

        return existingResource.ResourceId!.Value;
    }

    private static Task<int> RemoveResourceLinksElsewhereAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        ComponentTables tables,
        Guid componentId,
        Guid userId,
        Guid resourceId)
        => connection.ExecuteAsync(
            $@"UPDATE cr
               SET IsActive = 0, IsDeleted = 1, DeletedAt = GETDATE(), DeletedBy = @UserId,
                   UpdatedAt = GETDATE(), UpdatedBy = @UserId
               FROM dbo.{tables.ComponentResources} cr
               WHERE cr.ResourceId = @ResourceId
                 AND cr.ComponentId <> @ComponentId
                 AND cr.IsActive = 1 AND cr.IsDeleted = 0;

               UPDATE ci
               SET IsActive = 0, IsDeleted = 1, DeletedAt = GETDATE(), DeletedBy = @UserId,
                   UpdatedAt = GETDATE(), UpdatedBy = @UserId
               FROM dbo.{tables.ComponentIncludes} ci
               INNER JOIN dbo.{tables.Includes} i ON i.IncludeId = ci.IncludeId
               WHERE i.ResourceId = @ResourceId AND i.IsExternal = 0
                 AND ci.ComponentId <> @ComponentId
                 AND ci.IsActive = 1 AND ci.IsDeleted = 0;

               UPDATE i
               SET IsActive = 0, IsDeleted = 1, DeletedAt = GETDATE(), DeletedBy = @UserId,
                   UpdatedAt = GETDATE(), UpdatedBy = @UserId
               FROM dbo.{tables.Includes} i
               WHERE i.ResourceId = @ResourceId AND i.IsExternal = 0
                 AND i.IsActive = 1 AND i.IsDeleted = 0
                 AND NOT EXISTS (
                     SELECT 1
                     FROM dbo.{tables.ComponentIncludes} ci
                     WHERE ci.IncludeId = i.IncludeId
                       AND ci.IsActive = 1 AND ci.IsDeleted = 0
                 );",
            new { ResourceId = resourceId, ComponentId = componentId, UserId = userId },
            transaction);

    private static async Task<Guid> GetOrCreateCoreResourceAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        ComponentTables tables,
        Guid componentId,
        Guid userId,
        ComponentResourceRequest resource)
    {
        var existingResource = await connection.QuerySingleOrDefaultAsync<StoredResource>(
            $@"SELECT TOP (1) ResourceId, ResourceBody, IsShared
               FROM dbo.{tables.Resources} WITH (UPDLOCK, HOLDLOCK)
               WHERE ResourceName = @ResourceName
                 AND ResourceType = @ResourceType
                 AND Version = @ResourceVersion",
            new
            {
                ResourceName = resource.Name,
                ResourceType = resource.Type,
                resource.ResourceVersion
            },
            transaction);

        if (existingResource is null)
        {
            var newResourceId = Guid.NewGuid();
            await InsertResourceAsync(
                connection, transaction, tables, newResourceId, userId, resource);
            return newResourceId;
        }

        var hasChanged = !string.Equals(
                existingResource.ResourceBody, resource.ResourceBody, StringComparison.Ordinal) ||
            existingResource.IsShared != resource.IsShared;

        if (hasChanged && await IsResourceUsedElsewhereAsync(
                connection, transaction, tables, componentId, existingResource.ResourceId))
        {
            throw new ComponentConflictException(
                $"Resource '{resource.Name}' is used by another component and cannot be changed here. Choose a different name or resource version.");
        }

        await connection.ExecuteAsync(
            $@"UPDATE dbo.{tables.Resources}
               SET ResourceBody = @ResourceBody, IsShared = @IsShared, IsActive = 1, IsDeleted = 0,
                   DeletedAt = NULL, DeletedBy = NULL, UpdatedAt = GETDATE(), UpdatedBy = @UserId
               WHERE ResourceId = @ResourceId",
            new
            {
                existingResource.ResourceId,
                ResourceBody = resource.ResourceBody,
                resource.IsShared,
                UserId = userId
            },
            transaction);

        return existingResource.ResourceId;
    }

    private static async Task UpdatePrivateResourceAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        ComponentTables tables,
        Guid componentId,
        Guid userId,
        ComponentResourceRequest existingResource,
        ComponentResourceRequest resource)
    {
        var hasChanged =
            !string.Equals(existingResource.Name, resource.Name, StringComparison.Ordinal) ||
            !string.Equals(existingResource.Type, resource.Type, StringComparison.Ordinal) ||
            !string.Equals(existingResource.ResourceBody, resource.ResourceBody, StringComparison.Ordinal) ||
            existingResource.ResourceVersion != resource.ResourceVersion ||
            existingResource.IsShared != resource.IsShared;

        if (hasChanged && await IsResourceUsedElsewhereAsync(
                connection, transaction, tables, componentId, existingResource.ResourceId!.Value))
        {
            throw new ComponentConflictException(
                $"Private resource '{existingResource.Name}' is linked to another component and cannot be changed.");
        }

        if (tables.HasPrice)
        {
            var duplicateResourceId = await connection.QuerySingleOrDefaultAsync<Guid?>(
                $@"SELECT TOP (1) ResourceId
                   FROM dbo.{tables.Resources} WITH (UPDLOCK, HOLDLOCK)
                   WHERE ResourceName = @Name
                     AND ResourceType = @Type
                     AND Version = @ResourceVersion
                     AND ResourceId <> @ResourceId",
                new
                {
                    resource.Name,
                    resource.Type,
                    resource.ResourceVersion,
                    ResourceId = existingResource.ResourceId
                },
                transaction);

            if (duplicateResourceId.HasValue)
                throw new ComponentConflictException(
                    $"A resource named '{resource.Name}' with this type and resource version already exists.");
        }

        await connection.ExecuteAsync(
            $@"UPDATE dbo.{tables.Resources}
               SET ResourceName = @Name, ResourceType = @Type, ResourceBody = @ResourceBody,
                   Version = @ResourceVersion, IsShared = @IsShared, IsActive = 1, IsDeleted = 0,
                   DeletedAt = NULL, DeletedBy = NULL, UpdatedAt = GETDATE(), UpdatedBy = @UserId
               WHERE ResourceId = @ResourceId",
            new
            {
                ResourceId = existingResource.ResourceId,
                resource.Name,
                resource.Type,
                resource.ResourceBody,
                resource.ResourceVersion,
                resource.IsShared,
                UserId = userId
            },
            transaction);
    }

    private static Task<bool> IsResourceUsedElsewhereAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        ComponentTables tables,
        Guid componentId,
        Guid resourceId)
        => connection.QuerySingleAsync<bool>(
            $@"SELECT CAST(CASE WHEN EXISTS (
                   SELECT 1
                   FROM dbo.{tables.ComponentResources} cr
                   WHERE cr.ResourceId = @ResourceId
                     AND cr.ComponentId <> @ComponentId
                     AND cr.IsActive = 1 AND cr.IsDeleted = 0
                   UNION ALL
                   SELECT 1
                   FROM dbo.{tables.ComponentIncludes} ci
                   INNER JOIN dbo.{tables.Includes} i ON i.IncludeId = ci.IncludeId
                   WHERE i.ResourceId = @ResourceId
                     AND ci.ComponentId <> @ComponentId
                     AND ci.IsActive = 1 AND ci.IsDeleted = 0
                     AND i.IsExternal = 0 AND i.IsActive = 1 AND i.IsDeleted = 0
               ) THEN 1 ELSE 0 END AS bit)",
            new { ResourceId = resourceId, ComponentId = componentId },
            transaction);

    private static Task InsertResourceAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        ComponentTables tables,
        Guid resourceId,
        Guid userId,
        ComponentResourceRequest resource)
        => connection.ExecuteAsync(
            $@"INSERT INTO dbo.{tables.Resources}
                (ResourceId, ResourceName, ResourceType, ResourceBody, Version, IsShared,
                 IsActive, IsDeleted, CreatedAt, CreatedBy)
               VALUES
                (@ResourceId, @ResourceName, @ResourceType, @ResourceBody, @ResourceVersion, @IsShared,
                 1, 0, GETDATE(), @UserId)",
            new
            {
                ResourceId = resourceId,
                ResourceName = resource.Name,
                ResourceType = resource.Type,
                ResourceBody = resource.ResourceBody,
                resource.ResourceVersion,
                resource.IsShared,
                UserId = userId
            },
            transaction);

    private static async Task LinkResourceToComponentAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        ComponentTables tables,
        Guid componentId,
        Guid resourceId,
        Guid userId)
    {
        var componentResourceId = await connection.QuerySingleOrDefaultAsync<Guid?>(
            $@"SELECT TOP (1) ComponentResourceId
               FROM dbo.{tables.ComponentResources} WITH (UPDLOCK, HOLDLOCK)
               WHERE ComponentId = @ComponentId AND ResourceId = @ResourceId",
            new { ComponentId = componentId, ResourceId = resourceId },
            transaction);

        if (componentResourceId.HasValue)
        {
            await connection.ExecuteAsync(
                $@"UPDATE dbo.{tables.ComponentResources}
                   SET IsActive = 1, IsDeleted = 0, DeletedAt = NULL, DeletedBy = NULL,
                       UpdatedAt = GETDATE(), UpdatedBy = @UserId
                   WHERE ComponentResourceId = @ComponentResourceId",
                new { ComponentResourceId = componentResourceId.Value, UserId = userId },
                transaction);
            return;
        }

        await connection.ExecuteAsync(
            $@"INSERT INTO dbo.{tables.ComponentResources}
                (ComponentResourceId, ComponentId, ResourceId, IsActive,
                 IsDeleted, CreatedAt, CreatedBy)
               VALUES
                (@Id, @ComponentId, @ResourceId, 1, 0, GETDATE(), @UserId)",
            new
            {
                Id = Guid.NewGuid(),
                ComponentId = componentId,
                ResourceId = resourceId,
                UserId = userId
            },
            transaction);
    }

    private static async Task<bool> DeleteAsync(
        IDbConnection connection,
        ComponentTables tables,
        Guid componentId,
        Guid userId,
        string confirmationName)
    {
        using (connection)
        {
            connection.Open();
            using var transaction = connection.BeginTransaction();

            var componentName = await connection.QuerySingleOrDefaultAsync<string>(
                $@"SELECT Name
                   FROM dbo.{tables.Components} WITH (UPDLOCK, HOLDLOCK)
                   WHERE ComponentId = @ComponentId
                     AND IsActive = 1 AND IsDeleted = 0",
                new { ComponentId = componentId },
                transaction);

            if (componentName is null)
                return false;

            if (!string.Equals(componentName, confirmationName, StringComparison.Ordinal))
                throw new ComponentRequestException(
                    "The confirmation name must exactly match the component name.");

            var affected = await connection.ExecuteAsync(
                $@"UPDATE dbo.{tables.Components}
                   SET IsActive = 0, IsDeleted = 1, DeletedAt = GETDATE(), DeletedBy = @UserId,
                       UpdatedAt = GETDATE(), UpdatedBy = @UserId
                   WHERE ComponentId = @ComponentId AND IsActive = 1 AND IsDeleted = 0;

                   UPDATE dbo.{tables.ComponentResources}
                   SET IsActive = 0, IsDeleted = 1, DeletedAt = GETDATE(), DeletedBy = @UserId,
                       UpdatedAt = GETDATE(), UpdatedBy = @UserId
                   WHERE ComponentId = @ComponentId AND IsActive = 1 AND IsDeleted = 0;

                   UPDATE dbo.{tables.ComponentIncludes}
                   SET IsActive = 0, IsDeleted = 1, DeletedAt = GETDATE(), DeletedBy = @UserId,
                       UpdatedAt = GETDATE(), UpdatedBy = @UserId
                   WHERE ComponentId = @ComponentId AND IsActive = 1 AND IsDeleted = 0;",
                new { ComponentId = componentId, UserId = userId },
                transaction);

            if (affected == 0)
                return false;

            transaction.Commit();
            return true;
        }
    }

    private static async Task<Guid> GetOrCreateComponentTypeAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        ComponentTables tables,
        string componentType,
        Guid userId)
    {
        var componentTypeId = await connection.QuerySingleOrDefaultAsync<Guid?>(
            $@"SELECT TOP (1) ComponentTypeId
               FROM dbo.{tables.ComponentTypes} WITH (UPDLOCK, HOLDLOCK)
               WHERE UPPER(ComponentTypeName) = UPPER(@ComponentType)
                 AND IsDeleted = 0
               ORDER BY IsActive DESC, CreatedAt",
            new { ComponentType = componentType },
            transaction);

        if (componentTypeId.HasValue)
        {
            await connection.ExecuteAsync(
                $@"UPDATE dbo.{tables.ComponentTypes}
                   SET IsActive = 1, UpdatedAt = GETDATE(), UpdatedBy = @UserId
                   WHERE ComponentTypeId = @ComponentTypeId AND IsActive = 0",
                new { ComponentTypeId = componentTypeId.Value, UserId = userId },
                transaction);

            return componentTypeId.Value;
        }

        var newTypeId = Guid.NewGuid();
        await connection.ExecuteAsync(
            $@"INSERT INTO dbo.{tables.ComponentTypes}
                (ComponentTypeId, ComponentTypeName, IsActive, IsDeleted, CreatedAt, CreatedBy)
               VALUES
                (@ComponentTypeId, @ComponentType, 1, 0, GETDATE(), @UserId)",
            new { ComponentTypeId = newTypeId, ComponentType = componentType, UserId = userId },
            transaction);

        return newTypeId;
    }

    private static string NormalizeComponentType(string? value)
    {
        var componentType = SupportedTypes.FirstOrDefault(
            type => string.Equals(type, value?.Trim(), StringComparison.OrdinalIgnoreCase));

        return componentType ?? throw new ComponentRequestException(
            "Component type must be Page, Template, or Plugin.");
    }

    private static List<ComponentResourceRequest> NormalizeResources(
        IReadOnlyCollection<ComponentResourceRequest>? resources)
    {
        if (resources is null || resources.Count == 0)
            throw new ComponentRequestException("Add at least one resource to the component.");

        var normalized = new List<ComponentResourceRequest>(resources.Count);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var resource in resources)
        {
            if (resource is null)
                throw new ComponentRequestException("Resource entries cannot be empty.");

            var name = resource.Name?.Trim() ?? string.Empty;
            var type = SupportedResourceTypes.FirstOrDefault(
                supported => string.Equals(supported, resource.Type?.Trim(), StringComparison.OrdinalIgnoreCase));
            var body = resource.ResourceBody ?? string.Empty;

            if (string.IsNullOrWhiteSpace(name) || name.Length > 30)
                throw new ComponentRequestException("Resource names must contain 1 to 30 characters.");

            if (!names.Add(name))
                throw new ComponentRequestException("Resource names must be unique within a component.");

            if (type is null)
                throw new ComponentRequestException("Resource type must be html, js, css, json, xml, or txt.");

            if (resource.ResourceId == Guid.Empty)
                throw new ComponentRequestException("Selected resource ID is invalid.");

            if (resource.CopyFromResourceId == Guid.Empty)
                throw new ComponentRequestException("Copy source resource ID is invalid.");

            if (resource.ResourceId.HasValue && resource.CopyFromResourceId.HasValue)
                throw new ComponentRequestException("A resource cannot be both an existing resource and a new copy.");

            if (resource.ResourceVersion < 1)
                throw new ComponentRequestException("Resource version must be at least 1.");

            if (!(resource.ResourceId.HasValue && resource.IsShared) &&
                string.IsNullOrWhiteSpace(body))
                throw new ComponentRequestException($"Resource '{name}' must have a body.");

            normalized.Add(new ComponentResourceRequest
            {
                ResourceId = resource.ResourceId,
                CopyFromResourceId = resource.CopyFromResourceId,
                UnshareConfirmationName = resource.UnshareConfirmationName,
                Name = name,
                Type = type,
                ResourceBody = body,
                ResourceVersion = resource.ResourceVersion,
                IsShared = resource.IsShared
            });
        }

        return normalized;
    }

    private static List<ComponentIncludeRequest> NormalizeIncludes(
        IReadOnlyCollection<ComponentIncludeRequest>? includes,
        IReadOnlyCollection<ComponentResourceRequest> resources)
    {
        var resourceNames = new HashSet<string>(
            resources.Select(resource => resource.Name),
            StringComparer.OrdinalIgnoreCase);
        var normalized = new List<ComponentIncludeRequest>();

        foreach (var include in includes ?? Array.Empty<ComponentIncludeRequest>())
        {
            if (include is null)
                throw new ComponentRequestException("Include entries cannot be empty.");

            var kind = include.Kind?.Trim().ToLowerInvariant();
            if (kind == "external")
            {
                var url = include.Url?.Trim();
                if (url is null || url.Length > 2048 ||
                    !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                    uri is null ||
                    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                {
                    throw new ComponentRequestException(
                        "External includes must use a valid HTTP or HTTPS URL.");
                }

                var externalType = Path.GetExtension(uri.AbsolutePath).TrimStart('.').ToLowerInvariant();
                if (!SupportedExternalTypes.Contains(externalType, StringComparer.Ordinal))
                    throw new ComponentRequestException(
                        "External include URLs must end in .css, .js, .json, or .xml so their type can be detected.");

                normalized.Add(new ComponentIncludeRequest
                {
                    Kind = kind,
                    Url = url,
                    ExternalType = externalType
                });
                continue;
            }

            if (kind == "resource")
            {
                var resourceName = include.ResourceName?.Trim();
                if (resourceName is null || !resourceNames.Contains(resourceName))
                    throw new ComponentRequestException(
                        "Each local include must reference a resource in this component.");

                normalized.Add(new ComponentIncludeRequest
                {
                    Kind = kind,
                    ResourceName = resourceName,
                    ExternalType = null
                });
                continue;
            }

            throw new ComponentRequestException("Include kind must be external or resource.");
        }

        return normalized;
    }

    private sealed record ComponentTables(
        string Components,
        string ComponentTypes,
        string Resources,
        string ComponentResources,
        string Includes,
        string ComponentIncludes,
        bool HasPrice);

    private sealed class StoredResource
    {
        public Guid ResourceId { get; set; }
        public string ResourceBody { get; set; } = string.Empty;
        public bool IsShared { get; set; }
    }
}

public sealed class ComponentRequestException : Exception
{
    public ComponentRequestException(string message) : base(message)
    {
    }
}

public sealed class ComponentConflictException : Exception
{
    public ComponentConflictException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
