using Microsoft.AspNetCore.Http;

namespace JobMarket.Web.Services
{
    /// <summary>Loại tệp tải lên được phép.</summary>
    public enum UploadKind { Image, Document, ImageOrDocument }

    /// <summary>
    /// [quality-docs] Kiểm tra tệp tải lên: whitelist đuôi file, giới hạn dung lượng,
    /// kiểm tra "magic bytes" (chữ ký) và sinh tên file an toàn (GUID + đuôi chuẩn hóa).
    /// </summary>
    public static class UploadSecurity
    {
        public const long MaxImageBytes = 5 * 1024 * 1024;     // 5 MB
        public const long MaxDocumentBytes = 10 * 1024 * 1024; // 10 MB

        private static readonly HashSet<string> ImageExts = new(StringComparer.OrdinalIgnoreCase)
            { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        private static readonly HashSet<string> DocExts = new(StringComparer.OrdinalIgnoreCase)
            { ".pdf", ".doc", ".docx" };

        public static string AllowedDescription(UploadKind kind) => kind switch
        {
            UploadKind.Image => "JPG, PNG, GIF, WEBP (tối đa 5MB)",
            UploadKind.Document => "PDF, DOC, DOCX (tối đa 10MB)",
            _ => "JPG, PNG, GIF, WEBP, PDF, DOC, DOCX (tối đa 10MB)"
        };

        /// <summary>Trả về null nếu hợp lệ, ngược lại là thông báo lỗi tiếng Việt.</summary>
        public static string? Validate(IFormFile? file, UploadKind kind)
        {
            if (file == null || file.Length == 0) return "Vui lòng chọn tệp.";

            var ext = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();
            bool isImg = ImageExts.Contains(ext), isDoc = DocExts.Contains(ext);
            bool extOk = kind switch
            {
                UploadKind.Image => isImg,
                UploadKind.Document => isDoc,
                _ => isImg || isDoc
            };
            if (!extOk) return $"Định dạng tệp không được hỗ trợ. Chỉ chấp nhận: {AllowedDescription(kind)}.";

            long max = isImg ? MaxImageBytes : MaxDocumentBytes;
            if (file.Length > max) return $"Tệp quá lớn (tối đa {max / 1024 / 1024}MB).";

            try
            {
                using var s = file.OpenReadStream();
                var head = new byte[8];
                int n = s.Read(head, 0, head.Length);
                if (!SignatureMatches(ext, head, n)) return "Nội dung tệp không khớp với định dạng khai báo.";
            }
            catch { return "Không đọc được tệp."; }
            return null;
        }

        private static bool SignatureMatches(string ext, byte[] h, int n)
        {
            if (n < 4) return false;
            return ext switch
            {
                ".jpg" or ".jpeg" => h[0] == 0xFF && h[1] == 0xD8,
                ".png" => h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47,
                ".gif" => h[0] == 'G' && h[1] == 'I' && h[2] == 'F',
                ".webp" => h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F',
                ".pdf" => h[0] == '%' && h[1] == 'P' && h[2] == 'D' && h[3] == 'F',
                ".docx" => h[0] == 'P' && h[1] == 'K',
                ".doc" => h[0] == 0xD0 && h[1] == 0xCF,
                _ => false
            };
        }

        /// <summary>Tên file lưu trên đĩa: GUID + đuôi chuẩn hóa (không dùng tên người dùng gửi).</summary>
        public static string SafeStoredName(IFormFile file)
            => Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();

        /// <summary>Tên hiển thị an toàn (bỏ đường dẫn, ký tự điều khiển, giới hạn độ dài).</summary>
        public static string SafeDisplayName(IFormFile file)
        {
            var name = Path.GetFileName(file.FileName ?? "file");
            name = new string(name.Where(c => !char.IsControl(c) && c != '<' && c != '>' && c != '"').ToArray());
            return name.Length > 80 ? name[..80] : name;
        }
    }
}
