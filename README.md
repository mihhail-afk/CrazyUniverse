## Käivitusjuhend (LocalDB ja ADO.NET)

### 1. Eeldused
- Paigaldatud .NET SDK (projektid `Core` ja `WPF`, sihtplatvorm `net8.0-windows`).
- Paigaldatud SQL Server Express LocalDB (`(localdb)\MSSQLLocalDB`) ning NuGet-pakett `Microsoft.Data.SqlClient` (versioon `5.2.2` projektides `Core` ja `WPF`).

### 2. Andmebaasi ja tabelite loomine / uuendamine
Käivita SQL-skript SQL Server Management Studios, Visual Studio SQL-redaktoris või `sqlcmd` abil instantsis `(localdb)\MSSQLLocalDB`:

```sql
IF DB_ID(N'CrazyUniverseDb') IS NULL
BEGIN
    CREATE DATABASE [CrazyUniverseDb];
END
GO

USE [CrazyUniverseDb];
GO

IF OBJECT_ID(N'dbo.Worlds', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Worlds
    (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Name NVARCHAR(150) NOT NULL,
        UpdatedAt DATETIME2 NOT NULL
    );
END
GO

IF OBJECT_ID(N'dbo.Animals', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Animals
    (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        WorldId INT NOT NULL,
        AnimalGuid UNIQUEIDENTIFIER NULL,
        Name NVARCHAR(100) NULL,
        AnimalType NVARCHAR(100) NULL,
        Energy INT NULL,
        GroupName NVARCHAR(100) NULL,
        FirePower INT NULL,
        ReincarnationCount INT NULL,
        IceArmor INT NULL,
        CreatedAt DATETIME2 NOT NULL
    );
END
ELSE
BEGIN
    IF COL_LENGTH(N'dbo.Animals', N'AnimalGuid') IS NULL
        ALTER TABLE dbo.Animals ADD AnimalGuid UNIQUEIDENTIFIER NULL;

    IF COL_LENGTH(N'dbo.Animals', N'GroupName') IS NULL
        ALTER TABLE dbo.Animals ADD GroupName NVARCHAR(100) NULL;

    IF COL_LENGTH(N'dbo.Animals', N'FirePower') IS NULL
        ALTER TABLE dbo.Animals ADD FirePower INT NULL;

    IF COL_LENGTH(N'dbo.Animals', N'ReincarnationCount') IS NULL
        ALTER TABLE dbo.Animals ADD ReincarnationCount INT NULL;

    IF COL_LENGTH(N'dbo.Animals', N'IceArmor') IS NULL
        ALTER TABLE dbo.Animals ADD IceArmor INT NULL;
END
GO