IF OBJECT_ID(N'[auth].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'auth') IS NULL EXEC(N'CREATE SCHEMA [auth];');
    CREATE TABLE [auth].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208094857_InitialSchema'
)
BEGIN
    IF SCHEMA_ID(N'log') IS NULL EXEC(N'CREATE SCHEMA [log];');
END;

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208094857_InitialSchema'
)
BEGIN
    IF SCHEMA_ID(N'auth') IS NULL EXEC(N'CREATE SCHEMA [auth];');
END;

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208094857_InitialSchema'
)
BEGIN
    CREATE TABLE [log].[app_log] (
        [Id] int NOT NULL IDENTITY,
        [Message] nvarchar(max) NULL,
        [MessageTemplate] nvarchar(max) NULL,
        [Level] nvarchar(128) NULL,
        [TimeStamp] datetime NOT NULL,
        [Exception] nvarchar(max) NULL,
        [LogEvent] nvarchar(max) NULL,
        CONSTRAINT [PK_app_log] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208094857_InitialSchema'
)
BEGIN
    CREATE TABLE [auth].[refresh_token] (
        [refresh_token_id] bigint NOT NULL IDENTITY,
        [emp_id] int NOT NULL,
        [token_hash] char(64) NOT NULL,
        [family_id] uniqueidentifier NOT NULL,
        [auth_mode] varchar(20) NOT NULL,
        [pw_change_required] bit NOT NULL,
        [created_at_utc] datetime2 NOT NULL,
        [expires_at_utc] datetime2 NOT NULL,
        [created_by_ip] varchar(50) NULL,
        [revoked_at_utc] datetime2 NULL,
        [revoked_by_ip] varchar(50) NULL,
        [revoked_reason] varchar(100) NULL,
        [replaced_by_token_hash] char(64) NULL,
        [row_version] rowversion NOT NULL,
        CONSTRAINT [PK_refresh_token] PRIMARY KEY ([refresh_token_id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208094857_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_app_log_TimeStamp] ON [log].[app_log] ([TimeStamp]);
END;

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208094857_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_refresh_token_emp_id_revoked_at_utc] ON [auth].[refresh_token] ([emp_id], [revoked_at_utc]);
END;

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208094857_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_refresh_token_family_id] ON [auth].[refresh_token] ([family_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208094857_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_refresh_token_token_hash] ON [auth].[refresh_token] ([token_hash]);
END;

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208094857_InitialSchema'
)
BEGIN
    INSERT INTO [auth].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208094857_InitialSchema', N'11.0.0');
END;

COMMIT;
GO

