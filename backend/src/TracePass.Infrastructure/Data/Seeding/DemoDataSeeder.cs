using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TracePass.Domain.Entities;
using TracePass.Infrastructure.Identity;

namespace TracePass.Infrastructure.Data.Seeding;

public static class DemoDataSeeder
{
    private const string DemoPassword = "password123";

    public static async Task SeedUsersOnlyAsync(UserManager<ApplicationUser> userManager)
    {
        await EnsureUserAsync(userManager, "admin@test.com", "Admin", "User", TracePassRoles.Administrator, null);
        await EnsureUserAsync(userManager, "manufacturer@test.com", "Ahmad", "Shah", TracePassRoles.Manufacturer, null);
        await EnsureUserAsync(userManager, "supplier@test.com", "Bilal", "Tariq", TracePassRoles.Supplier, null);
        await EnsureUserAsync(userManager, "dyesupplier@test.com", "Sana", "Mirza", TracePassRoles.Supplier, null);
        await EnsureUserAsync(userManager, "auditor@test.com", "Fatima", "Khan", TracePassRoles.Auditor, null);
        await EnsureUserAsync(userManager, "distributor@test.com", "Lukas", "Weber", TracePassRoles.Distributor, null);
        await EnsureUserAsync(userManager, "buyer@test.com", "Elena", "Richter", TracePassRoles.Buyer, null);
    }

