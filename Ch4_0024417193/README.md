# Ch04 — EF Core, PostgreSQL và Full API: EduHub Database

Bài tập Chương 4 (IN4211 — Phát triển phần mềm hướng đối tượng), thực hiện theo Clean Architecture 4 tầng với ASP.NET Core (`.NET 10`), EF Core 10 + PostgreSQL 16, Dapper, ProblemDetails (RFC 9457) và Serilog.

- **Sinh viên thực hiện:** Lê Tuấn Kiệt (`0024417193`)
- **Nhánh làm việc:** `feature/ch04-0024417193`

## Các Nhiệm Vụ Đã Hoàn Thành

| # | Nhiệm vụ | Thành phần chính |
|---|---|---|
| 1 | EF Core, PostgreSQL, Migration, Seeding (20đ) | `EduHubDbContext.cs` (Fluent API 4 bảng `members`, `clubs`, `events`, `registrations`, unique index, FK cascade, `SeedAsync` idempotent), Migration `Init`, auto-migrate trong `Program.cs` |
| 2 | Repository & Unit of Work (15đ) | `EfClubRepository`, `EfEventRepository`, `EfRegistrationRepository`, `EfUnitOfWork`, đăng ký DI `Scoped` |
| 3 | CRUD, DTO, Validation, Phân trang (25đ) | `SearchAsync` (filter → order → skip/take ở SQL), `ClubService`, `EventService`, `GetEventsQueryHandler`, DataAnnotations + `[FutureDate]` trong `Requests.cs`, `[ProducesResponseType]` |
| 4 | Registration API + Tests (15đ) | `RegisterForEventCommandHandler` (kiểm tra thứ tự: 404 event → 404 member → 409 trùng → 400 đầy), `CancelRegistrationCommandHandler` (hủy mềm đổi `Status = "Cancelled"`), Moq tests |
| 5 | Dapper cho báo cáo (10đ) | `DapperEventReportQuery` (SQL thuần tham số hóa `JOIN` + `LEFT JOIN` + `GROUP BY` + `HAVING COUNT(...) >= @minRegistered`) |
| 6 | ProblemDetails & Serilog (15đ) | `GlobalExceptionHandler` (`application/problem+json`, `traceId`, ẩn `ex.Message` lỗi 500 ngoài Development), `AddProblemDetails`, `UseSerilogRequestLogging` đúng thứ tự middleware, cấu hình Serilog trong `appsettings.json` |

## Cải Tiến Bổ Sung Chuẩn IN4211

- **Đóng gói miền (Encapsulation):** Các Entity (`Club`, `Event`, `Member`, `Registration`) dùng `private set` để bảo vệ invariants, mọi thay đổi trạng thái đi qua Factory Method (`Create`) hoặc phương thức nghiệp vụ (`Update`, `Cancel`, `Confirm`).
- **Swagger theo môi trường:** Chỉ bật `UseSwagger()` / `UseSwaggerUI()` trong môi trường `Development`.
- **Docker đầy đủ:** Bổ sung `EduHub.API/Dockerfile` và service `api` trong `docker-compose.yml` để khởi chạy trọn gói PostgreSQL + API.

## Danh Sách API Endpoints

| Method | Endpoint | Mô tả | Status Code |
|---|---|---|---|
| `GET` | `/api/clubs?search=&page=1&pageSize=10` | Tìm kiếm & phân trang câu lạc bộ | `200` |
| `GET` | `/api/clubs/{id}` | Chi tiết câu lạc bộ | `200`, `404` |
| `POST` | `/api/clubs` | Tạo câu lạc bộ | `201`, `400` |
| `PUT` | `/api/clubs/{id}` | Cập nhật câu lạc bộ | `200`, `400`, `404` |
| `DELETE` | `/api/clubs/{id}` | Xóa câu lạc bộ | `204`, `404` |
| `GET` | `/api/events?clubId=&search=&page=1&pageSize=10` | Tìm kiếm & phân trang sự kiện | `200` |
| `GET` | `/api/events/{id}` | Chi tiết sự kiện | `200`, `404` |
| `POST` | `/api/events` | Tạo sự kiện (kiểm tra club tồn tại, `[FutureDate]`) | `201`, `400` |
| `PUT` | `/api/events/{id}` | Cập nhật sự kiện (không cho giảm sức chứa dưới số đã đăng ký) | `200`, `400`, `404` |
| `DELETE` | `/api/events/{id}` | Xóa sự kiện | `204`, `404` |
| `POST` | `/api/events/{eventId}/registrations` | Đăng ký tham gia sự kiện | `201`, `400`, `404`, `409` |
| `GET` | `/api/events/{eventId}/registrations` | Danh sách thành viên đăng ký | `200`, `404` |
| `DELETE` | `/api/events/{eventId}/registrations/{registrationId}` | Hủy đăng ký (đổi trạng thái `Cancelled`) | `204`, `404` |
| `GET` | `/api/reports/events?minRegistered=0` | Báo cáo lượt đăng ký bằng Dapper | `200` |

