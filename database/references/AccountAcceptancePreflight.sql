-- Run with Windows Authentication on QUYTAMMM\QUYTAM, with SIMSDb selected.
-- This batch inventories the target, writes a new full backup and verifies its checksums.
SET NOCOUNT ON;

IF ISNULL(CONVERT(nvarchar(128), SERVERPROPERTY('MachineName')), N'') <> N'QUYTAMMM'
    OR ISNULL(CONVERT(nvarchar(128), SERVERPROPERTY('InstanceName')), N'') <> N'QUYTAM'
    OR DB_NAME() <> N'SIMSDb'
    THROW 51000, 'Unexpected instance or database. Select QUYTAMMM\QUYTAM / SIMSDb.', 1;

SELECT CONVERT(nvarchar(128), SERVERPROPERTY('ServerName')) AS ServerName,
       d.name AS DatabaseName, d.state_desc, d.recovery_model_desc, d.is_read_only,
       d.collation_name, d.compatibility_level, SYSUTCDATETIME() AS ObservedUtc
FROM sys.databases AS d
WHERE d.database_id = DB_ID();

IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT MigrationId, ProductVersion FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;';
ELSE
    SELECT N'EF history is absent or not visible to this login' AS HistoryStatus;

SELECT s.name AS SchemaName, t.name AS TableName, SUM(p.rows) AS ApproximateRows
FROM sys.tables AS t
JOIN sys.schemas AS s ON s.schema_id = t.schema_id
JOIN sys.partitions AS p ON p.object_id = t.object_id AND p.index_id IN (0, 1)
WHERE t.is_ms_shipped = 0
GROUP BY s.name, t.name
ORDER BY s.name, t.name;

SELECT t.name AS WorkflowTable, i.name AS IndexName, i.is_unique, i.is_disabled, i.filter_definition
FROM sys.tables AS t
JOIN sys.indexes AS i ON i.object_id = t.object_id AND i.index_id > 0
WHERE t.schema_id = SCHEMA_ID(N'dbo') AND t.name IN
    (N'AccountAccessRequests', N'AccountAccessRequestEvents', N'PasswordResetRequests',
     N'PasswordResetRequestEvents', N'EmailDeliveries')
ORDER BY t.name, i.index_id;

DECLARE @folder nvarchar(4000) = CONVERT(nvarchar(4000), SERVERPROPERTY('InstanceDefaultBackupPath'));
IF NULLIF(@folder, N'') IS NULL
    THROW 51001, 'SQL Server did not return its default backup directory.', 1;

DECLARE @label nvarchar(128) = N'SIMSDb_account_acceptance_' + CONVERT(nvarchar(36), NEWID());
DECLARE @file nvarchar(4000) = @folder + CASE WHEN RIGHT(@folder, 1) = N'\' THEN N'' ELSE N'\' END + @label + N'.bak';
SELECT @file AS PlannedBackupFile;

BEGIN TRY
    BACKUP DATABASE [SIMSDb] TO DISK = @file
        WITH COPY_ONLY, CHECKSUM, STOP_ON_ERROR, NOINIT, NOFORMAT, MEDIANAME = @label, NAME = @label;
    RESTORE VERIFYONLY FROM DISK = @file WITH FILE = 1, MEDIANAME = @label, CHECKSUM, STOP_ON_ERROR;
    SELECT N'BACKUP_VERIFIED' AS Result, @file AS VerifiedBackupFile, SYSUTCDATETIME() AS VerifiedUtc;
END TRY
BEGIN CATCH
    THROW;
END CATCH;
