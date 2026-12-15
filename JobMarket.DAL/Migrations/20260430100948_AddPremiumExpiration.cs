using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobMarket.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddPremiumExpiration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "PremiumExpirationDate",
                table: "Users",
                type: "datetime2",
                nullable: true);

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

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserID",
                keyValue: 1,
                column: "PremiumExpirationDate",
                value: null);

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserID",
                keyValue: 2,
                column: "PremiumExpirationDate",
                value: null);

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserID",
                keyValue: 3,
                column: "PremiumExpirationDate",
                value: null);

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserID",
                keyValue: 4,
                column: "PremiumExpirationDate",
                value: null);

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserID",
                keyValue: 5,
                column: "PremiumExpirationDate",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PremiumExpirationDate",
                table: "Users");

            migrationBuilder.UpdateData(
                table: "SubscriptionPlans",
                keyColumn: "PlanID",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 4, 30, 16, 58, 40, 171, DateTimeKind.Local).AddTicks(5951));

            migrationBuilder.UpdateData(
                table: "SubscriptionPlans",
                keyColumn: "PlanID",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 4, 30, 16, 58, 40, 171, DateTimeKind.Local).AddTicks(6836));
        }
    }
}
