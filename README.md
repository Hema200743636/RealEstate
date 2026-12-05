# Makany

Makany is a real estate sales platform for developers and brokerages selling new-build units. One
app covers both sides of the sale: the buyer searching for a home, and the sales team working the
leads that search produces, with the admin catalogue both of them depend on.

## What it is for

A buyer browses projects and units, narrows them down by price, location, area, rooms, finishing and
delivery date, saves favourites, compares units side by side, books a site visit and, once a deal
closes, rates the agent who handled it. Behind that, the sales team works a pipeline of leads with
follow-ups and visits, managers watch dashboards and lost-lead analysis, and admins keep the
catalogue, media, users and lookup lists in order.

## The four roles

**Customer.** Registers, signs in, resets a forgotten password by email, edits their profile.
Searches units with filters, sort and paging, opens unit details with photos, videos, floor plans
and a payment calculator, keeps a favourites list, compares two to four units, books a site visit
and cancels it, and rates the agent after a deal closes. In-app notifications keep them posted.

**Sales agent.** Owns a personal lead pipeline: own leads, follow-up records with due dates, today's
and overdue follow-ups, and the full activity timeline of each lead. Confirms, completes or marks a
no-show on visits for their own leads, and sees the sales dashboard for their numbers.

**Manager.** Sees every lead, not only their own, and can assign or reassign leads to agents and
change unit status. Has the manager dashboard, sales analytics with date-range and project filters,
lost-lead analysis and the agent ratings overview.

**Admin.** Runs the catalogue: projects, buildings, floors, units, payment plans and unit statuses.
Manages media (upload images, videos and floor plans, set the cover, order them, delete them, with
file-type and 25 MB size checks), users and roles including activate/deactivate, and the lost-reason
lookup list. Has every manager screen as well.

Each role lands on its own home screen after signing in: customer on unit search, sales on the sales
dashboard, manager on the manager dashboard, admin on the admin panel.

## Lead pipeline

Six stages: **New, Contacted, Visit Scheduled, Negotiation, Won, Lost**.

Leads arrive three ways: automatically when a signed-in customer shows interest in a unit, when a
customer books a site visit, or created by hand by a sales agent for a walk-in or phone enquiry. A
manual lead links itself to the customer's account when that person registers with the same email.
Every stage change is stamped on the lead's activity timeline, follow-ups are recorded against the
lead with a due date, and closing a lead as Lost requires a reason from the lookup list.

## Units and media

The catalogue is a hierarchy: project, then building, then floor, then unit. A unit carries its type
(apartment, villa, townhouse, duplex, studio, office, shop), finishing, area, rooms, bathrooms,
price, status and payment plan. Deleting a project, building, floor or unit hides it from the
catalogue but keeps its history, so lead and visit records never point at a missing row.

Media attaches to projects and units: images, videos and floor plans, with one cover item and a
manual order. Uploads are validated by type and size.

## Site visits

A customer books a visit by project, date and time, and past dates are refused. The assigned agent
confirms it, marks it completed, or records a no-show. Visits are visible from the lead, the visit
list and the dashboards, and they move the lead along the pipeline.

## Favourites and compare

Customers keep a favourites list and compare two to four units side by side on the attributes that
decide a purchase: price, area, rooms, finishing, delivery date and payment terms.

## Agent ratings

After a lead is closed as won or lost, the customer rates the assigned agent from one to five stars
with an optional comment, one rating per lead. Ratings appear on the lead, in the sales dashboard
KPI and in a manager and admin overview with per-agent averages.

## Languages

The whole interface ships in English and Arabic with a language switch in the header. Arabic runs
right to left, with its own typography, number and date formatting.

---

Setup, configuration and deployment live in [docs/SETUP.md](docs/SETUP.md).
