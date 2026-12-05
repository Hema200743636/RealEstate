# Makany - setup and operations

Everything needed to run, configure, seed and deploy Makany. The product description is in the
[README](../README.md).

## Requirements

- .NET 8 SDK
- SQL Server (LocalDB is fine) for the default setup, or nothing at all with the SQLite switch

## 1. Running it locally

### Option A - SQL Server (default)

```bash
cd src/Makany.Web
dotnet run
```

The connection string lives in `appsettings.json` under `ConnectionStrings:DefaultConnection` and
defaults to `(localdb)\MSSQLLocalDB`. On first start the app applies the EF migration
(`src/Makany.Data/Migrations`) and seeds demo data. The site opens on <http://localhost:5080>.

To point it at another server, edit that connection string or set an environment variable:

```bash
ConnectionStrings__DefaultConnection="Server=.;Database=Makany;Trusted_Connection=True;TrustServerCertificate=True" dotnet run
```

### Option B - SQLite (no server needed)

```bash
cd src/Makany.Web
Database__Provider=Sqlite dotnet run
```

This uses `ConnectionStrings:Sqlite` (`Data Source=makany.db`), creates the schema with
`EnsureCreated` and seeds the same demo data. Handy for a quick look or for CI.

## 2. Creating the database from the SQL script

`docs/Makany_SQLServer_Schema.sql` is the full schema as plain SQL Server DDL: the 22 application
tables plus the Identity tables, every primary key, 30 foreign keys, 42 indexes, and the
`__EFMigrationsHistory` row, so EF treats the database as already migrated. Use it when the
database should be created by a DBA or a hosting panel instead of by the app.

1. Open the script in SSMS against the target instance and run it top to bottom. It creates the
   `Makany` database when it is missing, and prints a message and does nothing when the tables
   already exist. To start over, `DROP DATABASE [Makany]` and run it again.
2. Set `Database:InitializeOnStartup` to `false` in `appsettings.json`, or set
   `Database__InitializeOnStartup=false` in the environment, so the app does not create or migrate
   anything on start.
3. The script is schema only. To load the demo data, set `Database:InitializeOnStartup` back to
   `true` for one start, then to `false` again.

**Hosted databases.** A hosted panel usually hands you a database that already exists and a login
already scoped to it, so the instance-level statements in the script (`USE [master]`, the `DB_ID`
check, `CREATE DATABASE [Makany]`, `USE [Makany]`) have to go. Strip those and run the rest in the
panel's SQL runner; tables, keys, indexes and the migration-history row are unchanged.

## 3. Configuration

Nothing secret is committed. Every value comes from configuration or the environment.

| Setting | Environment variable | Meaning |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | SQL Server connection string. |
| `Database:Provider` | `Database__Provider` | `SqlServer` (default) or `Sqlite`. |
| `Database:InitializeOnStartup` | `Database__InitializeOnStartup` | Apply migrations / `EnsureCreated` and seed on start. Set to `false` when the schema is created by the SQL script. |
| `Smtp:Host` | `Smtp__Host` | SMTP server. Unset means no mail is sent. |
| `Smtp:Port` | `Smtp__Port` | Defaults to 587. |
| `Smtp:User` | `Smtp__User` | SMTP user name. Leave empty for a relay that needs no login. |
| `Smtp:Password` | `Smtp__Password` | SMTP password or app password. |
| `Smtp:From` | `Smtp__From` | Sender address, for example `no-reply@example.com`. |
| `Smtp:EnableSsl` | `Smtp__EnableSsl` | Defaults to `true`. |
| `Seed:AdminPassword` | `Seed__AdminPassword` | Password for the seeded admin account. |
| `DataProtection:KeysPath` | `DataProtection__KeysPath` | Where the DataProtection keys are stored. |
| `Demo:ShowAccounts` | `Demo__ShowAccounts` | Show the demo account list on the login page. On in Development, off otherwise unless set to `true`. |

Nested keys use `__` in environment variables, which is what a hosting panel's environment-variable
screen expects.

