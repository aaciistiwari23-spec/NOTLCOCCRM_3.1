using Microsoft.EntityFrameworkCore;
using NCC_MMS.Models;

namespace NCC_MMS.Data
{
    public class ChamberContext : DbContext
    {
        private readonly IHttpContextAccessor? _httpContextAccessor;

        public string UserName { get; private set; }

        public ChamberContext(DbContextOptions<ChamberContext> options, IHttpContextAccessor httpContextAccessor)
            : base(options)
        {
            _httpContextAccessor = httpContextAccessor;
            UserName = _httpContextAccessor.HttpContext?.User?.Identity?.Name ?? "Seed Data";
        }

        public ChamberContext(DbContextOptions<ChamberContext> options)
            : base(options)
        {
            UserName = "Seed Data";
        }

        public DbSet<Member> Members { get; set; }
        public DbSet<MembershipStatus> MembershipStatuses { get; set; }
        public DbSet<MembershipType> MembershipTypes { get; set; }
        public DbSet<MembershipCategory> MembershipCategories { get; set; }
        public DbSet<MembershipSubCategory> MembershipSubCategories { get; set; }
        public DbSet<Contact> Contacts { get; set; }
        public DbSet<MemberNote> MemberNotes { get; set; }
        public DbSet<MemberClassification> MemberClassifications { get; set; }
        public DbSet<DiscountOffer> DiscountOffers { get; set; }
        public DbSet<CancellationReason> CancellationReasons { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<MembershipStatus>()
                .HasMany<Member>(s => s.Members)
                .WithOne(m => m.MembershipStatus)
                .HasForeignKey(m => m.MembershipStatusID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Member>()
                .HasIndex(m => m.BusinessName)
                .IsUnique();

            modelBuilder.Entity<Member>()
                .Property(m => m.RowVersion)
                .IsRowVersion();

            modelBuilder.Entity<DiscountOffer>()
                .Property(d => d.RowVersion)
                .IsRowVersion();

            modelBuilder.Entity<MembershipType>()
                .HasMany(mt => mt.Members)
                .WithOne(m => m.MembershipType)
                .HasForeignKey(m => m.MembershipTypeID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MemberClassification>()
                .HasKey(mc => mc.ID);

            modelBuilder.Entity<MemberClassification>()
                .HasIndex(mc => new { mc.MemberID, mc.MembershipSubCategoryID })
                .IsUnique();

            modelBuilder.Entity<MemberClassification>()
                .HasOne(mc => mc.Member)
                .WithMany(m => m.MemberClassifications)
                .HasForeignKey(mc => mc.MemberID)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MemberClassification>()
                .HasOne(mc => mc.MembershipSubCategory)
                .WithMany(sc => sc.MemberClassifications)
                .HasForeignKey(mc => mc.MembershipSubCategoryID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MembershipCategory>()
                .HasMany(c => c.MembershipSubCategories)
                .WithOne(sc => sc.MembershipCategory!)
                .HasForeignKey(sc => sc.MembershipCategoryID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Contact>()
                .HasOne(c => c.Member)
                .WithMany(m => m.Contacts)
                .HasForeignKey(c => c.MemberID)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MemberNote>()
                .HasOne(n => n.Member)
                .WithMany(m => m.Notes)
                .HasForeignKey(n => n.MemberID)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<DiscountOffer>()
                .HasOne(d => d.OfferingMember)
                .WithMany(m => m.DiscountOffers)
                .HasForeignKey(d => d.OfferingMemberID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Member>()
                .HasOne(m => m.CancellationReason)
                .WithMany(r => r.Members)
                .HasForeignKey(m => m.CancellationReasonID)
                .OnDelete(DeleteBehavior.Restrict);
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            OnBeforeSaving();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            OnBeforeSaving();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        private void OnBeforeSaving()
        {
            var entries = ChangeTracker.Entries();

            foreach (var entry in entries)
            {
                if (entry.Entity is IAuditable trackable)
                {
                    var now = DateTime.UtcNow;

                    switch (entry.State)
                    {
                        case EntityState.Added:
                            trackable.CreatedOn = now;
                            trackable.CreatedBy = UserName;
                            trackable.UpdatedOn = now;
                            trackable.UpdatedBy = UserName;
                            break;

                        case EntityState.Modified:
                            trackable.UpdatedOn = now;
                            trackable.UpdatedBy = UserName;
                            break;
                    }
                }
            }
        }
    }
}