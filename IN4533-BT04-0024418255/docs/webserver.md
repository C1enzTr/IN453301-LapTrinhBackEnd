# Phần 2 — Web server (Nginx & IIS)

## 2.1 Reverse proxy và Forwarded Headers

Nginx nhận toàn bộ traffic qua cổng `8080` và chuyển `/api/` về upstream `eduhub_api` với các header `Host`, `X-Real-IP`, `X-Forwarded-For`, `X-Forwarded-Proto`.

Trong `src/Program.cs`, `app.UseForwardedHeaders()` được đặt đầu pipeline cùng `KnownIPNetworks.Clear()` và `KnownProxies.Clear()` (do container Nginx có IP động trong Docker network), giúp `GET /api/v1/whoami` đọc đúng `remoteIp` của client thay vì IP của container Nginx, đồng thời với `ForwardLimit = 1` mặc định vẫn chống giả mạo header `X-Forwarded-For` từ client.

## 2.2 Load balancing và tính stateless

Upstream `eduhub_api` khai báo `zone eduhub_api 64k` (dùng chung bộ đếm round-robin giữa các worker process của Nginx) cho `api1:8080` và `api2:8080` kèm `max_fails=3 fail_timeout=30s`. Middleware gắn `X-Instance = Environment.MachineName` giúp quan sát các request luân phiên giữa `api1` và `api2`.

API phải giữ thiết kế stateless (không lưu trạng thái phiên hay dữ liệu tạm trong RAM cục bộ của từng instance) vì hai request liên tiếp của cùng một client có thể đi tới hai instance khác nhau; dữ liệu dùng chung được lưu tập trung ở PostgreSQL hoặc hệ thống chia sẻ như Redis/Kafka.

## 2.3 File tĩnh và IIS

Nginx phục vụ trực tiếp trang tĩnh `public/index.html` tại `location /` mà không đi qua API; vì frontend và API cùng chung origin `http://localhost:8080`, trình duyệt không cần CORS.

IIS (Internet Information Services) là web server tích hợp sẵn trên Windows Server, quản lý bằng giao diện IIS Manager (Site, Binding, Application Pool). Khi hạ tầng dùng Windows Server, cần tích hợp Windows Authentication/Active Directory hoặc đội ngũ vận hành quen IIS thì chọn IIS thay cho Nginx; trên Linux/Docker thì chọn Nginx. ASP.NET Core chạy sau IIS thông qua **ASP.NET Core Module (ANCM)** trong gói Hosting Bundle (khai báo qua `web.config` khi `dotnet publish`), hỗ trợ chế độ `inprocess` (chạy trực tiếp trong tiến trình `w3wp.exe`) hoặc `outofprocess` (IIS làm reverse proxy chuyển tiếp tới Kestrel) với Application Pool đặt `No Managed Code`.
