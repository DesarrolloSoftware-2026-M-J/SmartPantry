using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SmartPantry.ExpirationWarnings;
using SmartPantry.HouseholdMembers;
using SmartPantry.PantryItems;
using SmartPantry.Products;
using SmartPantry.UserPreferences;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.BackgroundJobs.EntityFrameworkCore;
using Volo.Abp.BlobStoring.Database.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using System;
using System.Linq;
using System.Text.Json;
using SmartPantry.ExternalCalls;

namespace SmartPantry.EntityFrameworkCore;

[ReplaceDbContext(typeof(IIdentityDbContext))]
[ConnectionStringName("Default")]
public class SmartPantryDbContext :
    AbpDbContext<SmartPantryDbContext>,
    IIdentityDbContext
{
    /* Add DbSet properties for your Aggregate Roots / Entities here. */
    public DbSet<Product> Products { get; set; }
    public DbSet<PantryItem> PantryItems { get; set; }
    public DbSet<ExpirationWarning> ExpirationWarnings { get; set; }
    public DbSet<UserPreference> UserPreferences { get; set; }
    public DbSet<HouseholdMember> HouseholdMembers { get; set; }
    public DbSet<ExternalCallLog> ExternalCallLogs { get; set; }


    #region Entities from the modules

    /* Notice: We only implemented IIdentityProDbContext 
     * and replaced them for this DbContext. This allows you to perform JOIN
     * queries for the entities of these modules over the repositories easily. You
     * typically don't need that for other modules. But, if you need, you can
     * implement the DbContext interface of the needed module and use ReplaceDbContext
     * attribute just like IIdentityProDbContext .
     *
     * More info: Replacing a DbContext of a module ensures that the related module
     * uses this DbContext on runtime. Otherwise, it will use its own DbContext class.
     */

    // Identity
    public DbSet<IdentityUser> Users { get; set; }
    public DbSet<IdentityRole> Roles { get; set; }
    public DbSet<IdentityClaimType> ClaimTypes { get; set; }
    public DbSet<OrganizationUnit> OrganizationUnits { get; set; }
    public DbSet<IdentitySecurityLog> SecurityLogs { get; set; }
    public DbSet<IdentityLinkUser> LinkUsers { get; set; }
    public DbSet<IdentityUserDelegation> UserDelegations { get; set; }
    public DbSet<IdentitySession> Sessions { get; set; }

    #endregion

    public SmartPantryDbContext(DbContextOptions<SmartPantryDbContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        /* Include modules to your migration db context */

        builder.ConfigurePermissionManagement();
        builder.ConfigureSettingManagement();
        builder.ConfigureBackgroundJobs();
        builder.ConfigureAuditLogging();
        builder.ConfigureFeatureManagement();
        builder.ConfigureIdentity();
        builder.ConfigureOpenIddict();
        builder.ConfigureBlobStoring();

        /* Configure your own tables/entities inside here */

        builder.Entity<Product>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "Products", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(ProductConsts.MaxNameLength);
            b.Property(x => x.Brand)
                .HasMaxLength(ProductConsts.MaxBrandLength);
            b.Property(x => x.Barcode)
                .IsRequired()
                .HasMaxLength(ProductConsts.MaxBarcodeLength);

            var listConverter = new ValueConverter<IReadOnlyList<string>, string>(
                list => JsonSerializer.Serialize(list, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>());

            var listComparer = new ValueComparer<IReadOnlyList<string>>(
                (left, right) => left!.SequenceEqual(right!),
                list => list.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
                list => list.ToList());

            b.Property(x => x.Ingredients).HasConversion(listConverter!, listComparer!);
            b.Property(x => x.Allergens).HasConversion(listConverter!, listComparer!);

            b.HasIndex(x => x.Barcode)
                .IsUnique()
                .HasDatabaseName($"UX_{SmartPantryConsts.DbTablePrefix}Products_Barcode");
        });

        builder.Entity<PantryItem>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "PantryItems", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.OwnerId).IsRequired();
            b.Property(x => x.ProductId).IsRequired();
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.ExpirationDate);
            b.Property(x => x.Quantity).HasPrecision(18, 3);
            b.Property(x => x.Unit).HasMaxLength(32);
            b.Property(x => x.Unit).HasMaxLength(32);
            b.Property(x => x.Note).HasMaxLength(PantryItemConsts.MaxNoteLength);
            b.Property(x => x.ConsumedAt);
        });

        builder.Entity<ExpirationWarning>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "ExpirationWarnings", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.PantryItemId).IsRequired();
            b.Property(x => x.Type).IsRequired();
            b.Property(x => x.ExpirationDate).IsRequired();
            b.Property(x => x.IsActive).IsRequired();

            b.HasOne<PantryItem>()
                .WithMany()
                .HasForeignKey(x => x.PantryItemId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => new { x.PantryItemId, x.Type })
                .IsUnique()
                .HasDatabaseName($"UX_{SmartPantryConsts.DbTablePrefix}ExpirationWarnings_PantryItemId_Type");
        });

        builder.Entity<UserPreference>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "UserPreferences", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.ShowAlerts).IsRequired();

            var listConverter = new ValueConverter<IReadOnlyList<string>, string>(
                list => JsonSerializer.Serialize(list, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>());

            var listComparer = new ValueComparer<IReadOnlyList<string>>(
                (left, right) => left!.SequenceEqual(right!),
                list => list.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
                list => list.ToList());

            b.Property(x => x.Allergens)
                .HasConversion(listConverter, listComparer)
                .IsRequired();

            b.Property(x => x.Ingredients)
                .HasConversion(listConverter, listComparer)
                .IsRequired();

            b.HasIndex(x => x.UserId)
                .IsUnique()
                .HasDatabaseName($"UX_{SmartPantryConsts.DbTablePrefix}UserPreferences_UserId");
        });

        builder.Entity<HouseholdMember>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "HouseholdMembers", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.OwnerId).IsRequired();
            b.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(HouseholdMemberConsts.MaxNameLength);

            var listConverter = new ValueConverter<IReadOnlyList<string>, string>(
                list => JsonSerializer.Serialize(list, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>());

            var listComparer = new ValueComparer<IReadOnlyList<string>>(
                (left, right) => left!.SequenceEqual(right!),
                list => list.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
                list => list.ToList());

            b.Property(x => x.Allergens)
                .HasConversion(listConverter, listComparer)
                .IsRequired();

            b.Property(x => x.Ingredients)
                .HasConversion(listConverter, listComparer)
                .IsRequired();

            /* Nombre único por usuario. SQL Server compara sin distinguir mayúsculas,
               así que "Lucas" y "lucas" cuentan como el mismo nombre. */
            b.HasIndex(x => new { x.OwnerId, x.Name })
                .IsUnique()
                .HasDatabaseName($"UX_{SmartPantryConsts.DbTablePrefix}HouseholdMembers_OwnerId_Name");
        });

        builder.Entity<ExternalCallLog>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "ExternalCallLogs", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.CallType).IsRequired();
            b.Property(x => x.DurationMs).IsRequired();
            b.Property(x => x.Result).IsRequired();
            b.Property(x => x.CreationTime).IsRequired();
            b.HasIndex(x => x.CreationTime);
        });
    }
}