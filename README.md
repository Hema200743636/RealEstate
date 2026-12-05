# Makany

A real estate sales platform built with ASP.NET Core 8 MVC, EF Core and ASP.NET Core Identity.

It covers the whole journey: a customer searches units, saves favorites, compares, books a site
visit and rates the agent who handled the deal; a sales agent works the lead pipeline and
follow-ups; a manager watches dashboards, analytics and lost-lead analysis; an admin runs the
catalogue, the media, the users and the lookup data.

Roles: **Customer, Sales, Manager, Admin**. (The BRD also had a Marketing role; it is intentionally
not part of this build - see "Deviations from the BRD" below.)

---

## 1. Running it

Requirements: .NET 8 SDK. SQL Server (LocalDB is fine) for the default setup, or nothing at all if
you use the SQLite switch.

### Option A - SQL Server (default)

```bash
cd src/Makany.Web
dotnet run
```

The connection string lives in `appsettings.json` under `ConnectionStrings:DefaultConnection` and
defaults to `(localdb)\MSSQLLocalDB`. On first start the app applies the EF migration
(`src/Makany.Data/Migrations`) and seeds demo data. The site opens on
<http://localhost:5080>.

To point it at another server, edit that connection string or set an environment variable:

```bash
ConnectionStrings__DefaultConnection="Server=.;Database=Makany;Trusted_Connection=True;TrustServerCertificate=True" dotnet run
```

### Create the database from the SQL script

`docs/Makany_SQLServer_Schema.sql` is the full schema as plain SQL Server DDL: the 22 application
tables plus the Identity tables, every primary key, 30 foreign keys, 42 indexes, and the
`__EFMigrationsHistory` row, so EF treats the database as already migrated. Use it when the
database should be created by a DBA instead of by the app.

1. Open the script in SSMS against the target instance and run it top to bottom. It creates the
   `Makany` database when it is missing and prints a message and does nothing when the tables
   already exist. To start over, `DROP DATABASE [Makany]` and run it again.
2. Set `Database:InitializeOnStartup` to `false` in `appsettings.json`, or set
   `Database__InitializeOnStartup=false` in the environment, so the app does not create or migrate
   anything on start.
3. The script is schema only. To load the demo data, set `Database:InitializeOnStartup` back to
   `true` for one start, then to `false` again.

### Option B - SQLite (no server needed)

```bash
cd src/Makany.Web
Database__Provider=Sqlite dotnet run
```

This uses `ConnectionStrings:Sqlite` (`Data Source=makany.db`), creates the schema with
`EnsureCreated` and seeds the same demo data. Handy for a quick look or for CI.

### Email, seeded admin password and key storage

None of this is committed. Every value comes from configuration or the environment.

| Setting | Environment variable | Meaning |
| --- | --- | --- |
| `Smtp:Host` | `Smtp__Host` | SMTP server. Unset means no mail is sent. |
| `Smtp:Port` | `Smtp__Port` | Defaults to 587. |
| `Smtp:User` | `Smtp__User` | SMTP user name. Leave empty for a relay that needs no login. |
| `Smtp:Password` | `Smtp__Password` | SMTP password or app password. |
| `Smtp:From` | `Smtp__From` | Sender address, for example `no-reply@example.com`. |
| `Smtp:EnableSsl` | `Smtp__EnableSsl` | Defaults to `true`. |
| `Seed:AdminPassword` | `Seed__AdminPassword` | Password for the seeded admin account. |
| `DataProtection:KeysPath` | `DataProtection__KeysPath` | Where the DataProtection keys are stored. |
| `Demo:ShowAccounts` | `Demo__ShowAccounts` | Show the demo account list on the login page. On in Development, off otherwise unless set to `true`. |

**Password reset.** When `Smtp:Host` and `Smtp:From` are set, Forgot password emails the reset
link (always an `https` URL) and the confirmation page shows only the generic message. Without
SMTP the local build keeps showing the link on the confirmation page, which is what the practice
setup does.

**Seeded admin password.** `Seed__AdminPassword` overrides the demo `Admin@123` (6 or more
characters, at least one digit). Seeding only runs when `Database:InitializeOnStartup` is `true`,
so a deployment that creates the schema with the SQL script and sets it to `false` never creates
demo accounts at all.

**Key storage.** DataProtection keys are written to `App_Data/keys` with the application name
`Makany` (`DataProtection__KeysPath` moves them). Keep that folder between deployments so
password reset links and sign-in cookies stay valid after a restart.

### Demo accounts

| Role     | Email                        | Password      |
|----------|------------------------------|---------------|
| Admin    | admin@makany.local           | Admin@123     |
| Manager  | manager@makany.local         | Staff@123     |
| Sales    | sara.sales@makany.local      | Staff@123     |
| Sales    | omar.sales@makany.local      | Staff@123     |
| Customer | customer@makany.local        | Customer@123  |
| Customer | mona.customer@makany.local   | Customer@123  |

