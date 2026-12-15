SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Resources', N'U') IS NOT NULL
       AND COL_LENGTH(N'dbo.Resources', N'IsShared') IS NULL
    BEGIN
            EXEC(N'ALTER TABLE dbo.Resources
                ADD IsShared bit NOT NULL
                    CONSTRAINT DF_Resources_IsShared DEFAULT (0) WITH VALUES;');
            EXEC(N'UPDATE dbo.Resources
                SET Version = 1
                WHERE Version IS NULL;
                UPDATE dbo.Resources
                SET IsShared = 1
                WHERE IsActive = 1 AND IsDeleted = 0;');
    END;

    IF OBJECT_ID(N'dbo.su_Resources', N'U') IS NOT NULL
       AND COL_LENGTH(N'dbo.su_Resources', N'IsShared') IS NULL
    BEGIN
            EXEC(N'ALTER TABLE dbo.su_Resources
                ADD IsShared bit NOT NULL
                    CONSTRAINT DF_su_Resources_IsShared DEFAULT (0) WITH VALUES;');
            EXEC(N'UPDATE dbo.su_Resources
                SET Version = 1
                WHERE Version IS NULL;
                UPDATE dbo.su_Resources
                SET IsShared = 1
                WHERE IsActive = 1 AND IsDeleted = 0;');
    END;

    IF OBJECT_ID(N'dbo.Resources', N'U') IS NOT NULL
        EXEC(N'UPDATE dbo.Resources SET Version = 1 WHERE Version IS NULL OR Version < 1;');

    IF OBJECT_ID(N'dbo.su_Resources', N'U') IS NOT NULL
        EXEC(N'UPDATE dbo.su_Resources SET Version = 1 WHERE Version IS NULL OR Version < 1;');

    IF OBJECT_ID(N'dbo.Resources', N'U') IS NULL
       AND OBJECT_ID(N'dbo.su_Resources', N'U') IS NULL
    BEGIN
            THROW 50002, 'Neither dbo.Resources nor dbo.su_Resources exists in the current database.', 1;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
