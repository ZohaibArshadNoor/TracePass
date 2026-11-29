using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TracePass.Application.Certificates;
using TracePass.Domain.Entities;
using TracePass.Infrastructure.Identity;

namespace TracePass.Infrastructure.Data.Seeding;

public static class DemoDataSeeder
{
    private const string DemoPassword = "password123";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task SeedUsersOnlyAsync(UserManager<ApplicationUser> userManager)
    {
        await EnsureUserAsync(userManager, "admin@test.com", "Ahmed", "Khan", TracePassRoles.Administrator, null, DemoPassword);
        await EnsureUserAsync(userManager, "manufacturer@test.com", "Zohaib", "Arshad", TracePassRoles.Manufacturer, null, DemoPassword);
        await EnsureUserAsync(userManager, "supplier@test.com", "Usman", "Ali", TracePassRoles.Supplier, null, DemoPassword);
        await EnsureUserAsync(userManager, "auditor@test.com", "Sarah", "Ahmed", TracePassRoles.Auditor, null, DemoPassword);
        await EnsureUserAsync(userManager, "distributor@test.com", "Michael", "Weber", TracePassRoles.Distributor, null, DemoPassword);
        await EnsureUserAsync(userManager, "buyer@test.com", "Emma", "De Vries", TracePassRoles.Buyer, null, DemoPassword);
    }

    public static async Task SeedAsync(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        IFileStorage? fileStorage = null)
    {
        var jsonPath = Path.Combine(AppContext.BaseDirectory, "Data", "Seeding", "demo-seed-data.json");
        if (!File.Exists(jsonPath))
        {
            return;
        }

        var raw = await File.ReadAllTextAsync(jsonPath);
        var seed = JsonSerializer.Deserialize<DemoSeedRoot>(raw, JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize demo-seed-data.json.");

        var now = DateTimeOffset.UtcNow;

        // 1. Organizations + SupplierProfiles + SupplierMaterialCategories
        var orgsByName = new Dictionary<string, Organization>(StringComparer.OrdinalIgnoreCase);
        foreach (var o in seed.Organizations)
        {
            var org = await dbContext.Organizations.FirstOrDefaultAsync(x => x.Name == o.Name);
            if (org is null)
            {
                org = new Organization
                {
                    Name = o.Name,
                    Type = o.Type,
                    Country = o.Country,
                    RegistrationNumber = o.RegistrationNumber,
                    ContactEmail = o.ContactEmail,
                    ContactPhone = o.ContactPhone,
                    IsVerified = o.IsVerified,
                    IsActive = true,
                    CreatedAt = now.AddDays(-60),
                    UpdatedAt = now.AddDays(-60)
                };
                dbContext.Organizations.Add(org);
                await dbContext.SaveChangesAsync();
            }

            orgsByName[org.Name] = org;

            if (o.Type == OrganizationType.Supplier)
            {
                var existingProfile = await dbContext.SupplierProfiles
                    .FirstOrDefaultAsync(p => p.OrganizationId == org.Id);
                if (existingProfile is null)
                {
                    var profile = new SupplierProfile
                    {
                        OrganizationId = org.Id,
                        Rating = o.SupplierRating ?? 4.5m,
                        Notes = o.SupplierNotes,
                        CreatedAt = now.AddDays(-60)
                    };
                    foreach (var cat in o.SupportedCategories.Distinct())
                    {
                        profile.MaterialCategories.Add(new SupplierMaterialCategory { Category = cat });
                    }
                    dbContext.SupplierProfiles.Add(profile);
                    await dbContext.SaveChangesAsync();
                }
            }
        }

        // 2. Users (linked to their Organizations, password "password123")
        var usersByEmail = new Dictionary<string, ApplicationUser>(StringComparer.OrdinalIgnoreCase);
        foreach (var u in seed.Users)
        {
            Guid? orgId = !string.IsNullOrWhiteSpace(u.OrganizationName) && orgsByName.TryGetValue(u.OrganizationName, out var org)
                ? org.Id
                : null;
            var user = await EnsureUserAsync(
                userManager,
                u.Email,
                u.FirstName,
                u.LastName,
                u.Role,
                orgId,
                string.IsNullOrWhiteSpace(u.Password) ? DemoPassword : u.Password);
            usersByEmail[u.Email] = user;
        }

        // Skip remaining seeding if products already exist
        if (await dbContext.Products.AnyAsync())
        {
            return;
        }

        // 3. Materials
        var materialsByName = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in seed.Materials)
        {
            var mat = await dbContext.Materials.FirstOrDefaultAsync(x => x.Name == m.Name);
            if (mat is null)
            {
                mat = new Material
                {
                    Name = m.Name,
                    Category = m.Category,
                    OriginCountry = m.OriginCountry,
                    Notes = m.Notes,
                    IsActive = true,
                    CreatedAt = now.AddDays(-50)
                };
                dbContext.Materials.Add(mat);
                await dbContext.SaveChangesAsync();
            }
            materialsByName[mat.Name] = mat;
        }

        // 4. StoredFiles (persist minimal valid PDF stub on disk if IFileStorage is available)
        var filesByName = new Dictionary<string, StoredFile>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in seed.StoredFiles)
        {
            var uploadedBy = usersByEmail.TryGetValue(f.UploadedByEmail, out var uploader) ? uploader.Id : "system";
            var stubPdfBytes = BuildValidStubPdf(f.OriginalName);
            var sha256 = Convert.ToHexString(SHA256.HashData(stubPdfBytes)).ToLowerInvariant();

            string storedName;
            if (fileStorage is not null)
            {
                await using var ms = new MemoryStream(stubPdfBytes);
                storedName = await fileStorage.SaveAsync(ms, Path.GetExtension(f.OriginalName));
            }
            else
            {
                storedName = $"{Guid.NewGuid():N}{Path.GetExtension(f.OriginalName)}";
            }

            var stored = new StoredFile
            {
                OriginalName = f.OriginalName,
                StoredName = storedName,
                ContentType = f.ContentType,
                SizeBytes = stubPdfBytes.LongLength,
                UploadedBy = uploadedBy,
                Sha256 = sha256,
                CreatedAt = now.AddDays(-20),
                UpdatedAt = now.AddDays(-20)
            };
            dbContext.StoredFiles.Add(stored);
            filesByName[f.OriginalName] = stored;
        }
        await dbContext.SaveChangesAsync();

