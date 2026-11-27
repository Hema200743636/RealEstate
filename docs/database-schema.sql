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
GO

CREATE TABLE [AspNetRoles] (
    [Id] nvarchar(450) NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [AspNetUsers] (
    [Id] nvarchar(450) NOT NULL,
    [FullName] nvarchar(120) NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [DeactivatedAt] datetime2 NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(450) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [LostReasons] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(80) NOT NULL,
    [IsActive] bit NOT NULL,
    [SortOrder] int NOT NULL,
    CONSTRAINT [PK_LostReasons] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Projects] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(120) NOT NULL,
    [Location] nvarchar(120) NOT NULL,
    [Address] nvarchar(200) NULL,
    [Description] nvarchar(2000) NULL,
    [DeliveryDate] date NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [CreatedById] nvarchar(max) NULL,
    [UpdatedById] nvarchar(max) NULL,
    CONSTRAINT [PK_Projects] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [AspNetRoleClaims] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserClaims] (
    [Id] int NOT NULL IDENTITY,
    [UserId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserTokens] (
    [UserId] nvarchar(450) NOT NULL,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Notifications] (
    [Id] int NOT NULL IDENTITY,
    [UserId] nvarchar(450) NOT NULL,
    [Title] nvarchar(150) NOT NULL,
    [Message] nvarchar(1000) NOT NULL,
    [Url] nvarchar(300) NULL,
    [IsRead] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ReadAt] datetime2 NULL,
    CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Notifications_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Leads] (
    [Id] int NOT NULL IDENTITY,
    [FullName] nvarchar(120) NOT NULL,
    [Phone] nvarchar(30) NOT NULL,
    [Email] nvarchar(200) NULL,
    [Source] int NOT NULL,
    [Status] int NOT NULL,
    [AssignedAgentId] nvarchar(450) NULL,
    [CustomerId] nvarchar(450) NULL,
    [Notes] nvarchar(2000) NULL,
    [LostReasonId] int NULL,
    [LostReasonNotes] nvarchar(1000) NULL,
    [StatusChangedAt] datetime2 NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [CreatedById] nvarchar(max) NULL,
    [UpdatedById] nvarchar(max) NULL,
    CONSTRAINT [PK_Leads] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Leads_AspNetUsers_AssignedAgentId] FOREIGN KEY ([AssignedAgentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Leads_AspNetUsers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Leads_LostReasons_LostReasonId] FOREIGN KEY ([LostReasonId]) REFERENCES [LostReasons] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [Buildings] (
    [Id] int NOT NULL IDENTITY,
    [ProjectId] int NOT NULL,
    [Name] nvarchar(80) NOT NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [CreatedById] nvarchar(max) NULL,
    [UpdatedById] nvarchar(max) NULL,
    CONSTRAINT [PK_Buildings] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Buildings_Projects_ProjectId] FOREIGN KEY ([ProjectId]) REFERENCES [Projects] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [AgentRatings] (
    [Id] int NOT NULL IDENTITY,
    [LeadId] int NOT NULL,
    [CustomerId] nvarchar(450) NOT NULL,
    [AgentId] nvarchar(450) NOT NULL,
    [Stars] int NOT NULL,
    [Comment] nvarchar(1000) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_AgentRatings] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AgentRatings_AspNetUsers_AgentId] FOREIGN KEY ([AgentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AgentRatings_AspNetUsers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AgentRatings_Leads_LeadId] FOREIGN KEY ([LeadId]) REFERENCES [Leads] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [FollowUps] (
    [Id] int NOT NULL IDENTITY,
    [LeadId] int NOT NULL,
    [Type] int NOT NULL,
    [DueDate] date NOT NULL,
    [Notes] nvarchar(2000) NOT NULL,
    [NextFollowUpDate] date NULL,
    [IsCompleted] bit NOT NULL,
    [CompletedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [CreatedById] nvarchar(max) NULL,
    [UpdatedById] nvarchar(max) NULL,
    CONSTRAINT [PK_FollowUps] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_FollowUps_Leads_LeadId] FOREIGN KEY ([LeadId]) REFERENCES [Leads] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [LeadActivities] (
    [Id] int NOT NULL IDENTITY,
    [LeadId] int NOT NULL,
    [Type] int NOT NULL,
    [Title] nvarchar(300) NOT NULL,
    [Description] nvarchar(2000) NULL,
    [OldStatus] int NULL,
    [NewStatus] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedById] nvarchar(max) NULL,
    [CreatedByName] nvarchar(max) NULL,
    CONSTRAINT [PK_LeadActivities] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_LeadActivities_Leads_LeadId] FOREIGN KEY ([LeadId]) REFERENCES [Leads] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Floors] (
    [Id] int NOT NULL IDENTITY,
    [BuildingId] int NOT NULL,
    [Number] int NOT NULL,
    [Name] nvarchar(80) NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [CreatedById] nvarchar(max) NULL,
    [UpdatedById] nvarchar(max) NULL,
    CONSTRAINT [PK_Floors] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Floors_Buildings_BuildingId] FOREIGN KEY ([BuildingId]) REFERENCES [Buildings] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [Units] (
    [Id] int NOT NULL IDENTITY,
    [FloorId] int NOT NULL,
    [UnitNumber] nvarchar(30) NOT NULL,
    [UnitType] int NOT NULL,
    [FinishingType] int NOT NULL,
    [Status] int NOT NULL,
    [Price] decimal(18,2) NOT NULL,
    [Area] decimal(10,2) NOT NULL,
    [Bedrooms] int NOT NULL,
    [Bathrooms] int NOT NULL,
    [DeliveryDate] date NULL,
    [Description] nvarchar(2000) NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [CreatedById] nvarchar(max) NULL,
    [UpdatedById] nvarchar(max) NULL,
    CONSTRAINT [PK_Units] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Units_Floors_FloorId] FOREIGN KEY ([FloorId]) REFERENCES [Floors] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [Favorites] (
    [Id] int NOT NULL IDENTITY,
    [CustomerId] nvarchar(450) NOT NULL,
    [UnitId] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Favorites] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Favorites_AspNetUsers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Favorites_Units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [Units] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [LeadInterests] (
    [Id] int NOT NULL IDENTITY,
    [LeadId] int NOT NULL,
    [UnitId] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_LeadInterests] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_LeadInterests_Leads_LeadId] FOREIGN KEY ([LeadId]) REFERENCES [Leads] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_LeadInterests_Units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [Units] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [PaymentPlans] (
    [Id] int NOT NULL IDENTITY,
    [UnitId] int NOT NULL,
    [Name] nvarchar(80) NOT NULL,
    [DownPaymentPercent] decimal(5,2) NOT NULL,
    [Years] int NOT NULL,
    [Frequency] int NOT NULL,
    [AnnualInterestRate] decimal(5,2) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [CreatedById] nvarchar(max) NULL,
    [UpdatedById] nvarchar(max) NULL,
    CONSTRAINT [PK_PaymentPlans] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PaymentPlans_Units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [Units] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [SiteVisits] (
    [Id] int NOT NULL IDENTITY,
    [LeadId] int NULL,
    [CustomerId] nvarchar(450) NOT NULL,
    [ProjectId] int NOT NULL,
    [UnitId] int NULL,
    [VisitDate] date NOT NULL,
    [VisitTime] time NOT NULL,
    [Status] int NOT NULL,
    [Notes] nvarchar(1000) NULL,
    [AssignedAgentId] nvarchar(450) NULL,
    [CancelledAt] datetime2 NULL,
    [CancelReason] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [CreatedById] nvarchar(max) NULL,
    [UpdatedById] nvarchar(max) NULL,
    CONSTRAINT [PK_SiteVisits] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_SiteVisits_AspNetUsers_AssignedAgentId] FOREIGN KEY ([AssignedAgentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SiteVisits_AspNetUsers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SiteVisits_Leads_LeadId] FOREIGN KEY ([LeadId]) REFERENCES [Leads] ([Id]) ON DELETE SET NULL,
    CONSTRAINT [FK_SiteVisits_Projects_ProjectId] FOREIGN KEY ([ProjectId]) REFERENCES [Projects] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SiteVisits_Units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [Units] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [UnitMedia] (
    [Id] int NOT NULL IDENTITY,
    [UnitId] int NULL,
    [ProjectId] int NULL,
    [MediaType] int NOT NULL,
    [Url] nvarchar(500) NOT NULL,
    [Title] nvarchar(120) NULL,
    [IsCover] bit NOT NULL,
    [SortOrder] int NOT NULL,
    [FileSizeBytes] bigint NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [CreatedById] nvarchar(max) NULL,
    [UpdatedById] nvarchar(max) NULL,
    CONSTRAINT [PK_UnitMedia] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_UnitMedia_Projects_ProjectId] FOREIGN KEY ([ProjectId]) REFERENCES [Projects] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_UnitMedia_Units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [Units] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_AgentRatings_AgentId] ON [AgentRatings] ([AgentId]);
GO

CREATE INDEX [IX_AgentRatings_CustomerId] ON [AgentRatings] ([CustomerId]);
GO

CREATE UNIQUE INDEX [IX_AgentRatings_LeadId_CustomerId] ON [AgentRatings] ([LeadId], [CustomerId]);
GO

CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
GO

CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;
GO

CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
GO

CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
GO

CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
GO

CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
GO

CREATE UNIQUE INDEX [IX_AspNetUsers_PhoneNumber] ON [AspNetUsers] ([PhoneNumber]) WHERE [PhoneNumber] IS NOT NULL;
GO

CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
GO

CREATE INDEX [IX_Buildings_ProjectId] ON [Buildings] ([ProjectId]);
GO

CREATE UNIQUE INDEX [IX_Favorites_CustomerId_UnitId] ON [Favorites] ([CustomerId], [UnitId]);
GO

CREATE INDEX [IX_Favorites_UnitId] ON [Favorites] ([UnitId]);
GO

CREATE INDEX [IX_Floors_BuildingId] ON [Floors] ([BuildingId]);
GO

CREATE INDEX [IX_FollowUps_DueDate] ON [FollowUps] ([DueDate]);
GO

CREATE INDEX [IX_FollowUps_LeadId] ON [FollowUps] ([LeadId]);
GO

CREATE INDEX [IX_LeadActivities_CreatedAt] ON [LeadActivities] ([CreatedAt]);
GO

CREATE INDEX [IX_LeadActivities_LeadId] ON [LeadActivities] ([LeadId]);
GO

CREATE UNIQUE INDEX [IX_LeadInterests_LeadId_UnitId] ON [LeadInterests] ([LeadId], [UnitId]);
GO

CREATE INDEX [IX_LeadInterests_UnitId] ON [LeadInterests] ([UnitId]);
GO

CREATE INDEX [IX_Leads_AssignedAgentId] ON [Leads] ([AssignedAgentId]);
GO

CREATE INDEX [IX_Leads_CustomerId] ON [Leads] ([CustomerId]);
GO

CREATE INDEX [IX_Leads_LostReasonId] ON [Leads] ([LostReasonId]);
GO

CREATE INDEX [IX_Leads_Phone] ON [Leads] ([Phone]);
GO

CREATE INDEX [IX_Leads_Status] ON [Leads] ([Status]);
GO

CREATE INDEX [IX_Notifications_CreatedAt] ON [Notifications] ([CreatedAt]);
GO

CREATE INDEX [IX_Notifications_UserId_IsRead] ON [Notifications] ([UserId], [IsRead]);
GO

CREATE INDEX [IX_PaymentPlans_UnitId] ON [PaymentPlans] ([UnitId]);
GO

CREATE INDEX [IX_SiteVisits_AssignedAgentId] ON [SiteVisits] ([AssignedAgentId]);
GO

CREATE INDEX [IX_SiteVisits_CustomerId] ON [SiteVisits] ([CustomerId]);
GO

CREATE INDEX [IX_SiteVisits_LeadId] ON [SiteVisits] ([LeadId]);
GO

CREATE INDEX [IX_SiteVisits_ProjectId] ON [SiteVisits] ([ProjectId]);
GO

CREATE INDEX [IX_SiteVisits_UnitId] ON [SiteVisits] ([UnitId]);
GO

CREATE INDEX [IX_SiteVisits_VisitDate_VisitTime] ON [SiteVisits] ([VisitDate], [VisitTime]);
GO

CREATE INDEX [IX_UnitMedia_ProjectId] ON [UnitMedia] ([ProjectId]);
GO

CREATE INDEX [IX_UnitMedia_UnitId] ON [UnitMedia] ([UnitId]);
GO

CREATE INDEX [IX_Units_Area] ON [Units] ([Area]);
GO

CREATE INDEX [IX_Units_Bedrooms] ON [Units] ([Bedrooms]);
GO

CREATE INDEX [IX_Units_FloorId] ON [Units] ([FloorId]);
GO

CREATE INDEX [IX_Units_Price] ON [Units] ([Price]);
GO

CREATE INDEX [IX_Units_Status] ON [Units] ([Status]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261127230620_InitialCreate', N'8.0.34');
GO

COMMIT;
GO

