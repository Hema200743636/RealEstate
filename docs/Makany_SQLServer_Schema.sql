/*
    Makany - SQL Server schema
    Source of truth: src/Makany.Data/Migrations/20261127230620_InitialCreate.cs
    (EF Core 8.0.34; ASP.NET Core Identity tables included exactly as EF maps them)
    Target: SQL Server 2019 or newer.

    Run top to bottom in SSMS against an empty instance. It creates the database
    [Makany] if it does not exist, then every table, key, foreign key and index.
    If the Makany tables already exist, the script prints a message and skips
    everything instead of failing halfway. To start over, DROP DATABASE [Makany]
    and run it again. To use a different database name, change it in all three places
    it appears (DB_ID, CREATE DATABASE, USE).
*/

SET NOCOUNT ON;
GO

USE [master];
GO

IF DB_ID(N'Makany') IS NULL
BEGIN
    CREATE DATABASE [Makany];
END
GO

USE [Makany];
GO

IF OBJECT_ID(N'dbo.AspNetUsers', N'U') IS NOT NULL
BEGIN
    PRINT 'The Makany schema already exists in this database. Nothing was changed. Drop the database first to recreate it.';
    SET NOEXEC ON;
END
GO

/* ---------- AspNetRoles ---------- */
CREATE TABLE [dbo].[AspNetRoles] (
    [Id] nvarchar(450) NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY CLUSTERED ([Id] ASC)
);
GO

/* ---------- AspNetUsers ---------- */
CREATE TABLE [dbo].[AspNetUsers] (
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
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY CLUSTERED ([Id] ASC)
);
GO

/* ---------- LostReasons ---------- */
CREATE TABLE [dbo].[LostReasons] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [Name] nvarchar(80) NOT NULL,
    [IsActive] bit NOT NULL,
    [SortOrder] int NOT NULL,
    CONSTRAINT [PK_LostReasons] PRIMARY KEY CLUSTERED ([Id] ASC)
);
GO

/* ---------- Projects ---------- */
CREATE TABLE [dbo].[Projects] (
    [Id] int IDENTITY(1,1) NOT NULL,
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
    CONSTRAINT [PK_Projects] PRIMARY KEY CLUSTERED ([Id] ASC)
);
GO

/* ---------- AspNetRoleClaims ---------- */
CREATE TABLE [dbo].[AspNetRoleClaims] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[AspNetRoles] ([Id]) ON DELETE CASCADE
);
GO

/* ---------- AspNetUserClaims ---------- */
CREATE TABLE [dbo].[AspNetUserClaims] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

/* ---------- AspNetUserLogins ---------- */
CREATE TABLE [dbo].[AspNetUserLogins] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY CLUSTERED ([LoginProvider] ASC, [ProviderKey] ASC),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

/* ---------- AspNetUserRoles ---------- */
CREATE TABLE [dbo].[AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY CLUSTERED ([UserId] ASC, [RoleId] ASC),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[AspNetRoles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

/* ---------- AspNetUserTokens ---------- */
CREATE TABLE [dbo].[AspNetUserTokens] (
    [UserId] nvarchar(450) NOT NULL,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY CLUSTERED ([UserId] ASC, [LoginProvider] ASC, [Name] ASC),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

/* ---------- Notifications ---------- */
CREATE TABLE [dbo].[Notifications] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [Title] nvarchar(150) NOT NULL,
    [Message] nvarchar(1000) NOT NULL,
    [Url] nvarchar(300) NULL,
    [IsRead] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ReadAt] datetime2 NULL,
    CONSTRAINT [PK_Notifications] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Notifications_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

/* ---------- Leads ---------- */
CREATE TABLE [dbo].[Leads] (
    [Id] int IDENTITY(1,1) NOT NULL,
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
    CONSTRAINT [PK_Leads] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Leads_AspNetUsers_AssignedAgentId] FOREIGN KEY ([AssignedAgentId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Leads_AspNetUsers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Leads_LostReasons_LostReasonId] FOREIGN KEY ([LostReasonId]) REFERENCES [dbo].[LostReasons] ([Id]) ON DELETE NO ACTION
);
GO

/* ---------- Buildings ---------- */
CREATE TABLE [dbo].[Buildings] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [ProjectId] int NOT NULL,
    [Name] nvarchar(80) NOT NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [CreatedById] nvarchar(max) NULL,
    [UpdatedById] nvarchar(max) NULL,
    CONSTRAINT [PK_Buildings] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Buildings_Projects_ProjectId] FOREIGN KEY ([ProjectId]) REFERENCES [dbo].[Projects] ([Id]) ON DELETE NO ACTION
);
GO

