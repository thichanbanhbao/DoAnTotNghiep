using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobMarket.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddResetPasswordToUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ResetPasswordExpiry",
                table: "Users",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResetPasswordToken",
                table: "Users",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlans",
                keyColumn: "PlanID",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 10, 11, 18, 16, 14, 59, DateTimeKind.Local).AddTicks(1172));

            migrationBuilder.UpdateData(
                table: "SubscriptionPlans",
                keyColumn: "PlanID",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 10, 11, 18, 16, 14, 59, DateTimeKind.Local).AddTicks(2120));

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserID",
                keyValue: 1,
                columns: new[] { "PasswordHash", "ResetPasswordExpiry", "ResetPasswordToken" },
                values: new object[] { "$pbkdf2$100000$mUFsEr7VU7zX1kqN6M/ywA==$ogBPxdYPcca1nVnG5ysGlHgU4oIAnyIx3HGcXO+6jP4=", null, null });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserID",
                keyValue: 2,
                columns: new[] { "PasswordHash", "ResetPasswordExpiry", "ResetPasswordToken" },
                values: new object[] { "$pbkdf2$100000$hzKrTPEqPldLLF3/OwwlRw==$zoylw+x6QBYa+rMOA1rs0XW127UymBeQ/N3Tx6mnkik=", null, null });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserID",
                keyValue: 3,
                columns: new[] { "PasswordHash", "ResetPasswordExpiry", "ResetPasswordToken" },
                values: new object[] { "$pbkdf2$100000$aGywpi9p1rJ9WPelM1MapA==$odYusA0T9umDVOGJDnR5zc7qzIsbgTcZTtzAqR9PM8I=", null, null });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserID",
                keyValue: 4,
                columns: new[] { "PasswordHash", "ResetPasswordExpiry", "ResetPasswordToken" },
                values: new object[] { "$pbkdf2$100000$IcezdmCXGU+gHpoVv6+Lvg==$LhZZZy2XVAsarDtEF9l2t36IL1ryYlkFABRlV3JwCKU=", null, null });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserID",
                keyValue: 5,
                columns: new[] { "PasswordHash", "ResetPasswordExpiry", "ResetPasswordToken" },
                values: new object[] { "$pbkdf2$100000$io3ZBufKqxXJNKoeq+F4kA==$if3MIxMHIL9JFRYHdY9/ZkIjzk3uncOqyFSLKX4a5EU=", null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ResetPasswordExpiry",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ResetPasswordToken",
                table: "Users");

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

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserID",
                keyValue: 1,
                column: "PasswordHash",
                value: "jZae727K08KaOmKSgOaGzww/XVqGr/PKEgIMkjrcbJI=");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserID",
                keyValue: 2,
                column: "PasswordHash",
                value: "jZae727K08KaOmKSgOaGzww/XVqGr/PKEgIMkjrcbJI=");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserID",
                keyValue: 3,
                column: "PasswordHash",
                value: "jZae727K08KaOmKSgOaGzww/XVqGr/PKEgIMkjrcbJI=");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserID",
                keyValue: 4,
                column: "PasswordHash",
                value: "jZae727K08KaOmKSgOaGzww/XVqGr/PKEgIMkjrcbJI=");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserID",
                keyValue: 5,
                column: "PasswordHash",
                value: "jZae727K08KaOmKSgOaGzww/XVqGr/PKEgIMkjrcbJI=");
        }
    }
}
