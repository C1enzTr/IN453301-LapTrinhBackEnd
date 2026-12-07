# IN4533-BT04-0024418255 – EduHub mini (Docker + Nginx + Kafka)

- Họ tên: Trần Minh Trung Kiên
- MSSV: 0024418255
- Học phần: Lập trình Back End (IN4533) – Bài tập 04

## Kiến trúc hệ thống

- `nginx` (`:8080`): phục vụ trang tĩnh `public/index.html` ở `/` và reverse proxy + load balancing (round robin) cho `/api/` tới `api1` và `api2`.
- `api1`, `api2`: Minimal API (.NET 10, Npgsql, Confluent.Kafka producer), thêm header `X-Instance`, xử lý `UseForwardedHeaders`, phát sự kiện `registration-created` sau khi tạo đăng ký.
- `postgres`: PostgreSQL 18 khởi tạo từ `sql/01-schema.sql`, `02-seed.sql`, `03-email-log.sql`, lưu dữ liệu bền vững trong volume `pgdata`.
- `kafka` + `kafka-init`: Kafka KRaft single-node, tự động tạo topic `registration-created` (3 partitions).
- `worker`: `EduHub.EmailWorker` tiêu thụ sự kiện `registration-created` (consumer group `email-service`), xử lý idempotent bằng bảng `email_log` và commit offset thủ công sau khi xử lý.

## Cách chạy

```bash
cp .env.example .env
# Đặt DB_PASSWORD trong .env
docker compose up -d --build
docker compose ps
```

Kiểm tra nhanh qua `http://localhost:8080` hoặc chạy `scripts/smoke.sh`.
