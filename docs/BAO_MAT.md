# BÁO CÁO BẢO MẬT & TỒN ĐỌNG

## Đã vá (phiên 1 – 09/12/2026)

| # | Lỗ hổng / rủi ro | Biện pháp | Vị trí |
|---|---|---|---|
| 1 | CSRF: nhiều action POST dùng `[IgnoreAntiforgeryToken]` (CV Save/Upload/UploadAvatar/Delete/SetDefault, Job ToggleSave/Apply, Premium Upgrade) | Bỏ ignore → `[ValidateAntiForgeryToken]`; thêm filter toàn cục `AutoValidateAntiforgeryToken`; `csrf.js` tự gắn header cho mọi fetch/XHR/jQuery | `SecurityConfig.cs`, `wwwroot/js/csrf.js`, 3 layout, CV/Job/PremiumController |
| 2 | Upload không kiểm soát (tên file người dùng, không giới hạn, mọi đuôi) | `UploadSecurity`: whitelist đuôi, 5MB ảnh/10MB tài liệu, magic bytes, tên GUID | CVController, CompanyController |
| 3 | Brute-force đăng nhập, spam quên mật khẩu | Rate limit `auth` (10/phút/IP), `reset` (5/15 phút/IP) | `SecurityConfig.cs`, AccountController, AdminAccountController |
| 4 | Bí mật trong mã/cấu hình (VnPay HashSecret, fallback cứng) | Chuyển sang user-secrets/env, xóa fallback, `.gitignore` + `.env.example` | appsettings.json, PaymentController |
| 5 | Cookie đăng nhập thiếu cờ | HttpOnly + SameSite=Lax + Secure (non-Dev) | `SecurityConfig.cs` |
| 6 | XSS lưu trữ qua `Html.Raw` (CV, mô tả việc làm, mô tả công ty, blog, banner) | HtmlSanitizer (bản vá 9.0.967) khi lưu CV và khi hiển thị | `HtmlSafe.cs`, Job/Detail, CV/View, CV/Create, Blog/Detail, Home/Index |
| 7 | XSS qua thông báo (tiêu đề tin chèn HTML) | `WebUtility.HtmlEncode` khi tạo thông báo | ApplicationService |
| 8 | Tài khoản bị khóa vẫn đăng nhập được | `LoginAsync` từ chối khi `IsLocked` | UserService |
| 9 | Thiếu header bảo mật | `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` | `SecurityConfig.cs` |

## Có chủ đích giữ lại / tồn đọng

- Tệp đính kèm chat nằm ở `/uploads/chat/<guid>` – công khai theo URL (không đoán được nhờ GUID). **Đề xuất:** phục vụ qua action kiểm tra quyền thay vì static file.
- Máy chủ AI thường trú chỉ lắng nghe `127.0.0.1` và yêu cầu token; không mở cổng ra ngoài.
- `FileUploadController` (CKEditor/CKFinder) vẫn `[IgnoreAntiforgeryToken]` vì CKFinder chạy trong cửa sổ riêng không đính được header; được bảo vệ bởi `[Authorize]` + cookie `SameSite=Lax` (chặn POST chéo site) + whitelist đuôi. **Đề xuất:** thêm kiểm tra magic bytes/dung lượng bằng `UploadSecurity` và giới hạn vai trò Employer/Admin.
- `ProfileController.UploadAvatar` (community) có kiểm tra riêng; có thể chuyển sang `UploadSecurity` để thống nhất.
- Lỗi mở: `Company.LogoUrl`/`BusinessLicenseUrl` nhận `CurrentLogoUrl` từ form (cần xác thực chỉ cho phép đường dẫn `/uploads/`).
- `CVController.View` cho mọi Employer xem CV theo ID (nên giới hạn theo đơn ứng tuyển của công ty họ).
- Chuỗi kết nối mặc định trỏ `DESKTOP-D5NSMNE`; cần đặt qua user-secrets/env khi chạy máy khác.
- `Applicants.cshtml:478` nhúng `JobTitle` vào JS bằng `Html.Raw` + escape thủ công → nên dùng `JsonSerializer.Serialize` (thuộc `employer-ats`).
- Production: bật HTTPS + HSTS (đã có), cấu hình `AllowedHosts`, Content-Security-Policy.
- Nên xem xét nâng cấp HtmlSanitizer định kỳ (đã có advisory GHSA-464h-4j8h-q5mf, dùng bản ≥ 9.0.967).
