using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TracePass.Domain.Entities;
using TracePass.Infrastructure.Identity;

namespace TracePass.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Organization> Organizations => Set<Organization>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Material> Materials => Set<Material>();

    public DbSet<SupplierProfile> SupplierProfiles => Set<SupplierProfile>();

    public DbSet<SupplierMaterialCategory> SupplierMaterialCategories => Set<SupplierMaterialCategory>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<ProductBatch> ProductBatches => Set<ProductBatch>();

    public DbSet<ProductMaterial> ProductMaterials => Set<ProductMaterial>();

    public DbSet<ProductClaim> ProductClaims => Set<ProductClaim>();

    public DbSet<SustainabilityInfo> SustainabilityInfos => Set<SustainabilityInfo>();

    public DbSet<QrCode> QrCodes => Set<QrCode>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<SupplyChainEvent> SupplyChainEvents => Set<SupplyChainEvent>();

    public DbSet<Shipment> Shipments => Set<Shipment>();

    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();

    public DbSet<Certificate> Certificates => Set<Certificate>();

    public DbSet<SupportingDocument> SupportingDocuments => Set<SupportingDocument>();

    public DbSet<ComplianceRule> ComplianceRules => Set<ComplianceRule>();

    public DbSet<ComplianceRequirement> ComplianceRequirements => Set<ComplianceRequirement>();

    public DbSet<ComplianceCheckRun> ComplianceCheckRuns => Set<ComplianceCheckRun>();

    public DbSet<ComplianceCheck> ComplianceChecks => Set<ComplianceCheck>();

    public DbSet<ComplianceReview> ComplianceReviews => Set<ComplianceReview>();

    public DbSet<Recall> Recalls => Set<Recall>();

    public DbSet<RecallNotice> RecallNotices => Set<RecallNotice>();

    public DbSet<Incident> Incidents => Set<Incident>();

    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Organization>(entity =>
        {
            entity.HasKey(organization => organization.Id);

            entity.Property(organization => organization.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(organization => organization.Country)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(organization => organization.RegistrationNumber)
                .HasMaxLength(100);

            entity.Property(organization => organization.ContactEmail)
                .HasMaxLength(256);

            entity.Property(organization => organization.ContactPhone)
                .HasMaxLength(30);

            entity.Property(organization => organization.Type)
                .HasConversion<string>()
                .HasMaxLength(30);

            entity.HasMany<ApplicationUser>()
                .WithOne(user => user.Organization)
                .HasForeignKey(user => user.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.FirstName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(user => user.LastName)
                .HasMaxLength(100)
                .IsRequired();
        });

        builder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(token => token.Id);

            entity.Property(token => token.TokenHash)
                .HasMaxLength(128)
                .IsRequired();

            entity.HasIndex(token => token.TokenHash)
                .IsUnique();

            entity.HasIndex(token => token.UserId);

            entity.Property(token => token.RevokedAt)
                .IsConcurrencyToken();

            entity.HasOne(token => token.User)
                .WithMany()
                .HasForeignKey(token => token.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Material>(entity =>
        {
            entity.HasKey(material => material.Id);

            entity.Property(material => material.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(material => material.Category)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(material => material.OriginCountry)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(material => material.Notes)
                .HasMaxLength(1000);

            entity.HasIndex(material => material.Name);
            entity.HasIndex(material => material.Category);
        });

        builder.Entity<SupplierProfile>(entity =>
        {
            entity.HasKey(profile => profile.Id);

            entity.Property(profile => profile.Rating)
                .HasPrecision(3, 2);

            entity.Property(profile => profile.Notes)
                .HasMaxLength(1000);

            entity.HasOne(profile => profile.Organization)
                .WithOne()
                .HasForeignKey<SupplierProfile>(profile => profile.OrganizationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SupplierMaterialCategory>(entity =>
        {
            entity.HasKey(smc => new { smc.SupplierProfileId, smc.Category });

            entity.Property(smc => smc.Category)
                .HasConversion<string>()
                .HasMaxLength(50);

            entity.HasOne(smc => smc.SupplierProfile)
                .WithMany(profile => profile.MaterialCategories)
                .HasForeignKey(smc => smc.SupplierProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Product>(entity =>
        {
            entity.HasKey(p => p.Id);

            entity.Property(p => p.PassportCode)
                .HasMaxLength(32)
                .IsRequired();

            entity.HasIndex(p => p.PassportCode)
                .IsUnique();

            entity.Property(p => p.StyleNumber)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(p => p.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(p => p.Category)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(p => p.Brand)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(p => p.Description)
                .HasMaxLength(2000);

            entity.Property(p => p.PassportStatus)
                .HasConversion<string>()
                .HasMaxLength(40)
                .IsRequired();

            entity.Property(p => p.ComplianceStatus)
                .HasConversion<string>()
                .HasMaxLength(40)
                .IsRequired();

            entity.HasOne(p => p.ManufacturerOrg)
                .WithMany()
                .HasForeignKey(p => p.ManufacturerOrgId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(p => p.ManufacturerOrgId);
            entity.HasIndex(p => p.PassportStatus);
        });

        builder.Entity<ProductBatch>(entity =>
        {
            entity.HasKey(b => b.Id);

            entity.Property(b => b.BatchNo)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(b => b.ProductionOrderNo)
                .HasMaxLength(100);

            entity.Property(b => b.ProductionLocation)
                .HasMaxLength(200)
                .IsRequired();

            entity.HasOne(b => b.Product)
                .WithMany(p => p.Batches)
                .HasForeignKey(b => b.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(b => new { b.ProductId, b.BatchNo })
                .IsUnique();
        });

        builder.Entity<ProductMaterial>(entity =>
        {
            entity.HasKey(pm => pm.Id);

            entity.Property(pm => pm.Percentage)
                .HasPrecision(5, 2);

            entity.Property(pm => pm.Notes)
                .HasMaxLength(500);

            entity.HasOne(pm => pm.Product)
                .WithMany(p => p.Materials)
                .HasForeignKey(pm => pm.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(pm => pm.Material)
                .WithMany()
                .HasForeignKey(pm => pm.MaterialId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(pm => pm.SupplierOrg)
                .WithMany()
                .HasForeignKey(pm => pm.SupplierOrgId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ProductClaim>(entity =>
        {
            entity.HasKey(pc => pc.Id);

            entity.Property(pc => pc.ClaimType)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(pc => pc.Description)
                .HasMaxLength(500)
                .IsRequired();

            entity.HasOne(pc => pc.Product)
                .WithMany(p => p.Claims)
                .HasForeignKey(pc => pc.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SustainabilityInfo>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.Property(s => s.RecycledContentPercent)
                .HasPrecision(5, 2);

            entity.Property(s => s.CarbonKgPerUnit)
                .HasPrecision(10, 3);

            entity.Property(s => s.RecyclabilityNotes)
                .HasMaxLength(1000);

            entity.HasOne(s => s.Product)
                .WithOne(p => p.SustainabilityInfo)
                .HasForeignKey<SustainabilityInfo>(s => s.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(s => s.ProductId)
                .IsUnique();
        });

        builder.Entity<QrCode>(entity =>
        {
            entity.HasKey(q => q.Id);

            entity.Property(q => q.CodeValue)
                .HasMaxLength(500)
                .IsRequired();

            entity.HasOne(q => q.Product)
                .WithOne(p => p.QrCode)
                .HasForeignKey<QrCode>(q => q.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(q => q.ProductId)
                .IsUnique();
        });

        builder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(a => a.Id);

            entity.Property(a => a.UserId)
                .HasMaxLength(128);

            entity.Property(a => a.Source)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(a => a.Action)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(a => a.EntityType)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(a => a.EntityId)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(a => a.CreatedAt);
            entity.HasIndex(a => new { a.EntityType, a.EntityId });
        });

        builder.Entity<SupplyChainEvent>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.EventType)
                .HasConversion<string>()
                .HasMaxLength(40)
                .IsRequired();

            entity.Property(e => e.Location)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.ReferenceNo)
                .HasMaxLength(100);

            entity.Property(e => e.Notes)
                .HasMaxLength(1000);

            entity.HasOne(e => e.Product)
                .WithMany()
                .HasForeignKey(e => e.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Batch)
                .WithMany()
                .HasForeignKey(e => e.BatchId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.Organization)
                .WithMany()
                .HasForeignKey(e => e.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => new { e.ProductId, e.EventDate });
        });

        builder.Entity<Shipment>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Status)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(s => s.ReferenceNo)
                .HasMaxLength(100);

            entity.HasOne(s => s.Product)
                .WithMany()
                .HasForeignKey(s => s.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(s => s.Batch)
                .WithMany()
                .HasForeignKey(s => s.BatchId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(s => s.FromOrg)
                .WithMany()
                .HasForeignKey(s => s.FromOrgId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(s => s.ToOrg)
                .WithMany()
                .HasForeignKey(s => s.ToOrgId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(s => new { s.ProductId, s.ShippedDate });
        });

        builder.Entity<StoredFile>(entity =>
        {
            entity.HasKey(f => f.Id);

            entity.Property(f => f.OriginalName).HasMaxLength(255).IsRequired();
            entity.Property(f => f.StoredName).HasMaxLength(255).IsRequired();
            entity.Property(f => f.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(f => f.UploadedBy).HasMaxLength(128).IsRequired();
            entity.Property(f => f.Sha256).HasMaxLength(64).IsRequired();

            entity.HasIndex(f => f.StoredName).IsUnique();
        });

        builder.Entity<Certificate>(entity =>
        {
            entity.HasKey(c => c.Id);

            entity.Property(c => c.CertType).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.Property(c => c.CertificateNo).HasMaxLength(120).IsRequired();
            entity.Property(c => c.Issuer).HasMaxLength(200).IsRequired();
            entity.Property(c => c.VerificationStatus).HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(c => c.VerificationNotes).HasMaxLength(1000);
            entity.Property(c => c.VerifiedByUserId).HasMaxLength(128);

            entity.HasOne(c => c.Organization).WithMany().HasForeignKey(c => c.OrganizationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(c => c.Product).WithMany().HasForeignKey(c => c.ProductId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(c => c.Batch).WithMany().HasForeignKey(c => c.BatchId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(c => c.Material).WithMany().HasForeignKey(c => c.MaterialId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(c => c.File).WithMany().HasForeignKey(c => c.FileId).OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(c => new { c.CertificateNo, c.Issuer }).IsUnique();
            entity.HasIndex(c => c.ExpiryDate);
        });

        builder.Entity<SupportingDocument>(entity =>
        {
            entity.HasKey(d => d.Id);

            entity.Property(d => d.Description).HasMaxLength(500).IsRequired();

            entity.HasOne(d => d.Organization).WithMany().HasForeignKey(d => d.OrganizationId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(d => d.Product).WithMany().HasForeignKey(d => d.ProductId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(d => d.Batch).WithMany().HasForeignKey(d => d.BatchId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(d => d.File).WithMany().HasForeignKey(d => d.FileId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ComplianceRule>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.Property(r => r.Name).HasMaxLength(150).IsRequired();
            entity.Property(r => r.RuleType).HasMaxLength(80).IsRequired();
            entity.Property(r => r.ConfigJson).IsRequired();
            entity.Property(r => r.Severity).HasConversion<string>().HasMaxLength(30).IsRequired();
        });

        builder.Entity<ComplianceRequirement>(entity =>
        {
            entity.HasKey(req => req.Id);

            entity.Property(req => req.ProductCategory).HasMaxLength(100).IsRequired();
            entity.Property(req => req.ClaimType).HasConversion<string>().HasMaxLength(50);

            entity.HasOne(req => req.Rule)
                .WithMany(r => r.Requirements)
                .HasForeignKey(req => req.RuleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ComplianceCheckRun>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.Property(r => r.StartedBy).HasMaxLength(128).IsRequired();
            entity.Property(r => r.OverallResult).HasConversion<string>().HasMaxLength(40).IsRequired();

            entity.HasOne(r => r.Product)
                .WithMany()
                .HasForeignKey(r => r.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(r => new { r.ProductId, r.StartedAt });
        });

        builder.Entity<ComplianceCheck>(entity =>
        {
            entity.HasKey(c => c.Id);

            entity.Property(c => c.RuleName).HasMaxLength(150).IsRequired();
            entity.Property(c => c.RuleType).HasMaxLength(80).IsRequired();
            entity.Property(c => c.Severity).HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(c => c.Result).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(c => c.ReasonCode).HasMaxLength(100).IsRequired();
            entity.Property(c => c.Details).HasMaxLength(1000).IsRequired();
            entity.Property(c => c.Explanation).HasMaxLength(2000);

            entity.HasOne(c => c.Run)
                .WithMany(r => r.Checks)
                .HasForeignKey(c => c.RunId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(c => c.Product)
                .WithMany()
                .HasForeignKey(c => c.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(c => c.Rule)
                .WithMany()
                .HasForeignKey(c => c.RuleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ComplianceReview>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.Property(r => r.ReviewerId).HasMaxLength(128).IsRequired();
            entity.Property(r => r.Decision).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.Property(r => r.Comments).HasMaxLength(2000).IsRequired();

            entity.HasOne(r => r.Product)
                .WithMany()
                .HasForeignKey(r => r.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.Run)
                .WithMany()
                .HasForeignKey(r => r.RunId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Recall>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.Property(r => r.RecallCode).HasMaxLength(50).IsRequired();
            entity.Property(r => r.Reason).HasMaxLength(1000).IsRequired();
            entity.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(r => r.InitiatedBy).HasMaxLength(128).IsRequired();

            entity.HasIndex(r => r.RecallCode).IsUnique();

            entity.HasOne(r => r.Product).WithMany().HasForeignKey(r => r.ProductId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(r => r.Batch).WithMany().HasForeignKey(r => r.BatchId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<RecallNotice>(entity =>
        {
            entity.HasKey(n => n.Id);

            entity.HasOne(n => n.Recall).WithMany(r => r.Notices).HasForeignKey(n => n.RecallId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(n => n.Organization).WithMany().HasForeignKey(n => n.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Incident>(entity =>
        {
            entity.HasKey(i => i.Id);

            entity.Property(i => i.Description).HasMaxLength(2000).IsRequired();
            entity.Property(i => i.Severity).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(i => i.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(i => i.ReportedBy).HasMaxLength(128).IsRequired();
            entity.Property(i => i.AssignedTo).HasMaxLength(150);
            entity.Property(i => i.ResolutionNotes).HasMaxLength(2000);

            entity.HasOne(i => i.Product).WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Notification>(entity =>
        {
            entity.HasKey(n => n.Id);

            entity.Property(n => n.UserId).HasMaxLength(128).IsRequired();
            entity.Property(n => n.Type).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.Property(n => n.Message).HasMaxLength(1000).IsRequired();
            entity.Property(n => n.LinkEntityType).HasMaxLength(100);
            entity.Property(n => n.LinkEntityId).HasMaxLength(100);

            entity.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt });
        });
    }
}
