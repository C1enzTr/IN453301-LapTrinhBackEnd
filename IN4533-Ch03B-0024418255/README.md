# IN4533-Ch03B-0024418255 – EduHub.Api (Ch03B)

- Họ tên: Trần Minh Trung Kiên
- MSSV: 0024418255
- Học phần: Lập trình Back End (IN4533) – Chương 3 Phần B

## Nội dung hoàn thiện

- `IMemoryCache` cache-aside cho chi tiết khoá học (`CourseCache`) và xoá cache khi cập nhật/xoá/đăng ký.
- Redis `IDistributedCache` với khoá phiên bản (`courses:list:version`) cho danh sách khoá học, fallback về DB khi Redis gián đoạn.
- Output Caching (`CachePolicies.Catalog`) + `[ResponseCache]` cho `/api/courses/catalog`, tự động xoá theo tag `courses`.
- Typed `HttpClient` (`WeatherClient`) + `AddStandardResilienceHandler` (timeout, retry exponential + jitter, circuit breaker) và xử lý lỗi `502`/`503`/`504` tại `WeatherController`.
- ASP.NET Core Identity + JWT Bearer (`AuthController`, `TokenService`), phân quyền theo Role/Claim/Policy (`AdminOnly`, `CanDeleteCourses`) và CORS cho `http://localhost:5173`.

## Cách chạy

```bash
docker compose up -d
dotnet run
```

API lắng nghe tại `http://localhost:5081`, Scalar tại `http://localhost:5081/scalar/v1`.
Khoá `Jwt:SecretKey` ngoài Development cần truyền qua `user-secrets` hoặc biến môi trường `Jwt__SecretKey`.
