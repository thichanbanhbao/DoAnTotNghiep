---
trigger: always_on
---

# Quy tắc kiểm tra Dark Mode & Rà soát chéo khi sửa lỗi

1. **Không sửa cục bộ một chỗ duy nhất:** Khi người dùng báo lỗi ở một thành phần (Dark Mode, hover, validation, layout), phải quét toàn bộ các file CSS/JS/Razor liên quan để tìm và sửa triệt để các vị trí tương tự cùng lúc.
2. **Đồng bộ cả 2 hệ thống Dark Mode:**
   - Giao diện Ứng viên & Nhà tuyển dụng dùng `html.dark`.
   - Giao diện Admin dùng `[data-theme="dark"]`.
   - Mọi component dùng chung (như `jm-studio.css`, modal Thư viện Media, rich-text editor, toast/dialog) bắt buộc phải hỗ trợ đồng thời cả `html.dark` và `[data-theme="dark"]`.
3. **Cấm mã màu cứng cho nền/chữ UI và trạng thái `:hover`:**
   - Luôn dùng CSS variables (`--bg-white`, `--bg-light`, `--surface-2`, `--text-dark`, `--text-body`, `--text-muted`, `--border`) thay vì `#fff`, `#f8f9fa`, `#f4f5f5`, `#333`.
   - Riêng vùng tài liệu in ấn (như `.cv-a4-page`) phải cô lập rõ `html.dark .cv-a4-page` để giữ nền trắng & chữ đậm chuẩn bản in.
4. **Kiểm tra chéo trước khi kết luận:** Trước khi báo xong, rà soát lại các rule `:hover`, modal, dropdown và các form tương tự trong repo bằng `git grep`.
