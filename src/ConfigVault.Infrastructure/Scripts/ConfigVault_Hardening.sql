-- =============================================================================
-- ConfigVault Production SQL Server Security Hardening Script
-- Database: ConfigVault (localhost, Windows Auth during setup)
-- =============================================================================
-- Run this script after applying EF Core migrations to lock down the API's
-- dedicated service account login with least-privilege permissions.
-- In particular, the API login CANNOT UPDATE or DELETE rows in dbo.AuditLogs.
-- =============================================================================

USE [ConfigVault];
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'ConfigVaultAppRole' AND type = 'R')
BEGIN
    CREATE ROLE [ConfigVaultAppRole];
END
GO

-- Standard data permissions on operational tables
GRANT SELECT, INSERT, UPDATE ON dbo.Applications     TO [ConfigVaultAppRole];
GRANT SELECT                 ON dbo.Environments     TO [ConfigVaultAppRole];
GRANT SELECT, INSERT, UPDATE ON dbo.ApplicationKeys  TO [ConfigVaultAppRole];
GRANT SELECT, INSERT, UPDATE ON dbo.Settings         TO [ConfigVaultAppRole];
GRANT SELECT, INSERT         ON dbo.SettingValues    TO [ConfigVaultAppRole];
GRANT SELECT, INSERT, UPDATE ON dbo.ApiClients       TO [ConfigVaultAppRole];
GRANT SELECT, INSERT, UPDATE ON dbo.Users            TO [ConfigVaultAppRole];
GRANT SELECT, INSERT, UPDATE ON dbo.Groups           TO [ConfigVaultAppRole];
GRANT SELECT, INSERT, DELETE ON dbo.UserGroups       TO [ConfigVaultAppRole];
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.GroupAccess TO [ConfigVaultAppRole];

-- Append-only Audit Log: SELECT and INSERT only; explicitly DENY UPDATE/DELETE
GRANT SELECT, INSERT ON dbo.AuditLogs TO [ConfigVaultAppRole];
DENY  UPDATE, DELETE ON dbo.AuditLogs TO [ConfigVaultAppRole];

-- SettingValues is immutable version history: explicitly DENY UPDATE/DELETE
DENY  UPDATE, DELETE ON dbo.SettingValues TO [ConfigVaultAppRole];
GO

-- Example: bind your IIS service account or SQL login to the role (uncomment & customize)
-- CREATE USER [DOMAIN\svc_configvault_api] FOR LOGIN [DOMAIN\svc_configvault_api];
-- ALTER ROLE [ConfigVaultAppRole] ADD MEMBER [DOMAIN\svc_configvault_api];
-- GO
