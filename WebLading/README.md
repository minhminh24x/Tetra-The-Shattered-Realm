# WebLading — Tetra: The Shattered Realm Web Portal

Web Portal chính thức của **Tetra: The Shattered Realm**, bao gồm:
- **Landing Page (`/`):** Giới thiệu cốt truyện Aethelgard, 4 Elemental Realms + The Void Keep, hệ thống RPG, phím điều khiển và top Bảng Vinh Danh.
- **Trang Tải Game (`/download`):** Cấu hình yêu cầu, hướng dẫn cài đặt và liên kết tải bản build Windows (`.zip` trong `public/downloads/`).
- **Đăng nhập & Đăng ký (`/login`, `/register`):** Dùng chung tài khoản với game Unity qua **MongoDB Atlas** (hoặc chế độ Local Demo với `data/users.json`), mã hóa mật khẩu bằng **PBKDF2-SHA256** (tương thích 100% với `PasswordHasher.cs` trong Unity) và hỗ trợ ngược `bcryptjs` / tài khoản cũ.
- **Hồ sơ nhân vật (`/me` & `/api/me`):** Hiển thị HP/MP/EXP, 4 chỉ số RPG (`STR`, `AGI`, `DEF`, `INT`), bộ sưu tập 4 Viên Ngọc Nguyên Tố (`Earth`, `Water`, `Fire`, `Wind`) và danh sách Boss đã hạ.
- **Bảng xếp hạng (`/leaderboard` & `/api/leaderboard`):** Xếp hạng các Vessel theo điểm số và tiến độ khôi phục Tetra Core.

## Chạy local

```bash
cd WebLading
npm install
npm run dev
```

Mở trình duyệt tại `http://localhost:3000`.

## Cấu hình MongoDB Atlas (đồng bộ trực tiếp với Unity)

Tạo file `.env` trong `WebLading/` từ `.env.example`:

```env
PORT=3000
SESSION_SECRET=your-long-random-secret
MONGODB_URI=mongodb+srv://<username>:<password>@<cluster>.mongodb.net/?retryWrites=true&w=majority
MONGODB_DB=GameDB
MONGODB_TLS_INSECURE=false
```

- Khi chưa điền `MONGODB_URI`, web chạy ở **Local Demo Mode** với tài khoản mẫu `demo` / `demo123` (lưu tại `data/users.json`).
- Đặt file build game `.zip` (ví dụ `Tetra_Shattered_Realm_v1.0.zip`) vào `WebLading/public/downloads/` để bật nút tải trực tiếp.
