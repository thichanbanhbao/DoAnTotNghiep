using Microsoft.AspNetCore.Mvc;
using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;

namespace JobMarket.Web.Controllers
{
    public class BlogController : Controller
    {
        private readonly JobMarketDbContext _context;

        public BlogController(JobMarketDbContext context)
        {
            _context = context;
        }

        private async Task EnsureExpertAndCareerPostsSeededAsync()
        {
            bool hasExpert = await _context.Posts.AnyAsync(p => p.Category == "Góc chuyên gia");
            if (!hasExpert)
            {
                var seedPosts = new List<Post>
                {
                    new Post
                    {
                        Title = "Góc nhìn Chuyên gia: 5 Xu hướng Tuyển dụng Nhân sự Công nghệ & AI năm 2026 - 2027",
                        Category = "Góc chuyên gia",
                        Summary = "Phân tích chuyên sâu từ các Giám đốc Nhân sự (CHRO) về sự dịch chuyển yêu cầu kỹ năng ứng viên trong kỷ nguyên Trí tuệ nhân tạo và Tự động hóa.",
                        ImageUrl = "https://images.unsplash.com/photo-1552664730-d307ca884978?auto=format&fit=crop&w=900&q=80",
                        IsPublished = true,
                        CreatedAt = DateTime.Now.AddDays(-2),
                        ViewCount = 342,
                        Content = @"<p><strong>Thị trường lao động năm 2026 đang chứng kiến sự thay đổi sâu sắc trong cách các doanh nghiệp đánh giá và sàng lọc nhân tài.</strong> Thay vì chỉ nhìn vào bằng cấp truyền thống, các hệ thống ATS và nhà tuyển dụng ngày càng chú trọng vào năng lực giải quyết vấn đề thực tiễn và khả năng thích ứng công nghệ.</p>
<h3>1. Ứng viên biết kết hợp chuyên môn với công cụ AI chiếm ưu thế tuyệt đối</h3>
<p>Theo khảo sát từ hơn 500 doanh nghiệp đối tác trên hệ thống JobMarket, những ứng viên biết tận dụng AI để tối ưu hóa năng suất làm việc (lập trình, phân tích dữ liệu, sáng tạo nội dung, kiểm thử) có tỷ lệ nhận được thư mời phỏng vấn cao hơn <strong>68%</strong> so với nhóm ứng viên truyền thống.</p>
<h3>2. Hồ sơ CV cần được định lượng bằng con số (Data-Driven CV)</h3>
<p>Các chuyên gia tuyển dụng khuyến nghị ứng viên nên trình bày kinh nghiệm làm việc theo mô hình <strong>STAR (Situation - Task - Action - Result)</strong>. Việc nêu rõ các chỉ số như <em>""Tối ưu hóa 40% thời gian phản hồi API""</em> hay <em>""Đạt 125% KPI doanh số B2B""</em> giúp cả hệ thống AI Matching lẫn HR nhận diện ngay giá trị cốt lõi của bạn.</p>
<h3>3. Kỹ năng mềm & Tư duy phản biện là yếu tố quyết định ở vòng phỏng vấn cuối</h3>
<p>Khi kỹ năng cứng (Hard Skills) có thể được kiểm chứng nhanh qua bài test kỹ thuật, sự khác biệt để chốt mức lương (Offer) nằm ở thái độ chủ động, khả năng giao tiếp liên phòng ban và tư duy làm chủ sản phẩm (Product Mindset).</p>"
                    },
                    new Post
                    {
                        Title = "Chuyên gia HR chia sẻ: Vì sao CV của bạn giỏi chuyên môn nhưng vẫn trượt vòng lọc ATS?",
                        Category = "Góc chuyên gia",
                        Summary = "Giải mã cơ chế chấm điểm của các thuật toán sàng lọc hồ sơ tự động (ATS & AI Matching) và cách tối ưu từ khóa kỹ năng để đạt trên 85% độ tương thích.",
                        ImageUrl = "https://images.unsplash.com/photo-1586281380349-632531db7ed4?auto=format&fit=crop&w=900&q=80",
                        IsPublished = true,
                        CreatedAt = DateTime.Now.AddDays(-4),
                        ViewCount = 518,
                        Content = @"<p>Rất nhiều ứng viên có từ 2–4 năm kinh nghiệm thực tế nhưng lại không vượt qua được vòng sàng lọc hồ sơ đầu tiên. Nguyên nhân lớn nhất đến từ sự <strong>lệch pha giữa từ khóa trong CV và Bản mô tả công việc (JD)</strong>.</p>
<h3>1. Lỗi dùng từ viết tắt hoặc thiếu từ khóa kỹ năng chuẩn hóa</h3>
<p>Khi nhà tuyển dụng yêu cầu <em>""ASP.NET Core, Entity Framework Core, SQL Server, Microservices""</em> nhưng trong CV bạn chỉ ghi chung chung là <em>""Làm web bằng C# và cơ sở dữ liệu""</em>, tỷ lệ trùng khớp kỹ năng (Skill Overlap Ratio) sẽ bị giảm mạnh.</p>
<h3>2. Chọn bố cục mẫu CV phù hợp với ngành nghề</h3>
<p>Với khối Kỹ thuật, Công nghệ thông tin và Tài chính, các mẫu CV có cấu trúc phân mục rõ ràng (Tiêu chuẩn ATS hoặc Tech Timeline) giúp trình trích xuất văn bản đọc chính xác 100% thông tin học vấn, số năm kinh nghiệm và danh mục kỹ năng.</p>"
                    },
                    new Post
                    {
                        Title = "Lộ trình Thăng tiến từ Fresher lên Senior Developer trong 3 năm: Góc nhìn từ CTO",
                        Category = "Góc chuyên gia",
                        Summary = "Những cột mốc năng lực cốt lõi mà một kỹ sư phần mềm cần tích lũy qua từng giai đoạn để bứt phá thu nhập và vị trí trong doanh nghiệp.",
                        ImageUrl = "https://images.unsplash.com/photo-1522071820081-009f0129c71c?auto=format&fit=crop&w=900&q=80",
                        IsPublished = true,
                        CreatedAt = DateTime.Now.AddDays(-6),
                        ViewCount = 410,
                        Content = @"<p>Sự khác biệt giữa một Junior và một Senior Developer không chỉ nằm ở số năm làm việc, mà nằm ở <strong>độ sâu kiến trúc hệ thống</strong> và <strong>khả năng chịu trách nhiệm toàn trình</strong>.</p>
<ul>
<li><strong>Giai đoạn Năm 1 (Fresher / Junior):</strong> Nắm vững chuẩn viết code sạch (Clean Code, SOLID), sử dụng thành thạo Git, hiểu rõ luồng dữ liệu từ Frontend xuống Backend và Database.</li>
<li><strong>Giai đoạn Năm 2 (Middle):</strong> Làm chủ thiết kế cơ sở dữ liệu, tối ưu hóa truy vấn, viết Unit Test, triển khai CI/CD, Docker và giải quyết các bài toán hiệu năng.</li>
<li><strong>Giai đoạn Năm 3+ (Senior / Tech Lead):</strong> Thiết kế kiến trúc hệ thống (System Design, Microservices), đảm bảo an toàn bảo mật (OWASP) và dẫn dắt, review code cho các thành viên trong nhóm.</li>
</ul>"
                    }
                };

                bool hasInterview = await _context.Posts.AnyAsync(p => p.Category == "Phỏng vấn");
                if (!hasInterview)
                {
                    seedPosts.Add(new Post
                    {
                        Title = "Bộ 20 Câu hỏi Phỏng vấn Kỹ năng & Tình huống (Behavioral Interview) thường gặp nhất",
                        Category = "Phỏng vấn",
                        Summary = "Hướng dẫn cách trả lời thông minh theo phương pháp STAR cho các câu hỏi hóc búa từ hội đồng tuyển dụng.",
                        ImageUrl = "https://images.unsplash.com/photo-1573496359142-b8d87734a5a2?auto=format&fit=crop&w=900&q=80",
                        IsPublished = true,
                        CreatedAt = DateTime.Now.AddDays(-3),
                        ViewCount = 625,
                        Content = @"<p>Vòng phỏng vấn trực tiếp là cơ hội vàng để bạn chứng minh những gì viết trong CV là hoàn toàn xác thực. Dưới đây là 3 nhóm câu hỏi quan trọng nhất và chiến thuật trả lời ghi điểm tuyệt đối:</p>
<h3>1. ""Hãy giới thiệu ngắn gọn về bản thân bạn trong 2 phút""</h3>
<p>Đừng đọc lại toàn bộ CV. Hãy tóm tắt theo công thức: <strong>Hiện tại</strong> (Chuyên môn cốt lõi & số năm kinh nghiệm) &rarr; <strong>Quá khứ</strong> (1–2 dự án hoặc thành tích định lượng ấn tượng nhất) &rarr; <strong>Tương lai</strong> (Lý do bạn phù hợp với vị trí đang ứng tuyển).</p>
<h3>2. ""Kể về một khó khăn kỹ thuật hoặc xung đột lớn nhất bạn từng giải quyết""</h3>
<p>Áp dụng cấu trúc <strong>STAR</strong>: Nêu rõ bối cảnh dự án (Situation), nhiệm vụ của bạn (Task), giải pháp cụ thể bạn đã chủ động thực hiện (Action) và kết quả đo lường được sau cùng (Result).</p>"
                    });
                }

                _context.Posts.AddRange(seedPosts);
                await _context.SaveChangesAsync();
            }
        }

