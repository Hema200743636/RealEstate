using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Makany.Domain.Common;
using Makany.Domain.Entities;

namespace Makany.Data;

public class MakanyDbContext : IdentityDbContext<ApplicationUser>
{
    private readonly ICurrentUserAccessor? _currentUser;

    public MakanyDbContext(DbContextOptions<MakanyDbContext> options, ICurrentUserAccessor? currentUser = null)
        : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<Floor> Floors => Set<Floor>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<PaymentPlan> PaymentPlans => Set<PaymentPlan>();
    public DbSet<UnitMedia> UnitMedia => Set<UnitMedia>();
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<LeadInterest> LeadInterests => Set<LeadInterest>();
    public DbSet<LeadActivity> LeadActivities => Set<LeadActivity>();
    public DbSet<SiteVisit> SiteVisits => Set<SiteVisit>();
    public DbSet<FollowUp> FollowUps => Set<FollowUp>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<LostReason> LostReasons => Set<LostReason>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AgentRating> AgentRatings => Set<AgentRating>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // A project with a global soft-delete filter as the required principal is intentional here.
        optionsBuilder.ConfigureWarnings(w =>
            w.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning));
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.FullName).HasMaxLength(120).IsRequired();
            e.HasIndex(u => u.PhoneNumber).IsUnique().HasFilter("[PhoneNumber] IS NOT NULL");
            e.HasMany(u => u.AssignedLeads)
                .WithOne(l => l.AssignedAgent!)
                .HasForeignKey(l => l.AssignedAgentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Project>(e =>
        {
            e.Property(p => p.Name).HasMaxLength(120).IsRequired();
            e.Property(p => p.Location).HasMaxLength(120).IsRequired();
            e.HasQueryFilter(p => !p.IsDeleted);
        });

        builder.Entity<Building>(e =>
        {
            e.HasOne(b => b.Project).WithMany(p => p.Buildings)
                .HasForeignKey(b => b.ProjectId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(b => !b.IsDeleted);
        });

        builder.Entity<Floor>(e =>
        {
            e.HasOne(f => f.Building).WithMany(b => b.Floors)
                .HasForeignKey(f => f.BuildingId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(f => !f.IsDeleted);
        });

        builder.Entity<Unit>(e =>
        {
            e.Property(u => u.Price).HasPrecision(18, 2);
            e.Property(u => u.Area).HasPrecision(10, 2);
            e.HasOne(u => u.Floor).WithMany(f => f.Units)
                .HasForeignKey(u => u.FloorId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(u => u.Status);
            e.HasIndex(u => u.Price);
            e.HasIndex(u => u.Area);
            e.HasIndex(u => u.Bedrooms);
            e.HasQueryFilter(u => !u.IsDeleted);
            e.Ignore(u => u.DisplayName);
        });

        builder.Entity<PaymentPlan>(e =>
        {
            e.Property(p => p.DownPaymentPercent).HasPrecision(5, 2);
            e.Property(p => p.AnnualInterestRate).HasPrecision(5, 2);
            e.HasOne(p => p.Unit).WithMany(u => u.PaymentPlans)
                .HasForeignKey(p => p.UnitId).OnDelete(DeleteBehavior.Cascade);
            e.Ignore(p => p.PeriodsPerYear);
        });

        builder.Entity<UnitMedia>(e =>
        {
            e.HasOne(m => m.Unit).WithMany(u => u.Media)
                .HasForeignKey(m => m.UnitId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(m => m.Project).WithMany(p => p.Media)
                .HasForeignKey(m => m.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Lead>(e =>
        {
            e.Property(l => l.FullName).HasMaxLength(120).IsRequired();
            e.Property(l => l.Phone).HasMaxLength(30).IsRequired();
            e.HasOne(l => l.Customer).WithMany()
                .HasForeignKey(l => l.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(l => l.LostReason).WithMany()
                .HasForeignKey(l => l.LostReasonId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(l => l.Status);
            e.HasIndex(l => l.AssignedAgentId);
            e.HasIndex(l => l.Phone);
            e.HasQueryFilter(l => !l.IsDeleted);
        });

        builder.Entity<LeadInterest>(e =>
        {
            e.HasOne(i => i.Lead).WithMany(l => l.Interests)
                .HasForeignKey(i => i.LeadId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(i => i.Unit).WithMany()
                .HasForeignKey(i => i.UnitId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(i => new { i.LeadId, i.UnitId }).IsUnique();
        });

        builder.Entity<LeadActivity>(e =>
        {
            e.HasOne(a => a.Lead).WithMany(l => l.Activities)
                .HasForeignKey(a => a.LeadId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(a => a.CreatedAt);
        });

        builder.Entity<SiteVisit>(e =>
        {
            e.HasOne(v => v.Lead).WithMany(l => l.Visits)
                .HasForeignKey(v => v.LeadId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(v => v.Customer).WithMany()
                .HasForeignKey(v => v.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(v => v.AssignedAgent).WithMany()
                .HasForeignKey(v => v.AssignedAgentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(v => v.Project).WithMany()
                .HasForeignKey(v => v.ProjectId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(v => v.Unit).WithMany()
                .HasForeignKey(v => v.UnitId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(v => new { v.VisitDate, v.VisitTime });
        });

        builder.Entity<FollowUp>(e =>
        {
            e.HasOne(f => f.Lead).WithMany(l => l.FollowUps)
                .HasForeignKey(f => f.LeadId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(f => f.DueDate);
        });

        builder.Entity<Favorite>(e =>
        {
            e.HasOne(f => f.Customer).WithMany()
                .HasForeignKey(f => f.CustomerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(f => f.Unit).WithMany()
                .HasForeignKey(f => f.UnitId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(f => new { f.CustomerId, f.UnitId }).IsUnique();
        });

        builder.Entity<LostReason>(e =>
        {
            e.Property(r => r.Name).HasMaxLength(80).IsRequired();
        });

        builder.Entity<AgentRating>(e =>
        {
            e.HasOne(r => r.Lead).WithMany()
                .HasForeignKey(r => r.LeadId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.Customer).WithMany()
                .HasForeignKey(r => r.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Agent).WithMany()
                .HasForeignKey(r => r.AgentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(r => new { r.LeadId, r.CustomerId }).IsUnique();
            e.HasIndex(r => r.AgentId);
        });

        builder.Entity<Notification>(e =>
        {
            e.HasOne(n => n.User).WithMany()
                .HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(n => new { n.UserId, n.IsRead });
            e.HasIndex(n => n.CreatedAt);
        });
    }

    public override int SaveChanges()
    {
        ApplyAuditInformation();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditInformation();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyAuditInformation()
    {
        var now = DateTime.UtcNow;
        var userId = _currentUser?.UserId;

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.CreatedAt == default) entry.Entity.CreatedAt = now;
                entry.Entity.CreatedById ??= userId;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
                entry.Entity.UpdatedById = userId;
            }
        }
    }
}
