-- Script de restauration idempotente d'AdventureWorks2022
-- Placez AdventureWorks2022.bak dans sql/backup/

IF DB_ID('AdventureWorks2022') IS NULL
BEGIN
    DECLARE @BackupPath NVARCHAR(500) = '/backup/AdventureWorks2022.bak';
    DECLARE @DataPath NVARCHAR(500);
    DECLARE @LogPath NVARCHAR(500);
    
    -- Obtenir les chemins par défaut
    SELECT @DataPath = SUBSTRING(physical_name, 1, CHARINDEX(N'master.mdf', LOWER(physical_name)) - 1)
    FROM master.sys.master_files
    WHERE database_id = 1 AND file_id = 1;
    
    SELECT @LogPath = SUBSTRING(physical_name, 1, CHARINDEX(N'mastlog.ldf', LOWER(physical_name)) - 1)
    FROM master.sys.master_files
    WHERE database_id = 1 AND file_id = 2;
    
    -- Tenter la restauration (gère l'erreur si le fichier n'existe pas)
    BEGIN TRY
        RESTORE DATABASE AdventureWorks2022
        FROM DISK = @BackupPath
        WITH MOVE 'AdventureWorks2022' TO @DataPath + 'AdventureWorks2022.mdf',
             MOVE 'AdventureWorks2022_Log' TO @LogPath + 'AdventureWorks2022_Log.ldf',
             REPLACE,
             STATS = 10;
        
        PRINT 'AdventureWorks2022 restauré avec succès';
        
        -- Créer l'utilisateur read-only après restauration
        USE AdventureWorks2022;
        IF NOT EXISTS (SELECT * FROM sys.database_principals WHERE name = 'mcp_ro')
        BEGIN
            CREATE USER mcp_ro FOR LOGIN mcp_ro;
            ALTER ROLE db_datareader ADD MEMBER mcp_ro;
            PRINT 'Utilisateur mcp_ro créé dans AdventureWorks2022';
        END
    END TRY
    BEGIN CATCH
        PRINT 'ATTENTION: Erreur lors de la restauration';
        PRINT 'Message: ' + ERROR_MESSAGE();
        PRINT 'Veuillez vérifier que AdventureWorks2022.bak est bien dans sql/backup/';
    END CATCH
END
ELSE
BEGIN
    PRINT 'AdventureWorks2022 existe déjà, restauration ignorée';
END
GO
