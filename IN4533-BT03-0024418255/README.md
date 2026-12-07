# IN4533-BT03-0024418255 – EduHub mini (Redis Cache + Security + Testing)

- Họ tên: Trần Minh Trung Kiên
- MSSV: 0024418255
- Học phần: Lập trình Back End (IN4533) – Bài tập 03

## Cấu trúc thư mục

- `sql/`: `01-schema.sql`, `02-seed.sql` (CSDL `eduhub_bt03`)
- `src/EduHub.MiniApi/`: Minimal API (.NET 10, Npgsql, Redis `IDistributedCache`, CORS, Rate Limiting, HTTPS/HSTS)
- `tests/EduHub.MiniApi.Tests/`: xUnit + Moq + `WebApplicationFactory` (unit test & integration test không cần PostgreSQL/Redis thật)
- `docs/`: `redis.md`, `security.md`
- `docker-compose.yml`, `.env.example`: PostgreSQL 18 + Redis 7

## Cách chạy

```bash
cp .env.example .env
# Chỉnh POSTGRES_PASSWORD trong .env
docker compose up -d

cd src/EduHub.MiniApi
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=eduhub_bt03;Username=postgres;Password=<mat-khau>"
dotnet run
```

API lắng nghe tại `http://localhost:5003`.

## Kiểm thử

```bash
dotnet test
```
