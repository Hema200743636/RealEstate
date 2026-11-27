# Makany - Database Schema Reference

Generated from the EF Core 8 migration `InitialCreate` (`dotnet ef migrations script`), i.e. exactly
what EF Core creates in SQL Server. The app code-first model in `src/Makany.Data/MakanyDbContext.cs`
is the single source of truth; the SQL Server DDL is in `database-schema.sql`, the diagram in
`erd.png` / `erd.svg` and the mermaid source in `erd.mmd`.

Conventions: **PK** = primary key, *FK* = foreign key. All money is `decimal(18,2)`. Enums are
stored as `int`; the value lists are given per table below. Tables marked "audit" carry the
`CreatedAt / UpdatedAt / CreatedById / UpdatedById` columns, stamped automatically in
`MakanyDbContext.SaveChanges`. Tables marked "soft delete" use `IsDeleted` + `DeletedAt` with a
global query filter, so deleted rows stay in the database but disappear from the app.

## Relationships at a glance

"NO ACTION" is SQL Server's name for EF Core's `Restrict`: the parent row cannot be deleted while
children reference it. The app enforces the same rule and soft-deletes the catalogue instead.

| From | To | FK column | On delete |
|---|---|---|---|
| AspNetRoleClaims | AspNetRoles | RoleId | CASCADE |
| AspNetUserClaims | AspNetUsers | UserId | CASCADE |
| AspNetUserLogins | AspNetUsers | UserId | CASCADE |
| AspNetUserRoles | AspNetRoles | RoleId | CASCADE |
| AspNetUserRoles | AspNetUsers | UserId | CASCADE |
| AspNetUserTokens | AspNetUsers | UserId | CASCADE |
| Notifications | AspNetUsers | UserId | CASCADE |
| Leads | AspNetUsers | AssignedAgentId | NO ACTION |
| Leads | AspNetUsers | CustomerId | NO ACTION |
| Leads | LostReasons | LostReasonId | NO ACTION |
| Buildings | Projects | ProjectId | NO ACTION |
| AgentRatings | AspNetUsers | AgentId | NO ACTION |
| AgentRatings | AspNetUsers | CustomerId | NO ACTION |
| AgentRatings | Leads | LeadId | CASCADE |
| FollowUps | Leads | LeadId | CASCADE |
| LeadActivities | Leads | LeadId | CASCADE |
| Floors | Buildings | BuildingId | NO ACTION |
| Units | Floors | FloorId | NO ACTION |
| Favorites | AspNetUsers | CustomerId | CASCADE |
| Favorites | Units | UnitId | CASCADE |
| LeadInterests | Leads | LeadId | CASCADE |
| LeadInterests | Units | UnitId | NO ACTION |
| PaymentPlans | Units | UnitId | CASCADE |
| SiteVisits | AspNetUsers | AssignedAgentId | NO ACTION |
| SiteVisits | AspNetUsers | CustomerId | NO ACTION |
| SiteVisits | Leads | LeadId | SET NULL |
| SiteVisits | Projects | ProjectId | NO ACTION |
| SiteVisits | Units | UnitId | NO ACTION |
| UnitMedia | Projects | ProjectId | CASCADE |
| UnitMedia | Units | UnitId | CASCADE |

## AspNetRoles

The four roles: Admin, Manager, Sales, Customer.

| Column | Type | Null | Key |
|---|---|---|---|
| Id | nvarchar(450) | NOT NULL | PK |
| Name | nvarchar(256) | NULL |  |
| NormalizedName | nvarchar(256) | NULL |  |
| ConcurrencyStamp | nvarchar(max) | NULL |  |

Indexes: `RoleNameIndex` (unique, NormalizedName, filtered: [NormalizedName] IS NOT NULL)

## AspNetUsers

All user accounts (customers and staff), from ASP.NET Core Identity plus the app's own columns: FullName, IsActive (admin can deactivate), CreatedAt, DeactivatedAt. PhoneNumber has a unique filtered index. Passwords are stored only as PasswordHash (PBKDF2).

