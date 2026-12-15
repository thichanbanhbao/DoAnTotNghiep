using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobMarket.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddExternalLinkToPost : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExternalLink",
                table: "Posts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Posts",
                keyColumn: "PostID",
                keyValue: 1,
                column: "ExternalLink",
                value: null);

            migrationBuilder.UpdateData(
                table: "Posts",
                keyColumn: "PostID",
                keyValue: 2,
                column: "ExternalLink",
                value: null);

            migrationBuilder.UpdateData(
                table: "Posts",
                keyColumn: "PostID",
                keyValue: 3,
                column: "ExternalLink",
                value: null);

            migrationBuilder.UpdateData(
                table: "Posts",
                keyColumn: "PostID",
                keyValue: 4,
                column: "ExternalLink",
                value: null);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlans",
                keyColumn: "PlanID",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 5, 2, 20, 23, 43, 239, DateTimeKind.Local).AddTicks(6271));

            migrationBuilder.UpdateData(
                table: "SubscriptionPlans",
                keyColumn: "PlanID",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 5, 2, 20, 23, 43, 239, DateTimeKind.Local).AddTicks(7125));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExternalLink",
                table: "Posts");

            migrationBuilder.UpdateData(
                table: "SubscriptionPlans",
                keyColumn: "PlanID",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 4, 30, 17, 9, 47, 513, DateTimeKind.Local).AddTicks(9120));

            migrationBuilder.UpdateData(
                table: "SubscriptionPlans",
                keyColumn: "PlanID",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 4, 30, 17, 9, 47, 513, DateTimeKind.Local).AddTicks(9938));
        }
    }
}
