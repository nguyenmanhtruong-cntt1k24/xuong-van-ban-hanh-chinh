using Microsoft.EntityFrameworkCore;
using VanBan.Entities;

namespace VanBan.Data;

/// <summary>English entity model mapped explicitly to the existing SQL Server schema.</summary>
public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<BrowserProfile> BrowserProfileRecords => Set<BrowserProfile>();
    public DbSet<DocumentTemplate> DocumentTemplateRecords => Set<DocumentTemplate>();
    public DbSet<UserSetting> UserSettingRecords => Set<UserSetting>();
    public DbSet<DocumentDraft> DocumentDraftRecords => Set<DocumentDraft>();
    public DbSet<UserAccount> UserAccountRecords => Set<UserAccount>();
    public DbSet<LoginSession> LoginSessionRecords => Set<LoginSession>();
    public DbSet<LoginAttempt> LoginAttemptRecords => Set<LoginAttempt>();
    public DbSet<Tag> TagRecords => Set<Tag>();
    public DbSet<OrganizationalUnit> OrganizationalUnitRecords => Set<OrganizationalUnit>();
    public DbSet<AuditEntry> AuditEntryRecords => Set<AuditEntry>();
    public DbSet<TemplateVersion> TemplateVersionRecords => Set<TemplateVersion>();
    public DbSet<ApplicationUpgrade> ApplicationUpgradeRecords => Set<ApplicationUpgrade>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BrowserProfile>(entity =>
        {
            entity.ToTable("HoSoTrinhDuyet", "dbo");
            entity.HasKey(entity => entity.AccessHash);
            entity.Property(entity => entity.AccessHash).HasColumnName("MaTruyCapBam").HasColumnType("char(64)").IsRequired().IsFixedLength().IsUnicode(false);
            entity.Property(entity => entity.CreatedAt).HasColumnName("NgayTao").HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        });

        modelBuilder.Entity<DocumentTemplate>(entity =>
        {
            entity.ToTable("MauVanBan", "dbo", table =>
            {
                table.HasCheckConstraint("CK_MauVanBan_Json", "ISJSON([DuLieuJson])=1");
            });
            entity.HasKey(entity => entity.Id);
            entity.Property(entity => entity.Id).HasColumnName("MaMau").HasColumnType("varchar(40)").IsRequired().IsUnicode(false);
            entity.Property(entity => entity.Category).HasColumnName("NhomCongViec").HasColumnType("nvarchar(250)").IsRequired();
            entity.Property(entity => entity.Title).HasColumnName("TieuDe").HasColumnType("nvarchar(500)").IsRequired();
            entity.Property(entity => entity.ContentJson).HasColumnName("DuLieuJson").HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(entity => entity.SortOrder).HasColumnName("ThuTu").HasColumnType("int");
            entity.Property(entity => entity.UpdatedAt).HasColumnName("NgayCapNhat").HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(entity => entity.IsDeleted).HasColumnName("DaXoa").HasColumnType("bit").HasDefaultValueSql("0");
            entity.Property(entity => entity.IsActive).HasColumnName("DangSuDung").HasColumnType("bit").HasDefaultValueSql("1");
            entity.Property(entity => entity.Version).HasColumnName("SoPhienBan").HasColumnType("int").HasDefaultValueSql("1");
        });

        modelBuilder.Entity<UserSetting>(entity =>
        {
            entity.ToTable("ThietLapNguoiDung", "dbo", table =>
            {
                table.HasCheckConstraint("CK_ThietLapNguoiDung_Json", "ISJSON([DuLieuJson])=1");
            });
            entity.HasKey(entity => new { entity.ProfileHash, entity.Key });
            entity.Property(entity => entity.ProfileHash).HasColumnName("MaTruyCapBam").HasColumnType("char(64)").IsRequired().IsFixedLength().IsUnicode(false);
            entity.Property(entity => entity.Key).HasColumnName("KhoaThietLap").HasColumnType("varchar(40)").IsRequired().IsUnicode(false);
            entity.Property(entity => entity.ContentJson).HasColumnName("DuLieuJson").HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(entity => entity.UpdatedAt).HasColumnName("NgayCapNhat").HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasOne<BrowserProfile>().WithMany().HasForeignKey(entity => entity.ProfileHash).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<DocumentDraft>(entity =>
        {
            entity.ToTable("BanNhap", "dbo", table =>
            {
                table.HasCheckConstraint("CK_BanNhap_Json", "ISJSON([DuLieuJson])=1");
            });
            entity.HasKey(entity => new { entity.ProfileHash, entity.TemplateId });
            entity.Property(entity => entity.ProfileHash).HasColumnName("MaTruyCapBam").HasColumnType("char(64)").IsRequired().IsFixedLength().IsUnicode(false);
            entity.Property(entity => entity.TemplateId).HasColumnName("MaMau").HasColumnType("varchar(40)").IsRequired().IsUnicode(false);
            entity.Property(entity => entity.ContentJson).HasColumnName("DuLieuJson").HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(entity => entity.UpdatedAt).HasColumnName("NgayCapNhat").HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasOne<BrowserProfile>().WithMany().HasForeignKey(entity => entity.ProfileHash).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne<DocumentTemplate>().WithMany().HasForeignKey(entity => entity.TemplateId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<UserAccount>(entity =>
        {
            entity.ToTable("TaiKhoan", "dbo", table =>
            {
                table.HasCheckConstraint("CK_TaiKhoan_Role", "[VaiTro] IN('quantri','bientap','nguoidung')");
            });
            entity.HasKey(entity => entity.Id);
            entity.Property(entity => entity.Id).HasColumnName("MaTaiKhoan").HasColumnType("int").UseIdentityColumn();
            entity.Property(entity => entity.Username).HasColumnName("TenDangNhap").HasColumnType("varchar(50)").IsRequired().UseCollation("Latin1_General_100_CI_AS").IsUnicode(false);
            entity.Property(entity => entity.FullName).HasColumnName("HoTen").HasColumnType("nvarchar(120)").IsRequired();
            entity.Property(entity => entity.PasswordHash).HasColumnName("MatKhauBam").HasColumnType("varchar(250)").IsRequired().IsUnicode(false);
            entity.Property(entity => entity.Role).HasColumnName("VaiTro").HasColumnType("varchar(20)").IsRequired().HasDefaultValueSql("'nguoidung'").IsUnicode(false);
            entity.Property(entity => entity.IsActive).HasColumnName("DangHoatDong").HasColumnType("bit").HasDefaultValueSql("1");
            entity.Property(entity => entity.ProfileHash).HasColumnName("MaTruyCapBam").HasColumnType("char(64)").IsRequired().IsFixedLength().IsUnicode(false);
            entity.Property(entity => entity.CreatedAt).HasColumnName("NgayTao").HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(entity => entity.IsDeleted).HasColumnName("DaXoa").HasColumnType("bit").HasDefaultValueSql("0");
            entity.HasIndex(entity => entity.Username).IsUnique();
            entity.HasIndex(entity => entity.ProfileHash).IsUnique();
            entity.HasOne<BrowserProfile>().WithMany().HasForeignKey(entity => entity.ProfileHash).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<LoginSession>(entity =>
        {
            entity.ToTable("PhienDangNhap", "dbo");
            entity.HasKey(entity => entity.TokenHash);
            entity.Property(entity => entity.TokenHash).HasColumnName("MaPhienBam").HasColumnType("char(64)").IsRequired().IsFixedLength().IsUnicode(false);
            entity.Property(entity => entity.AccountId).HasColumnName("MaTaiKhoan").HasColumnType("int");
            entity.Property(entity => entity.CreatedAt).HasColumnName("NgayTao").HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(entity => entity.ExpiresAt).HasColumnName("NgayHetHan").HasColumnType("datetime2");
            entity.Property(entity => entity.IsRevoked).HasColumnName("DaThuHoi").HasColumnType("bit").HasDefaultValueSql("0");
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.AccountId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<LoginAttempt>(entity =>
        {
            entity.ToTable("GioiHanDangNhap", "dbo");
            entity.HasKey(entity => entity.KeyHash);
            entity.Property(entity => entity.KeyHash).HasColumnName("MaGioiHan").HasColumnType("char(64)").IsRequired().IsFixedLength().IsUnicode(false);
            entity.Property(entity => entity.AttemptCount).HasColumnName("SoLan").HasColumnType("int");
            entity.Property(entity => entity.StartedAt).HasColumnName("BatDau").HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        });

        modelBuilder.Entity<Tag>(entity =>
        {
            entity.ToTable("The", "dbo");
            entity.HasKey(entity => entity.Id);
            entity.Property(entity => entity.Id).HasColumnName("MaThe").HasColumnType("int").UseIdentityColumn();
            entity.Property(entity => entity.Name).HasColumnName("TenThe").HasColumnType("nvarchar(40)").IsRequired().UseCollation("Latin1_General_100_CI_AS");
            entity.Property(entity => entity.CreatedAt).HasColumnName("NgayTao").HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(entity => entity.Name).IsUnique();
        });

        modelBuilder.Entity<OrganizationalUnit>(entity =>
        {
            entity.ToTable("DonVi", "dbo");
            entity.HasKey(entity => entity.Id);
            entity.Property(entity => entity.Id).HasColumnName("MaDonVi").HasColumnType("int").UseIdentityColumn();
            entity.Property(entity => entity.Name).HasColumnName("TenDonVi").HasColumnType("nvarchar(200)").IsRequired();
            entity.Property(entity => entity.IsDeleted).HasColumnName("DaXoa").HasColumnType("bit").HasDefaultValueSql("0");
            entity.HasIndex(entity => entity.Name).IsUnique();
        });

        modelBuilder.Entity<AuditEntry>(entity =>
        {
            entity.ToTable("NhatKyQuanTri", "dbo");
            entity.HasKey(entity => entity.Id);
            entity.Property(entity => entity.Id).HasColumnName("MaNhatKy").HasColumnType("int").UseIdentityColumn();
            entity.Property(entity => entity.AccountId).HasColumnName("MaTaiKhoan").HasColumnType("int");
            entity.Property(entity => entity.Action).HasColumnName("HanhDong").HasColumnType("varchar(40)").IsRequired().IsUnicode(false);
            entity.Property(entity => entity.Target).HasColumnName("DoiTuong").HasColumnType("nvarchar(250)").IsRequired();
            entity.Property(entity => entity.CreatedAt).HasColumnName("NgayTao").HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.AccountId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<TemplateVersion>(entity =>
        {
            entity.ToTable("PhienBanMau", "dbo", table =>
            {
                table.HasCheckConstraint("CK_PhienBanMau_Json", "ISJSON([DuLieuJson])=1");
            });
            entity.HasKey(entity => new { entity.TemplateId, entity.Version });
            entity.Property(entity => entity.TemplateId).HasColumnName("MaMau").HasColumnType("varchar(40)").IsRequired().IsUnicode(false);
            entity.Property(entity => entity.Version).HasColumnName("SoPhienBan").HasColumnType("int");
            entity.Property(entity => entity.ContentJson).HasColumnName("DuLieuJson").HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(entity => entity.IsActive).HasColumnName("DangSuDung").HasColumnType("bit");
            entity.Property(entity => entity.IsDeleted).HasColumnName("DaXoa").HasColumnType("bit");
            entity.Property(entity => entity.AccountId).HasColumnName("MaTaiKhoan").HasColumnType("int");
            entity.Property(entity => entity.Action).HasColumnName("HanhDong").HasColumnType("varchar(40)").IsRequired().IsUnicode(false);
            entity.Property(entity => entity.CreatedAt).HasColumnName("NgayTao").HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasOne<DocumentTemplate>().WithMany().HasForeignKey(entity => entity.TemplateId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.AccountId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<ApplicationUpgrade>(entity =>
        {
            entity.ToTable("NangCapUngDung", "dbo");
            entity.HasKey(entity => entity.Id);
            entity.Property(entity => entity.Id).HasColumnName("MaNangCap").HasColumnType("varchar(80)").IsRequired().IsUnicode(false);
        });

    }
}
