using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobMarket.DAL.Migrations
{
    public partial class AddKYCAndPartners : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Thêm cột BusinessLicenseUrl vào bảng Companies
            migrationBuilder.AddColumn<string>(
                name: "BusinessLicenseUrl",
                table: "Companies",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            // 2. Tạo bảng Partners mới
            migrationBuilder.CreateTable(
                name: "Partners",
                columns: table => new
                {
                    PartnerID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    LogoUrl = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    WebsiteUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Partners", x => x.PartnerID);
                });

            // 3. Chèn dữ liệu mẫu cho Partners
            migrationBuilder.InsertData(
                table: "Partners",
                columns: new[] { "PartnerID", "CreatedAt", "IsActive", "LogoUrl", "Name", "SortOrder", "WebsiteUrl" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 3, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), true, "https://www.google.com/images/branding/googlelogo/1x/googlelogo_color_272x92dp.png", "Google", 1, null },
                    { 2, new DateTime(2026, 3, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), true, "https://upload.wikimedia.org/wikipedia/commons/4/44/Microsoft_logo.svg", "Microsoft", 2, null },
                    { 3, new DateTime(2026, 3, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), true, "https://upload.wikimedia.org/wikipedia/commons/a/a9/Amazon_logo.svg", "Amazon", 3, null },
                    { 4, new DateTime(2026, 3, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), true, "https://upload.wikimedia.org/wikipedia/commons/5/51/Facebook_f_logo_%282019%29.svg", "Facebook", 4, null }
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Partners");
            migrationBuilder.DropColumn(name: "BusinessLicenseUrl", table: "Companies");
        }
    }
}