Seed content: 5 projects, 160 units, 2 payment plans per unit, media (images and floor plans), 12 leads with visits, follow-ups and activities, favorites, notifications and one agent
rating.

### Migrations

```bash
dotnet tool restore
dotnet ef migrations add <Name> -p src/Makany.Data -s src/Makany.Web
dotnet ef database update -p src/Makany.Data -s src/Makany.Web
```

---

## 2. What each role can do

| Area | Customer | Sales | Manager | Admin |
|------|----------|-------|---------|-------|
| Register / log in / reset password / own profile | yes | yes | yes | yes |
| Unit search (price, location, area, rooms, type, finishing, delivery date, sort, paging) | yes | yes | yes | yes |
| Unit details, media, floor plan | yes | yes | yes | yes |
| Payment calculator | yes | yes | yes | yes |
| Favorites, compare 2-4 units | yes | - | - | - |
| Book a site visit, view/cancel own visits | yes | - | - | - |
| Rate the sales agent after a closed deal | yes | - | - | - |
| Lead pipeline, own leads, follow-ups, timeline | - | own | all | all |
| Visit management (confirm / complete / no-show) | - | own leads | all | all |
| Sales dashboard | - | yes | yes | yes |
| Manager dashboard, sales analytics, lost-lead analysis, agent ratings overview | - | - | yes | yes |
| Assign / reassign leads, change unit status | - | - | yes | yes |
| Projects, buildings, floors, units, payment plans | - | - | - | yes |
| Media management (upload, cover, order, delete) | - | - | - | yes |
| Users and roles, lost reasons | - | - | - | yes |
| Notifications (in-app) | yes | yes | yes | yes |

Role landing pages after login follow the BRD: customer -> unit search, sales -> sales dashboard,
manager -> manager dashboard, admin -> admin panel.

---

## 3. Project layout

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
```

Design decisions worth knowing:

- **Soft delete** on projects, buildings, floors and units (`ISoftDeletable` + global query filters).
- **Audit fields** (`CreatedAt`, `UpdatedAt`, `CreatedById`) are stamped in `SaveChanges`.
- **Ownership checks** are server side: a sales agent can only open leads assigned to them
  (`LeadService.CanAccessAsync`), a customer only their own visits, favorites and ratings.
- **Money is `decimal`** everywhere; the calculator is informational only and creates no commitment.
- **Media** is stored under `wwwroot/uploads` with a type whitelist and a 25 MB limit, or referenced
- **Notifications** are in-app only; no email or WhatsApp integration is wired.

---

## 4. Requirement coverage (BRD)

Implemented:

- FR-01..FR-08 accounts: registration, login, password reset, role-based landing, admin user
  management, activate/deactivate, customer profile.
- FR-09..FR-15 catalogue: projects, buildings, floors, units, payment plans, unit statuses,
  soft delete.
- FR-16..FR-24 customer journey: combined search + sort + paging, available-only by default, unit
  details with media/floor plan, payment calculator, favorites, comparison.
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
  validation, cover image and ordering - **admin only** (see below).
- FR-47..FR-48 notifications: in-app notifications for visit, lead assignment and unit status
  events; list and mark as read.
- NFR-12 (Arabic / RTL): the whole interface ships in English and Arabic with a language
  switch in the header, Arabic resource files, and RTL layout and typography.
- NFR-01..NFR-11: layered structure, server-side validation, Identity password hashing, CSRF tokens
  on every POST, ownership-based authorization, responsive layout, audit columns.

Not implemented / out of scope:

- **FR-49 (WhatsApp messaging)** is marked "Won't (now)" in the BRD and is not built.
- **FR-03 password reset email**: the flow is implemented and sends real mail through
  `IEmailSender` once `Smtp:Host` and `Smtp:From` are configured. Without SMTP the local build
  shows the reset link on the confirmation page.

---

## 5. Deviations from the BRD

1. **Marketing role removed.** As requested, only Customer, Sales, Manager and Admin exist. Every
   marketing-only capability was dropped: the Marketing media workspace and FR-44/FR-46 ownership.
   Media management itself was kept because admins need it, and it now lives under
   Admin -> Media (upload, cover, ordering, delete, validation).
2. **Agent rating added** (not in the BRD). After a lead is closed as Won or Lost, the customer can
   rate the assigned sales agent 1-5 stars with an optional comment: one rating per lead per
   customer. Ratings appear on the lead, in the sales dashboard KPI and in a manager/admin
   "Agent ratings" overview with per-agent averages. This is the only feature outside the BRD.
3. **Marketing landing redirect** (FR-05) removed with the role.

---

## 6. Notes and open items

- The GitHub repository this was meant to extend (`Hema200743636/RealEstate`) is empty - it has no
  commits, so nothing from it was reused. Everything here is new code.
- No email, SMS or WhatsApp provider is configured.
- Demo images are placeholder SVGs. Replace them through
  Admin -> Media with real photos.
- `bin/`, `obj/` and the local SQLite file are excluded from version control.
