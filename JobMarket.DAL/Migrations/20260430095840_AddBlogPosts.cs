using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace JobMarket.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddBlogPosts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Posts",
                columns: table => new
                {
                    PostID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ViewCount = table.Column<int>(type: "int", nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Posts", x => x.PostID);
                });

            migrationBuilder.InsertData(
                table: "Posts",
                columns: new[] { "PostID", "Category", "Content", "CreatedAt", "ImageUrl", "IsPublished", "Summary", "Title", "ViewCount" },
                values: new object[,]
                {
                    { 1, "Phỏng vấn", "<p>Trong thị trường lao động cạnh tranh hiện nay, kỹ năng chuyên môn thôi là chưa đủ. Các nhà tuyển dụng ngày càng coi trọng kỹ năng mềm - những đặc điểm tính cách và khả năng tương tác giúp bạn làm việc hiệu quả với người khác.</p><ul><li>Kỹ năng giao tiếp</li><li>Khả năng làm việc nhóm</li><li>Giải quyết vấn đề</li><li>Quản lý thời gian</li></ul>", new DateTime(2026, 3, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), "https://images.unsplash.com/photo-1573497019940-1c28c88b4f3e?q=80&w=1974&auto=format&fit=crop", true, "Khám phá những kỹ năng mềm quan trọng giúp bạn ghi điểm trong mắt nhà tuyển dụng...", "10 kỹ năng mềm cần có để thành công trong phỏng vấn", 1250 },
                    { 2, "Xu hướng", "<p>Năm 2026 hứa hẹn mang lại nhiều cơ hội mới trong các lĩnh vực công nghệ và dịch vụ. Dưới đây là 5 ngành nghề đang khát nhân lực nhất:</p><ol><li>Kỹ sư Trí tuệ nhân tạo (AI Engineer)</li><li>Chuyên gia An ninh mạng</li><li>Phân tích dữ liệu lớn</li><li>Chăm sóc sức khỏe</li><li>Năng lượng tái tạo</li></ol>", new DateTime(2026, 3, 12, 0, 0, 0, 0, DateTimeKind.Unspecified), "https://images.unsplash.com/photo-1485827404703-89b55fcc595e?q=80&w=2070&auto=format&fit=crop", true, "Thị trường lao động 2026 đang chứng kiến những thay đổi lớn với sự phát triển của AI...", "Top 5 ngành nghề có nhu cầu tuyển dụng cao nhất 2026", 2800 },
                    { 3, "Lương thưởng", "<p>Ngành IT vẫn giữ vững vị thế là một trong những ngành có mức lương hấp dẫn nhất. Dựa trên dữ liệu từ Job Market, mức lương trung bình cho các vị trí như sau: ...</p>", new DateTime(2026, 3, 10, 0, 0, 0, 0, DateTimeKind.Unspecified), "https://images.unsplash.com/photo-1454165833767-027eeef1593e?q=80&w=2070&auto=format&fit=crop", true, "Tổng hợp dữ liệu lương chi tiết cho các vị trí phổ biến trong ngành công nghệ thông tin...", "Báo cáo lương ngành IT Việt Nam - Quý 1/2026", 5430 },
                    { 4, "Phỏng vấn", "<p>Đây là một câu hỏi kinh điển nhưng luôn khiến ứng viên bối rối. Bí quyết là hãy chọn một điểm yếu thật sự nhưng đang trong quá trình khắc phục...</p>", new DateTime(2026, 3, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), "https://images.unsplash.com/photo-1551836022-d5d88e9218df?q=80&w=2070&auto=format&fit=crop", true, "Mẹo trả lời khôn ngoan giúp bạn biến điểm yếu thành điểm cộng trong mắt nhà tuyển dụng.", "Cách trả lời câu hỏi 'Điểm yếu của bạn là gì?'", 950 }
                });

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Posts");

            migrationBuilder.UpdateData(
                table: "SubscriptionPlans",
                keyColumn: "PlanID",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 4, 28, 20, 10, 56, 997, DateTimeKind.Local).AddTicks(5323));

            migrationBuilder.UpdateData(
                table: "SubscriptionPlans",
                keyColumn: "PlanID",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 4, 28, 20, 10, 56, 997, DateTimeKind.Local).AddTicks(6149));
        }
    }
}