/* ---------- AgentRatings ---------- */
CREATE TABLE [dbo].[AgentRatings] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [LeadId] int NOT NULL,
    [CustomerId] nvarchar(450) NOT NULL,
    [AgentId] nvarchar(450) NOT NULL,
    [Stars] int NOT NULL,
    [Comment] nvarchar(1000) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_AgentRatings] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_AgentRatings_AspNetUsers_AgentId] FOREIGN KEY ([AgentId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AgentRatings_AspNetUsers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AgentRatings_Leads_LeadId] FOREIGN KEY ([LeadId]) REFERENCES [dbo].[Leads] ([Id]) ON DELETE CASCADE
);
GO

/* ---------- FollowUps ---------- */
CREATE TABLE [dbo].[FollowUps] (
    [Id] int IDENTITY(1,1) NOT NULL,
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
    CONSTRAINT [PK_FollowUps] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_FollowUps_Leads_LeadId] FOREIGN KEY ([LeadId]) REFERENCES [dbo].[Leads] ([Id]) ON DELETE CASCADE
);
GO

/* ---------- LeadActivities ---------- */
CREATE TABLE [dbo].[LeadActivities] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [LeadId] int NOT NULL,
    [Type] int NOT NULL,
    [Title] nvarchar(300) NOT NULL,
    [Description] nvarchar(2000) NULL,
    [OldStatus] int NULL,
    [NewStatus] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedById] nvarchar(max) NULL,
    [CreatedByName] nvarchar(max) NULL,
    CONSTRAINT [PK_LeadActivities] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_LeadActivities_Leads_LeadId] FOREIGN KEY ([LeadId]) REFERENCES [dbo].[Leads] ([Id]) ON DELETE CASCADE
);
GO

/* ---------- Floors ---------- */
CREATE TABLE [dbo].[Floors] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [BuildingId] int NOT NULL,
    [Number] int NOT NULL,
    [Name] nvarchar(80) NULL,
    [IsDeleted] bit NOT NULL,
    [DeletedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [CreatedById] nvarchar(max) NULL,
    [UpdatedById] nvarchar(max) NULL,
    CONSTRAINT [PK_Floors] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Floors_Buildings_BuildingId] FOREIGN KEY ([BuildingId]) REFERENCES [dbo].[Buildings] ([Id]) ON DELETE NO ACTION
);
GO

/* ---------- Units ---------- */
CREATE TABLE [dbo].[Units] (
    [Id] int IDENTITY(1,1) NOT NULL,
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
    CONSTRAINT [PK_Units] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Units_Floors_FloorId] FOREIGN KEY ([FloorId]) REFERENCES [dbo].[Floors] ([Id]) ON DELETE NO ACTION
);
GO

/* ---------- Favorites ---------- */
CREATE TABLE [dbo].[Favorites] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [CustomerId] nvarchar(450) NOT NULL,
    [UnitId] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Favorites] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Favorites_AspNetUsers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Favorites_Units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Units] ([Id]) ON DELETE CASCADE
);
GO

/* ---------- LeadInterests ---------- */
CREATE TABLE [dbo].[LeadInterests] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [LeadId] int NOT NULL,
    [UnitId] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_LeadInterests] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_LeadInterests_Leads_LeadId] FOREIGN KEY ([LeadId]) REFERENCES [dbo].[Leads] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_LeadInterests_Units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Units] ([Id]) ON DELETE NO ACTION
);
GO

/* ---------- PaymentPlans ---------- */
CREATE TABLE [dbo].[PaymentPlans] (
    [Id] int IDENTITY(1,1) NOT NULL,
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
    CONSTRAINT [PK_PaymentPlans] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_PaymentPlans_Units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Units] ([Id]) ON DELETE CASCADE
);
GO

