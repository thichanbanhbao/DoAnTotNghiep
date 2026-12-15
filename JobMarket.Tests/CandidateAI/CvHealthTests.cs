using JobMarket.BLL.Services;
using JobMarket.Models.Entities;
using Microsoft.Extensions.Caching.Memory;

namespace JobMarket.Tests.CandidateAI;

public class CvHealthTests
{
    private const string Good = @"<h1>Nguyen Van A</h1><p>Email: a@gmail.com - 0901234567</p>
<h2>Mục tiêu nghề nghiệp</h2><p>Trở thành lập trình viên backend giỏi.</p>
<h2>Kinh nghiệm làm việc</h2><ul>
<li>Phát triển hệ thống thương mại điện tử phục vụ 5000 người dùng, giảm 40% thời gian tải trang.</li>
<li>Xây dựng 3 dự án web bằng ASP.NET Core, tối ưu truy vấn tăng 30% hiệu năng.</li>
<li>Triển khai CI/CD, quản lý nhóm 4 thành viên và cải thiện quy trình review code giảm 20% lỗi.</li></ul>
<h2>Học vấn</h2><p>Đại học Công nghệ - 2018-2022</p>
<h2>Kỹ năng</h2><p>C#, SQL Server, Docker, Git, JavaScript</p>
<h2>Dự án</h2><p>JobMarket - sàn việc làm, thiết kế kiến trúc 3 tầng.</p>
<h2>Chứng chỉ</h2><p>TOEIC 800</p>";

    private static string Pad(string s, int words) => s + " " + string.Join(" ", Enumerable.Repeat("từ", words));

    [Fact]
    public void Empty_IsUnsupported()
    {
        var r = CvHealthAnalyzer.Analyze("   ");
        Assert.False(r.Supported);
        Assert.Equal(0, r.Score);
    }

    [Fact]
    public void UploadedPdfWithoutHtml_MentionsFile()
    {
        var r = CvHealthAnalyzer.Analyze(null, "/uploads/cv.pdf");
        Assert.False(r.Supported);
        Assert.Contains("file", r.Note!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void WellFormedCv_ScoresHigh()
    {
        var r = CvHealthAnalyzer.Analyze(Pad(Good, 150));
        Assert.True(r.Supported);
        Assert.True(r.Score >= 80, "score=" + r.Score);
        Assert.Equal("Tốt", r.Grade);
    }

    [Fact]
    public void TinyCv_ScoresLow_WithTips()
    {
        var r = CvHealthAnalyzer.Analyze("<p>Tôi là sinh viên</p>");
        Assert.True(r.Score < 40);
        Assert.Equal("Yếu", r.Grade);
        Assert.Contains(r.Criteria, c => c.Tip != null);
    }

    [Fact]
    public void ScoreAlwaysWithin0To100_AndCriteriaSumMatches()
    {
        foreach (var html in new[] { "<p>x</p>", Good, Pad(Good, 3000), "<table></table><table></table><table></table><img><img><img><img>" })
        {
            var r = CvHealthAnalyzer.Analyze(html);
            Assert.InRange(r.Score, 0, 100);
            Assert.Equal(r.Score, r.Criteria.Sum(c => c.Score));
            Assert.All(r.Criteria, c => Assert.InRange(c.Score, 0, c.Max));
            Assert.Equal(100, r.Criteria.Sum(c => c.Max));
        }
    }

    [Fact]
    public void MissingContact_IsFlagged()
    {
        var r = CvHealthAnalyzer.Analyze("<h2>Kỹ năng</h2><p>C#</p>");
        var c = r.Criteria.First(x => x.Name == "Thông tin liên hệ");
        Assert.Equal(0, c.Score);
        Assert.NotNull(c.Tip);
    }

    [Fact]
    public void Metrics_RaiseScore()
    {
        var without = CvHealthAnalyzer.Analyze("<h2>Kinh nghiệm</h2><p>Làm việc tại công ty</p>");
        var with = CvHealthAnalyzer.Analyze("<h2>Kinh nghiệm</h2><p>Giảm 40% thời gian, tăng 30% doanh thu, 5000 người dùng, 3 dự án, 2 năm</p>");
        Assert.True(with.Criteria.First(c => c.Name == "Số liệu định lượng").Score >
                    without.Criteria.First(c => c.Name == "Số liệu định lượng").Score);
    }

    [Fact]
    public void HeavyTablesAndImages_LowerAtsScore()
    {
        var clean = CvHealthAnalyzer.Analyze("<h2>Kỹ năng</h2><p>C#</p>");
        var heavy = CvHealthAnalyzer.Analyze("<h2>Kỹ năng</h2><table></table><table></table><table></table><table></table><img><img><img><img><p>C#</p>");
        Assert.True(heavy.Criteria.First(c => c.Name == "Thân thiện ATS").Score <
                    clean.Criteria.First(c => c.Name == "Thân thiện ATS").Score);
    }

    [Fact]
    public void ScriptContentIsIgnored()
    {
        var r = CvHealthAnalyzer.Analyze("<script>kinh nghiệm học vấn kỹ năng dự án mục tiêu</script><p>abc</p>");
        Assert.Equal(0, r.Criteria.First(c => c.Name == "Đầy đủ các mục").Score);
    }

    [Fact]
    public async Task Service_GetCvHealth_OnlyOwnCvs()
    {
        var env = new TestEnv();
        var a = await env.AddUserAsync("A", "a@x.com");
        var b = await env.AddUserAsync("B", "b@x.com");
        env.Db.Resumes.AddRange(
            new Resume { UserID = a.UserID, ResumeTitle = "A1", HtmlContent = Good },
            new Resume { UserID = b.UserID, ResumeTitle = "B1", HtmlContent = Good });
        await env.Db.SaveChangesAsync();
        var svc = new CandidateAIService(env.Db, new MemoryCache(new MemoryCacheOptions()));
        var list = await svc.GetCvHealthAsync(a.UserID);
        Assert.Single(list);
        Assert.Equal("A1", list[0].Cv.Title);
    }
}
