# Makany - What Was Built and How It Works

Makany is a real estate sales platform (a CRM for a property developer). It covers the full
journey from a stranger browsing units to a closed deal: a customer searches the catalogue,
saves favorites, compares units, books a site visit and later rates the agent; a sales agent
works the lead pipeline and follow-ups; a manager watches dashboards, analytics and lost-lead
analysis; an admin runs the catalogue, media, users and lookup lists.

This document explains the architecture, each module, the roles and permission rules, and the
main flows, so you can present the system as your own work.

---

## 1. Technology stack

- **ASP.NET Core 8 MVC** - server-rendered web app (controllers, Razor views, view models).
- **Entity Framework Core 8** - code-first ORM; one migration (`InitialCreate`) creates the
  whole database.
- **ASP.NET Core Identity** - accounts, password hashing, roles, login cookies, lockout.
- **SQL Server** by default (LocalDB works), with a **SQLite** switch for running anywhere
  (`Database__Provider=Sqlite`).
- **Bootstrap 5** plus a custom CSS design system, plain JavaScript (no front-end framework,
  no build step), and a small self-written 360° panorama viewer.

## 2. Architecture

The solution is split into three projects, each with one job:

```
Makany.sln
src/
  Makany.Domain/    entities, enums, role constants, audit + soft-delete base types
  Makany.Data/      MakanyDbContext, EF migration, demo data seeder
  Makany.Web/       the MVC app
```

Why this split: the domain knows nothing about the web or the database, the data layer knows
nothing about HTTP, and the web layer composes both. A rule like "a lead always has a phone
number" lives on the entity, so it holds no matter which screen or service saves it.

Inside the web project:

- **Controllers** are thin. They check authorization, call a service, and hand a view model
  to a view. No business rules in controllers.
