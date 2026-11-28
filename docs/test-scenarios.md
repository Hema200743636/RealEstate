---
title: "Makany - Test Scenarios"
---

# Makany - Test Scenarios

How to use this document. Each scenario is one line: **Do** (what the tester does) and **Expect** (what should happen). Run them in order inside each role, because later scenarios use data created by earlier ones. Tick the result column when you print it.

**Setup.** Start the site (`Database__Provider=Sqlite dotnet run` in `src/Makany.Web`, then open http://localhost:5080). A fresh database holds the demo data.

| Role | Email | Password |
|---|---|---|
| Admin | admin@makany.local | Admin@123 |
| Manager | manager@makany.local | Staff@123 |
| Sales | sara.sales@makany.local | Staff@123 |
| Sales (second agent) | omar.sales@makany.local | Staff@123 |
| Customer | customer@makany.local | Customer@123 |
| Customer (second) | mona.customer@makany.local | Customer@123 |

Menus per role: **Customer** = Search units, Favorites, Compare, My visits, Rate your agent. **Sales** = Workspace (Sales dashboard, Leads, My follow-ups, Site visits, Units). **Manager** = Workspace (Leads, Units) plus Management (Manager dashboard, Sales analytics, Lost lead analysis, Agent ratings). **Admin** = Administration only (Admin overview, Projects, Buildings, Floors, Units, Payment plans, Media, Users and roles, Lost reasons).

The 360 tour feature has been removed. The unit page shows a plain floor plan card only. Scenario G-10 checks this.

---

# A. Common to all roles (G)

**G-01 Open the site while signed out.** Do: open http://localhost:5080/. Expect: you are sent to the login page. No private data is shown.

**G-02 Protected page while signed out.** Do: signed out, open /Units, /Leads and /Admin directly. Expect: each redirects to login. After login you land on the page you asked for (if your role may open it).

**G-03 Login with wrong password.** Do: enter customer@makany.local with a wrong password. Expect: "Email or password is incorrect." You stay on the login page.

**G-04 Login with unknown email.** Do: enter nobody@makany.local with any password. Expect: the same generic "Email or password is incorrect." message (no hint whether the email exists).

**G-05 Lockout after repeated failures.** Do: submit a wrong password repeatedly for one account (about 5 times). Expect: "Too many failed attempts. Try again in a few minutes." The correct password is also refused until the lockout ends.

**G-06 Empty login form.** Do: press Sign in with both fields empty. Expect: validation messages for the required fields, no login.

**G-07 Logout.** Do: click Sign out in the sidebar. Expect: you return to login. Pressing the browser Back button does not show private pages without asking you to log in again.

**G-08 Role-based landing.** Do: log in as each role in turn. Expect: Customer lands on the customer home, Sales on the sales dashboard, Manager on the manager dashboard, Admin on the Admin overview.

**G-09 Brand.** Do: look at the login page, sidebar and browser tab on every role. Expect: the name is "Makany" everywhere, no old name.

**G-10 360 tour is gone.** Do: as any role, open unit details for unit id 1 (/Units/Details/1). Then open /tour/viewer.html. Expect: the unit page has no "360° tour" card and no room buttons; it shows gallery, details, payment plans and, when the unit has one, a "Floor plan" card with the plan image. /tour/viewer.html is not served (redirects to login or shows not found). In Admin, Media > Upload the type list shows only Image, Video and Floor Plan.

**G-11 Notifications page.** Do: click the bell icon. Expect: your own notifications list opens. Other users' notifications are not visible.

**G-12 Profile edit.** Do: click the profile icon, change full name and phone, save. Expect: "Profile updated." and the new name shows in the header.

**G-13 Profile validation.** Do: clear the full name and save. Expect: a validation error, nothing saved.

**G-14 Change password.** Do: on Profile, enter the current password, a new valid password twice, save. Expect: "Password changed." Log out and log in with the new password. Change it back afterwards.

**G-15 Change password with wrong current password.** Do: enter a wrong current password. Expect: an error message, password unchanged.

**G-16 Forgot password.** Do: on login click Forgot password, enter a valid email. Expect: a reset link is shown on screen (no email is sent in this build). Opening it and setting a new password gives "Your password was reset. You can sign in now."

**G-17 Forgot password with unknown email.** Do: enter an email that does not exist. Expect: the same neutral message "If an account exists for that email, a reset link has been created." and no link.

**G-18 Registration.** Do: click Register, fill name, a new email, phone, a valid password and confirmation, submit. Expect: "Welcome! Your customer account is ready." and you are signed in as a Customer.

**G-19 Registration with an email already used.** Do: register with customer@makany.local. Expect: an error that the email is taken, no new account.

**G-20 Registration with weak or mismatched password.** Do: use a short password, then mismatched confirmation. Expect: validation errors each time, no account created.

**G-21 Deactivated account cannot log in.** Do: (after Admin scenario AD-37) log in with the deactivated account. Expect: "This account has been deactivated. Contact the administrator."

**G-22 Access denied page.** Do: as a Customer, open /Leads. Expect: Access denied page (or redirect to it), not the leads list.

**G-23 Anti-forgery.** Do: send any POST action (for example a favorite toggle) from a copied form without the token. Expect: the request is rejected (400).

**G-24 Responsive layout.** Do: narrow the browser window to phone width on the unit search page. Expect: the layout adapts, no overlapping text, the menu stays reachable.

---

# B. Customer (C)

Log in as customer@makany.local / Customer@123.

## Browse and search

**C-01 Menu.** Do: look at the sidebar. Expect: exactly Search units, Favorites, Compare, My visits, Rate your agent. No Leads, no Admin, no dashboards.

**C-02 Customer home.** Do: open Home. Expect: a welcome page with shortcuts and no staff data.

**C-03 Search units list.** Do: open Search units. Expect: unit cards with price, area, type and status, paginated.

**C-04 Search by text.** Do: type a project name or unit number and search. Expect: only matching units.

**C-05 Filter by project, type, price and area.** Do: set each filter and combinations. Expect: results match every filter. Clearing filters brings the full list back.

**C-06 Filter by status.** Do: filter Available, Reserved and Sold. Expect: only units of that status per filter, each card shows the right status badge.

**C-07 Sorting.** Do: sort by price low to high and high to low. Expect: the order changes correctly.

**C-08 Empty result.** Do: search for text that matches nothing. Expect: a friendly "no units found" message, no error.

**C-09 Unit details.** Do: open an available unit. Expect: gallery, price, area, bedrooms, bathrooms, location (project, building, floor), payment plans table, calculator, similar units, and no 360 tour.

**C-10 Floor plan card.** Do: open unit id 1 (one of the first 15, which have floor plans). Expect: a "Floor plan" card with the plan image. Open a unit above the first 15: no Floor plan card and no broken image.

**C-11 Payment calculator.** Do: on unit details change price, down payment %, years and press calculate. Expect: down payment and installment update. Down payment 100% gives installment 0; 0 years is refused or limited by validation, not a crash.

**C-12 Payment plan table.** Do: read the plans table. Expect: each row shows plan name, down payment (percent and amount), years, frequency and installment, and the numbers agree with the calculator.

**C-13 Similar units.** Do: click a similar unit. Expect: its details page opens.

## Favorites

**C-14 Add favorite.** Do: click the heart on a unit. Expect: "Unit saved to your favorites." The heart is filled.

**C-15 Remove favorite.** Do: click the filled heart. Expect: "Unit removed from your favorites."

**C-16 Favorites page.** Do: open Favorites. Expect: only your favorites, with a link to each unit. Another customer's favorites are not shown.

## Compare (customer only)

**C-17 Add to compare.** Do: press Compare on a unit. Expect: a success message and the unit appears in the Compare page.

**C-18 Compare table.** Do: add 2 units and open Compare. Expect: a side-by-side table with price, area, bedrooms, bathrooms, project, status and payment info, with the best value highlighted where the design shows it.

**C-19 Only one unit.** Do: add only one unit and open Compare. Expect: the page tells you to add one more unit.

**C-20 Limit of 4.** Do: add 4 units, then try a 5th. Expect: "You can compare up to 4 units. Remove one first."

**C-21 Remove from compare.** Do: press remove on one unit. Expect: it disappears, the others stay.

**C-22 Duplicate add.** Do: add the same unit twice. Expect: it is listed once.

**C-23 Compare feedback messages.** Do: add the first unit, then the second, then remove one. Expect: a message after each action (for example asking you to add one more unit to compare, a success message, or the limit message), and the page keeps working.

## Interest

**C-24 Show interest.** Do: on an available unit press the interest button. Expect: "Thanks! A sales agent will contact you about this unit." A lead now exists for you (check as Sales, S-05) and the sales team gets a notification.

**C-25 Repeated interest.** Do: press interest again on the same unit. Expect: no duplicate lead; the existing lead gets an activity entry.

## Site visits

**C-26 My visits page.** Do: open My visits. Expect: your visits with date, time, project, unit and status. Only yours.

**C-27 Book a visit (valid).** Do: Book a visit, choose a project, optionally a unit, a date and time in the future, submit. Expect: "Your visit is booked for ..." and the visit appears with status Pending. Managers get a notification. A lead is created or reused with status Visit Scheduled.

**C-28 No visit in the past.** Do: pick yesterday's date, or today with a time already passed. Expect: error "Choose a date and time in the future." Nothing is booked.

**C-29 Required fields.** Do: submit with no project, then with no date or time. Expect: validation messages, nothing booked.

**C-30 Unit list follows the project.** Do: change the project in the booking form. Expect: the unit list reloads with that project's units; reserved or sold units are shown disabled.

**C-31 Reserved or sold unit cannot be booked.** Do: try to book a visit for a Reserved or Sold unit (use the URL /Visits/Book?unitId=N for such a unit, or post it). Expect: "This unit is not available any more." Nothing booked.

**C-32 Unit from another project.** Do: tamper the form to send a unit from a different project. Expect: "The selected unit belongs to another project."

**C-33 General visit (no unit).** Do: book a visit with the unit left as general. Expect: it works and shows "General visit".

**C-34 Cancel a visit.** Do: cancel an upcoming Pending or Confirmed visit (add a reason). Expect: "Visit cancelled." Status becomes Cancelled, managers are notified, the lead gets an activity entry.

**C-35 Cannot cancel twice.** Do: try to cancel a cancelled or completed visit. Expect: "This visit can no longer be cancelled." (the button is hidden in the UI; test by posting).

**C-36 Cannot cancel a past visit.** Do: try to cancel a visit whose date has passed. Expect: "A visit in the past cannot be cancelled."

**C-37 Other customer's visit.** Do: sign in as mona.customer and post a cancel for a visit id owned by customer@makany.local. Expect: "Visit not found." The visit is unchanged.

**C-38 Visit status notification.** Do: after Sales confirms your visit (S-28), open Notifications. Expect: "Visit Confirmed" for your visit.

## Agent rating

**C-39 Rate page lists closed deals.** Do: open Rate your agent. Expect: your leads that are Won or Lost with an assigned agent, each with a Rate button or the existing rating.

**C-40 Cannot rate an open lead.** Do: open /Ratings/Rate?leadId=N for a lead that is still open. Expect: "You can rate the agent once the deal is closed (won or lost)."

**C-41 Rate a closed lead.** Do: after S-16 (Won), open Rate your agent, choose 4 stars and a comment, submit. Expect: "Thanks for rating your sales agent." The page shows your rating.

**C-42 Stars required, 1 to 5.** Do: submit with no stars, then post 0 and 6. Expect: "Choose between 1 and 5 stars." Nothing saved.

**C-43 Rate only once.** Do: open the rate page again for the same lead, or post twice. Expect: "You already rated the agent for this lead." The first rating stays.

**C-44 Cannot rate someone else's lead.** Do: as mona.customer, open /Ratings/Rate?leadId=N for customer@makany.local's lead. Expect: "Lead not found." or an error, no rating.

**C-45 Lead without an agent.** Do: try to rate a closed lead that has no agent. Expect: "This lead has no agent to rate."

**C-46 Agent is notified.** Do: after C-41 sign in as the rated agent. Expect: a notification "Customer rated the agent 4/5".

## Role boundaries

**C-47 No staff pages.** Do: open /Leads, /Leads/Details/1, /Visits/Manage, /Dashboard/Sales, /Dashboard/Manager, /Ratings/Overview. Expect: Access denied each time.

**C-48 No admin pages.** Do: open /Admin, /Admin/Users, /Admin/Units. Expect: Access denied.

**C-49 Cannot change unit status.** Do: post to /Units/ChangeStatus/1 with status Sold. Expect: denied, unit unchanged.

**C-50 Cannot see soft-deleted units.** Do: after AD-17 deletes a unit, search for it and open its old URL. Expect: it is not in results and the details page shows not found.

---

# C. Sales agent (S)

Log in as sara.sales@makany.local / Staff@123.

## Navigation

**S-01 Menu.** Do: read the sidebar. Expect: Workspace with Sales dashboard, Leads, My follow-ups, Site visits, Units. No Management group, no Administration.

**S-02 Sales dashboard.** Do: open Sales dashboard. Expect: KPI cards (open leads, visits, follow-ups, won, lost), charts or lists, and it shows your own numbers.

**S-03 Dashboard filters.** Do: change dates and project. Expect: numbers update. A "from" date after the "to" date does not crash.

## Leads

**S-04 Leads list.** Do: open Leads. Expect: a list with name, phone, status, source, agent and last activity. Pagination works.

**S-05 Customer interest appears.** Do: find the lead created by C-24. Expect: source Website, status New, the unit is linked.

**S-06 Search and filter leads.** Do: search by name and phone, filter by status, source and agent. Expect: correct results, clear resets.

**S-07 Create lead.** Do: Create lead with name, phone, email, source, status, unit, notes. Expect: "Lead <name> created." and the lead details page opens with a Created activity.

**S-08 Lead validation.** Do: save with empty name or phone, then with a bad email. Expect: validation messages, nothing saved.

**S-09 Duplicate phone.** Do: create a lead with the phone number of an existing lead. Expect: the lead is created without a crash (duplicates are not blocked). For a customer-linked lead, interest and visits reuse the lead that matches the customer's phone number.

**S-10 Edit lead.** Do: edit name, phone, notes. Expect: "Lead updated." and an activity entry.

**S-11 Lead details.** Do: open a lead. Expect: contact info, unit, status, agent, lost reason (when lost), visits, follow-ups, notes and the activity timeline in time order.

**S-12 Add a note.** Do: write a note and save. Expect: "Note added." and it appears in the timeline.

**S-13 Empty note.** Do: save an empty note. Expect: "Write a note first."

**S-14 Change status step by step.** Do: move a lead New -> Contacted -> Visit Scheduled -> Negotiation. Expect: each change succeeds with an activity "Status changed from X to Y".

**S-15 Same status.** Do: set the current status again. Expect: "The lead already has this status."

**S-16 Won.** Do: set a lead Won. Expect: status Won, activity logged, the linked customer can now rate (C-41).

**S-17 Lost needs a reason.** Do: set a lead Lost with no lost reason. Expect: "Choose a lost reason before marking the lead as lost." Status unchanged.

**S-18 Lost with reason.** Do: set Lost with a reason and notes. Expect: status Lost, the reason is shown on the lead, the customer can rate (C-41).

**S-19 Reopen a lost lead.** Do: move a Lost lead back to Contacted. Expect: it works and the lost reason is cleared.

**S-20 Inactive lost reason is hidden.** Do: after AD-42 (a reason switched off), open the Lost form. Expect: the disabled reason is not selectable.

**S-21 Log a follow-up.** Do: on a lead add a follow-up (type call, date, note). Expect: "Follow-up logged." and it appears on the lead.

**S-22 My follow-ups.** Do: open My follow-ups. Expect: your follow-ups grouped as overdue, today and upcoming. Mark one done and it moves or disappears.

**S-23 Follow-up validation.** Do: save with no date. Expect: validation error.

**S-24 Cannot assign leads.** Do: look for an Assign control; post to /Leads/Assign. Expect: no assign control for Sales; the post is denied.

**S-25 Cannot delete leads.** Do: look for Delete; post to /Leads/Delete/1. Expect: no delete button; the post is denied.

**S-26 Other agent's leads.** Do: log in as omar.sales and open the leads list. Expect: a Sales agent sees only the leads assigned to them. Omar does not see Sara's leads, and opening one by URL does not show it as his. Manager and Admin see all leads.

## Site visits

**S-27 Visits list.** Do: open Site visits. Expect: all visits with customer, project, unit, date, status. Filter by status and dates.

**S-28 Confirm a visit.** Do: mark a Pending visit Confirmed. Expect: "Visit marked Confirmed." The customer gets a notification and the lead gets an activity.

**S-29 Complete a visit.** Do: mark a Confirmed visit Completed. Expect: "Visit marked Completed."

**S-30 No-show.** Do: mark a visit No-show. Expect: "Visit marked No-show."

**S-31 Cancel a visit as staff.** Do: mark Cancelled with a reason. Expect: "Visit marked Cancelled." The reason is saved and the customer is notified.

**S-32 Same status.** Do: set the same status again. Expect: "The visit already has this status."

## Units

**S-33 Units list and details.** Do: open Units, search, filter, open details. Expect: the same data as the customer sees, with no compare or favorite buttons (customer only).

**S-34 No 360 tour.** Do: open unit id 1. Expect: floor plan card only, no tour.

**S-35 Cannot change unit status.** Do: look for a status control on a unit; post to /Units/ChangeStatus/1. Expect: no control for Sales; the post is denied.

## Role boundaries

**S-36 Customer-only pages.** Do: open /Favorites, /Units/Compare, /Visits (My visits), /Visits/Book, /Ratings. Expect: Access denied.

**S-37 Management pages.** Do: open /Dashboard/Manager, /Dashboard/Analytics, /Dashboard/LostAnalysis, /Ratings/Overview. Expect: Access denied.

**S-38 Admin pages.** Do: open /Admin and /Admin/Users. Expect: Access denied.

---

# D. Manager (M)

Log in as manager@makany.local / Staff@123.

## Navigation

**M-01 Menu.** Do: read the sidebar. Expect: Workspace (Leads, Units) and Management (Manager dashboard, Sales analytics, Lost lead analysis, Agent ratings). No Administration, no sales-only items.

**M-02 Manager dashboard.** Do: open it. Expect: team KPIs, funnel, per-agent table, visits. Change date range and project; numbers update.

**M-03 Sales analytics.** Do: open it and change filters. Expect: charts or tables for leads by source, conversion and trend. Empty ranges show "no data", not an error.

**M-04 Lost lead analysis.** Do: open it. Expect: lost leads grouped by reason. After S-18 the count for that reason increases.

**M-05 Agent ratings.** Do: open Agent ratings. Expect: each agent with average stars, number of ratings and recent comments. After C-41 the rated agent's numbers change.

## Leads (management powers)

**M-06 Leads list and details.** Do: open Leads and a lead. Expect: same as Sales, with extra Assign and Delete controls.

**M-07 Assign a lead.** Do: choose an agent in Assign and save. Expect: "Lead assignment updated." An activity is logged and the agent is notified.

**M-08 Unassign.** Do: choose "no agent" and save. Expect: the lead has no agent.

**M-09 Inactive agent cannot be assigned.** Do: after AD-37, try to assign to the deactivated agent (post). Expect: "The selected agent is not available."

**M-10 Soft delete a lead.** Do: Delete a lead and confirm. Expect: "Lead deleted. The history is kept." It disappears from the list and the dashboards, but its visits, notes and activity are kept in the database.

**M-11 Cancel the delete confirmation.** Do: press Delete, then Cancel in the browser dialog. Expect: nothing happens.

**M-12 Status, notes, follow-ups.** Do: repeat S-14 to S-23 as Manager. Expect: the same rules (lost needs a reason, same status refused, empty note refused).

## Units (status control)

**M-13 Mark a unit Reserved.** Do: on an Available unit's details set status Reserved. Expect: "Unit status set to Reserved." Badge changes, sales are notified.

**M-14 Mark a unit Sold.** Do: set Sold. Expect: "Unit status set to Sold."

**M-15 Same unit status.** Do: set the current status again. Expect: "The unit is already ...".

**M-16 Back to Available.** Do: set an Available status again from Reserved. Expect: the unit is bookable again (check C-31 now allows a visit).

**M-17 Reserved unit blocks visits.** Do: after M-13, as a customer try to book a visit for that unit. Expect: "This unit is not available any more."

## Visits

**M-18 Visits management by URL.** Do: type /Visits/Manage in the address bar. Expect: the page opens (staff policy includes Manager) although the Manager menu has no link to it. Status changes work as in S-28 to S-32.

## Role boundaries

**M-19 No admin pages.** Do: open /Admin, /Admin/Projects, /Admin/Users, /Admin/Media. Expect: Access denied, or redirect to login/denied. No admin data visible.

**M-20 No customer pages.** Do: open /Favorites, /Units/Compare, /Ratings. Expect: Access denied.

**M-21 No compare or favorite buttons.** Do: open a unit as Manager. Expect: no heart, no compare, no interest button.

---

# E. Admin (AD)

Log in as admin@makany.local / Admin@123.

## Navigation

**AD-01 Menu.** Do: read the sidebar. Expect: Administration only: Admin overview, Projects, Buildings, Floors, Units, Payment plans, Media, Users and roles, Lost reasons. No Leads, no dashboards.

**AD-02 Overview.** Do: open Admin overview. Expect: KPI cards for projects, buildings, units, users, media items ("Images, videos and floor plans"). Numbers match the lists.

## Projects

**AD-03 Projects list.** Do: open Projects. Expect: 5 seeded projects with counts.

**AD-04 Create project.** Do: create a project with name, location, description. Expect: "Project created."

**AD-05 Project validation.** Do: save with an empty name. Expect: validation error.

**AD-06 Edit project.** Do: change the name. Expect: "Project updated." and the new name shows everywhere (unit search filter, visit form).

**AD-07 Soft delete project.** Do: delete the project created in AD-04. Expect: "Project deleted. Its history is kept." It disappears from lists and customer filters, but old visits and leads that refer to it still display.

## Buildings and floors

**AD-08 Buildings.** Do: open Buildings, filter by project, create a building, edit it. Expect: "Building created." and "Building updated."

**AD-09 Delete building.** Do: delete a test building. Expect: "Building deleted." (soft delete).

**AD-10 Floors.** Do: open Floors, create a floor with a number under a building, edit it. Expect: it saves and shows under that building.

**AD-11 Floor validation.** Do: save a floor with no building. Expect: validation error.

## Units

**AD-12 Units list.** Do: open Admin > Units. Search by text, filter by project and status, use pagination. Expect: correct rows.

**AD-13 Create unit.** Do: create a unit (floor, number, type, price, area, bedrooms, bathrooms, status Available). Expect: "Unit created." It shows in customer search.

**AD-14 Unit validation.** Do: save with price 0 or negative, area 0, or an empty number. Expect: validation errors.

**AD-15 Duplicate unit number.** Do: reuse a unit number on the same floor. Expect: no crash (the build does not enforce unique unit numbers); the unit is saved or a validation message appears.

**AD-16 Edit unit.** Do: change the price and status. Expect: "Unit updated." The customer unit page shows the new price.

**AD-17 Soft delete unit.** Do: delete the unit from AD-13. Expect: "Unit deleted." It is gone from search and favorites, and its old URL shows not found; leads and visits that referenced it still load.

## Payment plans

**AD-18 Plans list.** Do: open Payment plans. Expect: plans per unit with down payment, years, frequency, interest rate.

**AD-19 Create plan.** Do: add a plan (name, down payment 15, years 6, Monthly, rate 0). Expect: it saves and shows on the unit page for customers, with the right installment.

**AD-20 Plan validation.** Do: save with down payment 120 or years 0. Expect: validation error.

**AD-21 Edit and delete plan.** Do: edit a plan, then delete it. Expect: the unit page updates each time.

## Media (no tour)

**AD-22 Media list.** Do: open Media. Expect: subtitle "Images, videos and floor plans." Items show type chips Image, Video or Floor Plan only. No 360 items remain in the seeded data.

**AD-23 Upload an image.** Do: Upload, choose an image file under 25 MB, type Image, attach to a unit, save. Expect: it appears in the list and in the unit's gallery.

**AD-24 Upload a floor plan.** Do: upload a floor plan for a unit that has none (a unit past the first 15). Expect: the unit page now shows the "Floor plan" card with your image.

**AD-25 Upload types.** Do: open the Type dropdown. Expect: Image, Video, Floor Plan. No "360° Tour". The hint reads "Up to 25 MB. Images, mp4/webm video, or floor plans."

**AD-26 Invalid file.** Do: upload an .exe or a file over 25 MB. Expect: a clear error, nothing saved.

**AD-27 Neither file nor URL.** Do: save with no file and no URL. Expect: "Upload a file or enter a URL."

**AD-28 URL media.** Do: add media by URL instead of a file. Expect: it saves and displays.

**AD-29 Cover image.** Do: mark an image as cover. Expect: it is the first image on the unit page and card.

**AD-30 Edit and delete media.** Do: edit the title, then delete an item. Expect: the list and the unit page update; the stored file is removed.

## Users and roles

**AD-31 Users list.** Do: open Users and roles. Expect: all users with role and active state, counts of active and inactive. Search and role filter work.

**AD-32 Create user.** Do: create a Sales user with a temporary password. Expect: "Account created for <name> (Sales)." That user can log in.

**AD-33 Password required.** Do: create a user with no password. Expect: "Set a temporary password for the new account."

**AD-34 Duplicate email.** Do: create a user with an existing email. Expect: an error, no user.

**AD-35 Edit user and role.** Do: change a user's role and name. Expect: "Account updated." The new role's menu appears at their next login.

**AD-36 Reset password for a user.** Do: edit a user and enter a new password. Expect: the user logs in with it.

**AD-37 Deactivate.** Do: press Deactivate on a user. Expect: "Account deactivated." The user cannot log in (G-21) and cannot be assigned leads (M-09).

**AD-38 Reactivate.** Do: press Reactivate. Expect: "Account reactivated." The user can log in again.

**AD-39 Cannot deactivate yourself.** Do: deactivate your own admin account. Expect: "You cannot deactivate your own account."

## Lost reasons

**AD-40 List and create.** Do: open Lost reasons, add "Budget too high". Expect: "Lost reason added." It appears in the Lost form for staff.

**AD-41 Edit.** Do: rename it. Expect: "Lost reason updated."

**AD-42 Toggle off and on.** Do: switch it off, then on. Expect: off = hidden in the Lost form (S-20), still shown on old lost leads; on = selectable again.

## Role boundaries

**AD-43 CRM pages are hidden from the menu.** Do: look at the menu, then open /Leads, /Dashboard/Manager, /Visits/Manage by URL. Expect: the menu shows none of them. The server policies still let Admin open these pages by URL (Admin is part of the Staff and Management policies), so they load. Note this as intended behaviour; if you want Admin fully blocked it is a one-line policy change.

**AD-44 No customer pages.** Do: open /Favorites, /Units/Compare, /Ratings. Expect: Access denied.

**AD-45 Admin sees units without customer tools.** Do: open a unit from Admin. Expect: no heart, compare or interest button.

---

# F. Cross-role end-to-end flows (X)

**X-01 Full deal, won.** Do: Customer shows interest in an available unit -> Sales sees the lead, moves it to Contacted -> Customer books a future visit -> Sales confirms and completes it -> Manager assigns the lead to Sara -> Sara sets Won -> Manager marks the unit Sold -> Customer rates the agent 5 stars -> Manager sees the rating in Agent ratings. Expect: every step works; notifications arrive to the right person; the unit can no longer take a visit.

**X-02 Full deal, lost.** Do: Customer books a visit -> visit is marked No-show -> Sales sets the lead Lost, first with no reason (refused), then with a reason -> Manager opens Lost lead analysis. Expect: the lost reason counts increase; the customer can rate.

**X-03 Soft delete keeps history.** Do: Manager deletes a lead that has visits and notes -> Admin deletes the unit it referred to. Expect: neither appears in lists; the database still has the rows with IsDeleted = true; dashboards no longer count them.

**X-04 Role change.** Do: Admin changes a Sales user to Manager -> that user logs out and in. Expect: the sidebar switches to the Manager menu; /Dashboard/Manager now opens.

**X-05 Deactivated agent mid-flow.** Do: Admin deactivates Omar while he owns leads -> Manager reassigns them. Expect: reassign works; Omar cannot log in.

**X-06 Reserved unit end to end.** Do: Manager marks a unit Reserved -> Customer tries to visit it -> Manager sets it Available -> Customer books. Expect: refused while Reserved, allowed after.

**X-07 Media change reaches customers.** Do: Admin uploads a floor plan and a new cover image -> Customer opens the unit. Expect: both appear, nothing about a 360 tour.

**X-08 Notifications across roles.** Do: perform one visit booking, one status change, one rating. Expect: Manager (new visit), Customer (visit status) and Agent (rating) each see exactly one new notification.

**X-09 Two customers isolated.** Do: both customers add favorites, book visits and rate. Expect: each sees only their own favorites, visits and ratings.

**X-10 Browser smoke test.** Do: open the main page of every menu item for all four roles, in Chrome and one other browser. Expect: no 500 error page, no broken images, no console errors on the unit page.
