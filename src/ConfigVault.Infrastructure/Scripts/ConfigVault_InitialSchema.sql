IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[Applications] (
        [ApplicationId] int NOT NULL IDENTITY,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(500) NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Applications] PRIMARY KEY ([ApplicationId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[AuditLogs] (
        [AuditId] bigint NOT NULL IDENTITY,
        [OccurredAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [ActorType] varchar(10) NOT NULL,
        [ActorName] nvarchar(100) NOT NULL,
        [Action] varchar(50) NOT NULL,
        [ApplicationId] int NULL,
        [EnvironmentId] int NULL,
        [Target] nvarchar(200) NULL,
        [Details] nvarchar(500) NULL,
        [IpAddress] varchar(45) NULL,
        [CorrelationId] varchar(64) NULL,
        [Success] bit NOT NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([AuditId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[Environments] (
        [EnvironmentId] int NOT NULL IDENTITY,
        [Name] nvarchar(20) NOT NULL,
        [SortOrder] int NOT NULL DEFAULT 0,
        CONSTRAINT [PK_Environments] PRIMARY KEY ([EnvironmentId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[Groups] (
        [GroupId] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Description] nvarchar(300) NULL,
        [IsSystemAdmin] bit NOT NULL DEFAULT CAST(0 AS bit),
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Groups] PRIMARY KEY ([GroupId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[Users] (
        [UserId] int NOT NULL IDENTITY,
        [UserName] nvarchar(100) NOT NULL,
        [DisplayName] nvarchar(200) NOT NULL,
        [Email] nvarchar(200) NULL,
        [PasswordHash] nvarchar(500) NULL,
        [WindowsSid] nvarchar(184) NULL,
        [MfaSecretEncrypted] varbinary(512) NULL,
        [MfaEnabled] bit NOT NULL DEFAULT CAST(0 AS bit),
        [FailedCount] int NOT NULL DEFAULT 0,
        [LockoutEndAt] datetime2 NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [LastLoginAt] datetime2 NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[ApplicationKeys] (
        [ApplicationKeyId] int NOT NULL IDENTITY,
        [ApplicationId] int NOT NULL,
        [KeyVersion] int NOT NULL,
        [WrappedKey] varbinary(512) NOT NULL,
        [CertThumbprint] nvarchar(64) NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ApplicationKeys] PRIMARY KEY ([ApplicationKeyId]),
        CONSTRAINT [FK_ApplicationKeys_Applications_ApplicationId] FOREIGN KEY ([ApplicationId]) REFERENCES [dbo].[Applications] ([ApplicationId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[ApiClients] (
        [ApiClientId] int NOT NULL IDENTITY,
        [ClientId] nvarchar(100) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [ApplicationId] int NOT NULL,
        [EnvironmentId] int NOT NULL,
        [SecretHash] varbinary(64) NULL,
        [SecretSalt] varbinary(32) NULL,
        [CertThumbprint] nvarchar(64) NULL,
        [AllowedIps] nvarchar(500) NULL,
        [ExpiresAt] datetime2 NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [LastUsedAt] datetime2 NULL,
        CONSTRAINT [PK_ApiClients] PRIMARY KEY ([ApiClientId]),
        CONSTRAINT [FK_ApiClients_Applications_ApplicationId] FOREIGN KEY ([ApplicationId]) REFERENCES [dbo].[Applications] ([ApplicationId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ApiClients_Environments_EnvironmentId] FOREIGN KEY ([EnvironmentId]) REFERENCES [dbo].[Environments] ([EnvironmentId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[Settings] (
        [SettingId] int NOT NULL IDENTITY,
        [ApplicationId] int NOT NULL,
        [EnvironmentId] int NOT NULL,
        [KeyName] nvarchar(200) NOT NULL,
        [Description] nvarchar(500) NULL,
        [ValueType] varchar(10) NOT NULL DEFAULT 'string',
        [IsSecret] bit NOT NULL DEFAULT CAST(1 AS bit),
        [IsClientVisible] bit NOT NULL DEFAULT CAST(0 AS bit),
        [CurrentVersion] int NOT NULL DEFAULT 1,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Settings] PRIMARY KEY ([SettingId]),
        CONSTRAINT [CK_Settings_ValueType] CHECK ([ValueType] IN ('string','int','bool','json','url','secret')),
        CONSTRAINT [FK_Settings_Applications_ApplicationId] FOREIGN KEY ([ApplicationId]) REFERENCES [dbo].[Applications] ([ApplicationId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Settings_Environments_EnvironmentId] FOREIGN KEY ([EnvironmentId]) REFERENCES [dbo].[Environments] ([EnvironmentId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[GroupAccess] (
        [GroupId] int NOT NULL,
        [ApplicationId] int NOT NULL,
        [EnvironmentId] int NOT NULL,
        [Role] varchar(10) NOT NULL,
        CONSTRAINT [PK_GroupAccess] PRIMARY KEY ([GroupId], [ApplicationId], [EnvironmentId]),
        CONSTRAINT [CK_GroupAccess_Role] CHECK ([Role] IN ('Viewer','Editor','Admin')),
        CONSTRAINT [FK_GroupAccess_Applications_ApplicationId] FOREIGN KEY ([ApplicationId]) REFERENCES [dbo].[Applications] ([ApplicationId]) ON DELETE CASCADE,
        CONSTRAINT [FK_GroupAccess_Environments_EnvironmentId] FOREIGN KEY ([EnvironmentId]) REFERENCES [dbo].[Environments] ([EnvironmentId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GroupAccess_Groups_GroupId] FOREIGN KEY ([GroupId]) REFERENCES [dbo].[Groups] ([GroupId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[UserGroups] (
        [UserId] int NOT NULL,
        [GroupId] int NOT NULL,
        [AssignedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_UserGroups] PRIMARY KEY ([UserId], [GroupId]),
        CONSTRAINT [FK_UserGroups_Groups_GroupId] FOREIGN KEY ([GroupId]) REFERENCES [dbo].[Groups] ([GroupId]) ON DELETE CASCADE,
        CONSTRAINT [FK_UserGroups_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE TABLE [dbo].[SettingValues] (
        [SettingValueId] bigint NOT NULL IDENTITY,
        [SettingId] int NOT NULL,
        [Version] int NOT NULL,
        [CipherValue] varbinary(max) NOT NULL,
        [Nonce] binary(12) NOT NULL,
        [AuthTag] binary(16) NOT NULL,
        [ApplicationKeyId] int NOT NULL,
        [ChangeNote] nvarchar(300) NULL,
        [CreatedBy] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_SettingValues] PRIMARY KEY ([SettingValueId]),
        CONSTRAINT [FK_SettingValues_ApplicationKeys_ApplicationKeyId] FOREIGN KEY ([ApplicationKeyId]) REFERENCES [dbo].[ApplicationKeys] ([ApplicationKeyId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SettingValues_Settings_SettingId] FOREIGN KEY ([SettingId]) REFERENCES [dbo].[Settings] ([SettingId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SettingValues_Users_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [dbo].[Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'EnvironmentId', N'Name', N'SortOrder') AND [object_id] = OBJECT_ID(N'[dbo].[Environments]'))
        SET IDENTITY_INSERT [dbo].[Environments] ON;
    EXEC(N'INSERT INTO [dbo].[Environments] ([EnvironmentId], [Name], [SortOrder])
    VALUES (1, N''DEV'', 1),
    (2, N''UAT'', 2),
    (3, N''PROD'', 3)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'EnvironmentId', N'Name', N'SortOrder') AND [object_id] = OBJECT_ID(N'[dbo].[Environments]'))
        SET IDENTITY_INSERT [dbo].[Environments] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApiClients_ApplicationId] ON [dbo].[ApiClients] ([ApplicationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ApiClients_ClientId] ON [dbo].[ApiClients] ([ClientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApiClients_EnvironmentId] ON [dbo].[ApiClients] ([EnvironmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ApplicationKeys_ApplicationId_KeyVersion] ON [dbo].[ApplicationKeys] ([ApplicationId], [KeyVersion]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Applications_Code] ON [dbo].[Applications] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_ActorName_OccurredAt] ON [dbo].[AuditLogs] ([ActorName], [OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_ApplicationId_OccurredAt] ON [dbo].[AuditLogs] ([ApplicationId], [OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_OccurredAt] ON [dbo].[AuditLogs] ([OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Environments_Name] ON [dbo].[Environments] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_GroupAccess_ApplicationId] ON [dbo].[GroupAccess] ([ApplicationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_GroupAccess_EnvironmentId] ON [dbo].[GroupAccess] ([EnvironmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Groups_Name] ON [dbo].[Groups] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Settings_ApplicationId_EnvironmentId_KeyName] ON [dbo].[Settings] ([ApplicationId], [EnvironmentId], [KeyName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Settings_EnvironmentId] ON [dbo].[Settings] ([EnvironmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SettingValues_ApplicationKeyId] ON [dbo].[SettingValues] ([ApplicationKeyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SettingValues_CreatedBy] ON [dbo].[SettingValues] ([CreatedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SettingValues_SettingId_Version] ON [dbo].[SettingValues] ([SettingId], [Version]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UserGroups_GroupId] ON [dbo].[UserGroups] ([GroupId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_UserName] ON [dbo].[Users] ([UserName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Users_WindowsSid] ON [dbo].[Users] ([WindowsSid]) WHERE [WindowsSid] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224173125_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224173125_InitialCreate', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224180827_RenameEnvironmentsToDevTestProd'
)
BEGIN
    EXEC(N'UPDATE [dbo].[Environments] SET [Name] = N''Dev''
    WHERE [EnvironmentId] = 1;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224180827_RenameEnvironmentsToDevTestProd'
)
BEGIN
    EXEC(N'UPDATE [dbo].[Environments] SET [Name] = N''Test''
    WHERE [EnvironmentId] = 2;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224180827_RenameEnvironmentsToDevTestProd'
)
BEGIN
    EXEC(N'UPDATE [dbo].[Environments] SET [Name] = N''Prod''
    WHERE [EnvironmentId] = 3;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224180827_RenameEnvironmentsToDevTestProd'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224180827_RenameEnvironmentsToDevTestProd', N'10.0.16');
END;

COMMIT;
GO

