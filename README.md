# Đề tài 16 - Hệ thống chat hỗ trợ trực tuyến

Hệ thống chat hỗ trợ trực tuyến sử dụng .NET 8, ASP.NET Core Web API, SignalR, RabbitMQ và Worker Service.

## Kiến trúc

- `SupportChat.Domain`: Entities, Enums, DTOs, event contracts và Entity Framework DbContext.
- `SupportChat.API`: Web API, SignalR Hub và RabbitMQ producer.
- `SupportChat.HistoryWorker`: Worker Service, RabbitMQ consumer và lưu lịch sử tin nhắn vào PostgreSQL.

## Hạ tầng

Dự án sử dụng Docker Compose để chạy PostgreSQL và RabbitMQ Management:

```powershell
docker compose up -d
```

Sau khi khởi động:

- PostgreSQL: `localhost:5432`
- RabbitMQ AMQP: `localhost:5672`
- RabbitMQ Management: `http://localhost:15672`

## Chạy ứng dụng

```powershell
dotnet build
dotnet run --project SupportChat.API
dotnet run --project SupportChat.HistoryWorker
```
