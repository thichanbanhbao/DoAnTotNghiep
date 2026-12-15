# CHƯƠNG – CÁC CHỨC NĂNG MỚI BỔ SUNG (GIAI ĐOẠN HOÀN THIỆN)

> Tài liệu để đưa vào báo cáo. Sơ đồ viết bằng Mermaid (xuất PNG bằng mermaid.live hoặc plugin Mermaid của VS Code).

## 1. Tổng quan

| STT | Nhóm chức năng | Tác nhân | Mô tả ngắn |
|---|---|---|---|
| 1 | Hệ thống thiết kế giao diện (Design System) | Tất cả | Bộ token màu/nút/card đồng nhất tông xanh `#00b14f`, trang chủ & danh sách việc làm mới |
| 2 | AI cho ứng viên | Ứng viên | Chấm điểm CV–JD, phân tích khoảng cách kỹ năng (Skill Gap), lộ trình học, Top việc làm phù hợp |
| 3 | ATS Kanban + lịch phỏng vấn | Nhà tuyển dụng | Kéo-thả hồ sơ giữa các cột trạng thái, đặt lịch phỏng vấn, xuất CSV, dashboard HR |
| 4 | Chat HR–Ứng viên (thời gian thực) | HR, Ứng viên | SignalR, chỉ chat khi có đơn ứng tuyển, đếm tin chưa đọc |
| 5 | Danh bạ công ty, Hồ sơ cá nhân, Trung tâm thông báo | Mọi người dùng | Trang công khai công ty; đổi thông tin/ảnh/mật khẩu, tự khóa tài khoản |
| 6 | Dashboard quản trị & Nhật ký hoạt động | Quản trị | KPI, biểu đồ Chart.js, Audit Log, xuất báo cáo CSV |
| 7 | Chất lượng & bảo mật | Hệ thống | Unit test, CSRF, upload an toàn, rate-limit, chống XSS |
| 8 | Đánh giá công ty | Ứng viên, Quản trị | Chấm 1–5 sao + bình luận (chỉ ứng viên đã ứng tuyển), quản trị duyệt/từ chối/xóa |
| 9 | Chat nâng cao | HR, Ứng viên | Gửi ảnh/tệp (≤10MB, kiểm tra bằng `UploadSecurity`), trạng thái online/đang gõ, tìm hội thoại, email báo tin nhắn mới (tùy chọn) |
| 10 | CV Health Score | Ứng viên | Chấm sức khỏe CV 100 điểm (mục, liên hệ, số liệu, độ dài, động từ hành động, chuẩn ATS) hiển thị trên từng thẻ CV |
| 11 | ATS nâng cao | Nhà tuyển dụng | Xuất Excel `.xlsx`, so sánh 2–3 ứng viên, email phỏng vấn HTML đính kèm `.ics` |
| 12 | AI thường trú | Hệ thống | `ai_server.py` giữ sẵn mô hình trong bộ nhớ (HTTP 127.0.0.1:8765, có token), tự dự phòng về tiến trình con khi chưa sẵn sàng |

## 2. Sơ đồ Use Case

### 2.1 Use case tổng quát

```mermaid
flowchart LR
    UV(["Ứng viên"])
    HR(["Nhà tuyển dụng"])
    AD(["Quản trị viên"])
    subgraph SYS["Hệ thống JobMarket"]
        direction TB
        U1["Tìm kiếm / lọc việc làm"]
        U2["Ứng tuyển, lưu việc"]
        U3["Tạo & quản lý CV"]
        U4["AI chấm CV–JD / Skill Gap"]
        U5["Xem Top việc làm phù hợp"]
        U6["Chat với nhà tuyển dụng"]
        U7["Quản lý hồ sơ cá nhân"]
        U8["Nhận thông báo"]
        H1["Đăng / sửa / đóng tin"]
        H2["Quản lý ứng viên Kanban"]
        H3["Đặt lịch phỏng vấn"]
        H4["Xuất danh sách ứng viên"]
        H5["Dashboard tuyển dụng"]
        A1["Quản lý người dùng / công ty / tin"]
        A2["Dashboard & báo cáo"]
        A3["Xem nhật ký hoạt động"]
        A4["Quản lý doanh thu & gói dịch vụ"]
    end
    UV --- U1 & U2 & U3 & U4 & U5 & U6 & U7 & U8
    HR --- H1 & H2 & H3 & H4 & H5 & U6 & U7
    AD --- A1 & A2 & A3 & A4
```