| Column | Type | Null | Key |
|---|---|---|---|
| Id | nvarchar(450) | NOT NULL | PK |
| FullName | nvarchar(120) | NOT NULL |  |
| IsActive | bit | NOT NULL |  |
| CreatedAt | datetime2 | NOT NULL |  |
| DeactivatedAt | datetime2 | NULL |  |
| UserName | nvarchar(256) | NULL |  |
| NormalizedUserName | nvarchar(256) | NULL |  |
| Email | nvarchar(256) | NULL |  |
| NormalizedEmail | nvarchar(256) | NULL |  |
| EmailConfirmed | bit | NOT NULL |  |
| PasswordHash | nvarchar(max) | NULL |  |
| SecurityStamp | nvarchar(max) | NULL |  |
| ConcurrencyStamp | nvarchar(max) | NULL |  |
| PhoneNumber | nvarchar(450) | NULL |  |
| PhoneNumberConfirmed | bit | NOT NULL |  |
| TwoFactorEnabled | bit | NOT NULL |  |
| LockoutEnd | datetimeoffset | NULL |  |
| LockoutEnabled | bit | NOT NULL |  |
| AccessFailedCount | int | NOT NULL |  |

Indexes: `EmailIndex` (NormalizedEmail); `IX_AspNetUsers_PhoneNumber` (unique, PhoneNumber, filtered: [PhoneNumber] IS NOT NULL); `UserNameIndex` (unique, NormalizedUserName, filtered: [NormalizedUserName] IS NOT NULL)

## LostReasons

Lookup list of reasons for losing a lead (managed by Admin).

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| Name | nvarchar(80) | NOT NULL |  |
| IsActive | bit | NOT NULL |  |
| SortOrder | int | NOT NULL |  |

## Projects *(soft delete, audit)*

Property development projects. Top of the catalogue hierarchy Project > Building > Floor > Unit. Soft-deleted (IsDeleted) so history is preserved.

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| Name | nvarchar(120) | NOT NULL |  |
| Location | nvarchar(120) | NOT NULL |  |
| Address | nvarchar(200) | NULL |  |
| Description | nvarchar(2000) | NULL |  |
| DeliveryDate | date | NULL |  |
| IsDeleted | bit | NOT NULL |  |
| DeletedAt | datetime2 | NULL |  |
| CreatedAt | datetime2 | NOT NULL |  |
| UpdatedAt | datetime2 | NULL |  |
| CreatedById | nvarchar(max) | NULL |  |
| UpdatedById | nvarchar(max) | NULL |  |

## AspNetRoleClaims

Optional per-role claims (standard Identity).

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| RoleId | nvarchar(450) | NOT NULL | FK -> AspNetRoles.Id |
| ClaimType | nvarchar(max) | NULL |  |
| ClaimValue | nvarchar(max) | NULL |  |

Indexes: `IX_AspNetRoleClaims_RoleId` (RoleId)

## AspNetUserClaims

Optional per-user claims (standard Identity).

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| UserId | nvarchar(450) | NOT NULL | FK -> AspNetUsers.Id |
| ClaimType | nvarchar(max) | NULL |  |
| ClaimValue | nvarchar(max) | NULL |  |

Indexes: `IX_AspNetUserClaims_UserId` (UserId)

## AspNetUserLogins

External login providers per user (standard Identity; unused in this build but kept by Identity).

| Column | Type | Null | Key |
|---|---|---|---|
| LoginProvider | nvarchar(450) | NOT NULL | PK |
| ProviderKey | nvarchar(450) | NOT NULL | PK |
| ProviderDisplayName | nvarchar(max) | NULL |  |
| UserId | nvarchar(450) | NOT NULL | FK -> AspNetUsers.Id |

Indexes: `IX_AspNetUserLogins_UserId` (UserId)

## AspNetUserRoles

Which users hold which roles (join table, composite key).

| Column | Type | Null | Key |
|---|---|---|---|
| UserId | nvarchar(450) | NOT NULL | PK, FK -> AspNetUsers.Id |
| RoleId | nvarchar(450) | NOT NULL | PK, FK -> AspNetRoles.Id |

Indexes: `IX_AspNetUserRoles_RoleId` (RoleId)

## AspNetUserTokens

Tokens such as password-reset tokens per user (standard Identity).

| Column | Type | Null | Key |
|---|---|---|---|
| UserId | nvarchar(450) | NOT NULL | PK, FK -> AspNetUsers.Id |
| LoginProvider | nvarchar(450) | NOT NULL | PK |
| Name | nvarchar(450) | NOT NULL | PK |
| Value | nvarchar(max) | NULL |  |

## Notifications

