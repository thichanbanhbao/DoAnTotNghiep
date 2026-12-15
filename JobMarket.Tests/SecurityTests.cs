using JobMarket.Web.Services;
using Microsoft.AspNetCore.Http;

namespace JobMarket.Tests;

public class HtmlSafeTests
{
    [Theory]
    [InlineData("<script>alert(1)</script>ok", "alert")]
    [InlineData("<img src=x onerror=alert(1)>", "onerror")]
    [InlineData("<a href=\"javascript:alert(1)\">x</a>", "javascript:")]
    [InlineData("<p onclick=\"evil()\">hi</p>", "onclick")]
    [InlineData("<iframe src=\"http://evil\"></iframe>", "iframe")]
    [InlineData("<svg onload=alert(1)></svg>", "svg")]
    [InlineData("<form action=/x><input></form>", "<form")]
    [InlineData("<div style=\"background:url(javascript:alert(1))\">x</div>", "javascript")]
    [InlineData("<object data=x></object>", "object")]
    public void Sanitize_RemovesDangerousContent(string input, string forbidden)
    {
        var o = HtmlSafe.Sanitize(input);
        Assert.DoesNotContain(forbidden, o, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Sanitize_KeepsFormatting()
    {
        var o = HtmlSafe.Sanitize("<p><strong>Đậm</strong> <em>nghiêng</em></p><ul><li>a</li></ul>");
        Assert.Contains("<strong>Đậm</strong>", o);
        Assert.Contains("<li>a</li>", o);
    }

    [Fact]
    public void Sanitize_KeepsSafeLinkWithNoopener()
    {
        var o = HtmlSafe.Sanitize("<a href=\"https://example.com\">x</a>");
        Assert.Contains("https://example.com", o);
        Assert.Contains("noopener", o);
    }

    [Fact]
    public void Sanitize_KeepsInlineColorStyle()
    {
        Assert.Contains("color", HtmlSafe.Sanitize("<span style=\"color:#00b14f\">x</span>"));
    }

    [Fact]
    public void Sanitize_AllowsRasterDataImage_BlocksSvgData()
    {
        Assert.Contains("data:image/png", HtmlSafe.Sanitize("<img src=\"data:image/png;base64,AAAA\">"));
        Assert.DoesNotContain("svg", HtmlSafe.Sanitize("<img src=\"data:image/svg+xml;base64,AAAA\">"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Sanitize_EmptyInput_ReturnsEmpty(string? s) => Assert.Equal(string.Empty, HtmlSafe.Sanitize(s));
}

public class UploadSecurityTests
{
    static IFormFile File(string name, byte[] content)
        => new FormFile(new MemoryStream(content), 0, content.Length, "f", name);

    static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
    static readonly byte[] Pdf = { (byte)'%', (byte)'P', (byte)'D', (byte)'F', (byte)'-', (byte)'1', (byte)'.', (byte)'4' };

    [Fact] public void Valid_Png_Accepted() => Assert.Null(UploadSecurity.Validate(File("a.png", Png), UploadKind.Image));
    [Fact] public void Valid_Pdf_Accepted() => Assert.Null(UploadSecurity.Validate(File("cv.pdf", Pdf), UploadKind.Document));
    [Fact] public void Null_File_Rejected() => Assert.NotNull(UploadSecurity.Validate(null, UploadKind.Image));
    [Fact] public void Empty_File_Rejected() => Assert.NotNull(UploadSecurity.Validate(File("a.png", Array.Empty<byte>()), UploadKind.Image));

    [Theory]
    [InlineData("shell.exe")]
    [InlineData("page.html")]
    [InlineData("x.php")]
    [InlineData("a.svg")]
    [InlineData("noext")]
    [InlineData("evil.png.aspx")]
    public void Bad_Extensions_Rejected(string name)
        => Assert.NotNull(UploadSecurity.Validate(File(name, Png), UploadKind.ImageOrDocument));

    [Fact] public void Pdf_Not_Allowed_As_Image() => Assert.NotNull(UploadSecurity.Validate(File("a.pdf", Pdf), UploadKind.Image));

    [Fact]
    public void Disguised_Content_Rejected()
        => Assert.NotNull(UploadSecurity.Validate(File("fake.png", System.Text.Encoding.ASCII.GetBytes("<script>alert(1)</script>")), UploadKind.Image));

    [Fact]
    public void Oversized_Image_Rejected()
    {
        var big = new byte[UploadSecurity.MaxImageBytes + 1];
        Array.Copy(Png, big, Png.Length);
        Assert.NotNull(UploadSecurity.Validate(File("big.png", big), UploadKind.Image));
    }

    [Fact]
    public void StoredName_IgnoresUserSuppliedName_KeepsExtension()
    {
        var n = UploadSecurity.SafeStoredName(File("../../evil name.PNG", Png));
        Assert.EndsWith(".png", n);
        Assert.DoesNotContain("evil", n);
        Assert.DoesNotContain("/", n);
        Assert.DoesNotContain("..", n);
    }

    [Fact]
    public void StoredName_IsUnique()
        => Assert.NotEqual(UploadSecurity.SafeStoredName(File("a.png", Png)), UploadSecurity.SafeStoredName(File("a.png", Png)));

    [Fact]
    public void DisplayName_StripsPathAndMarkup()
    {
        var n = UploadSecurity.SafeDisplayName(File("..\\..\\<b>cv</b>.pdf", Pdf));
        Assert.DoesNotContain("<", n);
        Assert.DoesNotContain("\\", n);
    }
}