## 4. Password reset and SMTP

When `Smtp:Host` and `Smtp:From` are set, "Forgot password" emails the reset link (always an
`https` URL) and the confirmation page shows only the generic message. Without SMTP the local build
keeps showing the link on the confirmation page, which is what the practice setup does.

Gmail works with an app password: host `smtp.gmail.com`, port `587`, SSL on, user and from set to
the Gmail address, password set to the 16-character app password. A hosting panel that also offers
its own SMTP relay can be used the same way.

## 5. Seeding and demo accounts

Seeding runs when `Database:InitializeOnStartup` is `true` and only creates what is missing: roles,
the six demo accounts, and demo catalogue data when there are no projects yet.

| Role     | Email                        | Password      |
|----------|------------------------------|---------------|
| Admin    | admin@makany.local           | Admin@123     |
| Manager  | manager@makany.local         | Staff@123     |
| Sales    | sara.sales@makany.local      | Staff@123     |
| Sales    | omar.sales@makany.local      | Staff@123     |
| Customer | customer@makany.local        | Customer@123  |
| Customer | mona.customer@makany.local   | Customer@123  |

Seed content: 5 projects, 160 units, 2 payment plans per unit, media (images and floor plans), 12
leads with visits, follow-ups and activities, favourites, notifications and one agent rating.

**Seeded admin password.** `Seed__AdminPassword` overrides the demo `Admin@123` (6 or more
characters, at least one digit). It only affects the account when seeding creates it; an account
that already exists keeps its password, so change it through the app instead.

**Key storage.** DataProtection keys are written to `App_Data/keys` with the application name
`Makany` (`DataProtection__KeysPath` moves them). Keep that folder between deployments, otherwise
password reset links and sign-in cookies stop working after a restart.

## 6. Migrations

```bash
dotnet tool restore
dotnet ef migrations add <Name> -p src/Makany.Data -s src/Makany.Web
dotnet ef database update -p src/Makany.Data -s src/Makany.Web
```

## 7. Project layout

```
Makany.sln
src/
  Makany.Domain/          entities, enums, role constants, audit + soft delete
  Makany.Data/            DbContext, migrations, demo seeder
  Makany.Web/             MVC app
    Areas/Admin/                 admin controllers + views (catalogue, media, users)
    Controllers/                 Home, Account, Units, Favorites, Visits, Leads, Dashboard, Ratings, Notifications
    Services/                    search, payment calculator, leads, visits, ratings, media storage,
                                 notifications, dashboard aggregation, UI helpers
    ViewModels/                  view models per feature (no entities passed straight to views)
    Views/                       Razor views, shared layout, partials
    wwwroot/                     css design system, site.js, icon sprite, placeholder art
docs/
  Makany_SQLServer_Schema.sql    full schema script (see section 2)
  database-schema.md             table-by-table reference
  test-scenarios.md              manual test script
  what-was-built.md              build notes and the BRD permission matrix
```

Design decisions worth knowing:

- **Soft delete** on projects, buildings, floors and units (`ISoftDeletable` + global query filters).
- **Audit fields** (`CreatedAt`, `UpdatedAt`, `CreatedById`) are stamped in `SaveChanges`.
- **Ownership checks** are server side: a sales agent can only open leads assigned to them
  (`LeadService.CanAccessAsync`), a customer only their own visits, favourites and ratings.
- **Money is `decimal`** everywhere; the payment calculator is informational only and creates no
  commitment.
- **Media** is stored under `wwwroot/uploads` with a type whitelist and a 25 MB limit.
- **Notifications** are in-app only; no email, SMS or WhatsApp provider is wired.

## 8. Deployment

A .NET 8 app behind IIS, or any host that publishes an ASP.NET Core app. Two things to carry into
production:

- Set the connection string, SMTP and `DataProtection__KeysPath` through environment variables (see
  section 3), not in a committed file.
- Keep `App_Data/keys` (and `App_Data/uploads`) across deployments. On hosts that replace the site
  folder on every deploy, mark those paths as protected files in the panel.