In-app notification for one user: visit events, lead assignment, unit status changes. Indexed on (UserId, IsRead) for the unread badge and on CreatedAt.

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| UserId | nvarchar(450) | NOT NULL | FK -> AspNetUsers.Id |
| Title | nvarchar(150) | NOT NULL |  |
| Message | nvarchar(1000) | NOT NULL |  |
| Url | nvarchar(300) | NULL |  |
| IsRead | bit | NOT NULL |  |
| CreatedAt | datetime2 | NOT NULL |  |
| ReadAt | datetime2 | NULL |  |

Indexes: `IX_Notifications_CreatedAt` (CreatedAt); `IX_Notifications_UserId_IsRead` (UserId, IsRead)

## Leads *(soft delete, audit)*

A prospect in the sales pipeline. Created manually by staff or automatically when a customer books a visit or shows interest. AssignedAgentId points at the sales agent (one at a time); CustomerId links to the customer account when one exists. LostReasonId is required by the app whenever Status becomes Lost. Soft-deleted.

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| FullName | nvarchar(120) | NOT NULL |  |
| Phone | nvarchar(30) | NOT NULL |  |
| Email | nvarchar(200) | NULL |  |
| Source | int | NOT NULL |  |
| Status | int | NOT NULL |  |
| AssignedAgentId | nvarchar(450) | NULL | FK -> AspNetUsers.Id |
| CustomerId | nvarchar(450) | NULL | FK -> AspNetUsers.Id |
| Notes | nvarchar(2000) | NULL |  |
| LostReasonId | int | NULL | FK -> LostReasons.Id |
| LostReasonNotes | nvarchar(1000) | NULL |  |
| StatusChangedAt | datetime2 | NULL |  |
| IsDeleted | bit | NOT NULL |  |
| DeletedAt | datetime2 | NULL |  |
| CreatedAt | datetime2 | NOT NULL |  |
| UpdatedAt | datetime2 | NULL |  |
| CreatedById | nvarchar(max) | NULL |  |
| UpdatedById | nvarchar(max) | NULL |  |

Indexes: `IX_Leads_AssignedAgentId` (AssignedAgentId); `IX_Leads_CustomerId` (CustomerId); `IX_Leads_LostReasonId` (LostReasonId); `IX_Leads_Phone` (Phone); `IX_Leads_Status` (Status)

Enum columns: Status: 0 New, 1 Contacted, 2 VisitScheduled, 3 Negotiation, 4 Won, 5 Lost. Source: 0 Website, 1 WalkIn, 2 Phone, 3 Referral, 4 SocialMedia, 5 Other.

## Buildings *(soft delete, audit)*

Buildings inside a project. Soft-deleted; deleting is blocked while referenced (FK Restrict).

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| ProjectId | int | NOT NULL | FK -> Projects.Id |
| Name | nvarchar(80) | NOT NULL |  |
| IsDeleted | bit | NOT NULL |  |
| DeletedAt | datetime2 | NULL |  |
| CreatedAt | datetime2 | NOT NULL |  |
| UpdatedAt | datetime2 | NULL |  |
| CreatedById | nvarchar(max) | NULL |  |
| UpdatedById | nvarchar(max) | NULL |  |

Indexes: `IX_Buildings_ProjectId` (ProjectId)

## AgentRatings

A customer's 1-5 star rating of the sales agent who handled their lead, allowed after the lead is closed (Won or Lost). Unique on (LeadId, CustomerId): one rating per lead per customer.

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| LeadId | int | NOT NULL | FK -> Leads.Id |
| CustomerId | nvarchar(450) | NOT NULL | FK -> AspNetUsers.Id |
| AgentId | nvarchar(450) | NOT NULL | FK -> AspNetUsers.Id |
| Stars | int | NOT NULL |  |
| Comment | nvarchar(1000) | NULL |  |
| CreatedAt | datetime2 | NOT NULL |  |

Indexes: `IX_AgentRatings_AgentId` (AgentId); `IX_AgentRatings_CustomerId` (CustomerId); `IX_AgentRatings_LeadId_CustomerId` (unique, LeadId, CustomerId)

## FollowUps *(audit)*

A logged call/meeting with the next follow-up date. Indexed on DueDate to power the "today and overdue" list. Cascade-deleted with the lead.

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| LeadId | int | NOT NULL | FK -> Leads.Id |
| Type | int | NOT NULL |  |
| DueDate | date | NOT NULL |  |
| Notes | nvarchar(2000) | NOT NULL |  |
| NextFollowUpDate | date | NULL |  |
| IsCompleted | bit | NOT NULL |  |
| CompletedAt | datetime2 | NULL |  |
| CreatedAt | datetime2 | NOT NULL |  |
| UpdatedAt | datetime2 | NULL |  |
| CreatedById | nvarchar(max) | NULL |  |
| UpdatedById | nvarchar(max) | NULL |  |

