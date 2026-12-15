SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'dbo.Includes', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.Includes', N'ExternalType') IS NULL
BEGIN
    ALTER TABLE dbo.Includes ADD ExternalType nvarchar(10) NULL;
END;
GO

IF OBJECT_ID(N'dbo.su_Includes', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.su_Includes', N'ExternalType') IS NULL
BEGIN
    ALTER TABLE dbo.su_Includes ADD ExternalType nvarchar(10) NULL;
END;
GO

IF OBJECT_ID(N'dbo.Includes', N'U') IS NULL
   AND OBJECT_ID(N'dbo.su_Includes', N'U') IS NULL
BEGIN
    THROW 50001, 'Neither dbo.Includes nor dbo.su_Includes exists in the current database.', 1;
END;
GO
