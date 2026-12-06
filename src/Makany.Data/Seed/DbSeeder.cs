using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Makany.Domain.Common;
using Makany.Domain.Entities;
using Makany.Domain.Enums;

namespace Makany.Data.Seed;

/// <summary>
/// Creates roles, the demo accounts and a realistic set of projects / units / leads so the app is
/// usable the moment it starts. Safe to run on every startup: it only seeds an empty database.
/// </summary>
public static class DbSeeder
{
    public const string AdminEmail = "admin@makany.local";
    public const string ManagerEmail = "manager@makany.local";
    public const string Sales1Email = "sara.sales@makany.local";
    public const string Sales2Email = "omar.sales@makany.local";
    public const string CustomerEmail = "customer@makany.local";
    public const string Customer2Email = "mona.customer@makany.local";

    /// <summary>Local demo password. A deployment overrides it with Seed:AdminPassword.</summary>
    public const string DefaultAdminPassword = "Admin@123";
    public const string StaffPassword = "Staff@123";
    public const string CustomerPassword = "Customer@123";

    public static async Task SeedAsync(IServiceProvider services, ILogger? logger = null)
    {
        var configuration = services.GetService(typeof(Microsoft.Extensions.Configuration.IConfiguration))
            as Microsoft.Extensions.Configuration.IConfiguration;
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<MakanyDbContext>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var adminPassword = configuration?["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(adminPassword)) adminPassword = DefaultAdminPassword;
        else if (adminPassword.Length < 6 || !adminPassword.Any(char.IsDigit))
        {
            logger?.LogWarning("Seed:AdminPassword does not meet the password rules (6+ characters, at least one digit). " +
                               "The seeded admin account may fail to be created.");
        }

        var admin = await EnsureUserAsync(userManager, "Ibrahim Admin", AdminEmail, "+201000000001", adminPassword, Roles.Admin);
        var manager = await EnsureUserAsync(userManager, "Mariam Manager", ManagerEmail, "+201000000002", StaffPassword, Roles.Manager);
        var sales1 = await EnsureUserAsync(userManager, "Sara Hassan", Sales1Email, "+201000000003", StaffPassword, Roles.Sales);
        var sales2 = await EnsureUserAsync(userManager, "Omar Fathy", Sales2Email, "+201000000004", StaffPassword, Roles.Sales);
        var customer1 = await EnsureUserAsync(userManager, "Nour Adel", CustomerEmail, "+201000000005", CustomerPassword, Roles.Customer);
        var customer2 = await EnsureUserAsync(userManager, "Mona Sherif", Customer2Email, "+201000000006", CustomerPassword, Roles.Customer);

        if (await db.Projects.AnyAsync())
        {
            logger?.LogInformation("Demo data already present, skipping seeding.");
            return;
        }

        var reasons = new[]
        {
            new LostReason { Name = "Price too high", SortOrder = 1 },
            new LostReason { Name = "Location not suitable", SortOrder = 2 },
            new LostReason { Name = "Payment plan not suitable", SortOrder = 3 },
            new LostReason { Name = "No response", SortOrder = 4 },
            new LostReason { Name = "Other", SortOrder = 5 }
        };
        db.LostReasons.AddRange(reasons);

        var rnd = new Random(2026);
        var projects = new List<Project>();
        var projectSpecs = new (string Name, string Location, string Address, decimal BasePrice, decimal BaseArea, DateOnly Delivery)[]
        {
            ("Palm Hills New Cairo", "New Cairo", "90th Street, Fifth Settlement", 6_500_000m, 140m, new DateOnly(2027, 6, 1)),
            ("Zed East", "New Cairo", "Al Rehab, New Cairo", 8_200_000m, 165m, new DateOnly(2027, 12, 1)),
            ("Beverly Hills Sheikh Zayed", "Sheikh Zayed", "Beverly Hills, Sheikh Zayed City", 7_100_000m, 150m, new DateOnly(2028, 3, 1)),
            ("Marassi North Coast", "North Coast", "Marassi, Sidi Abdel Rahman", 9_800_000m, 120m, new DateOnly(2027, 8, 1)),
            ("Westown 6th of October", "6th of October", "Westown, 6th of October City", 4_900_000m, 130m, new DateOnly(2028, 9, 1))
        };

        foreach (var spec in projectSpecs)
        {
            var project = new Project
            {
                Name = spec.Name,
                Location = spec.Location,
                Address = spec.Address,
                Description = $"{spec.Name} is a gated community in {spec.Location} with landscaped parks, " +
                              "a club house, underground parking and 24/7 security.",
                DeliveryDate = spec.Delivery,
                CreatedById = admin.Id
            };
            projects.Add(project);
            db.Projects.Add(project);
            db.UnitMedia.Add(new UnitMedia
            {
                Project = project,
                MediaType = MediaType.Image,
                Url = "/img/project-placeholder.svg",
                Title = $"{spec.Name} master plan",
                IsCover = true,
                SortOrder = 0
            });
        }

        await db.SaveChangesAsync();

        var unitTypes = new[] { UnitType.Apartment, UnitType.Apartment, UnitType.Apartment, UnitType.Duplex, UnitType.Villa, UnitType.Studio, UnitType.Office };
        var finishings = new[] { FinishingType.Finished, FinishingType.SemiFinished, FinishingType.CoreAndShell };
        var buildingNames = new[] { "Building A", "Building B" };
        var unitIndex = 0;
        var allUnits = new List<Unit>();

        foreach (var project in projects)
        {
            var spec = projectSpecs[Array.IndexOf(projects.ToArray(), project)];
            for (var b = 0; b < buildingNames.Length; b++)
            {
                var building = new Building { ProjectId = project.Id, Name = buildingNames[b], CreatedById = admin.Id };
                db.Buildings.Add(building);
                await db.SaveChangesAsync();

                for (var f = 0; f < 4; f++)
                {
                    var floor = new Floor
                    {
                        BuildingId = building.Id,
                        Number = f,
                        Name = f == 0 ? "Ground" : $"Floor {f}",
                        CreatedById = admin.Id
                    };
                    db.Floors.Add(floor);
                    await db.SaveChangesAsync();

                    for (var u = 1; u <= 4; u++)
                    {
                        unitIndex++;
                        var type = unitTypes[rnd.Next(unitTypes.Length)];
                        var area = Math.Round(spec.BaseArea + rnd.Next(-25, 60) + f * 6, 0);
                        var price = Math.Round((spec.BasePrice * (area / spec.BaseArea) + f * 150_000m) / 1000m, 0) * 1000m;
                        var unit = new Unit
                        {
                            FloorId = floor.Id,
                            UnitNumber = $"{buildingNames[b][^1]}{f}{u:00}",
                            UnitType = type,
                            FinishingType = finishings[rnd.Next(finishings.Length)],
                            Status = unitIndex % 17 == 0 ? UnitStatus.Sold : unitIndex % 11 == 0 ? UnitStatus.Reserved : UnitStatus.Available,
                            Price = price,
                            Area = area,
                            Bedrooms = type == UnitType.Studio ? 0 : type is UnitType.Villa or UnitType.Duplex ? 4 : rnd.Next(1, 4),
                            Bathrooms = rnd.Next(1, 4),
                            DeliveryDate = spec.Delivery,
                                                        CreatedById = admin.Id
                        };
                        db.Units.Add(unit);
                        allUnits.Add(unit);
                    }
                }
            }
        }

        await db.SaveChangesAsync();

        // Payment plans: two per unit (FR-13).
        foreach (var unit in allUnits)
        {
            db.PaymentPlans.Add(new PaymentPlan
            {
                UnitId = unit.Id,
                Name = "10% down / 8 years",
                DownPaymentPercent = 10,
                Years = 8,
                Frequency = InstallmentFrequency.Monthly,
                AnnualInterestRate = 0
            });
            db.PaymentPlans.Add(new PaymentPlan
            {
                UnitId = unit.Id,
                Name = "20% down / 5 years",
                DownPaymentPercent = 20,
                Years = 5,
                Frequency = InstallmentFrequency.Quarterly,
                AnnualInterestRate = 0
            });
        }

        // Media: every unit gets an image; the first 15 also get a floor plan.
        var imageVariant = 1;
        foreach (var unit in allUnits)
        {
            db.UnitMedia.Add(new UnitMedia
            {
                UnitId = unit.Id,
                MediaType = MediaType.Image,
                Url = $"/img/unit-placeholder-{(imageVariant++ % 3) + 1}.svg",
                Title = "Living room",
                IsCover = true,
                SortOrder = 0
            });
        }

        foreach (var unit in allUnits.Take(15))
        {
            db.UnitMedia.Add(new UnitMedia
            {
                UnitId = unit.Id,
                MediaType = MediaType.FloorPlan,
                Url = "/img/floorplan-placeholder.svg",
                Title = "Floor plan",
                SortOrder = 1
            });
        }

        await db.SaveChangesAsync();

        // Leads (FR-26, FR-27) spread over the lifecycle.
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var availableUnits = allUnits.Where(u => u.Status == UnitStatus.Available).ToList();

        Lead NewLead(string name, string phone, string? email, LeadSource source, LeadStatus status,
            ApplicationUser? agent, ApplicationUser? customer, string? notes = null)
        {
            return new Lead
            {
                FullName = name,
                Phone = phone,
                Email = email,
                Source = source,
                Status = status,
                AssignedAgentId = agent?.Id,
                CustomerId = customer?.Id,
                Notes = notes,
                StatusChangedAt = DateTime.UtcNow.AddDays(-rnd.Next(1, 20)),
                CreatedById = admin.Id
            };
        }

        var leads = new List<Lead>
        {
            NewLead("Nour Adel", customer1.PhoneNumber!, customer1.Email, LeadSource.Website, LeadStatus.Won, sales1, customer1,
                "Closed on a 3-bedroom apartment in New Cairo. Waiting for her rating."),
            NewLead("Mona Sherif", customer2.PhoneNumber!, customer2.Email, LeadSource.Website, LeadStatus.Lost, sales2, customer2,
                "Wanted a garden view, budget up to 8M. Went quiet after two visits."),
            NewLead("Ahmed Kamal", "+201112223334", "ahmed.kamal@example.com", LeadSource.Phone, LeadStatus.New, sales1, null,
                "Called about Palm Hills availability."),
            NewLead("Hala Mostafa", "+201223334445", "hala.mostafa@example.com", LeadSource.WalkIn, LeadStatus.Negotiation, sales1, null,
                "Negotiating the down payment."),
            NewLead("Tarek Samir", "+201334445556", null, LeadSource.Referral, LeadStatus.Won, sales2, null,
                "Signed for a duplex in Sheikh Zayed."),
            NewLead("Yasmine Adel", "+201445556667", "yasmine.adel@example.com", LeadSource.SocialMedia, LeadStatus.Lost, sales2, null,
                "Chose a competitor."),
            NewLead("Karim Nabil", "+201556667778", "karim.nabil@example.com", LeadSource.Website, LeadStatus.New, null, null,
                "Website enquiry, waiting for assignment."),
            NewLead("Dina Fouad", "+201667778889", "dina.fouad@example.com", LeadSource.Phone, LeadStatus.Contacted, sales2, null, null),
            NewLead("Sherif Gamal", "+201778889990", null, LeadSource.WalkIn, LeadStatus.VisitScheduled, sales1, null, null),
            NewLead("Rania Youssef", "+201889990001", "rania.youssef@example.com", LeadSource.Referral, LeadStatus.Negotiation, sales2, null, null),
            NewLead("Mostafa Ibrahim", "+201990001112", null, LeadSource.Other, LeadStatus.Lost, sales1, null, null),
            NewLead("Aya Hany", "+201000111223", "aya.hany@example.com", LeadSource.Website, LeadStatus.New, null, null, "Asked for a brochure.")
        };

        db.Leads.AddRange(leads);
        await db.SaveChangesAsync();

        var lostReasons = await db.LostReasons.OrderBy(r => r.SortOrder).ToListAsync();
        leads[1].LostReasonId = lostReasons[3].Id;
        leads[1].LostReasonNotes = "Did not answer after four calls and two WhatsApp messages.";
        leads[5].LostReasonId = lostReasons[0].Id;
        leads[5].LostReasonNotes = "Budget was 20% below our price.";
        leads[10].LostReasonId = lostReasons[3].Id;
        leads[10].LostReasonNotes = "Did not answer after four calls.";

        // Interests
        foreach (var lead in leads)
        {
            var picks = availableUnits.OrderBy(_ => rnd.Next()).Take(rnd.Next(1, 3)).ToList();
            foreach (var unit in picks)
                db.LeadInterests.Add(new LeadInterest { LeadId = lead.Id, UnitId = unit.Id });
        }

        // Timeline entries
        foreach (var lead in leads)
        {
            db.LeadActivities.Add(new LeadActivity
            {
                LeadId = lead.Id,
                Type = LeadActivityType.Created,
                Title = $"Lead created from {lead.Source}",
                CreatedByName = "System",
                CreatedAt = DateTime.UtcNow.AddDays(-25)
            });
            if (lead.AssignedAgentId is not null)
            {
                db.LeadActivities.Add(new LeadActivity
                {
                    LeadId = lead.Id,
                    Type = LeadActivityType.Assigned,
                    Title = "Lead assigned to agent",
                    CreatedByName = "Mariam Manager",
                    CreatedAt = DateTime.UtcNow.AddDays(-24)
                });
            }
            if (lead.Status != LeadStatus.New)
            {
                db.LeadActivities.Add(new LeadActivity
                {
                    LeadId = lead.Id,
                    Type = LeadActivityType.StatusChanged,
                    Title = $"Status changed to {lead.Status}",
                    OldStatus = LeadStatus.New,
                    NewStatus = lead.Status,
                    CreatedByName = "System",
                    CreatedAt = DateTime.UtcNow.AddDays(-10)
                });
            }
        }

        // Visits (FR-32..FR-35)
        var visits = new[]
        {
            new SiteVisit { LeadId = leads[1].Id, CustomerId = customer2.Id, ProjectId = projects[0].Id, UnitId = availableUnits[0].Id,
                VisitDate = today.AddDays(-12), VisitTime = new TimeOnly(11, 0), Status = VisitStatus.Completed,
                AssignedAgentId = sales2.Id, Notes = "Customer asked for a garden view unit." },
            new SiteVisit { LeadId = leads[6].Id, CustomerId = customer1.Id, ProjectId = projects[0].Id, UnitId = availableUnits[2].Id,
                VisitDate = today.AddDays(2), VisitTime = new TimeOnly(11, 0), Status = VisitStatus.Confirmed,
                AssignedAgentId = sales1.Id, Notes = "First visit for a website enquiry." },
            new SiteVisit { LeadId = leads[0].Id, CustomerId = customer1.Id, ProjectId = projects[1].Id, UnitId = availableUnits[5].Id,
                VisitDate = today.AddDays(4), VisitTime = new TimeOnly(16, 30), Status = VisitStatus.Pending,
                AssignedAgentId = sales1.Id },
            new SiteVisit { LeadId = leads[8].Id, CustomerId = customer1.Id, ProjectId = projects[2].Id, UnitId = availableUnits[9].Id,
                VisitDate = today.AddDays(-3), VisitTime = new TimeOnly(13, 0), Status = VisitStatus.Completed,
                AssignedAgentId = sales1.Id },
            new SiteVisit { LeadId = leads[4].Id, CustomerId = customer2.Id, ProjectId = projects[2].Id, UnitId = availableUnits[12].Id,
                VisitDate = today.AddDays(-9), VisitTime = new TimeOnly(10, 0), Status = VisitStatus.Completed,
                AssignedAgentId = sales2.Id },
            new SiteVisit { LeadId = leads[6].Id, CustomerId = customer1.Id, ProjectId = projects[3].Id, UnitId = availableUnits[20].Id,
                VisitDate = today.AddDays(-1), VisitTime = new TimeOnly(12, 0), Status = VisitStatus.NoShow,
                AssignedAgentId = sales1.Id }
        };
        db.SiteVisits.AddRange(visits);

        // Follow-ups (FR-37, FR-38): two overdue, two due today, one future.
        db.FollowUps.AddRange(
            new FollowUp { LeadId = leads[0].Id, Type = FollowUpType.Call, DueDate = today.AddDays(-2),
                Notes = "Called about the New Cairo visit; asked to reschedule to the weekend.",
                NextFollowUpDate = today, CreatedById = sales1.Id },
            new FollowUp { LeadId = leads[3].Id, Type = FollowUpType.Meeting, DueDate = today,
                Notes = "Meeting at the sales office to discuss the down payment.",
                NextFollowUpDate = today.AddDays(3), CreatedById = sales1.Id },
            new FollowUp { LeadId = leads[5].Id, Type = FollowUpType.WhatsApp, DueDate = today.AddDays(-6),
                Notes = "Sent the payment plan on WhatsApp, no reply.", IsCompleted = true,
                CompletedAt = DateTime.UtcNow.AddDays(-6), CreatedById = sales2.Id },
            new FollowUp { LeadId = leads[9].Id, Type = FollowUpType.Call, DueDate = today,
                Notes = "Confirm the unit selection before contract.", NextFollowUpDate = today.AddDays(1),
                CreatedById = sales2.Id },
            new FollowUp { LeadId = leads[1].Id, Type = FollowUpType.Call, DueDate = today.AddDays(2),
                Notes = "Confirm the site visit appointment.", CreatedById = sales2.Id });

        // Favorites
        db.Favorites.AddRange(
            new Favorite { CustomerId = customer1.Id, UnitId = availableUnits[1].Id },
            new Favorite { CustomerId = customer1.Id, UnitId = availableUnits[7].Id },
            new Favorite { CustomerId = customer2.Id, UnitId = availableUnits[3].Id });

        // Ratings from customers after the deal closed (Won / Lost leads with an agent).
        db.AgentRatings.Add(
            new AgentRating { LeadId = leads[1].Id, CustomerId = customer2.Id, AgentId = sales2.Id, Stars = 3,
                Comment = "Helpful, but follow-up was slow.",
                CreatedAt = DateTime.UtcNow.AddDays(-4) });

        // Notifications (FR-47)
        db.Notifications.AddRange(
            new Notification { UserId = sales1.Id, Title = "New visit booked", Message = "Nour Adel booked a visit at Zed East.",
                Url = "/Visits/Manage", CreatedAt = DateTime.UtcNow.AddHours(-3) },
            new Notification { UserId = sales2.Id, Title = "Lead assigned", Message = "Mona Sherif was assigned to you.",
                Url = "/Leads", CreatedAt = DateTime.UtcNow.AddHours(-26) },
            new Notification { UserId = manager.Id, Title = "Visit confirmed", Message = "A visit at Palm Hills New Cairo was confirmed.",
                Url = "/Visits/Manage", CreatedAt = DateTime.UtcNow.AddHours(-8) },
            new Notification { UserId = admin.Id, Title = "Welcome", Message = "Demo data was seeded. Explore the admin panel.",
                Url = "/Admin/Projects", CreatedAt = DateTime.UtcNow.AddDays(-1), IsRead = true, ReadAt = DateTime.UtcNow.AddHours(-20) });

        await db.SaveChangesAsync();
        logger?.LogInformation("Seeded {Units} units, {Leads} leads and demo accounts.", allUnits.Count, leads.Count);
    }

    private static async Task<ApplicationUser> EnsureUserAsync(UserManager<ApplicationUser> userManager,
        string fullName, string email, string phone, string password, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is not null)
        {
            // An existing account is never touched again. Re-applying the seed role here would
            // undo a role change made in the admin area on the next app start, and re-applying the
            // seed password would undo a password change. Startup seeding runs on every deploy,
            // so both would happen constantly.
            return user;
        }

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            PhoneNumber = phone,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Could not create seed user {email}: " +
                string.Join("; ", result.Errors.Select(e => e.Description)));

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);

        return user;
    }
}
