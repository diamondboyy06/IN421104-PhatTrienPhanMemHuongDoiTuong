# Ch05 — Authentication, JWT, Identity, Policy & QR Check-in: EduHub Security

Bài tập Chương 5 (IN4211 — Phát triển phần mềm hướng đối tượng), thực hiện theo Clean Architecture 4 tầng với ASP.NET Core (`.NET 10`), Argon2id, JWT Access/Refresh Token Rotation, ASP.NET Core Identity, Policy Authorization và điểm danh QR ký số HMAC-SHA256.

- **Sinh viên thực hiện:** Lê Tuấn Kiệt (`0024417193`)
- **Nhánh làm việc:** `ch05/0024417193`

## Các Nhiệm Vụ Đã Hoàn Thành

| # | Nhiệm vụ | Thành phần chính |
|---|---|---|
| 1 | Băm mật khẩu Argon2id (`TODO 1.1–1.8`) | `Argon2PasswordHasher` (64 MB, 4 vòng lặp, 2 luồng, salt 16 byte, `CryptographicOperations.FixedTimeEquals`), `IdentityArgon2Hasher` ghi đè hasher PBKDF2 mặc định của Identity |
| 2 | JWT Access + Refresh Token Rotation (`TODO 2.1–2.14`) | `JwtTokenService` (HS256, `sub`, `email`, `jti`, `role`, custom claims), `LoginCommandHandler` (chống user enumeration), `RefreshCommandHandler` (SHA-256 DB storage, xoay vòng + phát hiện tái sử dụng thu hồi toàn bộ phiên), `AddJwtBearer` (`MapInboundClaims = false`, `RoleClaimType = "role"`, `ClockSkew = TimeSpan.Zero`) |
| 3 | ASP.NET Core Identity, Roles, Claims & Policy (`TODO 3.1–3.11`) | `AccountRepository` (`UserManager<AppUser>`), `Policies` (`AdminOnly`, `CanIssueQr` cho Admin hoặc claim `permission = qr.issue`), `[Authorize]` trên `ClubsController` và `EventsController` |
| 4 | Điểm danh QR ký số HMAC-SHA256 (`TODO 4.1–4.11`) | `QrTokenService` (`base64url(json{eventId,issuedAt}).base64url(HMAC-SHA256)`, hạn 15 phút, kiểm tra chữ ký trước khi parse JSON, dùng `TimeProvider`), `CheckInService` |
| 5 | CORS, HTTPS/HSTS, Rate Limiting & Secret (`TODO 5.1–5.3`) | Policy CORS `EduHubWeb` giới hạn origin theo cấu hình, `UseHsts`/`UseHttpsRedirection` ngoài Development, rate limiting (`auth` 10 req/phút/IP, `checkin` 20 req/phút/user), secret đọc từ `user-secrets` / biến môi trường (`>= 32 bytes`) |
| 6 | Unit Tests (`TODO 6.1–6.9`) | `LoginCommandTests`, `RefreshTokenTests`, `QrTokenServiceTests`, `CheckInServiceTests` với xUnit, Moq và `ManualClock` (`22/22` passed) |

## Cải Tiến Bổ Sung Chuẩn IN4211

- **Đóng gói miền (Encapsulation):** Siết chặt `private set` cho các thuộc tính của `Club`, `Event`, `Registration`, `CheckIn` và `RefreshToken`; khởi tạo qua Factory Method (`Create`, `CreateForRegistration`) và đổi trạng thái qua phương thức nghiệp vụ (`Confirm`, `Cancel`, `Verify`, `Revoke`).
- **Swagger theo môi trường:** Chỉ kích hoạt `UseSwagger()` / `UseSwaggerUI()` trong môi trường `Development`.
- **Bảo mật Secret:** Không lưu `JwtSettings:Secret` trong `appsettings.json` hoặc mã nguồn; tách `UserSecretsId` riêng (`eduhub-ch05-0024417193`) và cung cấp `.env.example`.

## Danh Sách API Endpoints

| Method | Endpoint | Quyền | Status Code |
|---|---|---|---|
| `POST` | `/api/auth/register` | Công khai (Rate-limited `auth`) | `201`, `400`, `429` |
| `POST` | `/api/auth/login` | Công khai (Rate-limited `auth`) | `200`, `401`, `429` |
| `POST` | `/api/auth/refresh` | Công khai (cần refresh token) | `200`, `401`, `429` |
| `POST` | `/api/auth/logout` | Thu hồi refresh token | `204` |
| `GET` | `/api/auth/me` | Đã đăng nhập | `200`, `401` |
| `GET` | `/api/clubs` | Đã đăng nhập | `200`, `401` |
| `POST` / `DELETE` | `/api/clubs` / `/api/clubs/{id}` | Policy `AdminOnly` | `201`/`204`, `401`, `403`, `404` |
| `GET` | `/api/events` | Đã đăng nhập | `200`, `401` |
| `DELETE` | `/api/events/{id}` | Policy `AdminOnly` | `204`, `401`, `403`, `404` |
| `POST` | `/api/events/{id}/register` | Đã đăng nhập | `201`, `401`, `404`, `409` |
| `POST` | `/api/events/{id}/generate-qr` | Policy `CanIssueQr` | `200`, `401`, `403`, `404` |
| `POST` | `/api/events/{id}/checkin` | Đã đăng nhập (Rate-limited `checkin`) | `200`, `400`, `401`, `403`, `404`, `409`, `429` |

## Tài Khoản Demo (Seed tự động bởi `DbSeeder`)

| Vai trò | Email | Mật khẩu | Ghi chú |
|---|---|---|---|
| Admin | `admin@eduhub.local` | `Admin@123` | Đủ quyền `AdminOnly` & `CanIssueQr` |
| Member | `member@eduhub.local` | `Member@123` | Chỉ xem & đăng ký / check-in |
| Organizer | `organizer@eduhub.local` | `Organizer@123` | Role `Member` + claim `permission = qr.issue` |

## Hướng Dẫn Chạy

### 1. Build và chạy Unit Tests (không cần PostgreSQL)

```powershell
dotnet build
dotnet test
```

### 2. Chạy API cục bộ với PostgreSQL Docker

```powershell
docker compose up -d postgres
dotnet user-secrets set "JwtSettings:Secret" "chuoi-ngau-nhien-it-nhat-32-ky-tu-abcdef" --project EduHub.API
dotnet run --project EduHub.API
# Swagger UI (Development): http://localhost:5050/swagger
```

*(Hoặc dùng biến môi trường `JwtSettings__Secret` theo mẫu `.env.example`. Có thể chạy kịch bản kiểm thử `demo.sh` bằng Git Bash/WSL: `bash demo.sh http://localhost:5050`.)*
