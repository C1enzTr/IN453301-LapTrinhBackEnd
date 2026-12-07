# Phần 1.1 — Redis bằng Docker và redis-cli

## Dựng Redis

Sử dụng `docker compose up -d` với dịch vụ `redis` (image `redis:7`, cổng `6379`) và `postgres` (image `postgres:18`, cổng `5432`).

```bash
cp .env.example .env
docker compose up -d
docker compose exec redis redis-cli
```

## Lệnh đã chạy và kết quả

| Lệnh | Kết quả | Ý nghĩa |
|---|---|---|
| `PING` | `PONG` | Kiểm tra Redis đang hoạt động |
| `SET course:1 "Lap trinh Back End"` | `OK` | Lưu chuỗi vào key `course:1` |
| `GET course:1` | `"Lap trinh Back End"` | Đọc giá trị của key `course:1` |
| `EXPIRE course:1 60` | `(integer) 1` | Đặt thời gian sống (TTL) 60 giây cho `course:1` |
| `TTL course:1` | `(integer) 58` -> `(integer) 51` | Thời gian sống còn lại giảm dần theo giây |
| `SET otp:42 "123456" EX 5` | `OK` | Ghi key kèm TTL 5 giây |
| `GET otp:42` (sau 5 giây) | `(nil)` | Key đã hết hạn và tự xoá |
| `INCR views:course:1` (2 lần) | `(integer) 1`, `(integer) 2` | Tăng bộ đếm nguyên tử lên 1 rồi 2 |
| `DEL course:1` | `(integer) 1` | Xoá key `course:1` |
| `GET course:1` | `(nil)` | Key không còn tồn tại |
| `TTL course:1` | `(integer) -2` | `-2` nghĩa là key không tồn tại |

## Key của API trong Redis

Khi gọi `GET /api/v1/courses` lần đầu (`X-Cache: MISS`), `IDistributedCache` lưu danh sách khoá học vào Redis dưới key `eduhub:courses:list` (dạng hash gồm trường `data` và `absexp`) với TTL 60 giây:

- `SCAN 0 MATCH eduhub:*` trả về key `"eduhub:courses:list"`.
- `TTL eduhub:courses:list` trả về số giây còn lại (tối đa 60).
- Sau khi `POST /api/v1/courses/{courseId}/registrations` hoặc `PATCH /api/v1/registrations/{id}` thành công, `CourseService.InvalidateAsync` xoá key nên `EXISTS eduhub:courses:list` trả về `(integer) 0`.
