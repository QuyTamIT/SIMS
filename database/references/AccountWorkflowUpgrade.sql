BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204161000_AddAccountAccessRequests'
)
BEGIN
    CREATE TABLE [AccountAccessRequests] (
        [Id] uniqueidentifier NOT NULL,
        [FullName] nvarchar(128) NOT NULL,
        [Email] nvarchar(254) NOT NULL,
        [NormalizedEmail] nvarchar(254) NOT NULL,
        [RequestedRole] nvarchar(32) NOT NULL,
        [AcademicCode] nvarchar(64) NOT NULL,
        [NormalizedAcademicCode] nvarchar(64) NOT NULL,
        [DepartmentId] uniqueidentifier NULL,
        [Note] nvarchar(500) NULL,
        [Status] int NOT NULL,
        [VerificationStatus] int NOT NULL,
        [VerifiedAt] datetime2 NULL,
        [VerifiedByUserId] nvarchar(450) NULL,
        [VerifiedByDisplay] nvarchar(256) NULL,
        [VerificationSummary] nvarchar(500) NULL,
        [ReviewedByUserId] nvarchar(450) NULL,
        [ReviewedByDisplay] nvarchar(256) NULL,
        [ReviewedAt] datetime2 NULL,
        [RejectionReason] nvarchar(500) NULL,
        [CreatedUserId] nvarchar(450) NULL,
        [LinkedProfileId] uniqueidentifier NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_AccountAccessRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AccountAccessRequests_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204161000_AddAccountAccessRequests'
)
BEGIN
    CREATE TABLE [AccountAccessRequestEvents] (
        [Id] uniqueidentifier NOT NULL,
        [RequestId] uniqueidentifier NOT NULL,
        [EventType] nvarchar(32) NOT NULL,
        [ActorUserId] nvarchar(450) NULL,
        [ActorDisplay] nvarchar(256) NULL,
        [Summary] nvarchar(256) NOT NULL,
        [Detail] nvarchar(1000) NULL,
        [OccurredAt] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_AccountAccessRequestEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AccountAccessRequestEvents_AccountAccessRequests_RequestId] FOREIGN KEY ([RequestId]) REFERENCES [AccountAccessRequests] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204161000_AddAccountAccessRequests'
)
BEGIN
    CREATE INDEX [IX_AccountAccessRequestEvents_RequestId_OccurredAt] ON [AccountAccessRequestEvents] ([RequestId], [OccurredAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204161000_AddAccountAccessRequests'
)
BEGIN
    CREATE INDEX [IX_AccountAccessRequests_DepartmentId] ON [AccountAccessRequests] ([DepartmentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204161000_AddAccountAccessRequests'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_AccountAccessRequests_NormalizedEmail_Pending] ON [AccountAccessRequests] ([NormalizedEmail]) WHERE [Status] = 0 AND [IsDeleted] = 0');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204161000_AddAccountAccessRequests'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_AccountAccessRequests_Role_Code_Pending] ON [AccountAccessRequests] ([RequestedRole], [NormalizedAcademicCode]) WHERE [Status] = 0 AND [IsDeleted] = 0');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204161000_AddAccountAccessRequests'
)
BEGIN
    CREATE INDEX [IX_AccountAccessRequests_Status_CreatedAt] ON [AccountAccessRequests] ([Status], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204161000_AddAccountAccessRequests'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261204161000_AddAccountAccessRequests', N'8.0.22');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204234500_AddPasswordResetRequests'
)
BEGIN
    CREATE TABLE [PasswordResetRequests] (
        [Id] uniqueidentifier NOT NULL,
        [Email] nvarchar(254) NOT NULL,
        [NormalizedEmail] nvarchar(254) NOT NULL,
        [AcademicCode] nvarchar(64) NULL,
        [NormalizedAcademicCode] nvarchar(64) NULL,
        [Note] nvarchar(500) NULL,
        [MatchedUserId] nvarchar(450) NULL,
        [Status] int NOT NULL,
        [VerificationStatus] int NOT NULL,
        [VerifiedAt] datetime2 NULL,
        [VerifiedByUserId] nvarchar(450) NULL,
        [VerifiedByDisplay] nvarchar(256) NULL,
        [VerificationSummary] nvarchar(500) NULL,
        [ReviewedByUserId] nvarchar(450) NULL,
        [ReviewedByDisplay] nvarchar(256) NULL,
        [ReviewedAt] datetime2 NULL,
        [RejectionReason] nvarchar(500) NULL,
        [SubmissionCount] int NOT NULL,
        [LastSubmittedAt] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_PasswordResetRequests] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204234500_AddPasswordResetRequests'
)
BEGIN
    CREATE TABLE [PasswordResetRequestEvents] (
        [Id] uniqueidentifier NOT NULL,
        [RequestId] uniqueidentifier NOT NULL,
        [EventType] nvarchar(32) NOT NULL,
        [ActorUserId] nvarchar(450) NULL,
        [ActorDisplay] nvarchar(256) NULL,
        [Summary] nvarchar(256) NOT NULL,
        [Detail] nvarchar(1000) NULL,
        [OccurredAt] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_PasswordResetRequestEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PasswordResetRequestEvents_PasswordResetRequests_RequestId] FOREIGN KEY ([RequestId]) REFERENCES [PasswordResetRequests] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204234500_AddPasswordResetRequests'
)
BEGIN
    CREATE INDEX [IX_PasswordResetRequestEvents_RequestId_OccurredAt] ON [PasswordResetRequestEvents] ([RequestId], [OccurredAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204234500_AddPasswordResetRequests'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PasswordResetRequests_NormalizedEmail_Pending] ON [PasswordResetRequests] ([NormalizedEmail]) WHERE [Status] = 0 AND [IsDeleted] = 0');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204234500_AddPasswordResetRequests'
)
BEGIN
    CREATE INDEX [IX_PasswordResetRequests_Status_LastSubmittedAt] ON [PasswordResetRequests] ([Status], [LastSubmittedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204234500_AddPasswordResetRequests'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261204234500_AddPasswordResetRequests', N'8.0.22');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205001000_AddEmailDeliveryLogs'
)
BEGIN
    CREATE TABLE [EmailDeliveries] (
        [Id] uniqueidentifier NOT NULL,
        [NotificationKind] int NOT NULL,
        [Status] int NOT NULL,
        [RecipientEmail] nvarchar(254) NOT NULL,
        [NormalizedRecipientEmail] nvarchar(254) NOT NULL,
        [Subject] nvarchar(256) NOT NULL,
        [Provider] nvarchar(64) NOT NULL,
        [ExternalMessageId] nvarchar(256) NULL,
        [FailureCode] nvarchar(64) NULL,
        [FailureReason] nvarchar(500) NULL,
        [TargetUserId] nvarchar(450) NULL,
        [AccessRequestId] uniqueidentifier NULL,
        [PasswordResetRequestId] uniqueidentifier NULL,
        [TriggeredByUserId] nvarchar(450) NULL,
        [TriggeredByDisplay] nvarchar(256) NULL,
        [AttemptNumber] int NOT NULL,
        [IdempotencyKey] nvarchar(128) NULL,
        [SentAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_EmailDeliveries] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205001000_AddEmailDeliveryLogs'
)
BEGIN
    CREATE INDEX [IX_EmailDeliveries_AccessRequestId_CreatedAt] ON [EmailDeliveries] ([AccessRequestId], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205001000_AddEmailDeliveryLogs'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_EmailDeliveries_IdempotencyKey_Sent] ON [EmailDeliveries] ([IdempotencyKey]) WHERE [IdempotencyKey] IS NOT NULL AND [Status] = 1 AND [IsDeleted] = 0');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205001000_AddEmailDeliveryLogs'
)
BEGIN
    CREATE INDEX [IX_EmailDeliveries_PasswordResetRequestId_CreatedAt] ON [EmailDeliveries] ([PasswordResetRequestId], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205001000_AddEmailDeliveryLogs'
)
BEGIN
    CREATE INDEX [IX_EmailDeliveries_Recipient_Kind_CreatedAt] ON [EmailDeliveries] ([NormalizedRecipientEmail], [NotificationKind], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205001000_AddEmailDeliveryLogs'
)
BEGIN
    CREATE INDEX [IX_EmailDeliveries_TargetUserId_CreatedAt] ON [EmailDeliveries] ([TargetUserId], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205001000_AddEmailDeliveryLogs'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205001000_AddEmailDeliveryLogs', N'8.0.22');
END;
GO

COMMIT;
GO

