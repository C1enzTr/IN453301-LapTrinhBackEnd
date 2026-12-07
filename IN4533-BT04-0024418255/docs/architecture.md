# Phần 4 — Kiến trúc

## Sơ đồ phân lớp 3 lớp / Clean Architecture

```text
Presentation (src/Program.cs)
  └─ Minimal API endpoints (/api/v1/...), kiểm tra đầu vào, Problem Details
        │
        ▼
Business (Registration rules & use cases)
  └─ Kiểm tra chỗ trống (COUNT < capacity), trạng thái hợp lệ (cancelled không đổi)
        │
        ▼
Data / Infrastructure
  ├─ NpgsqlDataSource (truy vấn SQL có tham số @courseId, @memberId)
  └─ KafkaRegistrationEventPublisher (IRegistrationEventPublisher -> Kafka)
```

Theo Clean Architecture, `IRegistrationEventPublisher` đóng vai trò abstraction ở lớp ứng dụng, còn `KafkaRegistrationEventPublisher` nằm ở lớp Infrastructure thực thi việc gửi sự kiện sang Kafka.

## Command và Query (CQRS)

- **Query**: `GetCourseRegistrationsQuery` (`GET /api/v1/courses/{courseId}/registrations`), `WhoAmIQuery` (`GET /api/v1/whoami`) — chỉ đọc dữ liệu, không thay đổi trạng thái hệ thống.
- **Command**: `RegisterForCourseCommand` (`POST /api/v1/courses/{courseId}/registrations`), `ConfirmRegistrationCommand` / `CancelRegistrationCommand` (`PATCH /api/v1/registrations/{id}`) — thay đổi trạng thái dữ liệu và phát sự kiện khi đăng ký mới.

## Aggregate

- **Aggregate Root**: `Course` (nắm giữ danh sách `Registration` con và các invariant: tổng phiếu chưa huỷ không vượt quá `Capacity`, mỗi `MemberId` tối đa một phiếu trong khoá).
- **Entity con**: `Registration` (trạng thái `pending` / `confirmed` / `cancelled`; đã `cancelled` thì không chuyển tiếp được).
- **Aggregate khác**: `Member` (chỉ được tham chiếu qua `MemberId`, không nhúng trực tiếp đối tượng `Member` vào `Course`).
