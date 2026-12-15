using System.Text.RegularExpressions;

namespace JobMarket.Tests.UiDesign;

/// <summary>
/// Kiểm tra tĩnh (đọc mã nguồn) cho phần giao diện: route mới tồn tại ở controller,
/// _Layout không còn href="#" cho route đã có, design-system được nạp.
/// Project test không tham chiếu JobMarket.Web nên dùng phân tích văn bản thay cho reflection.
/// </summary>
public class UiRoutesAndLayoutTests
{
    private static string WebRoot([System.Runtime.CompilerServices.CallerFilePath] string thisFile = "")
    {
        // Bắt đầu từ đường dẫn file nguồn (ổn định cả khi output build nằm ngoài repo)
        var dir = new DirectoryInfo(Path.GetDirectoryName(thisFile) ?? AppContext.BaseDirectory);
        if (!dir.Exists) dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "JobMarket.Web")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "JobMarket.Web");
    }

    private static string Read(params string[] parts) =>
        File.ReadAllText(Path.Combine(new[] { WebRoot() }.Concat(parts).ToArray()));

    [Theory]
    [InlineData("ChatController", "Index")]
    [InlineData("ChatController", "UnreadCount")]
    [InlineData("ChatController", "Start")]
    [InlineData("ProfileController", "Index")]
    [InlineData("CompanyDirectoryController", "Index")]
    [InlineData("CompanyDirectoryController", "Detail")]
    [InlineData("NotificationController", "Index")]
    [InlineData("CandidateAIController", "Index")]
    [InlineData("CandidateAIController", "Top")]
    [InlineData("AtsController", "Board")]
    public void Controller_Has_Action(string controller, string action)
    {
        var src = Read("Controllers", controller + ".cs");
        Assert.Contains($"class {controller}", src);
        Assert.Matches(new Regex($@"public\s+(async\s+)?Task<IActionResult>\s+{action}\s*\(|public\s+IActionResult\s+{action}\s*\("), src);
    }

    [Fact]
    public void Layout_Loads_DesignSystem_After_Style()
    {
        var layout = Read("Views", "Shared", "_Layout.cshtml");
        var style = layout.IndexOf("css/style.css", StringComparison.Ordinal);
        var ds = layout.IndexOf("css/design-system.css", StringComparison.Ordinal);
        Assert.True(style >= 0 && ds > style);
        Assert.True(File.Exists(Path.Combine(WebRoot(), "wwwroot", "css", "design-system.css")));
    }

    [Fact]
    public void Layout_Links_Chat_Profile_Notification()
    {
        var layout = Read("Views", "Shared", "_Layout.cshtml");
        Assert.Contains("href=\"/Chat\"", layout);
        Assert.Contains("href=\"/Profile\"", layout);
        Assert.Contains("href=\"/Notification\"", layout);
        Assert.Contains("href=\"/CompanyDirectory\"", layout);
        Assert.Contains("data-chat-badge", layout);
    }

    [Fact]
    public void Layout_Footer_And_Menu_Have_No_Placeholder_Links()
    {
        var layout = Read("Views", "Shared", "_Layout.cshtml");
        var footer = layout.Substring(layout.IndexOf("<footer", StringComparison.Ordinal),
            layout.IndexOf("</footer>", StringComparison.Ordinal) - layout.IndexOf("<footer", StringComparison.Ordinal));
        Assert.DoesNotContain("href=\"#\"", footer);

        // Các liên kết tới Chat/Profile/Company không được là '#'
        foreach (var m in Regex.Matches(layout, "<a[^>]*href=\"#\"[^>]*>(.*?)</a>", RegexOptions.Singleline))
        {
            var text = ((Match)m).Groups[1].Value;
            Assert.DoesNotContain("Tin nhắn", text);
            Assert.DoesNotContain("Trang cá nhân", text);
            Assert.DoesNotContain("Danh sách công ty", text);
        }
    }

    [Fact]
    public void Home_Has_Dynamic_Stats_And_Steps()
    {
        var home = Read("Views", "Home", "Index.cshtml");
        Assert.Contains("hm-stats", home);
        Assert.Contains("hm-steps", home);
        Assert.DoesNotContain("data-target=\"3000000\"", home);
    }

    [Fact]
    public void Default_Fallback_Images_And_Unobtrusive_Paths_Exist()
    {
        foreach (var img in new[] { "default-banner.jpg", "default-company.png", "default-avatar.png" })
            Assert.True(File.Exists(Path.Combine(WebRoot(), "wwwroot", "images", img)), img);

        Assert.True(File.Exists(Path.Combine(WebRoot(), "wwwroot", "lib", "jquery-validation-unobtrusive", "dist", "jquery.validate.unobtrusive.min.js")));
        Assert.Contains("jquery-validation-unobtrusive/dist/jquery.validate.unobtrusive.min.js", Read("Views", "Account", "EmployerLogin.cshtml"));
        Assert.Contains("jquery-validation-unobtrusive/dist/jquery.validate.unobtrusive.min.js", Read("Views", "Account", "EmployerRegister.cshtml"));
        Assert.Contains("css/design-system.css", Read("Views", "Shared", "_LayoutEmployer.cshtml"));
    }
}
