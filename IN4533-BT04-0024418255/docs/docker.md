# Phần 1 — Docker

## Các lệnh vận hành chính

| Mục đích | Lệnh |
|---|---|
| Tạo file cấu hình bí mật | `cp .env.example .env` (đặt `DB_PASSWORD`) |
| Build image API | `docker build -t eduhub-bt04-api:1.0 .` |
| Dựng toàn bộ hệ thống | `docker compose up -d --build` |
| Kiểm tra trạng thái container | `docker compose ps` |
| Xem log API / Worker | `docker compose logs -f api1` · `docker compose logs -f worker` |
| Kết nối PostgreSQL | `docker compose exec postgres psql -U eduhub eduhub` |
| Dừng hệ thống (giữ volume) | `docker compose down` |
| Dừng và xoá volume dữ liệu | `docker compose down -v` |

## Dockerfile multi-stage

- Giai đoạn `build` dùng `mcr.microsoft.com/dotnet/sdk:10.0` để `restore` và `publish`; giai đoạn `final` dùng `mcr.microsoft.com/dotnet/aspnet:10.0` (cho API) hoặc `mcr.microsoft.com/dotnet/runtime:10.0` (cho Worker) giúp image gọn nhẹ và không chứa SDK hay mã nguồn.
- `COPY *.csproj` và `dotnet restore` được thực hiện trước `COPY` toàn bộ source code để tận dụng Docker layer cache khi chỉ sửa code.
- Chạy bằng user không phải root (`USER $APP_UID`), không nhúng connection string hay mật khẩu vào image.
- `.dockerignore` loại bỏ `bin/`, `obj/`, `.git/`, `.env` khỏi build context.

## Compose và dữ liệu bền vững

- Các service `api1`, `api2`, `worker` kết nối PostgreSQL qua `Host=postgres` (tên service trong mạng Docker) và đợi `postgres` đạt trạng thái `healthy` (`pg_isready`) cùng `kafka-init` hoàn tất tạo topic.
- Thư mục `./sql` được mount vào `/docker-entrypoint-initdb.d:ro` để chạy `01-schema.sql`, `02-seed.sql`, `03-email-log.sql` tự động khi volume `pgdata` khởi tạo lần đầu.
- Dữ liệu được lưu ở named volume `pgdata` (`/var/lib/postgresql`), nên khi chạy `docker compose down` rồi `docker compose up -d`, dữ liệu đăng ký trước đó vẫn còn nguyên vẹn (chỉ `down -v` mới xoá volume).
