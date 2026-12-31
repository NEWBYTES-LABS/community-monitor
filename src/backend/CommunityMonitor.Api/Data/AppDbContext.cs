using CommunityMonitor.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CommunityMonitor.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<ReportCategory> ReportCategories => Set<ReportCategory>();
    public DbSet<SeverityOption> SeverityOptions => Set<SeverityOption>();
    public DbSet<ReportTemplate> ReportTemplates => Set<ReportTemplate>();
    public DbSet<Zone> Zones => Set<Zone>();
    public DbSet<Consent> Consents => Set<Consent>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<ReportEvidence> ReportEvidence => Set<ReportEvidence>();
    public DbSet<ReportStatusHistory> ReportStatusHistory => Set<ReportStatusHistory>();
    public DbSet<ModerationAction> ModerationActions => Set<ModerationAction>();
    public DbSet<ReportVote> ReportVotes => Set<ReportVote>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<OtpCode> OtpCodes => Set<OtpCode>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    private const string JsonbColumnType = "jsonb";
    private const string LowSeverityNameI18n = "{\"es\":\"Baja\",\"en\":\"Low\"}";
    private const string MediumSeverityKey = "medium";
    private const string MediumSeverityNameI18n = "{\"es\":\"Media\",\"en\":\"Medium\"}";
    private const string HighSeverityNameI18n = "{\"es\":\"Alta\",\"en\":\"High\"}";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("postgis");

        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("users");
            e.HasKey(u => u.Id);
            e.HasIndex(u => u.Email).IsUnique().HasFilter("email IS NOT NULL");
            e.HasIndex(u => u.OAuthSub).IsUnique().HasFilter("oauth_sub IS NOT NULL");
            e.HasIndex(u => u.Phone).IsUnique().HasFilter("phone IS NOT NULL");
            e.Property(u => u.Alias).HasMaxLength(64).IsRequired();
            e.Property(u => u.Email).HasMaxLength(320);
            e.Property(u => u.Phone).HasMaxLength(32);
            e.Property(u => u.Role).HasConversion<string>().HasMaxLength(16);
        });

        modelBuilder.Entity<ReportCategory>(e =>
        {
            e.ToTable("report_categories");
            e.HasKey(c => c.Id);
            e.HasIndex(c => c.Key).IsUnique();
            e.Property(c => c.Key).HasMaxLength(32).IsRequired();
            e.Property(c => c.NameI18n).HasColumnType(JsonbColumnType);
            e.HasData(
                new ReportCategory { Id = 1, Key = "electricity", NameI18n = "{\"es\":\"Electricidad\",\"en\":\"Electricity\"}" },
                new ReportCategory { Id = 2, Key = "water", NameI18n = "{\"es\":\"Agua\",\"en\":\"Water\"}" },
                new ReportCategory { Id = 3, Key = "internet", NameI18n = "{\"es\":\"Internet\",\"en\":\"Internet\"}" },
                new ReportCategory { Id = 4, Key = "roads", NameI18n = "{\"es\":\"Vialidades\",\"en\":\"Roads\"}" },
                new ReportCategory { Id = 5, Key = "animals", NameI18n = "{\"es\":\"Animales\",\"en\":\"Animals\"}" });
        });

        modelBuilder.Entity<SeverityOption>(e =>
        {
            e.ToTable("severity_options");
            e.HasKey(s => s.Id);
            e.HasIndex(s => new { s.CategoryId, s.Key }).IsUnique();
            e.Property(s => s.Key).HasMaxLength(32).IsRequired();
            e.Property(s => s.NameI18n).HasColumnType(JsonbColumnType);
            e.HasOne(s => s.Category).WithMany().HasForeignKey(s => s.CategoryId);
            e.HasData(
                new SeverityOption { Id = 1, CategoryId = 1, Key = "low", SortOrder = 1, NameI18n = LowSeverityNameI18n },
                new SeverityOption { Id = 2, CategoryId = 1, Key = MediumSeverityKey, SortOrder = 2, NameI18n = MediumSeverityNameI18n },
                new SeverityOption { Id = 3, CategoryId = 1, Key = "high", SortOrder = 3, NameI18n = HighSeverityNameI18n },
                new SeverityOption { Id = 4, CategoryId = 2, Key = "low", SortOrder = 1, NameI18n = LowSeverityNameI18n },
                new SeverityOption { Id = 5, CategoryId = 2, Key = MediumSeverityKey, SortOrder = 2, NameI18n = MediumSeverityNameI18n },
                new SeverityOption { Id = 6, CategoryId = 2, Key = "high", SortOrder = 3, NameI18n = HighSeverityNameI18n },
                new SeverityOption { Id = 7, CategoryId = 3, Key = "low", SortOrder = 1, NameI18n = LowSeverityNameI18n },
                new SeverityOption { Id = 8, CategoryId = 3, Key = MediumSeverityKey, SortOrder = 2, NameI18n = MediumSeverityNameI18n },
                new SeverityOption { Id = 9, CategoryId = 3, Key = "high", SortOrder = 3, NameI18n = HighSeverityNameI18n },
                new SeverityOption { Id = 10, CategoryId = 4, Key = "low", SortOrder = 1, NameI18n = LowSeverityNameI18n },
                new SeverityOption { Id = 11, CategoryId = 4, Key = MediumSeverityKey, SortOrder = 2, NameI18n = MediumSeverityNameI18n },
                new SeverityOption { Id = 12, CategoryId = 4, Key = "high", SortOrder = 3, NameI18n = HighSeverityNameI18n },
                new SeverityOption { Id = 13, CategoryId = 5, Key = "low", SortOrder = 1, NameI18n = LowSeverityNameI18n },
                new SeverityOption { Id = 14, CategoryId = 5, Key = MediumSeverityKey, SortOrder = 2, NameI18n = MediumSeverityNameI18n },
                new SeverityOption { Id = 15, CategoryId = 5, Key = "high", SortOrder = 3, NameI18n = HighSeverityNameI18n });
        });

        modelBuilder.Entity<ReportTemplate>(e =>
        {
            e.ToTable("report_templates");
            e.HasKey(t => t.Id);
            e.HasIndex(t => new { t.CategoryId, t.Key }).IsUnique();
            e.Property(t => t.Key).HasMaxLength(32).IsRequired();
            e.Property(t => t.TitleI18n).HasColumnType(JsonbColumnType);
            e.Property(t => t.DescriptionI18n).HasColumnType(JsonbColumnType);
            e.HasOne(t => t.Category).WithMany().HasForeignKey(t => t.CategoryId);
            e.HasOne(t => t.SeverityOption).WithMany().HasForeignKey(t => t.SeverityOptionId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasData(

                new ReportTemplate { Id = 1, CategoryId = 1, Key = "outage", SortOrder = 1, SeverityOptionId = 3, TitleI18n = "{\"es\":\"Apagón / sin luz\",\"en\":\"Power outage\"}", DescriptionI18n = "{\"es\":\"No hay suministro eléctrico en la zona.\",\"en\":\"No power supply in the area.\"}" },
                new ReportTemplate { Id = 2, CategoryId = 1, Key = "fallen-cable", SortOrder = 2, SeverityOptionId = 3, TitleI18n = "{\"es\":\"Cable caído\",\"en\":\"Fallen cable\"}", DescriptionI18n = "{\"es\":\"Cable eléctrico caído o suelto; riesgo de electrocución.\",\"en\":\"Fallen or loose power cable; electrocution risk.\"}" },
                new ReportTemplate { Id = 3, CategoryId = 1, Key = "intermittent", SortOrder = 3, SeverityOptionId = 2, TitleI18n = "{\"es\":\"Cortes intermitentes\",\"en\":\"Intermittent cuts\"}", DescriptionI18n = "{\"es\":\"La luz se va y regresa constantemente.\",\"en\":\"Power keeps cutting in and out.\"}" },
                new ReportTemplate { Id = 4, CategoryId = 1, Key = "low-voltage", SortOrder = 4, SeverityOptionId = 1, TitleI18n = "{\"es\":\"Bajo voltaje\",\"en\":\"Low voltage\"}", DescriptionI18n = "{\"es\":\"Bajo voltaje: las luces parpadean o los aparatos no funcionan bien.\",\"en\":\"Low voltage: flickering lights or appliances not working properly.\"}" },

                new ReportTemplate { Id = 5, CategoryId = 2, Key = "no-service", SortOrder = 1, SeverityOptionId = 6, TitleI18n = "{\"es\":\"Sin servicio\",\"en\":\"No service\"}", DescriptionI18n = "{\"es\":\"No hay suministro de agua en la zona.\",\"en\":\"No water supply in the area.\"}" },
                new ReportTemplate { Id = 6, CategoryId = 2, Key = "low-pressure", SortOrder = 2, SeverityOptionId = 5, TitleI18n = "{\"es\":\"Baja presión\",\"en\":\"Low pressure\"}", DescriptionI18n = "{\"es\":\"La presión del agua es muy baja o intermitente.\",\"en\":\"Water pressure is very low or intermittent.\"}" },
                new ReportTemplate { Id = 7, CategoryId = 2, Key = "water-leak", SortOrder = 3, SeverityOptionId = 6, TitleI18n = "{\"es\":\"Fuga de agua\",\"en\":\"Water leak\"}", DescriptionI18n = "{\"es\":\"Fuga visible de agua en la vía pública.\",\"en\":\"Visible water leak on public property.\"}" },
                new ReportTemplate { Id = 8, CategoryId = 2, Key = "water-quality", SortOrder = 4, SeverityOptionId = 5, TitleI18n = "{\"es\":\"Agua turbia\",\"en\":\"Dirty water\"}", DescriptionI18n = "{\"es\":\"El agua sale turbia, con color u olor extraño.\",\"en\":\"Water comes out cloudy, discolored or smelly.\"}" },

                new ReportTemplate { Id = 9, CategoryId = 3, Key = "no-service", SortOrder = 1, SeverityOptionId = 9, TitleI18n = "{\"es\":\"Sin servicio\",\"en\":\"No service\"}", DescriptionI18n = "{\"es\":\"Sin conexión a internet en la zona.\",\"en\":\"No internet connection in the area.\"}" },
                new ReportTemplate { Id = 10, CategoryId = 3, Key = "intermittent", SortOrder = 2, SeverityOptionId = 8, TitleI18n = "{\"es\":\"Servicio intermitente\",\"en\":\"Intermittent service\"}", DescriptionI18n = "{\"es\":\"La conexión se cae constantemente.\",\"en\":\"Connection drops constantly.\"}" },
                new ReportTemplate { Id = 11, CategoryId = 3, Key = "slow", SortOrder = 3, SeverityOptionId = 8, TitleI18n = "{\"es\":\"Velocidad lenta\",\"en\":\"Slow speed\"}", DescriptionI18n = "{\"es\":\"La velocidad es mucho menor a la contratada.\",\"en\":\"Speed is much lower than contracted.\"}" },

                new ReportTemplate { Id = 12, CategoryId = 4, Key = "pothole", SortOrder = 1, SeverityOptionId = 11, TitleI18n = "{\"es\":\"Bache\",\"en\":\"Pothole\"}", DescriptionI18n = "{\"es\":\"Bache en la calle que puede dañar vehículos.\",\"en\":\"Pothole in the street that can damage vehicles.\"}" },
                new ReportTemplate { Id = 13, CategoryId = 4, Key = "streetlight", SortOrder = 2, SeverityOptionId = 10, TitleI18n = "{\"es\":\"Luminaria apagada\",\"en\":\"Broken streetlight\"}", DescriptionI18n = "{\"es\":\"Luminaria pública apagada o descompuesta.\",\"en\":\"Public streetlight off or broken.\"}" },
                new ReportTemplate { Id = 14, CategoryId = 4, Key = "flooding", SortOrder = 3, SeverityOptionId = 12, TitleI18n = "{\"es\":\"Encharcamiento\",\"en\":\"Flooding\"}", DescriptionI18n = "{\"es\":\"Acumulación de agua que obstruye el paso.\",\"en\":\"Water accumulation blocking the way.\"}" },
                new ReportTemplate { Id = 15, CategoryId = 4, Key = "signage", SortOrder = 4, SeverityOptionId = 10, TitleI18n = "{\"es\":\"Señalización dañada\",\"en\":\"Damaged signage\"}", DescriptionI18n = "{\"es\":\"Señal de tránsito caída, dañada o faltante.\",\"en\":\"Traffic sign fallen, damaged or missing.\"}" },

                new ReportTemplate { Id = 16, CategoryId = 5, Key = "stray", SortOrder = 1, SeverityOptionId = 14, TitleI18n = "{\"es\":\"Animal callejero\",\"en\":\"Stray animal\"}", DescriptionI18n = "{\"es\":\"Perro, gato u otro animal en la calle sin dueño.\",\"en\":\"Dog, cat or other animal on the street with no owner.\"}" },
                new ReportTemplate { Id = 17, CategoryId = 5, Key = "injured", SortOrder = 2, SeverityOptionId = 15, TitleI18n = "{\"es\":\"Animal herido\",\"en\":\"Injured animal\"}", DescriptionI18n = "{\"es\":\"Animal lastimado o atropellado que necesita atención.\",\"en\":\"Injured or run-over animal that needs attention.\"}" },
                new ReportTemplate { Id = 18, CategoryId = 5, Key = "abuse", SortOrder = 3, SeverityOptionId = 15, TitleI18n = "{\"es\":\"Maltrato animal\",\"en\":\"Animal abuse\"}", DescriptionI18n = "{\"es\":\"Animal sufriendo maltrato o abandono.\",\"en\":\"Animal suffering abuse or neglect.\"}" },
                new ReportTemplate { Id = 19, CategoryId = 5, Key = "dead-animal", SortOrder = 4, SeverityOptionId = 14, TitleI18n = "{\"es\":\"Animal muerto\",\"en\":\"Dead animal\"}", DescriptionI18n = "{\"es\":\"Animal muerto en la vía pública.\",\"en\":\"Dead animal on public property.\"}" });
        });

        modelBuilder.Entity<Zone>(e =>
        {
            e.ToTable("zones");
            e.HasKey(z => z.Id);
            e.Property(z => z.Name).HasMaxLength(200).IsRequired();
            e.Property(z => z.Geom).HasColumnType("geometry(MultiPolygon,4326)");
        });

        modelBuilder.Entity<Consent>(e =>
        {
            e.ToTable("consents");
            e.HasKey(c => c.Id);
            e.Property(c => c.DocKey).HasMaxLength(32).IsRequired();
            e.Property(c => c.Version).HasMaxLength(32).IsRequired();
            e.HasOne(c => c.User).WithMany(u => u.Consents).HasForeignKey(c => c.UserId);
        });

        modelBuilder.Entity<Report>(e =>
        {
            e.ToTable("reports");
            e.HasKey(r => r.Id);
            e.Property(r => r.Geom).HasColumnType("geometry(Point,4326)");
            e.Property(r => r.Description).HasMaxLength(2000).IsRequired();
            e.Property(r => r.Provider).HasMaxLength(64);
            e.Property(r => r.AuthorityFolio).HasMaxLength(64);
            e.Property(r => r.Status).HasConversion<string>().HasMaxLength(16);
            e.Property(r => r.IsPublic).HasDefaultValue(false);
            e.Property(r => r.HiddenByAdmin).HasDefaultValue(false);
            e.HasIndex(r => r.UserId);
            e.HasIndex(r => new { r.IsPublic, r.HiddenByAdmin });
            e.HasOne(r => r.User).WithMany().HasForeignKey(r => r.UserId);
            e.HasOne(r => r.Category).WithMany().HasForeignKey(r => r.CategoryId);
            e.HasOne(r => r.SeverityOption).WithMany().HasForeignKey(r => r.SeverityOptionId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ReportEvidence>(e =>
        {
            e.ToTable("report_evidence");
            e.HasKey(x => x.Id);
            e.Property(x => x.S3Key).HasMaxLength(512).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(64).IsRequired();
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(16);
            e.HasOne(x => x.Report).WithMany(r => r.Evidence).HasForeignKey(x => x.ReportId);
        });

        modelBuilder.Entity<ReportStatusHistory>(e =>
        {
            e.ToTable("report_status_history");
            e.HasKey(x => x.Id);
            e.Property(x => x.FromStatus).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.ToStatus).HasConversion<string>().HasMaxLength(16);
            e.HasOne(x => x.Report).WithMany(r => r.StatusHistory).HasForeignKey(x => x.ReportId);
        });

        modelBuilder.Entity<ReportVote>(e =>
        {
            e.ToTable("report_votes");
            e.HasKey(v => v.Id);
            e.Property(v => v.Vote).HasConversion<string>().HasMaxLength(16);
            e.HasIndex(v => new { v.ReportId, v.UserId }).IsUnique();
            e.HasIndex(v => v.UserId);
            e.HasOne(v => v.Report).WithMany(r => r.Votes).HasForeignKey(v => v.ReportId);
            e.HasOne(v => v.User).WithMany().HasForeignKey(v => v.UserId);
        });

        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.ToTable("refresh_tokens");
            e.HasKey(x => x.Id);
            e.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasIndex(x => x.UserId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<OtpCode>(e =>
        {
            e.ToTable("otp_codes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Phone).HasMaxLength(20).IsRequired();
            e.Property(x => x.CodeHash).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.Phone);
        });

        modelBuilder.Entity<PasswordResetToken>(e =>
        {
            e.ToTable("password_reset_tokens");
            e.HasKey(x => x.Id);
            e.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasIndex(x => x.UserId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<ModerationAction>(e =>
        {
            e.ToTable("moderation_actions");
            e.HasKey(x => x.Id);
            e.Property(x => x.TargetType).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Action).HasMaxLength(32).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(500);
            e.HasIndex(x => new { x.TargetType, x.TargetId });
        });
    }
}