Indexes: `IX_FollowUps_DueDate` (DueDate); `IX_FollowUps_LeadId` (LeadId)

Enum columns: Type: 0 Call, 1 Meeting, 2 Email, 3 WhatsApp, 4 Visit, 5 Other.

## LeadActivities

One entry of the lead timeline: creation, status changes (OldStatus/NewStatus), assignment, follow-ups, visits and notes. Cascade-deleted with the lead; indexed on CreatedAt.

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| LeadId | int | NOT NULL | FK -> Leads.Id |
| Type | int | NOT NULL |  |
| Title | nvarchar(300) | NOT NULL |  |
| Description | nvarchar(2000) | NULL |  |
| OldStatus | int | NULL |  |
| NewStatus | int | NULL |  |
| CreatedAt | datetime2 | NOT NULL |  |
| CreatedById | nvarchar(max) | NULL |  |
| CreatedByName | nvarchar(max) | NULL |  |

Indexes: `IX_LeadActivities_CreatedAt` (CreatedAt); `IX_LeadActivities_LeadId` (LeadId)

Enum columns: Type: 0 Created, 1 StatusChanged, 2 Assigned, 3 FollowUp, 4 Visit, 5 Note, 6 Interest. OldStatus/NewStatus use the LeadStatus values.

## Floors *(soft delete, audit)*

Floors inside a building. Number 0 means ground floor. Soft-deleted.

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| BuildingId | int | NOT NULL | FK -> Buildings.Id |
| Number | int | NOT NULL |  |
| Name | nvarchar(80) | NULL |  |
| IsDeleted | bit | NOT NULL |  |
| DeletedAt | datetime2 | NULL |  |
| CreatedAt | datetime2 | NOT NULL |  |
| UpdatedAt | datetime2 | NULL |  |
| CreatedById | nvarchar(max) | NULL |  |
| UpdatedById | nvarchar(max) | NULL |  |

Indexes: `IX_Floors_BuildingId` (BuildingId)

## Units *(soft delete, audit)*

The sellable item: an apartment, villa, office, etc. on a floor. Indexed on Status, Price, Area and Bedrooms because these are the main customer search filters. Soft-deleted. DisplayName is computed in code and not stored.

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| FloorId | int | NOT NULL | FK -> Floors.Id |
| UnitNumber | nvarchar(30) | NOT NULL |  |
| UnitType | int | NOT NULL |  |
| FinishingType | int | NOT NULL |  |
| Status | int | NOT NULL |  |
| Price | decimal(18,2) | NOT NULL |  |
| Area | decimal(10,2) | NOT NULL |  |
| Bedrooms | int | NOT NULL |  |
| Bathrooms | int | NOT NULL |  |
| DeliveryDate | date | NULL |  |
| Description | nvarchar(2000) | NULL |  |
| IsDeleted | bit | NOT NULL |  |
| DeletedAt | datetime2 | NULL |  |
| CreatedAt | datetime2 | NOT NULL |  |
| UpdatedAt | datetime2 | NULL |  |
| CreatedById | nvarchar(max) | NULL |  |
| UpdatedById | nvarchar(max) | NULL |  |

Indexes: `IX_Units_Area` (Area); `IX_Units_Bedrooms` (Bedrooms); `IX_Units_FloorId` (FloorId); `IX_Units_Price` (Price); `IX_Units_Status` (Status)

Enum columns: UnitType: 0 Apartment, 1 Villa, 2 Townhouse, 3 Duplex, 4 Studio, 5 Office, 6 Shop. Status: 0 Available, 1 Reserved, 2 Sold. FinishingType: 0 Finished, 1 SemiFinished, 2 CoreAndShell.

## Favorites

A unit saved by a customer. Unique on (CustomerId, UnitId). Cascade-deleted with either side.

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| CustomerId | nvarchar(450) | NOT NULL | FK -> AspNetUsers.Id |
| UnitId | int | NOT NULL | FK -> Units.Id |
| CreatedAt | datetime2 | NOT NULL |  |

Indexes: `IX_Favorites_CustomerId_UnitId` (unique, CustomerId, UnitId); `IX_Favorites_UnitId` (UnitId)

