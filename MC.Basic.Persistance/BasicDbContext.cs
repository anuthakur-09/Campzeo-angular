using MC.Basic.Domains.Common;
using MC.Basic.Domains.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Basic.Persistance
{
    public class BasicDbContext : DbContext
    {
        public BasicDbContext(DbContextOptions<BasicDbContext> options) : base(options) { }
        public DbSet<Organisation> Organizations { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Campaign> Campaigns { get; set; }
        public DbSet<CampaignPost> CampaignPosts { get; set; }
        public DbSet<PostTransaction> PostTransactions { get; set; }
        public DbSet<PostInsight> PostInsights { get; set; }
        public DbSet<Contact> Contact { get; set; }
        public DbSet<AdminPlatformConfiguration> AdminPlatformConfigurations { get; set; }
        public DbSet<JobSetting> JobSettings { get; set; }

        public DbSet<Plan> Plans { get; set; }
        public DbSet<Subscription> Subscriptions { get; set; }
        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<PaymentRecord> PaymentRecords { get; set; }

        public DbSet<Enquiry> Enquiries { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<LogEvents> LogEvents { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(BasicDbContext).Assembly);

            // Campaign <-> Contact many-to-many
            modelBuilder.Entity<Campaign>()
                .HasMany(c => c.Contacts)
                .WithMany(c => c.Campaigns)
                .UsingEntity(j => j.ToTable("CampaignContacts"));

            // Map LogEvents to Logs table (no primary key)
            modelBuilder.Entity<LogEvents>(entity =>
            {
                entity.HasNoKey();
                entity.ToTable("Logs");
            });

            // 👇 Add Invoice mapping here
            modelBuilder.Entity<Invoice>(entity =>
            {
                entity.ToTable("Invoices");

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Status).HasMaxLength(50);
                entity.Property(e => e.Currency).HasMaxLength(10);
                entity.Property(e => e.Description).HasMaxLength(500);
                entity.Property(e => e.InvoiceNumber).HasMaxLength(100);
                entity.Property(e => e.PaymentMethod).HasMaxLength(50);
                entity.Property(e => e.TaxInformation).HasMaxLength(200);

                // Relationship with Subscription
                entity.HasOne(e => e.Subscription)
                      .WithMany(s => s.Invoices)
                      .HasForeignKey(e => e.SubscriptionId);
            });

            base.OnModelCreating(modelBuilder);
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = new CancellationToken())
        {
            try
            {
                foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
                {
                    switch (entry.State)
                    {
                        case EntityState.Added:
                            entry.Entity.CreatedDate = DateTime.Now;
                            break;
                        case EntityState.Modified:
                            entry.Entity.LastModifiedDate = DateTime.Now;
                            break;
                    }
                }

                return await base.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                // Capture inner exception
                Console.WriteLine("Exception: " + ex.Message);
                if (ex.InnerException != null)
                    Console.WriteLine("Inner Exception: " + ex.InnerException.Message);

                throw; // rethrow the exception
            }
        }

    }
}