- **Services/** hold the business logic: `UnitSearchService`, `LeadService`, `VisitService`,
  `RatingService`, `PaymentCalculator`, `NotificationService`, `DashboardService`,
  `MediaStorage`, plus small helpers. They are registered in `Program.cs` and injected.
- **ViewModels/** are per-feature. Views never receive entity classes, so a screen can only
  show and post the fields it is supposed to (this also blocks overposting attacks).
- **Areas/Admin/** separates the admin panel (catalogue, media, users, lost reasons) from the
  customer and sales sides.

Cross-cutting design decisions:

- **Soft delete** on Projects, Buildings, Floors, Units and Leads: `IsDeleted` + `DeletedAt`
  columns plus a global EF query filter, so deleted rows vanish from the app but stay in the
  database for history.
- **Audit fields** (`CreatedAt`, `UpdatedAt`, `CreatedById`, `UpdatedById`) are stamped
  automatically in `MakanyDbContext.SaveChanges`, using the current user from
  `ICurrentUserAccessor`. No controller can forget them.
- **Every page requires login by default**: `Program.cs` sets an authorization *fallback
  policy*, and only explicitly marked pages (login, register) allow anonymous users.
- **Money is `decimal` everywhere**; the payment calculator is informational only.
- **Security basics**: Identity password hashing, CSRF tokens on every POST form, server-side
  validation mirroring the client validation, lockout after 5 failed logins, and ownership
  checks done on the server (details below).

## 3. The data model in one paragraph

The catalogue is a four-level hierarchy: **Project > Building > Floor > Unit**. A Unit carries
price, area, rooms, type, finishing and a status (Available / Reserved / Sold), and owns
**PaymentPlans** and **UnitMedia** (images, videos, floor plans, 360° scenes). The CRM side
revolves around **Leads**: a lead has a status pipeline, an assigned agent, optional link to a
customer account, a required lost reason when lost, and four child collections: **Interests**
(which units), **Activities** (the timeline), **FollowUps** and **SiteVisits**. Customers also
have **Favorites** and can leave one **AgentRating** per closed lead. **Notifications** deliver
in-app messages to every role. Accounts live in the standard **Identity tables**
(AspNetUsers extended with FullName and IsActive, plus roles). The full column-by-column
reference is in `database-schema.md` and the diagram in `erd.png`.

## 4. Roles and permission rules

Four roles: **Customer, Sales, Manager, Admin**. Permissions are enforced in three layers:

1. **Role attributes / policies** on controllers and actions. The policies are declared once in
   `Program.cs`: `AdminOnly`, `Management` (Manager + Admin), `Staff` (Sales + Manager +
   Admin), `CustomerOnly`.
2. **Ownership checks in services.** A role alone is not enough: a sales agent may only open
   leads assigned to them (`LeadService.CanAccessAsync`), a customer only sees their own
   visits, favorites and ratings. The check runs in the service layer, so it cannot be
   bypassed by calling a different action.
3. **The UI hides what you cannot do** (menu items, buttons), but this is convenience only;
   the server always re-checks.

Who can do what:

| Area | Customer | Sales | Manager | Admin |
|------|----------|-------|---------|-------|
| Register / log in / reset password / own profile | yes | yes | yes | yes |
| Unit search (price, location, area, rooms, type, finishing, delivery date, sort, paging) | yes | yes | yes | yes |
| Unit details, media, floor plan, 360° tour, payment calculator | yes | yes | yes | yes |
| Favorites, compare 2-4 units | yes | - | - | - |
| Book a site visit, view/cancel own visits | yes | - | - | - |
| Rate the agent after a closed deal | yes | - | - | - |
| Lead pipeline, follow-ups, timeline | - | own leads | all | all |
| Visit management (confirm / complete / no-show) | - | own leads | all | all |
| Sales dashboard | - | yes | yes | yes |
| Manager dashboard, analytics, lost-lead analysis, agent ratings overview | - | - | yes | yes |
| Assign / reassign leads, change unit status | - | - | yes | yes |
| Catalogue (projects, buildings, floors, units, payment plans), media, users, lost reasons | - | - | - | yes |

Only customers self-register. Staff accounts are created by the admin, and the admin can
deactivate any account (a deactivated user is signed out within five minutes by the security
stamp validator). After login each role lands on its own home: customer on unit search, sales
on the sales dashboard, manager on the manager dashboard, admin on the admin panel.

## 5. The main flows

### 5.1 Customer journey: from search to visit

1. The customer registers (name, email, unique phone, password) and lands on the unit search.
2. Search combines filters (price range, location, area, rooms, type, finishing, delivery
   date) with sorting and paging. Available units only by default.
3. A unit page shows gallery, floor plan and a 360° tour (a small panorama viewer that swaps
   scenes per room), plus the payment calculator: pick a plan, see down payment and the
   installment schedule.
4. The customer saves favorites and can compare 2-4 units side by side.
5. Booking a site visit (project, date, time; no past dates allowed) does two things at once:
   it creates the **SiteVisit** row and, through `LeadService.EnsureLeadForCustomerAsync`,
   creates or reuses a **Lead** for that customer with the interested unit attached. The
   customer never sees the lead; staff do.
6. After the deal closes (lead marked Won or Lost), the customer can rate the agent 1-5 stars
   with an optional comment. One rating per lead per customer, enforced by a unique index.

### 5.2 Sales pipeline

- Leads come from two sources: automatically (visit bookings, customer interest) or manually
  (walk-in, phone call). A manual lead can exist without an account; when that person later
  registers, `LinkUnlinkedLeadsAsync` attaches the lead to their new account by phone/email.
- The pipeline has six statuses: New, Contacted, Visit Scheduled, Negotiation, Won, Lost.
  Every status change writes a **LeadActivity** row (old status, new status, who, when), which
  builds the audit timeline on the lead page. Setting Lost requires picking a lost reason.
- Follow-ups are logged calls/meetings with a next date. The "My follow-ups" screen lists
  today's and overdue items, driven by the index on `FollowUps.DueDate`.
- Each lead has exactly one assigned agent at a time. Manager and Admin can assign or
  reassign; the reassignment is recorded on the timeline and the new agent gets a
  notification.
- The sales dashboard shows the agent's own pipeline: status counts, today's follow-ups,
  upcoming visits, won/lost counts and their average rating.

### 5.3 Visit lifecycle

Pending (customer booked) -> Confirmed (sales) -> Completed or No-show (sales after the
visit). The customer can cancel their own visit. Sales manage visits for their own leads;
Manager and Admin see all. Each transition notifies the other side.

### 5.4 Manager and admin

- Manager dashboard: team KPIs, conversion funnel, per-agent numbers.
- Sales analytics: trends over a date range, filterable by project.
- Lost-lead analysis: which lost reasons cost the most deals, so the company can fix causes
  instead of guessing.
- Agent ratings overview: per-agent averages across all closed leads.
- Admin: full CRUD over the catalogue (soft delete, so nothing breaks historically), media
  upload with type whitelist and 25 MB limit, cover image and ordering, user and role
  management, and the lost-reason lookup list.

### 5.5 Notifications

In-app only (no email/SMS provider is wired): visit booked/confirmed/cancelled, lead
assigned, unit status changed. Each user sees their list with an unread badge, backed by the
index on `(UserId, IsRead)`.

## 6. Good talking points for a presentation

- **Three-layer architecture** (Domain / Data / Web) and why rules live in services, not
  controllers.
- **Code-first database**: the C# model in `MakanyDbContext` is the single source of truth;
  the migration generates 22 tables from it (see `erd.png` and `database-schema.md`).
- **Soft delete + audit fields** as data-safety patterns, enforced globally by the DbContext.
- **Defense in depth on permissions**: fallback login policy, role policies, then ownership
  checks inside services.
- **Automatic lead creation** from customer behavior, so no prospect is lost even if no
  salesperson is involved yet.
- **Concurrency and integrity choices**: unique indexes for natural rules (one favorite per
  unit per customer, one rating per lead per customer, unique phone), Restrict deletes on the
  catalogue, SetNull on visits so deleting a lead never erases visit history.
- **Known limits** (honest scope): no email/SMS/WhatsApp integration (password reset shows the
  link instead of sending it), English-only UI, payment calculator is informational.

## 7. How to run it

```bash
cd src/Makany.Web
dotnet run                                # SQL Server / LocalDB
Database__Provider=Sqlite dotnet run      # or SQLite, no server needed
```

The app creates the database and seeds demo data on first start: 5 projects, 160 units,
payment plans, media, 12 leads with visits and follow-ups, and six demo accounts
(admin@makany.local / Admin@123, manager@makany.local / Staff@123, sara.sales@makany.local /
Staff@123, omar.sales@makany.local / Staff@123, customer@makany.local / Customer@123,
mona.customer@makany.local / Customer@123). See `README.md` for details.
