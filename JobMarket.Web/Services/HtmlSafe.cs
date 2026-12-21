using Ganss.Xss;

namespace JobMarket.Web.Services
{
    /// <summary>
    /// Làm sạch HTML do người dùng nhập (CKEditor, CV, mô tả công ty/việc làm) chống XSS.
    /// [quality-docs] Nâng cấp từ regex sang thư viện HtmlSanitizer (Ganss.Xss) với whitelist thẻ/thuộc tính;
    /// giữ nguyên chữ ký Sanitize(string?) để các View hiện có không phải sửa.
    /// </summary>
    public static class HtmlSafe
    {
        private static readonly HtmlSanitizer Sanitizer = Build();

        private static HtmlSanitizer Build()
        {
            var s = new HtmlSanitizer();
            s.AllowedTags.Clear();
            foreach (var t in new[]
            {
                "p","br","b","strong","i","em","u","s","strike","ul","ol","li","h1","h2","h3","h4","h5","h6",
                "blockquote","a","img","span","div","table","thead","tbody","tfoot","tr","td","th","hr","sub","sup",
                "pre","code","section","small","font","caption","colgroup","col"
            }) s.AllowedTags.Add(t);

            s.AllowedAttributes.Clear();
            foreach (var a in new[]
            {
                "href","src","alt","title","width","height","colspan","rowspan","target","style","class","align","color","face","size",
                "data-tpl","data-layout","data-theme","data-font","data-fontsize","data-lineheight","data-lang",
                "data-section","data-col","data-title","data-level"
            }) s.AllowedAttributes.Add(a);

            s.AllowedSchemes.Clear();
            foreach (var sc in new[] { "http", "https", "mailto", "tel" }) s.AllowedSchemes.Add(sc);

            // Cho phép ảnh nhúng base64 (ảnh đại diện CV) nhưng chỉ ảnh raster, không svg
            s.FilterUrl += (_, e) =>
            {
                var u = e.OriginalUrl?.Trim() ?? "";
                if (u.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase) &&
                    !u.StartsWith("data:image/svg", StringComparison.OrdinalIgnoreCase))
                    e.SanitizedUrl = u;
            };

            s.AllowedCssProperties.Clear();
            foreach (var p in new[]
            {
                "color","background-color","background","font-size","font-weight","font-style","font-family","text-align",
                "text-decoration","line-height","margin","margin-top","margin-bottom","margin-left","margin-right",
                "padding","padding-top","padding-bottom","padding-left","padding-right","width","height","max-width",
                "border","border-top","border-bottom","border-left","border-right","border-radius","border-collapse","border-color",
                "display","flex","flex-direction","flex-wrap","justify-content","align-items","gap","grid-template-columns",
                "letter-spacing","list-style-type","vertical-align","white-space","float","overflow","box-sizing","min-height"
            }) s.AllowedCssProperties.Add(p);

            s.PostProcessNode += (_, e) =>
            {
                if (e.Node is AngleSharp.Html.Dom.IHtmlAnchorElement a)
                    a.SetAttribute("rel", "noopener noreferrer nofollow");
            };
            return s;
        }

        public static string Sanitize(string? html)
        {
            if (string.IsNullOrWhiteSpace(html)) return string.Empty;
            return Sanitizer.Sanitize(html);
        }
    }
}