### 2.2 Use case Ứng viên – AI

```mermaid
flowchart LR
    UV(["Ứng viên"])
    UV --- A["Chọn CV + tin tuyển dụng"]
    A -. include .-> B["Chấm điểm phù hợp (%)"]
    B -. include .-> C["Trích xuất kỹ năng / kinh nghiệm / học vấn"]
    B -. extend .-> D["Gợi ý sửa CV"]
    B -. extend .-> E["Lộ trình học kỹ năng còn thiếu"]
    UV --- F["Xem Top việc làm phù hợp theo CV mặc định"]
    F -. include .-> B
```

### 2.3 Use case Nhà tuyển dụng – ATS

```mermaid
flowchart LR
    HR(["Nhà tuyển dụng"])
    HR --- A["Xem bảng Kanban của tin"]
    A -. include .-> B["Kéo-thả đổi trạng thái hồ sơ"]
    B -. extend .-> C["Đặt lịch phỏng vấn"]
    B -. include .-> D["Gửi email + thông báo cho ứng viên"]
    A -. extend .-> E["Chấm điểm AI (Premium)"]
    A -. extend .-> F["Nhắn tin ứng viên"]
    HR --- G["Xuất CSV ứng viên"]
```

## 3. Sơ đồ thực thể – quan hệ (ERD) cập nhật

```mermaid
erDiagram
    USERS ||--o{ COMPANIES : "sở hữu"
    USERS ||--o{ RESUMES : "tạo"
    USERS ||--o{ APPLICATIONS : "nộp"
    USERS ||--o{ SAVEDJOBS : "lưu"
    USERS ||--o{ NOTIFICATIONS : "nhận"
    USERS ||--o{ TRANSACTIONS : "thanh toán"
    USERS ||--o{ JOBREPORTS : "báo cáo"
    USERS ||--o{ CHATMESSAGES : "gửi/nhận"
    USERS ||--o{ AUDITLOGS : "thực hiện"
    COMPANIES ||--o{ JOBS : "đăng"
    CATEGORIES ||--o{ JOBS : "phân loại"
    JOBS ||--o{ APPLICATIONS : "nhận"
    JOBS ||--o{ SAVEDJOBS : "được lưu"
    JOBS ||--o{ JOBREPORTS : "bị báo cáo"
    RESUMES ||--o{ APPLICATIONS : "đính kèm"
    APPLICATIONS ||--o{ INTERVIEWSCHEDULES : "có lịch"
    APPLICATIONS ||--o{ CHATMESSAGES : "ngữ cảnh"
    SUBSCRIPTIONPLANS ||--o{ TRANSACTIONS : "áp dụng"
    COMPANIES ||--o{ COMPANYREVIEWS : "được đánh giá"
    USERS ||--o{ COMPANYREVIEWS : "viết"

    COMPANYREVIEWS {
        int ReviewID PK
        int CompanyID FK
        int UserID FK
        int Rating "1-5"
        string Comment
        string Status "Pending-Approved-Rejected"
        datetime CreatedAt
    }

    USERS {
        int UserID PK
        string FullName
        string Email
        string PasswordHash
        string Role
        bool IsPremium
        datetime PremiumExpirationDate
        bool IsLocked
        string ResetPasswordToken
        datetime ResetPasswordExpiry
    }
    APPLICATIONS {
        int ApplicationID PK
        int JobID FK
        int UserID FK
        int ResumeID FK
        string Status "Pending-Reviewed-Interviewing-Accepted-Rejected"
        datetime AppliedAt
    }
    INTERVIEWSCHEDULES {
        int InterviewScheduleID PK
        int ApplicationID FK
        datetime ScheduledAt
        string Mode "Online-Offline"
        string LocationOrLink
        string Note
        string Status
        datetime CreatedAt
    }
    CHATMESSAGES {
        int ChatMessageID PK
        int SenderID FK
        int ReceiverID FK
        int ApplicationID FK
        int JobID
        string Content
        datetime SentAt
        bool IsRead
    }
    AUDITLOGS {
        int AuditLogID PK
        int UserID
        string UserName
        string Action
        string Entity
        string Details
        string IP
        datetime CreatedAt
    }
    JOBREPORTS {
        int ReportID PK
        int JobID FK
        int UserID FK
        string Reason
        string Details
        string Status
    }
```

