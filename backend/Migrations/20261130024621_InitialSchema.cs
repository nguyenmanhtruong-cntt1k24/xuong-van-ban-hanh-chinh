using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VanBan.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "DonVi",
                schema: "dbo",
                columns: table => new
                {
                    MaDonVi = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenDonVi = table.Column<string>(type: "nvarchar(200)", nullable: false),
                    DaXoa = table.Column<bool>(type: "bit", nullable: false, defaultValueSql: "0")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DonVi", x => x.MaDonVi);
                });

            migrationBuilder.CreateTable(
                name: "GioiHanDangNhap",
                schema: "dbo",
                columns: table => new
                {
                    MaGioiHan = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, nullable: false),
                    SoLan = table.Column<int>(type: "int", nullable: false),
                    BatDau = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GioiHanDangNhap", x => x.MaGioiHan);
                });

            migrationBuilder.CreateTable(
                name: "HoSoTrinhDuyet",
                schema: "dbo",
                columns: table => new
                {
                    MaTruyCapBam = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HoSoTrinhDuyet", x => x.MaTruyCapBam);
                });

            migrationBuilder.CreateTable(
                name: "MauVanBan",
                schema: "dbo",
                columns: table => new
                {
                    MaMau = table.Column<string>(type: "varchar(40)", unicode: false, nullable: false),
                    NhomCongViec = table.Column<string>(type: "nvarchar(250)", nullable: false),
                    TieuDe = table.Column<string>(type: "nvarchar(500)", nullable: false),
                    DuLieuJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ThuTu = table.Column<int>(type: "int", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    DaXoa = table.Column<bool>(type: "bit", nullable: false, defaultValueSql: "0"),
                    DangSuDung = table.Column<bool>(type: "bit", nullable: false, defaultValueSql: "1"),
                    SoPhienBan = table.Column<int>(type: "int", nullable: false, defaultValueSql: "1")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MauVanBan", x => x.MaMau);
                    table.CheckConstraint("CK_MauVanBan_Json", "ISJSON([DuLieuJson])=1");
                });

            migrationBuilder.CreateTable(
                name: "NangCapUngDung",
                schema: "dbo",
                columns: table => new
                {
                    MaNangCap = table.Column<string>(type: "varchar(80)", unicode: false, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NangCapUngDung", x => x.MaNangCap);
                });

            migrationBuilder.CreateTable(
                name: "The",
                schema: "dbo",
                columns: table => new
                {
                    MaThe = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenThe = table.Column<string>(type: "nvarchar(40)", nullable: false, collation: "Latin1_General_100_CI_AS"),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_The", x => x.MaThe);
                });

            migrationBuilder.CreateTable(
                name: "TaiKhoan",
                schema: "dbo",
                columns: table => new
                {
                    MaTaiKhoan = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenDangNhap = table.Column<string>(type: "varchar(50)", unicode: false, nullable: false, collation: "Latin1_General_100_CI_AS"),
                    HoTen = table.Column<string>(type: "nvarchar(120)", nullable: false),
                    MatKhauBam = table.Column<string>(type: "varchar(250)", unicode: false, nullable: false),
                    VaiTro = table.Column<string>(type: "varchar(20)", unicode: false, nullable: false, defaultValueSql: "'nguoidung'"),
                    DangHoatDong = table.Column<bool>(type: "bit", nullable: false, defaultValueSql: "1"),
                    MaTruyCapBam = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    DaXoa = table.Column<bool>(type: "bit", nullable: false, defaultValueSql: "0")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaiKhoan", x => x.MaTaiKhoan);
                    table.CheckConstraint("CK_TaiKhoan_Role", "[VaiTro] IN('quantri','bientap','nguoidung')");
                    table.ForeignKey(
                        name: "FK_TaiKhoan_HoSoTrinhDuyet_MaTruyCapBam",
                        column: x => x.MaTruyCapBam,
                        principalSchema: "dbo",
                        principalTable: "HoSoTrinhDuyet",
                        principalColumn: "MaTruyCapBam");
                });

            migrationBuilder.CreateTable(
                name: "ThietLapNguoiDung",
                schema: "dbo",
                columns: table => new
                {
                    MaTruyCapBam = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, nullable: false),
                    KhoaThietLap = table.Column<string>(type: "varchar(40)", unicode: false, nullable: false),
                    DuLieuJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThietLapNguoiDung", x => new { x.MaTruyCapBam, x.KhoaThietLap });
                    table.CheckConstraint("CK_ThietLapNguoiDung_Json", "ISJSON([DuLieuJson])=1");
                    table.ForeignKey(
                        name: "FK_ThietLapNguoiDung_HoSoTrinhDuyet_MaTruyCapBam",
                        column: x => x.MaTruyCapBam,
                        principalSchema: "dbo",
                        principalTable: "HoSoTrinhDuyet",
                        principalColumn: "MaTruyCapBam");
                });

            migrationBuilder.CreateTable(
                name: "BanNhap",
                schema: "dbo",
                columns: table => new
                {
                    MaTruyCapBam = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, nullable: false),
                    MaMau = table.Column<string>(type: "varchar(40)", unicode: false, nullable: false),
                    DuLieuJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BanNhap", x => new { x.MaTruyCapBam, x.MaMau });
                    table.CheckConstraint("CK_BanNhap_Json", "ISJSON([DuLieuJson])=1");
                    table.ForeignKey(
                        name: "FK_BanNhap_HoSoTrinhDuyet_MaTruyCapBam",
                        column: x => x.MaTruyCapBam,
                        principalSchema: "dbo",
                        principalTable: "HoSoTrinhDuyet",
                        principalColumn: "MaTruyCapBam");
                    table.ForeignKey(
                        name: "FK_BanNhap_MauVanBan_MaMau",
                        column: x => x.MaMau,
                        principalSchema: "dbo",
                        principalTable: "MauVanBan",
                        principalColumn: "MaMau");
                });

            migrationBuilder.CreateTable(
                name: "NhatKyQuanTri",
                schema: "dbo",
                columns: table => new
                {
                    MaNhatKy = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaTaiKhoan = table.Column<int>(type: "int", nullable: true),
                    HanhDong = table.Column<string>(type: "varchar(40)", unicode: false, nullable: false),
                    DoiTuong = table.Column<string>(type: "nvarchar(250)", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhatKyQuanTri", x => x.MaNhatKy);
                    table.ForeignKey(
                        name: "FK_NhatKyQuanTri_TaiKhoan_MaTaiKhoan",
                        column: x => x.MaTaiKhoan,
                        principalSchema: "dbo",
                        principalTable: "TaiKhoan",
                        principalColumn: "MaTaiKhoan");
                });

            migrationBuilder.CreateTable(
                name: "PhienBanMau",
                schema: "dbo",
                columns: table => new
                {
                    MaMau = table.Column<string>(type: "varchar(40)", unicode: false, nullable: false),
                    SoPhienBan = table.Column<int>(type: "int", nullable: false),
                    DuLieuJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DangSuDung = table.Column<bool>(type: "bit", nullable: false),
                    DaXoa = table.Column<bool>(type: "bit", nullable: false),
                    MaTaiKhoan = table.Column<int>(type: "int", nullable: true),
                    HanhDong = table.Column<string>(type: "varchar(40)", unicode: false, nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhienBanMau", x => new { x.MaMau, x.SoPhienBan });
                    table.CheckConstraint("CK_PhienBanMau_Json", "ISJSON([DuLieuJson])=1");
                    table.ForeignKey(
                        name: "FK_PhienBanMau_MauVanBan_MaMau",
                        column: x => x.MaMau,
                        principalSchema: "dbo",
                        principalTable: "MauVanBan",
                        principalColumn: "MaMau");
                    table.ForeignKey(
                        name: "FK_PhienBanMau_TaiKhoan_MaTaiKhoan",
                        column: x => x.MaTaiKhoan,
                        principalSchema: "dbo",
                        principalTable: "TaiKhoan",
                        principalColumn: "MaTaiKhoan");
                });

            migrationBuilder.CreateTable(
                name: "PhienDangNhap",
                schema: "dbo",
                columns: table => new
                {
                    MaPhienBam = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, nullable: false),
                    MaTaiKhoan = table.Column<int>(type: "int", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    NgayHetHan = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DaThuHoi = table.Column<bool>(type: "bit", nullable: false, defaultValueSql: "0")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhienDangNhap", x => x.MaPhienBam);
                    table.ForeignKey(
                        name: "FK_PhienDangNhap_TaiKhoan_MaTaiKhoan",
                        column: x => x.MaTaiKhoan,
                        principalSchema: "dbo",
                        principalTable: "TaiKhoan",
                        principalColumn: "MaTaiKhoan");
                });

            migrationBuilder.CreateIndex(
                name: "IX_BanNhap_MaMau",
                schema: "dbo",
                table: "BanNhap",
                column: "MaMau");

            migrationBuilder.CreateIndex(
                name: "IX_DonVi_TenDonVi",
                schema: "dbo",
                table: "DonVi",
                column: "TenDonVi",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NhatKyQuanTri_MaTaiKhoan",
                schema: "dbo",
                table: "NhatKyQuanTri",
                column: "MaTaiKhoan");

            migrationBuilder.CreateIndex(
                name: "IX_PhienBanMau_MaTaiKhoan",
                schema: "dbo",
                table: "PhienBanMau",
                column: "MaTaiKhoan");

            migrationBuilder.CreateIndex(
                name: "IX_PhienDangNhap_MaTaiKhoan",
                schema: "dbo",
                table: "PhienDangNhap",
                column: "MaTaiKhoan");

            migrationBuilder.CreateIndex(
                name: "IX_TaiKhoan_MaTruyCapBam",
                schema: "dbo",
                table: "TaiKhoan",
                column: "MaTruyCapBam",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaiKhoan_TenDangNhap",
                schema: "dbo",
                table: "TaiKhoan",
                column: "TenDangNhap",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_The_TenThe",
                schema: "dbo",
                table: "The",
                column: "TenThe",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BanNhap",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "DonVi",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "GioiHanDangNhap",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "NangCapUngDung",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "NhatKyQuanTri",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PhienBanMau",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PhienDangNhap",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "The",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ThietLapNguoiDung",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "MauVanBan",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "TaiKhoan",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "HoSoTrinhDuyet",
                schema: "dbo");
        }
    }
}
