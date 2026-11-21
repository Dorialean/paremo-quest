# Paremo Quest

Backend-сервер квеста на ASP.NET Core (.NET 10).

## Структура решения

- `Quest.Api` — ASP.NET Core Web API, REST-эндпоинты
- `Quest.Domain` — бизнес-логика и сервисы
- `Quest.Dal` — доступ к данным, EF Core, сущности и миграции
- `Quest.Contracts` — DTO (запросы/ответы)
- `Quest.Common` — общие утилиты
- `Quest.Tests` — модульные и интеграционные тесты

## Запуск

```
docker compose up
```

или локально через `dotnet run` в проекте `Quest.Api`.