    public static async Task SeedAsync(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager)
    {
        var now = DateTimeOffset.UtcNow;

        // 1. Ensure Demo Organizations exist
        var karachiKnit = await EnsureOrgAsync(dbContext, new Organization
        {
            Name = "Karachi Knit Works",
            Type = OrganizationType.Manufacturer,
            RegistrationNumber = "PK-MFG-KKW-001",
            Country = "Pakistan",
            ContactEmail = "compliance@karachiknit.pk",
            ContactPhone = "+922135550101",
            IsVerified = true,
            IsActive = true
        });

        var indusSpinning = await EnsureOrgAsync(dbContext, new Organization
        {
            Name = "Indus Valley Spinning Mills",
            Type = OrganizationType.Supplier,
            RegistrationNumber = "PK-REG-SPIN-010",
            Country = "Pakistan",
            ContactEmail = "sales@indusspinning.pk",
            ContactPhone = "+92418877110",
            IsVerified = true,
            IsActive = true
        });

        var lahoreDye = await EnsureOrgAsync(dbContext, new Organization
        {
            Name = "Lahore EcoDye Works",
            Type = OrganizationType.Supplier,
            RegistrationNumber = "PK-SUP-LEW-022",
            Country = "Pakistan",
            ContactEmail = "qa@lahoreecodye.pk",
            ContactPhone = "+924235550202",
            IsVerified = true,
            IsActive = true
        });

        var crescentTrims = await EnsureOrgAsync(dbContext, new Organization
        {
            Name = "Crescent Trims & Labels",
            Type = OrganizationType.Supplier,
            RegistrationNumber = "PK-SUP-CTL-033",
            Country = "Pakistan",
            ContactEmail = "orders@crescenttrims.pk",
            ContactPhone = "+922135550303",
            IsVerified = false,
            IsActive = true
        });

        var euBuyer = await EnsureOrgAsync(dbContext, new Organization
        {
            Name = "EU Fashion Buyer GmbH",
            Type = OrganizationType.Distributor,
            RegistrationNumber = "DE-DIST-EFB-401",
            Country = "Germany",
            ContactEmail = "sourcing@eufashion.de",
            ContactPhone = "+49305550404",
            IsVerified = true,
            IsActive = true
        });

        var auditPro = await EnsureOrgAsync(dbContext, new Organization
        {
            Name = "AuditPro International",
            Type = OrganizationType.AuditFirm,
            RegistrationNumber = "UK-AUD-API-901",
            Country = "United Kingdom",
            ContactEmail = "reviews@auditpro.co.uk",
            ContactPhone = "+442079460901",
            IsVerified = true,
            IsActive = true
        });

        await EnsureSupplierProfileAsync(dbContext, lahoreDye.Id, 4.5m, "ZDHC MRSL compliant reactive dye house.", [MaterialCategory.Dye, MaterialCategory.Fabric]);
        await EnsureSupplierProfileAsync(dbContext, crescentTrims.Id, 4.1m, "Recycled zippers, buttons, and GOTS care labels.", [MaterialCategory.Trim, MaterialCategory.Packaging]);

        // 2. Ensure Demo Users across all roles (password: "123")
        var adminUser = await EnsureUserAsync(userManager, "admin@test.com", "Admin", "User", TracePassRoles.Administrator, null);
        var mfgUser = await EnsureUserAsync(userManager, "manufacturer@test.com", "Ahmad", "Shah", TracePassRoles.Manufacturer, karachiKnit.Id);
        await EnsureUserAsync(userManager, "supplier@test.com", "Bilal", "Tariq", TracePassRoles.Supplier, indusSpinning.Id);
        await EnsureUserAsync(userManager, "dyesupplier@test.com", "Sana", "Mirza", TracePassRoles.Supplier, lahoreDye.Id);
        var auditorUser = await EnsureUserAsync(userManager, "auditor@test.com", "Fatima", "Khan", TracePassRoles.Auditor, auditPro.Id);
        await EnsureUserAsync(userManager, "distributor@test.com", "Lukas", "Weber", TracePassRoles.Distributor, euBuyer.Id);
        await EnsureUserAsync(userManager, "buyer@test.com", "Elena", "Richter", TracePassRoles.Buyer, euBuyer.Id);

        // Skip product/workflow seeding if demo products already exist
        if (await dbContext.Products.AnyAsync())
        {
            return;
        }

        var cottonFibre = await dbContext.Materials.FirstAsync(m => m.Name.Contains("Organic Cotton Fibre"));
        var recycledPoly = await dbContext.Materials.FirstAsync(m => m.Name.Contains("Recycled Polyester Staple"));
        var reactiveDye = await dbContext.Materials.FirstAsync(m => m.Name.Contains("Eco-Reactive Navy"));
        var careLabel = await dbContext.Materials.FirstAsync(m => m.Name.Contains("Care Labels"));

        // 3. Product 1: Published & Compliant Organic Cotton Polo Shirt (TP-BF4K9X)
        var polo = new Product
        {
            PassportCode = "TP-BF4K9X",
            StyleNumber = "GW-2025-001",
            Name = "Organic Cotton Polo Shirt",
            Category = "Knitwear",
            Brand = "GreenWear",
            ManufacturerOrgId = karachiKnit.Id,
            Description = "100% GOTS-certified ring-spun organic cotton polo shirt crafted for EU sustainable apparel retail.",
            PassportStatus = PassportStatus.Published,
            ComplianceStatus = ComplianceStatus.Compliant,
            PublishedAt = now.AddDays(-12),
            CreatedAt = now.AddDays(-16),
            UpdatedAt = now.AddDays(-12)
        };
        dbContext.Products.Add(polo);

        var poloBatch = new ProductBatch
        {
            ProductId = polo.Id,
            BatchNo = "B-2025-071",
            ProductionOrderNo = "PO-KKW-8841",
            ManufactureDate = now.AddDays(-25),
            ProductionLocation = "Karachi, Pakistan",
            Quantity = 12000,
            CreatedAt = now.AddDays(-16),
            UpdatedAt = now.AddDays(-16)
        };
        dbContext.ProductBatches.Add(poloBatch);

        dbContext.ProductMaterials.AddRange(
            new ProductMaterial
            {
                ProductId = polo.Id,
                MaterialId = cottonFibre.Id,
                SupplierOrgId = indusSpinning.Id,
                Percentage = 100m,
                Notes = "Primary combed organic cotton body"
            },
            new ProductMaterial
            {
                ProductId = polo.Id,
                MaterialId = reactiveDye.Id,
                SupplierOrgId = lahoreDye.Id,
                Percentage = 4m,
                Notes = "Low-impact navy reactive dye"
            });

        dbContext.ProductClaims.AddRange(
            new ProductClaim { ProductId = polo.Id, ClaimType = ClaimType.OrganicCotton, Description = "100% GOTS Certified Organic Cotton" },
            new ProductClaim { ProductId = polo.Id, ClaimType = ClaimType.RestrictedSubstancesFree, Description = "OEKO-TEX Standard 100 Class I compliant" });

        dbContext.SustainabilityInfos.Add(new SustainabilityInfo
        {
            ProductId = polo.Id,
            RecycledContentPercent = 15m,
            CarbonKgPerUnit = 2.4m,
            RecyclabilityNotes = "100% biodegradable natural cotton fibres; remove care label before textile recycling."
        });

        dbContext.QrCodes.Add(new QrCode
        {
            ProductId = polo.Id,
            CodeValue = "http://localhost:5173/p/TP-BF4K9X",
            GeneratedAt = now.AddDays(-12)
        });

        // 4. Product 2: UnderReview Hoodie (TP-8F4K9X) - ready for Auditor Review demo
        var hoodie = new Product
        {
            PassportCode = "TP-8F4K9X",
            StyleNumber = "GW-2025-002",
            Name = "Recycled Poly-Cotton Fleece Hoodie",
            Category = "Outerwear",
            Brand = "GreenWear",
            ManufacturerOrgId = karachiKnit.Id,
            Description = "Heavyweight 320 GSM fleece blend combining organic cotton and recycled PET polyester.",
            PassportStatus = PassportStatus.UnderReview,
            ComplianceStatus = ComplianceStatus.NonCompliant,
            CreatedAt = now.AddDays(-5),
            UpdatedAt = now.AddDays(-1)
        };
        dbContext.Products.Add(hoodie);

        var hoodieBatch = new ProductBatch
        {
            ProductId = hoodie.Id,
            BatchNo = "B-2025-088",
            ProductionOrderNo = "PO-KKW-9012",
            ManufactureDate = now.AddDays(-8),
            ProductionLocation = "Karachi, Pakistan",
            Quantity = 4500
        };
        dbContext.ProductBatches.Add(hoodieBatch);

        dbContext.ProductMaterials.AddRange(
            new ProductMaterial { ProductId = hoodie.Id, MaterialId = cottonFibre.Id, SupplierOrgId = indusSpinning.Id, Percentage = 60m },
            new ProductMaterial { ProductId = hoodie.Id, MaterialId = recycledPoly.Id, SupplierOrgId = lahoreDye.Id, Percentage = 40m },
            new ProductMaterial { ProductId = hoodie.Id, MaterialId = careLabel.Id, SupplierOrgId = crescentTrims.Id, Percentage = 1m });

        dbContext.ProductClaims.AddRange(
            new ProductClaim { ProductId = hoodie.Id, ClaimType = ClaimType.OrganicCotton, Description = "60% GOTS Organic Cotton" },
            new ProductClaim { ProductId = hoodie.Id, ClaimType = ClaimType.RecycledContent, Description = "40% GRS Post-Consumer Recycled Polyester" });

        // 5. Product 3: CorrectionsRequested Chino (TP-3C9M2P)
        var chino = new Product
        {
            PassportCode = "TP-3C9M2P",
            StyleNumber = "UL-2025-014",
            Name = "Combed Cotton Chino Trouser",
            Category = "Bottomwear",
            Brand = "UrbanLoom",
            ManufacturerOrgId = karachiKnit.Id,
            Description = "Tailored twill chino dyed with low-impact reactive pigments.",
            PassportStatus = PassportStatus.CorrectionsRequested,
            ComplianceStatus = ComplianceStatus.NonCompliant,
            CreatedAt = now.AddDays(-9),
            UpdatedAt = now.AddDays(-2)
        };
        dbContext.Products.Add(chino);

        var chinoBatch = new ProductBatch
        {
            ProductId = chino.Id,
            BatchNo = "B-2025-044",
            ProductionOrderNo = "PO-KKW-8420",
            ManufactureDate = now.AddDays(-18),
            ProductionLocation = "Karachi, Pakistan",
            Quantity = 3200
        };
        dbContext.ProductBatches.Add(chinoBatch);

        // 6. Product 4: Draft Denim Jacket (TP-7D2R5N)
        var jacket = new Product
        {
            PassportCode = "TP-7D2R5N",
            StyleNumber = "ID-2025-009",
            Name = "Sustainable Indigo Denim Jacket",
            Category = "Outerwear",
            Brand = "IndusDenim",
            ManufacturerOrgId = karachiKnit.Id,
            Description = "Draft passport awaiting final trim supplier verification.",
            PassportStatus = PassportStatus.Draft,
            ComplianceStatus = ComplianceStatus.NotEvaluated,
            CreatedAt = now.AddDays(-2),
            UpdatedAt = now.AddDays(-2)
        };
        dbContext.Products.Add(jacket);

        // 7. Traceability Events & Shipments for Polo
        dbContext.SupplyChainEvents.AddRange(
            new SupplyChainEvent { ProductId = polo.Id, BatchId = poloBatch.Id, EventType = SupplyChainEventType.FibreSourced, EventDate = now.AddDays(-35), Location = "Multan, Pakistan", OrganizationId = indusSpinning.Id, ReferenceNo = "LOT-MLT-101", Notes = "Organic cotton harvested and ginned" },
            new SupplyChainEvent { ProductId = polo.Id, BatchId = poloBatch.Id, EventType = SupplyChainEventType.Spinning, EventDate = now.AddDays(-30), Location = "Faisalabad, Pakistan", OrganizationId = indusSpinning.Id, ReferenceNo = "SPN-FSD-204", Notes = "30/1 Ne combed ring-spun yarn" },
            new SupplyChainEvent { ProductId = polo.Id, BatchId = poloBatch.Id, EventType = SupplyChainEventType.Dyeing, EventDate = now.AddDays(-26), Location = "Lahore, Pakistan", OrganizationId = lahoreDye.Id, ReferenceNo = "DYE-LHE-309", Notes = "ZDHC compliant navy reactive dyeing" },
            new SupplyChainEvent { ProductId = polo.Id, BatchId = poloBatch.Id, EventType = SupplyChainEventType.Stitching, EventDate = now.AddDays(-22), Location = "Karachi, Pakistan", OrganizationId = karachiKnit.Id, ReferenceNo = "STH-KHI-412", Notes = "Cut & sew assembly completed" },
            new SupplyChainEvent { ProductId = polo.Id, BatchId = poloBatch.Id, EventType = SupplyChainEventType.Packing, EventDate = now.AddDays(-18), Location = "Karachi, Pakistan", OrganizationId = karachiKnit.Id, ReferenceNo = "PCK-KHI-505", Notes = "Packed with FSC certified hangtags and QR labels" });

        dbContext.Shipments.AddRange(
            new Shipment { ProductId = polo.Id, BatchId = poloBatch.Id, FromOrgId = indusSpinning.Id, ToOrgId = karachiKnit.Id, ShippedDate = now.AddDays(-28), ReceivedDate = now.AddDays(-27), Quantity = 12000, Status = ShipmentStatus.Received, ReferenceNo = "SHP-PK-901" },
            new Shipment { ProductId = polo.Id, BatchId = poloBatch.Id, FromOrgId = karachiKnit.Id, ToOrgId = euBuyer.Id, ShippedDate = now.AddDays(-10), Quantity = 12000, Status = ShipmentStatus.InTransit, ReferenceNo = "EXP-DE-402" });

        // 8. Certificates (Verified, Expiring Soon, and Pending)
        dbContext.Certificates.AddRange(
            new Certificate
            {
                OrganizationId = indusSpinning.Id,
                ProductId = polo.Id,
                MaterialId = cottonFibre.Id,
                CertType = CertType.GOTS,
                CertificateNo = "GOTS-123456",
                Issuer = "Control Union",
                IssueDate = now.AddMonths(-3),
                ExpiryDate = now.AddMonths(9),
                VerificationStatus = VerificationStatus.Verified,
                VerificationNotes = "Scope certificate verified against CU registry.",
                VerifiedByUserId = auditorUser.Id,
                VerifiedAt = now.AddDays(-14)
            },
            new Certificate
            {
                OrganizationId = lahoreDye.Id,
                ProductId = polo.Id,
                MaterialId = reactiveDye.Id,
                CertType = CertType.OekoTex100,
                CertificateNo = "OEKO-12545",
                Issuer = "Hohenstein Institute",
                IssueDate = now.AddMonths(-11),
                ExpiryDate = now.AddDays(18),
                VerificationStatus = VerificationStatus.Verified,
                VerificationNotes = "Expiring within 30 days — renewal advised.",
                VerifiedByUserId = auditorUser.Id,
                VerifiedAt = now.AddDays(-14)
            },
            new Certificate
            {
                OrganizationId = lahoreDye.Id,
                ProductId = hoodie.Id,
                MaterialId = recycledPoly.Id,
                CertType = CertType.GRS,
                CertificateNo = "GRS-PENDING-77",
                Issuer = "Intertek",
                IssueDate = now.AddMonths(-1),
                ExpiryDate = now.AddMonths(11),
                VerificationStatus = VerificationStatus.Pending
            });

        // 9. Compliance Check Runs & Reviews
        var rules = await dbContext.ComplianceRules.AsNoTracking().ToListAsync();
        var firstRule = rules.FirstOrDefault();

        var poloRun = new ComplianceCheckRun
        {
            ProductId = polo.Id,
            StartedBy = mfgUser.Id,
            StartedAt = now.AddDays(-13),
            OverallResult = ComplianceStatus.Compliant
        };
        dbContext.ComplianceCheckRuns.Add(poloRun);

        if (firstRule is not null)
        {
            foreach (var r in rules)
            {
                dbContext.ComplianceChecks.Add(new ComplianceCheck
                {
                    RunId = poloRun.Id,
                    ProductId = polo.Id,
                    RuleId = r.Id,
                    RuleName = r.Name,
                    RuleType = r.RuleType,
                    Severity = r.Severity,
                    Result = CheckResult.Pass,
                    ReasonCode = "DEMO_PASS",
                    Details = "All required conditions satisfied.",
                    CheckedAt = now.AddDays(-13)
                });
            }
        }

        dbContext.ComplianceReviews.Add(new ComplianceReview
        {
            ProductId = polo.Id,
            RunId = poloRun.Id,
            ReviewerId = auditorUser.Id,
            Decision = ReviewDecision.Approved,
            Comments = "All GOTS and OEKO-TEX proofs verified. Approved for EU DPP publishing.",
            ReviewedAt = now.AddDays(-12)
        });

        var hoodieRun = new ComplianceCheckRun
        {
            ProductId = hoodie.Id,
            StartedBy = auditorUser.Id,
            StartedAt = now.AddDays(-1),
            OverallResult = ComplianceStatus.NonCompliant
        };
        dbContext.ComplianceCheckRuns.Add(hoodieRun);

        foreach (var r in rules.Take(4))
        {
            var isCertRule = r.RuleType is "ClaimNeedsEvidence" or "SupplierVerified";
            dbContext.ComplianceChecks.Add(new ComplianceCheck
            {
                RunId = hoodieRun.Id,
                ProductId = hoodie.Id,
                RuleId = r.Id,
                RuleName = r.Name,
                RuleType = r.RuleType,
                Severity = r.Severity,
                Result = isCertRule ? CheckResult.Fail : CheckResult.Pass,
                ReasonCode = isCertRule ? "MISSING_EVIDENCE_OR_VERIFICATION" : "DEMO_PASS",
                Details = isCertRule ? "GRS certificate verification pending and Crescent Trims not yet verified." : "Passed.",
                CheckedAt = now.AddDays(-1)
            });
        }

        // 10. Recall, Incident, Notifications & AuditLogs
        var recall = new Recall
        {
            ProductId = chino.Id,
            BatchId = chinoBatch.Id,
            RecallCode = "RC-2025-001",
            Reason = "Detected dye batch shade variance requiring partner inspection before EU dispatch.",
            Status = RecallStatus.Open,
            InitiatedBy = auditorUser.Id,
            InitiatedAt = now.AddDays(-2)
        };
        recall.Notices.Add(new RecallNotice { RecallId = recall.Id, OrganizationId = karachiKnit.Id, SentAt = now.AddDays(-2), AcknowledgedAt = now.AddDays(-1) });
        recall.Notices.Add(new RecallNotice { RecallId = recall.Id, OrganizationId = lahoreDye.Id, SentAt = now.AddDays(-2) });
        dbContext.Recalls.Add(recall);

        dbContext.Incidents.Add(new Incident
        {
            ProductId = hoodie.Id,
            Description = "Pending GRS transaction certificate reference mismatch on batch B-2025-088.",
            Severity = IncidentSeverity.Medium,
            ReportedBy = auditorUser.Id,
            Status = IncidentStatus.Open,
            ReportedAt = now.AddDays(-1)
        });

        dbContext.Notifications.AddRange(
            new Notification { UserId = adminUser.Id, Type = NotificationType.CertificateExpiring, Message = "OEKO-12545 expires in 18 days for Organic Cotton Polo Shirt.", LinkEntityType = nameof(Certificate), IsRead = false },
            new Notification { UserId = mfgUser.Id, Type = NotificationType.CorrectionsRequested, Message = "Corrections requested on Combed Cotton Chino Trouser (TP-3C9M2P).", LinkEntityType = nameof(Product), LinkEntityId = chino.Id.ToString(), IsRead = false },
            new Notification { UserId = auditorUser.Id, Type = NotificationType.ReviewRequested, Message = "Passport TP-8F4K9X (Recycled Poly-Cotton Fleece Hoodie) awaits auditor review.", LinkEntityType = nameof(Product), LinkEntityId = hoodie.Id.ToString(), IsRead = false });

        dbContext.AuditLogs.AddRange(
            new AuditLog { UserId = mfgUser.Id, Source = AuditSource.User, Action = "ProductPublished", EntityType = nameof(Product), EntityId = polo.Id.ToString(), NewValue = "{\"PassportCode\":\"TP-BF4K9X\",\"Status\":\"Published\"}", CreatedAt = now.AddDays(-12) },
            new AuditLog { UserId = auditorUser.Id, Source = AuditSource.User, Action = "ComplianceReview_Approved", EntityType = nameof(ComplianceReview), EntityId = polo.Id.ToString(), NewValue = "{\"Decision\":\"Approved\"}", CreatedAt = now.AddDays(-12) },
            new AuditLog { UserId = auditorUser.Id, Source = AuditSource.System, Action = "ComplianceCheckRunExecuted", EntityType = nameof(ComplianceCheckRun), EntityId = hoodieRun.Id.ToString(), NewValue = "{\"OverallResult\":\"NonCompliant\"}", CreatedAt = now.AddDays(-1) },
            new AuditLog { UserId = auditorUser.Id, Source = AuditSource.User, Action = "RecallInitiated", EntityType = nameof(Recall), EntityId = recall.Id.ToString(), NewValue = "{\"RecallCode\":\"RC-2025-001\"}", CreatedAt = now.AddDays(-2) });

        await dbContext.SaveChangesAsync();
    }