        // Danh sách bài viết đồng nhất theo chuyên mục
        public async Task<IActionResult> Index(string? category)
        {
            await EnsureExpertAndCareerPostsSeededAsync();

            var categories = new List<string> { "Tất cả", "Phỏng vấn", "Góc chuyên gia", "Kỹ năng", "Xu hướng", "Lương thưởng" };
            ViewBag.Categories = categories;

            var query = _context.Posts.Where(p => p.IsPublished).AsQueryable();

            string selectedCategory = string.IsNullOrWhiteSpace(category) || category == "Tất cả" ? "Tất cả" : category.Trim();
            ViewBag.CurrentCategory = selectedCategory;

            if (selectedCategory != "Tất cả")
            {
                query = query.Where(p => p.Category == selectedCategory);
            }

            var posts = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();
            return View(posts);
        }

        // Chi tiết bài viết (giữ đúng ngữ cảnh chuyên mục khi bấm Quay lại)
        public async Task<IActionResult> Detail(int id, string? returnCategory)
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.PostID == id && p.IsPublished);
            if (post == null) return NotFound();

            post.ViewCount++;
            await _context.SaveChangesAsync();

            string activeCategory = !string.IsNullOrWhiteSpace(returnCategory) ? returnCategory : (post.Category ?? "Tất cả");
            ViewBag.ReturnCategory = activeCategory;

            var relatedPosts = await _context.Posts
                .Where(p => p.IsPublished && p.PostID != id && p.Category == post.Category)
                .OrderByDescending(p => p.CreatedAt)
                .Take(3)
                .ToListAsync();
            ViewBag.RelatedPosts = relatedPosts;

            return View(post);
        }
    }
}
