# JobMarket – Nền tảng tuyển dụng tích hợp AI

Website tuyển dụng (ASP.NET Core MVC 9, kiến trúc 3 tầng) kết nối **Ứng viên – Nhà tuyển dụng – Quản trị viên**, tích hợp AI chấm điểm CV–JD (Python + scikit-learn + Underthesea + Gemini), Kanban ATS, chat thời gian thực, thanh toán VNPay (sandbox).

## 1. Chức năng chính

| Vai trò | Chức năng |
|---|---|
| Ứng viên | Tìm/lọc việc làm, lưu việc, ứng tuyển, tạo CV từ 8 mẫu, tải CV, **AI chấm CV–JD, Skill Gap, Top việc làm phù hợp, CV Health Score**, chat (kèm ảnh/tệp) với HR, lịch phỏng vấn, đánh giá công ty, hồ sơ cá nhân, thông báo, Premium |
| Nhà tuyển dụng | Hồ sơ/xác thực công ty, đăng/sửa/đóng tin, **Kanban ATS kéo-thả**, đặt lịch phỏng vấn (email HTML + `.ics`), xuất CSV/Excel, so sánh ứng viên, dashboard HR, chấm điểm AI (Premium), chat |
| Quản trị | Dashboard KPI + biểu đồ, quản lý người dùng/công ty/tin/blog/banner/đối tác, báo cáo vi phạm, duyệt đánh giá công ty, doanh thu & gói dịch vụ, **nhật ký hoạt động (Audit Log)**, xuất báo cáo CSV |
| Công khai | Trang chủ, danh bạ công ty, blog, công cụ (tính lương Gross/Net…), chính sách |

## 2. Kiến trúc 3 tầng

```mermaid
flowchart TB
    subgraph PL["Presentation – JobMarket.Web"]
        C["Controllers + Views (Razor)"]
        H["SignalR ChatHub"]
        S["Services: SecurityConfig, UploadSecurity, HtmlSafe, AuditService"]
    end
    subgraph BLL["Business – JobMarket.BLL"]
        B["UserService / JobService / ApplicationService / SavedJobService / NotificationService / EmailService / AIService / CandidateAIService"]
    end
    subgraph DAL["Data – JobMarket.DAL"]
        R["Repositories"]
        D["JobMarketDbContext (EF Core)"]
    end
    M["JobMarket.Models: Entities, ViewModels"]
    DB[("SQL Server")]
    PY["Python: cv_matcher.py, ai_candidate.py, mô hình .pkl"]
    C --> B --> R --> D --> DB
    H --> D
    B -. "tiến trình con" .-> PY
    C --- M
    B --- M
    R --- M
    T["JobMarket.Tests (xUnit) + tests_ai (pytest)"] -.-> B
    T -.-> D
```

| Project | Vai trò |
|---|---|
| `JobMarket.Models` | Entity + ViewModel (không phụ thuộc tầng khác) |
| `JobMarket.DAL` | `JobMarketDbContext`, Migrations, Repositories |
| `JobMarket.BLL` | Nghiệp vụ: đăng ký/đăng nhập, tin tuyển dụng, ứng tuyển, email, AI |
| `JobMarket.Web` | MVC Controllers/Views, SignalR, cấu hình bảo mật |
| `JobMarket.Tests` | xUnit (EF InMemory) kiểm thử BLL/DAL + lớp bảo mật |
| `tests_ai/` | pytest kiểm thử AI (trích xuất CV, ai_candidate, ai_server) |
| `docs/` | Tiến độ, báo cáo chương, script seed |

## 3. Yêu cầu hệ thống

- .NET SDK 9.0+, SQL Server (LocalDB/Express/Developer)
- Python 3.10+ (cho tính năng AI): `pip install -r requirements.txt`

## 4. Cách chạy

```powershell
# 1) Cấu hình chuỗi kết nối (xem mục 6) rồi:
dotnet restore
dotnet run --project JobMarket.Web      # tự động Migrate + tạo các bảng bổ sung khi khởi động
# Mặc định: http://localhost:5161  (https://localhost:7274)

# 2) (Tùy chọn) nạp dữ liệu demo – chạy lại nhiều lần an toàn
sqlcmd -S "<SERVER>" -d JobMarket -E -f 65001 -i docs\seed\seed_demo_all.sql

# 3) Python AI
pip install -r requirements.txt
copy .env.example .env     # điền GEMINI_API_KEY
```

### Kiểm thử

```powershell
dotnet test JobMarket.Tests          # 360+ test xUnit (BLL/DAL, controller, bảo mật, tích hợp, smoke route)
python -m pytest tests_ai -q         # 45+ test AI
.\run_all_tests.ps1                  # chạy cả hai và in tổng kết
```

## 5. Tài khoản demo (mật khẩu: `123456`)