> Ba bảng mới: `InterviewSchedules`, `ChatMessages`, `AuditLogs` (cùng `JobReports`) được tạo tự động khi ứng dụng khởi động (`CREATE TABLE IF NOT EXISTS` trong `Program.cs`).

## 4. Sơ đồ trình tự chọn lọc

### 4.1 Kéo-thả Kanban và đặt lịch phỏng vấn

```mermaid
sequenceDiagram
    actor HR as Nhà tuyển dụng
    participant UI as Kanban (SortableJS)
    participant C as AtsController
    participant S as ApplicationService
    participant DB as SQL Server
    participant M as Email / Notification
    HR->>UI: Kéo thẻ ứng viên sang cột "Phỏng vấn"
    UI->>HR: Mở modal đặt lịch
    HR->>UI: Chọn thời gian, hình thức, địa điểm
    UI->>C: POST /Ats/Schedule (header RequestVerificationToken)
    C->>C: Kiểm tra chủ sở hữu tin + antiforgery
    C->>S: UpdateStatusAsync(id, "Interviewing")
    S->>DB: Cập nhật Applications.Status
    C->>DB: Thêm InterviewSchedules
    S->>M: Tạo thông báo + gửi email cho ứng viên
    C-->>UI: JSON thành công
    UI-->>HR: Cập nhật cột, hiển thị toast
```

### 4.2 AI chấm điểm CV–JD

```mermaid
sequenceDiagram
    actor UV as Ứng viên
    participant C as CandidateAIController
    participant S as CandidateAIService
    participant PY as ai_candidate.py / cv_matcher.py
    UV->>C: POST /CandidateAI/Analyze (CV, tin tuyển dụng)
    C->>S: AnalyzeAsync(userId, resumeId, jobId)
    S->>S: Kiểm tra quyền sở hữu CV, tra cache 15 phút
    S->>PY: Tiến trình con (tối đa 2 đồng thời)
    PY->>PY: Trích xuất kỹ năng / kinh nghiệm / học vấn, tính điểm ML + TF-IDF
    PY-->>S: JSON (điểm, kỹ năng khớp/thiếu, lộ trình)
    S-->>C: Kết quả
    C-->>UV: Trang kết quả với biểu đồ radar
```

### 4.3 Đăng nhập có giới hạn tần suất

```mermaid
sequenceDiagram
    actor U as Người dùng
    participant RL as RateLimiter
    participant A as AccountController
    participant S as UserService
    U->>RL: POST /Account/Login
    alt vượt 10 lần/phút/IP
        RL-->>U: 429 Too Many Requests
    else hợp lệ
        RL->>A: chuyển tiếp (đã kiểm tra antiforgery)
        A->>S: LoginAsync(email, mật khẩu)
        S->>S: VerifyPassword (PBKDF2) và kiểm tra IsLocked
        S-->>A: kết quả
        A-->>U: Cookie HttpOnly/SameSite/Secure
    end
```

## 5. Bảng mô tả chức năng chi tiết (mẫu đưa vào báo cáo)

