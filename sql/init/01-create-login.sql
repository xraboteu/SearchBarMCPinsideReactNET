-- Création du login read-only pour MCP Server .NET
IF NOT EXISTS (SELECT * FROM sys.server_principals WHERE name = 'mcp_ro')
BEGIN
    CREATE LOGIN mcp_ro WITH PASSWORD = 'ReadOnly@Pass123';
END
GO

-- Attendre que la base AdventureWorks2022 existe
IF DB_ID('AdventureWorks2022') IS NOT NULL
BEGIN
    USE AdventureWorks2022;
    
    -- Créer l'utilisateur dans la base
    IF NOT EXISTS (SELECT * FROM sys.database_principals WHERE name = 'mcp_ro')
    BEGIN
        CREATE USER mcp_ro FOR LOGIN mcp_ro;
    END
    
    -- Accorder uniquement SELECT sur tous les schémas
    ALTER ROLE db_datareader ADD MEMBER mcp_ro;
    
    PRINT 'Login mcp_ro créé avec succès';
END
ELSE
BEGIN
    PRINT 'Base AdventureWorks2022 non trouvée, login sera créé après restauration';
END
GO