| Vai trò | Email |
|---|---|
| Quản trị (cổng `/AdminAccount/Login`) | `admin@jobmarket.com` |
| Nhà tuyển dụng | `hr@fpt.com`, `hr@vng.com` |
| Ứng viên | `vana@gmail.com`, `thib@gmail.com` |
| Sau khi chạy seed – HR | `hr@viettel.com.vn` (Premium), `hr@shopee.vn` (Premium), `hr@momo.vn`, `hr@techcombank.com.vn`, `hr@vingroup.net` |
| Sau khi chạy seed – Ứng viên | `khoa.devops@gmail.com`, `long.backend@gmail.com`, `nam.dotnet@gmail.com`, `trang.frontend@gmail.com`, `thao.ketoan@gmail.com`, `thinh.intern@gmail.com` |

> Chỉ dùng cho môi trường demo/phát triển. Đổi mật khẩu trước khi triển khai thật.

## 6. Cấu hình & biến môi trường

**Không commit bí mật.** Dùng *user-secrets* (dev) hoặc biến môi trường (prod; dấu `__` thay cho `:`).

| Khóa cấu hình | Biến môi trường | Ghi chú |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | Mặc định trỏ SQL Server cục bộ (Windows Auth) – sửa tên server |
| `VnPay:TmnCode`, `VnPay:HashSecret` | `VnPay__TmnCode`, `VnPay__HashSecret` | Lấy từ cổng sandbox VNPay |
| `EmailSettings:SenderEmail`, `EmailSettings:Password` | `EmailSettings__SenderEmail`, `EmailSettings__Password` | Gmail App Password. Để trống → email được *giả lập* (ghi log) |
| `GEMINI_API_KEY` | `GEMINI_API_KEY` (hoặc file `.env`) | Cho Python (`cv_matcher.py`) |
| — | `JM_AI_SERVER` | `0` = tắt máy chủ AI thường trú (`ai_server.py`, cổng 127.0.0.1:8765), dùng tiến trình con |

```powershell
cd JobMarket.Web
dotnet user-secrets set "VnPay:TmnCode" "<TMN_CODE>"
dotnet user-secrets set "VnPay:HashSecret" "<HASH_SECRET>"
dotnet user-secrets set "EmailSettings:SenderEmail" "you@gmail.com"
dotnet user-secrets set "EmailSettings:Password" "<app-password>"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.;Database=JobMarket;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
```

## 7. Bảo mật đã áp dụng

| Hạng mục | Cách thực hiện |
|---|---|
| CSRF | `AutoValidateAntiforgeryToken` toàn cục; `wwwroot/js/csrf.js` tự gắn header `RequestVerificationToken` cho fetch/XHR/jQuery (token từ cookie `XSRF-TOKEN`) |
| Cookie | `HttpOnly`, `SameSite=Lax`, `Secure` (bắt buộc ở môi trường không phải Development), sliding expiration |
| Rate limit | `Microsoft.AspNetCore.RateLimiting`: đăng nhập/đăng ký 10 lần/phút/IP; quên & đặt lại mật khẩu 5 lần/15 phút/IP |
| Upload | Whitelist đuôi, giới hạn dung lượng (ảnh 5MB, tài liệu 10MB), kiểm tra chữ ký (magic bytes), tên file lưu = GUID + đuôi chuẩn hóa (`UploadSecurity`) |
| XSS | `HtmlSafe.Sanitize` (thư viện HtmlSanitizer, whitelist thẻ/thuộc tính/CSS) áp dụng khi **lưu** CV và khi **hiển thị** mọi `Html.Raw` nội dung người dùng; thông báo được HTML-encode |
| Mật khẩu | PBKDF2-HMAC-SHA256, 100.000 vòng, salt ngẫu nhiên; token đặt lại 30 phút, dùng 1 lần |
| Tài khoản khóa | `LoginAsync` từ chối khi `IsLocked` |
| Header | `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` |
| Bí mật | VnPay/Email/Gemini nằm ngoài mã nguồn (user-secrets / env / `.env` đã `.gitignore`) |

Chi tiết và danh sách tồn đọng: [docs/BAO_MAT.md](docs/BAO_MAT.md).

## 8. Tài liệu báo cáo

- [docs/BAO_CAO_CHUONG_CHUC_NANG_MOI.md](docs/BAO_CAO_CHUONG_CHUC_NANG_MOI.md) – mô tả chức năng mới, sơ đồ use case, ERD, trình tự
- [docs/BAO_CAO_CHUONG_KIEM_THU_BAO_MAT.md](docs/BAO_CAO_CHUONG_KIEM_THU_BAO_MAT.md) – kiểm thử & bảo mật
- [docs/TIEN_DO_CONG_VIEC.md](docs/TIEN_DO_CONG_VIEC.md) – tiến độ & nhật ký