        // 5. Products, QrCodes, Composition, Claims, Sustainability, Batches, Events, Shipments
        var productsByCode = new Dictionary<string, Product>(StringComparer.OrdinalIgnoreCase);
        var batchesByKey = new Dictionary<string, ProductBatch>(StringComparer.OrdinalIgnoreCase);

        foreach (var p in seed.Products)
        {
            var mfgOrg = orgsByName[p.ManufacturerOrgName];
            var product = new Product
            {
                PassportCode = p.PassportCode,
                StyleNumber = p.StyleNumber,
                Name = p.Name,
                Category = p.Category,
                Brand = p.Brand,
                ManufacturerOrgId = mfgOrg.Id,
                Description = p.Description,
                PassportStatus = p.PassportStatus,
                ComplianceStatus = p.ComplianceStatus,
                PublishedAt = p.PassportStatus == PassportStatus.Published ? now.AddDays(-p.PublishedDaysAgo) : null,
                CreatedAt = now.AddDays(-30),
                UpdatedAt = now.AddDays(-p.PublishedDaysAgo)
            };
            dbContext.Products.Add(product);
            productsByCode[product.PassportCode] = product;

            if (p.QrCode is not null)
            {
                dbContext.QrCodes.Add(new QrCode
                {
                    ProductId = product.Id,
                    CodeValue = p.QrCode.CodeValue,
                    GeneratedAt = now.AddDays(-p.QrCode.GeneratedDaysAgo),
                    CreatedAt = now.AddDays(-p.QrCode.GeneratedDaysAgo),
                    UpdatedAt = now.AddDays(-p.QrCode.GeneratedDaysAgo)
                });
            }

            foreach (var comp in p.Composition)
            {
                dbContext.ProductMaterials.Add(new ProductMaterial
                {
                    ProductId = product.Id,
                    MaterialId = materialsByName[comp.MaterialName].Id,
                    SupplierOrgId = orgsByName[comp.SupplierOrgName].Id,
                    Percentage = comp.Percentage,
                    Notes = comp.Notes
                });
            }

            foreach (var claim in p.Claims)
            {
                dbContext.ProductClaims.Add(new ProductClaim
                {
                    ProductId = product.Id,
                    ClaimType = claim.ClaimType,
                    Description = claim.Description
                });
            }

            if (p.Sustainability is not null)
            {
                dbContext.SustainabilityInfos.Add(new SustainabilityInfo
                {
                    ProductId = product.Id,
                    RecycledContentPercent = p.Sustainability.RecycledContentPercent,
                    CarbonKgPerUnit = p.Sustainability.CarbonKgPerUnit,
                    RecyclabilityNotes = p.Sustainability.RecyclabilityNotes
                });
            }

            foreach (var b in p.Batches)
            {
                var batch = new ProductBatch
                {
                    ProductId = product.Id,
                    BatchNo = b.BatchNo,
                    ProductionOrderNo = b.ProductionOrderNo,
                    ManufactureDate = now.AddDays(-b.ManufactureDaysAgo),
                    ProductionLocation = b.ProductionLocation,
                    Quantity = b.Quantity
                };
                dbContext.ProductBatches.Add(batch);
                batchesByKey[$"{p.PassportCode}:{b.BatchNo}"] = batch;
            }

            foreach (var ev in p.Events)
            {
                Guid? batchId = !string.IsNullOrWhiteSpace(ev.BatchNo) &&
                                batchesByKey.TryGetValue($"{p.PassportCode}:{ev.BatchNo}", out var bObj)
                    ? bObj.Id
                    : null;

                dbContext.SupplyChainEvents.Add(new SupplyChainEvent
                {
                    ProductId = product.Id,
                    BatchId = batchId,
                    EventType = ev.EventType,
                    EventDate = now.AddDays(-ev.DaysAgo),
                    Location = ev.Location,
                    OrganizationId = orgsByName[ev.OrganizationName].Id,
                    ReferenceNo = ev.ReferenceNo,
                    Notes = ev.Notes
                });
            }

            foreach (var sh in p.Shipments)
            {
                Guid? batchId = !string.IsNullOrWhiteSpace(sh.BatchNo) &&
                                batchesByKey.TryGetValue($"{p.PassportCode}:{sh.BatchNo}", out var bObj)
                    ? bObj.Id
                    : null;

                var shippedAt = now.AddDays(-sh.ShippedDaysAgo);
                var receivedAt = sh.ReceivedDaysAgo.HasValue ? now.AddDays(-sh.ReceivedDaysAgo.Value) : (DateTimeOffset?)null;
                if (receivedAt.HasValue && receivedAt.Value < shippedAt)
                {
                    receivedAt = shippedAt;
                }

                dbContext.Shipments.Add(new Shipment
                {
                    ProductId = product.Id,
                    BatchId = batchId,
                    FromOrgId = orgsByName[sh.FromOrgName].Id,
                    ToOrgId = orgsByName[sh.ToOrgName].Id,
                    ShippedDate = shippedAt,
                    ReceivedDate = receivedAt,
                    Quantity = sh.Quantity,
                    Status = sh.Status,
                    ReferenceNo = sh.ReferenceNo
                });
            }
        }
        await dbContext.SaveChangesAsync();

