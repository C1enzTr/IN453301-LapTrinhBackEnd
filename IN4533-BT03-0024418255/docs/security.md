# Phần 2 — Bảo mật

## 2.1 CORS

Policy `EduHubWeb` chỉ cho phép origin `http://localhost:5173` (đọc từ `Cors:AllowedOrigins`), cho phép các method `GET`, `POST`, `PATCH`, header `Content-Type`, expose header `X-Cache` và cache preflight 10 phút. `UseCors` được đặt trước `UseRateLimiter` để request preflight `OPTIONS` không bị tính vào hạn mức ghi.

- Với `Origin: http://localhost:5173`, response preflight `OPTIONS` trả về `204 No Content` kèm `Access-Control-Allow-Origin: http://localhost:5173`.
- Với origin lạ (ví dụ `http://evil.example`), response `OPTIONS` không có header `Access-Control-Allow-Origin` nên trình duyệt chặn request từ trang lạ.

## 2.2 Rate limiting

Cấu hình fixed window limiter `"writes"` với giới hạn 5 request / 60 giây (`RateLimiting:PermitLimit`, `RateLimiting:WindowSeconds`), `QueueLimit = 0`, áp dụng lên hai endpoint ghi `POST /api/v1/courses/{courseId}/registrations` và `PATCH /api/v1/registrations/{id}` qua `.RequireRateLimiting("writes")`.

Khi vượt ngưỡng ở request thứ 6 trong cửa sổ 60 giây, API trả về `429 Too Many Requests` với `Content-Type: application/problem+json`, header `Retry-After` và payload Problem Details:

```json
{
  "type": "https://tools.ietf.org/html/rfc6585#section-4",
  "title": "Too Many Requests",
  "status": 429,
  "detail": "Too many write requests. Please wait and try again."
}
```

## 2.3 Secret và HTTPS

- `appsettings.json` không chứa mật khẩu CSDL; môi trường Development lưu chuỗi kết nối đầy đủ bằng `dotnet user-secrets set "ConnectionStrings:Default" "..."`, còn môi trường khác dùng biến môi trường `ConnectionStrings__Default`.
- `docker-compose.yml` đọc `${POSTGRES_PASSWORD}` từ tệp `.env` (được liệt kê trong `.gitignore`); kho chỉ commit `.env.example`.
- Ngoài môi trường Development (`!app.Environment.IsDevelopment()`), ứng dụng bật `app.UseHsts()` và `app.UseHttpsRedirection()`.

## Vì sao truy vấn tham số chống được SQL injection?

Khi dùng truy vấn tham số (như `WHERE course_id = @courseId`), câu lệnh SQL và giá trị tham số được gửi tách biệt đến PostgreSQL để bộ phân tích cú pháp biên dịch cấu trúc câu lệnh trước. Giá trị người dùng truyền vào chỉ được gán vào vị trí placeholder `@courseId` như dữ liệu thuần túy, không thể thay đổi cú pháp của câu lệnh SQL. Ví dụ nếu kẻ tấn công gửi giá trị độc hại `' OR '1'='1'; DROP TABLE registrations; --`, hệ quản trị CSDL chỉ xem toàn bộ chuỗi đó là một giá trị dữ liệu (hoặc báo lỗi kiểu nếu tham số là `int`) chứ không thực thi lệnh `DROP TABLE`.