## LeadInterests

Many-to-many link between a lead and the units it is interested in. Unique on (LeadId, UnitId) so the same unit cannot be added twice.

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| LeadId | int | NOT NULL | FK -> Leads.Id |
| UnitId | int | NOT NULL | FK -> Units.Id |
| CreatedAt | datetime2 | NOT NULL |  |

Indexes: `IX_LeadInterests_LeadId_UnitId` (unique, LeadId, UnitId); `IX_LeadInterests_UnitId` (UnitId)

## PaymentPlans *(audit)*

Payment options offered for a unit (down payment %, years, frequency, interest). Deleted with their unit (Cascade). PeriodsPerYear is computed from Frequency in code and not stored.

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| UnitId | int | NOT NULL | FK -> Units.Id |
| Name | nvarchar(80) | NOT NULL |  |
| DownPaymentPercent | decimal(5,2) | NOT NULL |  |
| Years | int | NOT NULL |  |
| Frequency | int | NOT NULL |  |
| AnnualInterestRate | decimal(5,2) | NOT NULL |  |
| CreatedAt | datetime2 | NOT NULL |  |
| UpdatedAt | datetime2 | NULL |  |
| CreatedById | nvarchar(max) | NULL |  |
| UpdatedById | nvarchar(max) | NULL |  |

Indexes: `IX_PaymentPlans_UnitId` (UnitId)

Enum columns: Frequency: 0 Monthly, 1 Quarterly, 2 Yearly.

## SiteVisits *(audit)*

A booked site visit. If the lead is deleted the visit survives (LeadId set to NULL); the customer, project, unit and agent rows cannot be deleted while a visit references them (Restrict). Indexed on (VisitDate, VisitTime).

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| LeadId | int | NULL | FK -> Leads.Id |
| CustomerId | nvarchar(450) | NOT NULL | FK -> AspNetUsers.Id |
| ProjectId | int | NOT NULL | FK -> Projects.Id |
| UnitId | int | NULL | FK -> Units.Id |
| VisitDate | date | NOT NULL |  |
| VisitTime | time | NOT NULL |  |
| Status | int | NOT NULL |  |
| Notes | nvarchar(1000) | NULL |  |
| AssignedAgentId | nvarchar(450) | NULL | FK -> AspNetUsers.Id |
| CancelledAt | datetime2 | NULL |  |
| CancelReason | nvarchar(max) | NULL |  |
| CreatedAt | datetime2 | NOT NULL |  |
| UpdatedAt | datetime2 | NULL |  |
| CreatedById | nvarchar(max) | NULL |  |
| UpdatedById | nvarchar(max) | NULL |  |

Indexes: `IX_SiteVisits_AssignedAgentId` (AssignedAgentId); `IX_SiteVisits_CustomerId` (CustomerId); `IX_SiteVisits_LeadId` (LeadId); `IX_SiteVisits_ProjectId` (ProjectId); `IX_SiteVisits_UnitId` (UnitId); `IX_SiteVisits_VisitDate_VisitTime` (VisitDate, VisitTime)

Enum columns: Status: 0 Pending, 1 Confirmed, 2 Completed, 3 Cancelled, 4 NoShow.

## UnitMedia *(audit)*

Images, videos, floor plans and 360 tour scenes attached to a unit or a project. IsCover marks the cover image; SortOrder controls gallery order. Cascade-deleted with the parent.

| Column | Type | Null | Key |
|---|---|---|---|
| Id | int IDENTITY | NOT NULL | PK |
| UnitId | int | NULL | FK -> Units.Id |
| ProjectId | int | NULL | FK -> Projects.Id |
| MediaType | int | NOT NULL |  |
| Url | nvarchar(500) | NOT NULL |  |
| Title | nvarchar(120) | NULL |  |
| IsCover | bit | NOT NULL |  |
| SortOrder | int | NOT NULL |  |
| FileSizeBytes | bigint | NULL |  |
| CreatedAt | datetime2 | NOT NULL |  |
| UpdatedAt | datetime2 | NULL |  |
| CreatedById | nvarchar(max) | NULL |  |
| UpdatedById | nvarchar(max) | NULL |  |

Indexes: `IX_UnitMedia_ProjectId` (ProjectId); `IX_UnitMedia_UnitId` (UnitId)

Enum columns: MediaType: 0 Image, 1 Video, 2 FloorPlan, 3 Tour360.
