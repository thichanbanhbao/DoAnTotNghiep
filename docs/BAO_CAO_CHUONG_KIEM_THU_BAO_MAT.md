# CHƯƠNG – KIỂM THỬ VÀ BẢO MẬT

## 1. Chiến lược kiểm thử

| Tầng | Công cụ | Phạm vi | Số test |
|---|---|---|---|
| BLL/DAL | xUnit + EF Core InMemory | `UserService`, `JobService`, `ApplicationService`, `SavedJobService`, `NotificationService`, các Repository | ~75 |
| Bảo mật | xUnit | `HtmlSafe` (chống XSS), `UploadSecurity` (whitelist/magic bytes/tên file), mã hóa mật khẩu | ~30 |
| AI (Python) | pytest | `extract_skills_from_text`, `extract_years_of_experience`, `extract_education_level`, tiền xử lý | 32 |

Mỗi test dùng một cơ sở dữ liệu InMemory riêng (`TestEnv`) nên độc lập, chạy song song được.

### Chạy kiểm thử

```powershell
dotnet test JobMarket.Tests
python -m pytest tests_ai -q
```

### Các kịch bản tiêu biểu

| Mã | Kịch bản | Kết quả mong đợi |
|---|---|---|
| TC-01 | Đăng ký email mới | Thành công, mật khẩu lưu dạng `$pbkdf2$...` |
| TC-02 | Đăng ký trùng email | Thất bại |
| TC-03 | Đăng nhập sai mật khẩu / email lạ | Thất bại |
| TC-04 | Đăng nhập tài khoản bị khóa | Bị từ chối |
| TC-05 | Quên mật khẩu → đặt lại → token dùng lại | Đổi được 1 lần, token hết hiệu lực |
| TC-06 | Token hết hạn 30 phút | Không hợp lệ |
| TC-07 | NTD khác sửa/xóa tin không phải của mình | Bị từ chối |
| TC-08 | Ứng tuyển 2 lần cùng tin | Lần 2 bị từ chối |
| TC-09 | Đổi trạng thái hồ sơ | Trạng thái đổi + ứng viên nhận thông báo |
| TC-10 | HR không sở hữu tin gửi thư ứng viên | Bị từ chối, trạng thái giữ nguyên |
| TC-11 | Tiêu đề tin chứa `<img onerror>` | Thông báo được mã hóa HTML |
| TC-12 | Làm sạch `<script>`, `onerror`, `javascript:`, `<iframe>`, `<svg>` | Bị loại bỏ, giữ định dạng hợp lệ |
| TC-13 | Tải lên `.exe`, `.html`, `.svg`, file giả `.png` chứa script | Bị từ chối |
| TC-14 | Tải ảnh > 5MB | Bị từ chối |
| TC-15 | Tên file `../../evil.PNG` | Lưu dưới tên GUID, không lộ đường dẫn |
| TC-16 | Trích xuất kỹ năng "chưa biết Docker" | Không tính Docker |
| TC-17 | "2019 - 2022" / "03/2021 - 03/2023" | 3 năm / 2 năm kinh nghiệm |
| TC-18 | "Thạc sĩ", "PhD", "Cử nhân" | Nhận diện đúng bậc học cao nhất |

## 2. Kết quả (09/12/2026)

- xUnit: **toàn bộ pass** (xem số lượng ở lần chạy gần nhất trong nhật ký `docs/TIEN_DO_CONG_VIEC.md`).
- pytest: **32/32 pass**.

## 3. Bảo mật

Xem bảng biện pháp và danh sách tồn đọng tại [BAO_MAT.md](BAO_MAT.md). Tóm tắt:

```mermaid
flowchart LR
    R["Request"] --> RL["Rate limiter<br/>(đăng nhập/quên MK)"]
    RL --> CSRF["Antiforgery toàn cục<br/>(header RequestVerificationToken)"]
    CSRF --> AUTH["Cookie auth<br/>HttpOnly + SameSite + Secure"]
    AUTH --> V["Kiểm tra đầu vào<br/>(ModelState, UploadSecurity)"]
    V --> BLL["Nghiệp vụ (kiểm tra quyền sở hữu)"]
    BLL --> OUT["Đầu ra: HtmlSafe.Sanitize / HtmlEncode"]
```

## 4. Dữ liệu demo

Một script duy nhất, chạy lại nhiều lần an toàn: `docs/seed/seed_demo_all.sql` (gộp 3 file seed cũ + dữ liệu cho lịch phỏng vấn, chat, nhật ký). Hướng dẫn chạy ở README mục 4.