    private static async Task<Organization> EnsureOrgAsync(ApplicationDbContext dbContext, Organization candidate)
    {
        var existing = await dbContext.Organizations.FirstOrDefaultAsync(o => o.Name == candidate.Name);
        if (existing is not null)
        {
            return existing;
        }

        dbContext.Organizations.Add(candidate);
        await dbContext.SaveChangesAsync();
        return candidate;
    }

    private static async Task EnsureSupplierProfileAsync(
        ApplicationDbContext dbContext,
        Guid organizationId,
        decimal rating,
        string notes,
        MaterialCategory[] categories)
    {
        var existing = await dbContext.SupplierProfiles.FirstOrDefaultAsync(p => p.OrganizationId == organizationId);
        if (existing is not null)
        {
            return;
        }

        var profile = new SupplierProfile
        {
            OrganizationId = organizationId,
            Rating = rating,
            Notes = notes,
            CreatedAt = DateTimeOffset.UtcNow
        };
        foreach (var cat in categories)
        {
            profile.MaterialCategories.Add(new SupplierMaterialCategory { Category = cat });
        }

        dbContext.SupplierProfiles.Add(profile);
        await dbContext.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string firstName,
        string lastName,
        string role,
        Guid? organizationId)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName,
                OrganizationId = organizationId,
                IsActive = true
            };

            var result = await userManager.CreateAsync(user, DemoPassword);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Could not seed demo user '{email}': {errors}");
            }
        }
        else if (!await userManager.CheckPasswordAsync(user, DemoPassword))
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var resetResult = await userManager.ResetPasswordAsync(user, token, DemoPassword);
            if (!resetResult.Succeeded)
            {
                var errors = string.Join("; ", resetResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Could not reset demo user password for '{email}': {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }
}