## Hướng Dẫn Chạy

### 1. Build và chạy Unit / SQLite Integration Tests (không cần PostgreSQL)

```powershell
dotnet build
dotnet test
```

### 2. Chạy trọn bộ với Docker Compose (PostgreSQL 16 + API)

```powershell
docker compose up -d --build
# Swagger UI: http://localhost:8080/swagger
```

### 3. Chạy API cục bộ với PostgreSQL Docker

```powershell
docker compose up -d postgres
# Nếu cổng 5432 bị chiếm: $env:DB_PORT=5433; docker compose up -d postgres
dotnet ef database update --project EduHub.Infrastructure --startup-project EduHub.API
dotnet run --project EduHub.API --urls http://localhost:5000
# Swagger UI: http://localhost:5000/swagger
```

*(Biến môi trường thay thế connection string: `ConnectionStrings__DefaultConnection`. Không commit secret thật.)*

## Trả Lời 2 Câu Hỏi Thiết Kế

### 1. Vì sao dự án này có `IEventRepository` nhưng không tạo `IMemberRepository` hay generic `IRepository<T>`?

- **Không tạo `IMemberRepository`:** Theo nguyên tắc *YAGNI* và thiết kế theo nhu cầu use case thực tế, hệ thống hiện chưa có CRUD riêng cho `Member`. Nhu cầu duy nhất với `Member` là kiểm tra tồn tại khi đăng ký (`MemberExistsAsync`) và ghép tên/email khi xem danh sách đăng ký (`GetByEventAsync`), cả hai đều đã nằm trọn trong `IRegistrationRepository`. Tạo thêm `IMemberRepository` chỉ sinh thêm abstraction thừa mà không có nơi tiêu thụ.
- **Không tạo generic `IRepository<T>`:** `DbSet<T>` của EF Core vốn dĩ đã là một generic repository. Bọc nó lại bằng `IRepository<T>` thường chỉ sao chép máy móc `Add/Get/Delete` và đánh mất tính diễn đạt nghiệp vụ (như `SearchAsync` lọc `clubId` cho Event hay `CountActiveByEventIdAsync` bỏ qua `Cancelled` cho Registration), đồng thời làm rò rỉ hoặc hạn chế khả năng tối ưu truy vấn SQL. Repository đặc thù theo Aggregate Root (`IEventRepository`, `IClubRepository`, `IRegistrationRepository`) giữ interface nhỏ gọn, đúng ISP (Interface Segregation Principle) và dễ mock khi viết unit test.

### 2. `IUnitOfWork` có cần thiết không khi `DbContext` đã là Unit of Work? Nêu một lý do giữ và một lý do bỏ.

- **Một lý do giữ:** Giữ ranh giới Clean Architecture nghiêm ngặt — tầng `Application` hoàn toàn không cần tham chiếu `Microsoft.EntityFrameworkCore` hay `EduHub.Infrastructure`. Handler gọi `uow.SaveChangesAsync(ct)` qua interface giúp dễ dàng kiểm thử với `Moq` (xác minh chính xác `Times.Once` khi hợp lệ và `Times.Never` khi vi phạm nghiệp vụ) và linh hoạt mở rộng transaction nhiều repository.
- **Một lý do bỏ:** Trong dự án nhỏ chỉ dùng duy nhất một `DbContext` với EF Core, `IUnitOfWork` (`EfUnitOfWork`) thực chất chỉ là một lớp bọc 1 dòng gọi `db.SaveChangesAsync(ct)`, tạo thêm boilerplate và gián tiếp che khuất các tính năng mạnh của EF Core (execution strategy, explicit transaction/savepoint, concurrency handling).