        // 6. Certificates
        var certsByNo = new Dictionary<string, Certificate>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in seed.Certificates)
        {
            Guid? productId = !string.IsNullOrWhiteSpace(c.ProductPassportCode) &&
                              productsByCode.TryGetValue(c.ProductPassportCode, out var prod)
                ? prod.Id
                : null;
            Guid? batchId = !string.IsNullOrWhiteSpace(c.ProductPassportCode) &&
                            !string.IsNullOrWhiteSpace(c.BatchNo) &&
                            batchesByKey.TryGetValue($"{c.ProductPassportCode}:{c.BatchNo}", out var bObj)
                ? bObj.Id
                : null;
            Guid? materialId = !string.IsNullOrWhiteSpace(c.MaterialName) &&
                               materialsByName.TryGetValue(c.MaterialName, out var mat)
                ? mat.Id
                : null;
            Guid? fileId = !string.IsNullOrWhiteSpace(c.FileOriginalName) &&
                           filesByName.TryGetValue(c.FileOriginalName, out var sf)
                ? sf.Id
                : null;
            string? verifiedBy = !string.IsNullOrWhiteSpace(c.VerifiedByEmail) &&
                                 usersByEmail.TryGetValue(c.VerifiedByEmail, out var verifier)
                ? verifier.Id
                : null;

            var cert = new Certificate
            {
                OrganizationId = orgsByName[c.OrganizationName].Id,
                ProductId = productId,
                BatchId = batchId,
                MaterialId = materialId,
                CertType = c.CertType,
                CertificateNo = c.CertificateNo,
                Issuer = c.Issuer,
                IssueDate = now.AddDays(-c.IssuedDaysAgo),
                ExpiryDate = now.AddDays(c.ExpiryDaysFromToday),
                FileId = fileId,
                VerificationStatus = c.VerificationStatus,
                VerificationNotes = c.VerificationNotes,
                VerifiedByUserId = verifiedBy,
                VerifiedAt = verifiedBy is not null ? now.AddDays(-Math.Max(1, c.IssuedDaysAgo / 3)) : null
            };
            dbContext.Certificates.Add(cert);
            certsByNo[cert.CertificateNo] = cert;
        }

        // 7. SupportingDocuments
        foreach (var d in seed.SupportingDocuments)
        {
            Guid? orgId = !string.IsNullOrWhiteSpace(d.OrganizationName) &&
                          orgsByName.TryGetValue(d.OrganizationName, out var org)
                ? org.Id
                : null;
            Guid? productId = !string.IsNullOrWhiteSpace(d.ProductPassportCode) &&
                              productsByCode.TryGetValue(d.ProductPassportCode, out var prod)
                ? prod.Id
                : null;
            Guid? batchId = !string.IsNullOrWhiteSpace(d.ProductPassportCode) &&
                            !string.IsNullOrWhiteSpace(d.BatchNo) &&
                            batchesByKey.TryGetValue($"{d.ProductPassportCode}:{d.BatchNo}", out var bObj)
                ? bObj.Id
                : null;

            dbContext.SupportingDocuments.Add(new SupportingDocument
            {
                OrganizationId = orgId,
                ProductId = productId,
                BatchId = batchId,
                FileId = filesByName[d.FileOriginalName].Id,
                Description = d.Description
            });
        }

        // 8. ComplianceRules & ComplianceRequirements
        var rulesByName = new Dictionary<string, ComplianceRule>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in seed.ComplianceRules)
        {
            var existing = await dbContext.ComplianceRules.FirstOrDefaultAsync(x => x.Name == r.Name);
            if (existing is null)
            {
                existing = new ComplianceRule
                {
                    Name = r.Name,
                    RuleType = r.RuleType,
                    ConfigJson = r.ConfigJson,
                    Severity = r.Severity,
                    IsActive = r.IsActive,
                    CreatedAt = now.AddDays(-60),
                    UpdatedAt = now.AddDays(-60)
                };
                dbContext.ComplianceRules.Add(existing);
                await dbContext.SaveChangesAsync();
            }
            rulesByName[existing.Name] = existing;
        }

        foreach (var req in seed.ComplianceRequirements)
        {
            if (rulesByName.TryGetValue(req.RuleName, out var rule))
            {
                dbContext.ComplianceRequirements.Add(new ComplianceRequirement
                {
                    RuleId = rule.Id,
                    ProductCategory = req.ProductCategory,
                    ClaimType = req.ClaimType
                });
            }
        }
        await dbContext.SaveChangesAsync();

        // 9. ComplianceCheckRuns & ComplianceChecks
        var latestRunByProduct = new Dictionary<string, ComplianceCheckRun>(StringComparer.OrdinalIgnoreCase);
        foreach (var runSeed in seed.ComplianceCheckRuns)
        {
            var product = productsByCode[runSeed.ProductPassportCode];
            var startedBy = usersByEmail.TryGetValue(runSeed.StartedByEmail, out var starter) ? starter.Id : "system";
            var startedAt = now.AddDays(-runSeed.StartedDaysAgo);

            var run = new ComplianceCheckRun
            {
                ProductId = product.Id,
                StartedBy = startedBy,
                StartedAt = startedAt,
                OverallResult = runSeed.OverallResult,
                CreatedAt = startedAt
            };
            dbContext.ComplianceCheckRuns.Add(run);
            latestRunByProduct[product.PassportCode] = run;

            foreach (var chk in runSeed.Checks)
            {
                var rule = rulesByName[chk.RuleName];
                dbContext.ComplianceChecks.Add(new ComplianceCheck
                {
                    RunId = run.Id,
                    ProductId = product.Id,
                    RuleId = rule.Id,
                    RuleName = rule.Name,
                    RuleType = rule.RuleType,
                    Severity = rule.Severity,
                    Result = chk.Result,
                    ReasonCode = chk.ReasonCode,
                    Details = chk.Details,
                    Explanation = chk.Explanation,
                    CheckedAt = startedAt
                });
            }
        }
        await dbContext.SaveChangesAsync();

        // 10. ComplianceReviews
        foreach (var rev in seed.ComplianceReviews)
        {
            var product = productsByCode[rev.ProductPassportCode];
            var run = latestRunByProduct[rev.ProductPassportCode];
            var reviewer = usersByEmail[rev.ReviewerEmail];

            dbContext.ComplianceReviews.Add(new ComplianceReview
            {
                ProductId = product.Id,
                RunId = run.Id,
                ReviewerId = reviewer.Id,
                Decision = rev.Decision,
                Comments = rev.Comments,
                ReviewedAt = now.AddDays(-rev.ReviewedDaysAgo)
            });
        }

        // 11. Recalls & RecallNotices
        var recallsByCode = new Dictionary<string, Recall>(StringComparer.OrdinalIgnoreCase);
        foreach (var rec in seed.Recalls)
        {
            var product = productsByCode[rec.ProductPassportCode];
            Guid? batchId = !string.IsNullOrWhiteSpace(rec.BatchNo) &&
                            batchesByKey.TryGetValue($"{rec.ProductPassportCode}:{rec.BatchNo}", out var bObj)
                ? bObj.Id
                : null;
            var initiator = usersByEmail[rec.InitiatedByEmail];
            var initiatedAt = now.AddDays(-rec.InitiatedDaysAgo);

            var recall = new Recall
            {
                ProductId = product.Id,
                BatchId = batchId,
                RecallCode = rec.RecallCode,
                Reason = rec.Reason,
                Status = rec.Status,
                InitiatedBy = initiator.Id,
                InitiatedAt = initiatedAt,
                CreatedAt = initiatedAt,
                UpdatedAt = initiatedAt
            };

            foreach (var n in rec.Notices)
            {
                recall.Notices.Add(new RecallNotice
                {
                    RecallId = recall.Id,
                    OrganizationId = orgsByName[n.OrganizationName].Id,
                    SentAt = now.AddDays(-n.SentDaysAgo),
                    AcknowledgedAt = n.AcknowledgedDaysAgo.HasValue ? now.AddDays(-n.AcknowledgedDaysAgo.Value) : null
                });
            }

            dbContext.Recalls.Add(recall);
            recallsByCode[recall.RecallCode] = recall;
        }

        // 12. Incidents
        foreach (var inc in seed.Incidents)
        {
            var product = productsByCode[inc.ProductPassportCode];
            var reporter = usersByEmail[inc.ReportedByEmail];
            var reportedAt = now.AddDays(-inc.ReportedDaysAgo);

            dbContext.Incidents.Add(new Incident
            {
                ProductId = product.Id,
                Description = inc.Description,
                Severity = inc.Severity,
                Status = inc.Status,
                ReportedBy = reporter.Id,
                AssignedTo = inc.AssignedToEmail,
                ResolutionNotes = inc.ResolutionNotes,
                ReportedAt = reportedAt,
                ResolvedAt = inc.Status == IncidentStatus.Resolved ? reportedAt.AddDays(1) : null,
                CreatedAt = reportedAt,
                UpdatedAt = reportedAt
            });
        }

        // 13. Notifications
        foreach (var notif in seed.Notifications)
        {
            var user = usersByEmail[notif.UserEmail];
            dbContext.Notifications.Add(new Notification
            {
                UserId = user.Id,
                Type = notif.Type,
                Message = notif.Message,
                LinkEntityType = notif.LinkEntityType,
                IsRead = notif.IsRead,
                CreatedAt = now.AddDays(-notif.CreatedDaysAgo)
            });
        }

        // 14. AuditLogs
        foreach (var log in seed.AuditLogs)
        {
            string? actorId = !string.IsNullOrWhiteSpace(log.UserEmail) &&
                              usersByEmail.TryGetValue(log.UserEmail, out var actor)
                ? actor.Id
                : null;

            string entityId = log.EntityTargetCode;
            if (productsByCode.TryGetValue(log.EntityTargetCode, out var pObj))
            {
                entityId = pObj.Id.ToString();
            }
            else if (recallsByCode.TryGetValue(log.EntityTargetCode, out var rObj))
            {
                entityId = rObj.Id.ToString();
            }
            else if (certsByNo.TryGetValue(log.EntityTargetCode, out var cObj))
            {
                entityId = cObj.Id.ToString();
            }
            else if (orgsByName.TryGetValue(log.EntityTargetCode, out var oObj))
            {
                entityId = oObj.Id.ToString();
            }

            dbContext.AuditLogs.Add(new AuditLog
            {
                UserId = actorId,
                Source = log.Source,
                Action = log.Action,
                EntityType = log.EntityType,
                EntityId = entityId,
                OldValue = log.OldValue,
                NewValue = log.NewValue,
                CreatedAt = now.AddDays(-log.CreatedDaysAgo)
            });
        }

        await dbContext.SaveChangesAsync();
    }

    private static byte[] BuildValidStubPdf(string title)
    {
        var content = $"%PDF-1.4\n% TracePass Demo Evidence File: {title}\n1 0 obj<< /Type /Catalog /Pages 2 0 R >>endobj\n2 0 obj<< /Type /Pages /Count 0 >>endobj\ntrailer<< /Root 1 0 R >>\n%%EOF\n";
        return Encoding.ASCII.GetBytes(content);
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string firstName,
        string lastName,
        string role,
        Guid? organizationId,
        string password)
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

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Could not seed demo user '{email}': {errors}");
            }
        }
        else
        {
            var dirty = false;
            if (user.FirstName != firstName) { user.FirstName = firstName; dirty = true; }
            if (user.LastName != lastName) { user.LastName = lastName; dirty = true; }
            if (user.OrganizationId != organizationId) { user.OrganizationId = organizationId; dirty = true; }
            if (dirty)
            {
                await userManager.UpdateAsync(user);
            }

            if (!await userManager.CheckPasswordAsync(user, password))
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(user);
                var resetResult = await userManager.ResetPasswordAsync(user, token, password);
                if (!resetResult.Succeeded)
                {
                    var errors = string.Join("; ", resetResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Could not reset demo user password for '{email}': {errors}");
                }
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }

    private sealed class DemoSeedRoot
    {
        public List<OrgSeed> Organizations { get; set; } = [];
        public List<UserSeed> Users { get; set; } = [];
        public List<MaterialSeed> Materials { get; set; } = [];
        public List<StoredFileSeed> StoredFiles { get; set; } = [];
        public List<ProductSeed> Products { get; set; } = [];
        public List<CertificateSeed> Certificates { get; set; } = [];
        public List<SupportingDocSeed> SupportingDocuments { get; set; } = [];
        public List<RuleSeed> ComplianceRules { get; set; } = [];
        public List<RequirementSeed> ComplianceRequirements { get; set; } = [];
        public List<CheckRunSeed> ComplianceCheckRuns { get; set; } = [];
        public List<ReviewSeed> ComplianceReviews { get; set; } = [];
        public List<RecallSeed> Recalls { get; set; } = [];
        public List<IncidentSeed> Incidents { get; set; } = [];
        public List<NotificationSeed> Notifications { get; set; } = [];
        public List<AuditLogSeed> AuditLogs { get; set; } = [];
    }

    private sealed class OrgSeed
    {
        public string Name { get; set; } = "";
        public OrganizationType Type { get; set; }
        public string Country { get; set; } = "";
        public string? RegistrationNumber { get; set; }
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
        public bool IsVerified { get; set; }
        public decimal? SupplierRating { get; set; }
        public string? SupplierNotes { get; set; }
        public List<MaterialCategory> SupportedCategories { get; set; } = [];
    }

    private sealed class UserSeed
    {
        public string Email { get; set; } = "";
        public string Password { get; set; } = "";
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public string Role { get; set; } = "";
        public string? OrganizationName { get; set; }
    }

    private sealed class MaterialSeed
    {
        public string Name { get; set; } = "";
        public MaterialCategory Category { get; set; }
        public string OriginCountry { get; set; } = "";
        public string? Notes { get; set; }
    }

    private sealed class StoredFileSeed
    {
        public string OriginalName { get; set; } = "";
        public string ContentType { get; set; } = "application/pdf";
        public long SizeBytes { get; set; }
        public string UploadedByEmail { get; set; } = "";
    }

    private sealed class ProductSeed
    {
        public string PassportCode { get; set; } = "";
        public string StyleNumber { get; set; } = "";
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public string Brand { get; set; } = "";
        public string ManufacturerOrgName { get; set; } = "";
        public string? Description { get; set; }
        public PassportStatus PassportStatus { get; set; }
        public ComplianceStatus ComplianceStatus { get; set; }
        public int PublishedDaysAgo { get; set; }
        public QrSeed? QrCode { get; set; }
        public List<CompSeed> Composition { get; set; } = [];
        public List<ClaimSeed> Claims { get; set; } = [];
        public SustSeed? Sustainability { get; set; }
        public List<BatchSeed> Batches { get; set; } = [];
        public List<EventSeed> Events { get; set; } = [];
        public List<ShipmentSeed> Shipments { get; set; } = [];
    }

    private sealed class QrSeed { public string CodeValue { get; set; } = ""; public int GeneratedDaysAgo { get; set; } }
    private sealed class CompSeed { public string MaterialName { get; set; } = ""; public string SupplierOrgName { get; set; } = ""; public decimal Percentage { get; set; } public string? Notes { get; set; } }
    private sealed class ClaimSeed { public ClaimType ClaimType { get; set; } public string Description { get; set; } = ""; }
    private sealed class SustSeed { public decimal? RecycledContentPercent { get; set; } public decimal? CarbonKgPerUnit { get; set; } public string? RecyclabilityNotes { get; set; } }
    private sealed class BatchSeed { public string BatchNo { get; set; } = ""; public string? ProductionOrderNo { get; set; } public int ManufactureDaysAgo { get; set; } public string ProductionLocation { get; set; } = ""; public int Quantity { get; set; } }
    private sealed class EventSeed { public SupplyChainEventType EventType { get; set; } public string? BatchNo { get; set; } public int DaysAgo { get; set; } public string Location { get; set; } = ""; public string OrganizationName { get; set; } = ""; public string? ReferenceNo { get; set; } public string? Notes { get; set; } }
    private sealed class ShipmentSeed { public string? BatchNo { get; set; } public string FromOrgName { get; set; } = ""; public string ToOrgName { get; set; } = ""; public int ShippedDaysAgo { get; set; } public int? ReceivedDaysAgo { get; set; } public int Quantity { get; set; } public ShipmentStatus Status { get; set; } public string? ReferenceNo { get; set; } }

    private sealed class CertificateSeed
    {
        public string OrganizationName { get; set; } = "";
        public string? ProductPassportCode { get; set; }
        public string? BatchNo { get; set; }
        public string? MaterialName { get; set; }
        public CertType CertType { get; set; }
        public string CertificateNo { get; set; } = "";
        public string Issuer { get; set; } = "";
        public int IssuedDaysAgo { get; set; }
        public int ExpiryDaysFromToday { get; set; }
        public string? FileOriginalName { get; set; }
        public VerificationStatus VerificationStatus { get; set; }
        public string? VerificationNotes { get; set; }
        public string? VerifiedByEmail { get; set; }
    }

    private sealed class SupportingDocSeed
    {
        public string? OrganizationName { get; set; }
        public string? ProductPassportCode { get; set; }
        public string? BatchNo { get; set; }
        public string FileOriginalName { get; set; } = "";
        public string Description { get; set; } = "";
    }

    private sealed class RuleSeed { public string Name { get; set; } = ""; public string RuleType { get; set; } = ""; public string ConfigJson { get; set; } = "{}"; public RuleSeverity Severity { get; set; } public bool IsActive { get; set; } }
    private sealed class RequirementSeed { public string RuleName { get; set; } = ""; public string ProductCategory { get; set; } = ""; public ClaimType? ClaimType { get; set; } }
    private sealed class CheckRunSeed { public string ProductPassportCode { get; set; } = ""; public string StartedByEmail { get; set; } = ""; public int StartedDaysAgo { get; set; } public ComplianceStatus OverallResult { get; set; } public List<CheckSeed> Checks { get; set; } = []; }
    private sealed class CheckSeed { public string RuleName { get; set; } = ""; public CheckResult Result { get; set; } public string ReasonCode { get; set; } = ""; public string Details { get; set; } = ""; public string? Explanation { get; set; } }
    private sealed class ReviewSeed { public string ProductPassportCode { get; set; } = ""; public string ReviewerEmail { get; set; } = ""; public ReviewDecision Decision { get; set; } public string Comments { get; set; } = ""; public int ReviewedDaysAgo { get; set; } }
    private sealed class RecallSeed { public string RecallCode { get; set; } = ""; public string ProductPassportCode { get; set; } = ""; public string? BatchNo { get; set; } public string Reason { get; set; } = ""; public RecallStatus Status { get; set; } public string InitiatedByEmail { get; set; } = ""; public int InitiatedDaysAgo { get; set; } public List<RecallNoticeSeed> Notices { get; set; } = []; }
    private sealed class RecallNoticeSeed { public string OrganizationName { get; set; } = ""; public int SentDaysAgo { get; set; } public int? AcknowledgedDaysAgo { get; set; } }
    private sealed class IncidentSeed { public string ProductPassportCode { get; set; } = ""; public IncidentSeverity Severity { get; set; } public IncidentStatus Status { get; set; } public string ReportedByEmail { get; set; } = ""; public string? AssignedToEmail { get; set; } public string Description { get; set; } = ""; public string? ResolutionNotes { get; set; } public int ReportedDaysAgo { get; set; } }
    private sealed class NotificationSeed { public string UserEmail { get; set; } = ""; public NotificationType Type { get; set; } public string Message { get; set; } = ""; public string? LinkEntityType { get; set; } public bool IsRead { get; set; } public int CreatedDaysAgo { get; set; } }
    private sealed class AuditLogSeed { public string? UserEmail { get; set; } public AuditSource Source { get; set; } public string Action { get; set; } = ""; public string EntityType { get; set; } = ""; public string EntityTargetCode { get; set; } = ""; public string? OldValue { get; set; } public string? NewValue { get; set; } public int CreatedDaysAgo { get; set; } }
}