**Deploying from GitHub on a hosting panel (as the current live site does).** Connect the
repository, branch `main`, deployment type "Build .NET app", project
`src/Makany.Web/Makany.Web.csproj`; then Pull and Build & publish. Production environment
variables for that site:

| Variable | Value |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | the panel's own connection string for the database |
| `Database__InitializeOnStartup` | `true` on the first start so the schema and demo data exist, then `false` |
| `Demo__ShowAccounts` | `false` so the login page lists no demo accounts |
| `Seed__AdminPassword` | a strong password for the seeded admin |
| `Smtp__Host`, `Smtp__Port`, `Smtp__EnableSsl` | `smtp.gmail.com`, `587`, `true` |
| `Smtp__User`, `Smtp__Password`, `Smtp__From` | the sending Gmail address and its app password |

HTTPS: a Let's Encrypt certificate can be issued from the panel's HTTPS page for a free-plan
subdomain and renews itself; enable the http-to-https redirect once the certificate is in place.

## 9. Requirement coverage (BRD)

Implemented:

- FR-01..FR-08 accounts: registration, login, password reset, role-based landing, admin user
  management, activate/deactivate, customer profile.
- FR-09..FR-15 catalogue: projects, buildings, floors, units, payment plans, unit statuses,
  soft delete.
- FR-16..FR-24 customer journey: combined search + sort + paging, available-only by default, unit
  details with media/floor plan, payment calculator, favourites, comparison.
- FR-25..FR-31 leads: automatic lead creation from customer interest and visit booking, manual
  leads, lead fields, six statuses, linking a manual lead to a customer account on registration,
  activity timeline, mandatory lost reason.
- FR-32..FR-35 visits: booking with project/date/time, no past dates, customer cancel, sales
  confirm/complete/no-show.
- FR-36..FR-38 assignment and follow-ups: assign/reassign, follow-up records, today's and overdue
  follow-up list.
- FR-39..FR-43 dashboards: sales dashboard, manager dashboard, sales analytics, lost-lead analysis,
  date-range and project filters.
- FR-44..FR-46 media: upload/manage images, videos and floor plans, file type and size
  validation, cover image and ordering - **admin only** (see section 10).
- FR-47..FR-48 notifications: in-app notifications for visit, lead assignment and unit status
  events; list and mark as read.
- NFR-12 (Arabic / RTL): the whole interface ships in English and Arabic with a language switch in
  the header, Arabic resource files, and RTL layout and typography.
- NFR-01..NFR-11: layered structure, server-side validation, Identity password hashing, CSRF tokens
  on every POST, ownership-based authorization, responsive layout, audit columns.

Not implemented / out of scope:

- **FR-49 (WhatsApp messaging)** is marked "Won't (now)" in the BRD and is not built.
- **FR-03 password reset email**: implemented and sends real mail through `IEmailSender` once
  `Smtp:Host` and `Smtp:From` are configured. Without SMTP the local build shows the reset link on
  the confirmation page.

The full BRD permission matrix per role is in `docs/what-was-built.md`.

## 10. Deviations from the BRD

1. **Marketing role removed.** As requested, only Customer, Sales, Manager and Admin exist. Every
   marketing-only capability was dropped: the Marketing media workspace and FR-44/FR-46 ownership.
   Media management itself was kept because admins need it, and it now lives under
   Admin -> Media (upload, cover, ordering, delete, validation).
2. **Agent rating added** (not in the BRD). After a lead is closed as Won or Lost, the customer can
   rate the assigned sales agent 1-5 stars with an optional comment: one rating per lead per
   customer. Ratings appear on the lead, in the sales dashboard KPI and in a manager/admin
   "Agent ratings" overview with per-agent averages. This is the only feature outside the BRD.
3. **Marketing landing redirect** (FR-05) removed with the role.

## 11. Notes and open items

- Demo images are placeholder SVGs. Replace them through Admin -> Media with real photos.
- `bin/`, `obj/` and the local SQLite file are excluded from version control.
