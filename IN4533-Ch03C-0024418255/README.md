# IN4533-Ch03C-0024418255 – EduHub.Api (Ch03C)

- Họ tên: Trần Minh Trung Kiên
- MSSV: 0024418255
- Học phần: Lập trình Back End (IN4533) – Chương 3 Phần C

## Nội dung hoàn thiện

- **Logging**: Serilog Console + File JSON (`CompactJsonFormatter`), `CorrelationIdMiddleware` gắn `X-Correlation-Id` và `LogContext`, structured logging bằng message template tại `CourseService`, `MemberService`, `RegistrationService` (không log email/họ tên).
- **Testing**: Unit test (`CourseServiceTests`, `RegistrationServiceTests` với Moq + EF InMemory + `FakeClock`), Integration test (`CoursesApiTests`, `MembersApiTests`, `RegistrationsApiTests`, `HealthTests`), Logging test (`SerilogSetupTests`, `CorrelationIdTests`, `ServiceLoggingTests`) và Postman collection (`postman/eduhub.postman_collection.json`).
- **Health & Deploy**: `/health` kiểm tra kết nối DB (`AddDbContextCheck`), `Dockerfile` multi-stage chạy với `$APP_UID`, `docker-compose.yml` (`api` + `postgres`), và GitHub Actions CI (`.github/workflows/ci.yml`).

## Kiểm thử & chạy Docker

```bash
dotnet test
cp .env.example .env
docker compose up -d --build --wait
```

API lắng nghe tại `http://localhost:5082`, health check tại `http://localhost:5082/health`.
