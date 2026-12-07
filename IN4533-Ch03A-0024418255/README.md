# IN4533-Ch03A-0024418255 – EduHub.Api (Ch03A)

- Họ tên: Trần Minh Trung Kiên
- MSSV: 0024418255
- Học phần: Lập trình Back End (IN4533) – Chương 3 Phần A

## Công nghệ

.NET 10 · ASP.NET Core Controller-based Web API · EF Core 10 + Npgsql (PostgreSQL) · OpenAPI + Scalar.

## Cách chạy

```bash
docker compose up -d
dotnet run
```

API lắng nghe tại `http://localhost:5080`, tài liệu API tại `http://localhost:5080/scalar/v1`.
Có thể ghi đè chuỗi kết nối bằng biến môi trường `ConnectionStrings__Default`.