| Mã | Chức năng | Đường dẫn | Quyền | Mô tả |
|---|---|---|---|---|
| CN-01 | Chấm điểm CV–JD | `/CandidateAI` | Ứng viên | Chọn CV + tin, trả điểm %, radar, kỹ năng khớp/thiếu |
| CN-02 | Top việc làm | `/CandidateAI/Top` | Ứng viên | Xếp hạng tin Active theo CV mặc định, cache 15 phút |
| CN-03 | Kanban ATS | `/Ats/Board/{jobId}` | Nhà tuyển dụng | 5 cột trạng thái, kéo-thả, kiểm tra chủ sở hữu |
| CN-04 | Lịch phỏng vấn | `/Ats/Schedule` | Nhà tuyển dụng | Tạo lịch, gửi email + thông báo, ứng viên xem ở "Việc đã ứng tuyển" |
| CN-05 | Xuất CSV | `/Ats/Export` | Nhà tuyển dụng | CSV UTF-8 BOM, chống formula-injection |
| CN-06 | Chat | `/Chat`, hub `/chatHub` | HR, Ứng viên | Thời gian thực, giới hạn 2000 ký tự |
| CN-07 | Danh bạ công ty | `/CompanyDirectory` | Công khai | Danh sách + chi tiết, mô tả được sanitize |
| CN-08 | Hồ sơ cá nhân | `/Profile` | Đăng nhập | Sửa thông tin, ảnh đại diện, đổi mật khẩu, tự khóa tài khoản |
| CN-09 | Trung tâm thông báo | `/Notification` | Đăng nhập | Lọc, phân trang, đánh dấu đã đọc, xóa |
| CN-10 | Dashboard quản trị | `/Admin` | Quản trị | KPI + 4 biểu đồ |
| CN-11 | Nhật ký hoạt động | `/AdminAudit` | Quản trị | Lọc, phân trang, xuất CSV |
| CN-12 | Xuất báo cáo | `/AdminExport` | Quản trị | CSV doanh thu / người dùng |
| CN-13 | Đánh giá công ty | `/CompanyDirectory/Detail/{id}` | Ứng viên đã ứng tuyển | 1–5 sao + bình luận, chờ duyệt |
| CN-14 | Duyệt đánh giá | `/AdminReview` | Quản trị | Duyệt / từ chối / xóa |
| CN-15 | CV Health Score | `/CandidateAI/HealthJson`, `/CV/Manage` | Ứng viên | Điểm sức khỏe CV trên 100 |
| CN-16 | So sánh ứng viên | `/Ats/Compare` | Nhà tuyển dụng | Đặt cạnh nhau 2–3 ứng viên |
| CN-17 | Xuất Excel | `/Ats/Export/{id}?format=xlsx` | Nhà tuyển dụng | Tệp `.xlsx` thật (tự sinh, không cần thư viện ngoài) |
| CN-18 | Chat đính kèm | `/Chat` | HR, Ứng viên | Ảnh/tệp lưu GUID ở `/uploads/chat` |

## 6. Sơ đồ bổ sung (giai đoạn 2)

### 6.1 Đánh giá công ty và duyệt đánh giá

```mermaid
sequenceDiagram
    actor UV as Ứng viên
    actor AD as Quản trị viên
    participant C as CompanyReviewController
    participant DB as SQL Server
    participant A as AdminReviewController
    UV->>C: POST đánh giá (1–5 sao, bình luận)
    C->>DB: Kiểm tra đã ứng tuyển vào công ty này
    alt chưa ứng tuyển
        C-->>UV: Từ chối
    else hợp lệ
        C->>DB: Lưu CompanyReviews (Status = Pending)
        C-->>UV: Thông báo chờ duyệt
    end
    AD->>A: Duyệt / từ chối / xóa
    A->>DB: Cập nhật Status + ghi AuditLogs
    Note over DB: Chỉ đánh giá Approved hiển thị ở danh bạ công ty
```

### 6.2 Kiến trúc AI thường trú

```mermaid
flowchart LR
    W["CandidateAIService (C#)"] -- "HTTP 127.0.0.1:8765 + token" --> S["ai_server.py (mô hình nạp sẵn)"]
    W -. "dự phòng khi server chưa sẵn sàng" .-> P["ai_candidate.py (tiến trình con ~11s)"]
    S --> M["cv_matcher.py + mô hình .pkl"]
    P --> M
    W --> CH[("IMemoryCache 15 phút")]
```

Máy chủ AI khởi động cùng ứng dụng, giữ mô hình trong bộ nhớ nên lần gọi đầu không còn chậm; đặt biến môi trường `JM_AI_SERVER=0` để tắt và dùng chế độ tiến trình con.