/* ---------- SiteVisits ---------- */
CREATE TABLE [dbo].[SiteVisits] (
    [Id] int IDENTITY(1,1) NOT NULL,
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
    CONSTRAINT [PK_SiteVisits] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_SiteVisits_AspNetUsers_AssignedAgentId] FOREIGN KEY ([AssignedAgentId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SiteVisits_AspNetUsers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SiteVisits_Leads_LeadId] FOREIGN KEY ([LeadId]) REFERENCES [dbo].[Leads] ([Id]) ON DELETE SET NULL,
    CONSTRAINT [FK_SiteVisits_Projects_ProjectId] FOREIGN KEY ([ProjectId]) REFERENCES [dbo].[Projects] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SiteVisits_Units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Units] ([Id]) ON DELETE NO ACTION
);
GO

/* ---------- UnitMedia ---------- */
CREATE TABLE [dbo].[UnitMedia] (
    [Id] int IDENTITY(1,1) NOT NULL,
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
    CONSTRAINT [PK_UnitMedia] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_UnitMedia_Projects_ProjectId] FOREIGN KEY ([ProjectId]) REFERENCES [dbo].[Projects] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_UnitMedia_Units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Units] ([Id]) ON DELETE CASCADE
);
GO

/* ---------- Indexes ---------- */

/* AgentRatings */
CREATE INDEX [IX_AgentRatings_AgentId] ON [dbo].[AgentRatings] ([AgentId] ASC);
GO

/* AgentRatings */
CREATE INDEX [IX_AgentRatings_CustomerId] ON [dbo].[AgentRatings] ([CustomerId] ASC);
GO

/* AgentRatings */
CREATE UNIQUE INDEX [IX_AgentRatings_LeadId_CustomerId] ON [dbo].[AgentRatings] ([LeadId] ASC, [CustomerId] ASC);
GO

/* AspNetRoleClaims */
CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [dbo].[AspNetRoleClaims] ([RoleId] ASC);
GO

/* AspNetRoles */
CREATE UNIQUE INDEX [RoleNameIndex] ON [dbo].[AspNetRoles] ([NormalizedName] ASC) WHERE [NormalizedName] IS NOT NULL;
GO

/* AspNetUserClaims */
CREATE INDEX [IX_AspNetUserClaims_UserId] ON [dbo].[AspNetUserClaims] ([UserId] ASC);
GO

/* AspNetUserLogins */
CREATE INDEX [IX_AspNetUserLogins_UserId] ON [dbo].[AspNetUserLogins] ([UserId] ASC);
GO

/* AspNetUserRoles */
CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [dbo].[AspNetUserRoles] ([RoleId] ASC);
GO

/* AspNetUsers */
CREATE INDEX [EmailIndex] ON [dbo].[AspNetUsers] ([NormalizedEmail] ASC);
GO

/* AspNetUsers */
CREATE UNIQUE INDEX [IX_AspNetUsers_PhoneNumber] ON [dbo].[AspNetUsers] ([PhoneNumber] ASC) WHERE [PhoneNumber] IS NOT NULL;
GO

/* AspNetUsers */
CREATE UNIQUE INDEX [UserNameIndex] ON [dbo].[AspNetUsers] ([NormalizedUserName] ASC) WHERE [NormalizedUserName] IS NOT NULL;
GO

/* Buildings */
CREATE INDEX [IX_Buildings_ProjectId] ON [dbo].[Buildings] ([ProjectId] ASC);
GO

/* Favorites */
CREATE UNIQUE INDEX [IX_Favorites_CustomerId_UnitId] ON [dbo].[Favorites] ([CustomerId] ASC, [UnitId] ASC);
GO

/* Favorites */
CREATE INDEX [IX_Favorites_UnitId] ON [dbo].[Favorites] ([UnitId] ASC);
GO

/* Floors */
CREATE INDEX [IX_Floors_BuildingId] ON [dbo].[Floors] ([BuildingId] ASC);
GO

/* FollowUps */
CREATE INDEX [IX_FollowUps_DueDate] ON [dbo].[FollowUps] ([DueDate] ASC);
GO

/* FollowUps */
CREATE INDEX [IX_FollowUps_LeadId] ON [dbo].[FollowUps] ([LeadId] ASC);
GO

/* LeadActivities */
CREATE INDEX [IX_LeadActivities_CreatedAt] ON [dbo].[LeadActivities] ([CreatedAt] ASC);
GO

/* LeadActivities */
CREATE INDEX [IX_LeadActivities_LeadId] ON [dbo].[LeadActivities] ([LeadId] ASC);
GO

/* LeadInterests */
CREATE UNIQUE INDEX [IX_LeadInterests_LeadId_UnitId] ON [dbo].[LeadInterests] ([LeadId] ASC, [UnitId] ASC);
GO

/* LeadInterests */
CREATE INDEX [IX_LeadInterests_UnitId] ON [dbo].[LeadInterests] ([UnitId] ASC);
GO

/* Leads */
CREATE INDEX [IX_Leads_AssignedAgentId] ON [dbo].[Leads] ([AssignedAgentId] ASC);
GO

/* Leads */
CREATE INDEX [IX_Leads_CustomerId] ON [dbo].[Leads] ([CustomerId] ASC);
GO

/* Leads */
CREATE INDEX [IX_Leads_LostReasonId] ON [dbo].[Leads] ([LostReasonId] ASC);
GO

/* Leads */
CREATE INDEX [IX_Leads_Phone] ON [dbo].[Leads] ([Phone] ASC);
GO

/* Leads */
CREATE INDEX [IX_Leads_Status] ON [dbo].[Leads] ([Status] ASC);
GO

/* Notifications */
CREATE INDEX [IX_Notifications_CreatedAt] ON [dbo].[Notifications] ([CreatedAt] ASC);
GO

/* Notifications */
CREATE INDEX [IX_Notifications_UserId_IsRead] ON [dbo].[Notifications] ([UserId] ASC, [IsRead] ASC);
GO

/* PaymentPlans */
CREATE INDEX [IX_PaymentPlans_UnitId] ON [dbo].[PaymentPlans] ([UnitId] ASC);
GO

/* SiteVisits */
CREATE INDEX [IX_SiteVisits_AssignedAgentId] ON [dbo].[SiteVisits] ([AssignedAgentId] ASC);
GO

/* SiteVisits */
CREATE INDEX [IX_SiteVisits_CustomerId] ON [dbo].[SiteVisits] ([CustomerId] ASC);
GO

/* SiteVisits */
CREATE INDEX [IX_SiteVisits_LeadId] ON [dbo].[SiteVisits] ([LeadId] ASC);
GO

/* SiteVisits */
CREATE INDEX [IX_SiteVisits_ProjectId] ON [dbo].[SiteVisits] ([ProjectId] ASC);
GO

/* SiteVisits */
CREATE INDEX [IX_SiteVisits_UnitId] ON [dbo].[SiteVisits] ([UnitId] ASC);
GO

/* SiteVisits */
CREATE INDEX [IX_SiteVisits_VisitDate_VisitTime] ON [dbo].[SiteVisits] ([VisitDate] ASC, [VisitTime] ASC);
GO

/* UnitMedia */
CREATE INDEX [IX_UnitMedia_ProjectId] ON [dbo].[UnitMedia] ([ProjectId] ASC);
GO

/* UnitMedia */
CREATE INDEX [IX_UnitMedia_UnitId] ON [dbo].[UnitMedia] ([UnitId] ASC);
GO

/* Units */
CREATE INDEX [IX_Units_Area] ON [dbo].[Units] ([Area] ASC);
GO

/* Units */
CREATE INDEX [IX_Units_Bedrooms] ON [dbo].[Units] ([Bedrooms] ASC);
GO

/* Units */
CREATE INDEX [IX_Units_FloorId] ON [dbo].[Units] ([FloorId] ASC);
GO

/* Units */
CREATE INDEX [IX_Units_Price] ON [dbo].[Units] ([Price] ASC);
GO

/* Units */
CREATE INDEX [IX_Units_Status] ON [dbo].[Units] ([Status] ASC);
GO

/* ---------- EF Core migration history ---------- */
/* Marks the initial migration as applied so that EF Core Database.Migrate()
   will not try to create these tables again if it is ever switched back on. */
IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM [dbo].[__EFMigrationsHistory] WHERE [MigrationId] = N'20261127230620_InitialCreate')
BEGIN
    INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127230620_InitialCreate', N'8.0.34');
END
GO

SET NOEXEC OFF;
GO

PRINT 'Makany schema created.';
GO
