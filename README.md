# Paremo Quest

Backend-сервер квеста на ASP.NET Core (.NET 10) с VK-ботом для сотрудников и frontend-приложением для игроков.

## Структура решения

- `Quest.Api` — ASP.NET Core Web API, REST-эндпоинты для игроков + вебхук от VK-бота
- `Quest.VkBot` — VK-бот: диалоговый конечный автомат, клавиатуры, QR-изображения, клиент VK API, inbox-воркер
- `Quest.Domain` — бизнес-логика и сервисы
- `Quest.Dal` — доступ к данным, EF Core, сущности и миграции
- `Quest.Contracts` — DTO (запросы/ответы)
- `Quest.Common` — общие утилиты и конфигурация
- `Quest.Tests` — модульные и интеграционные тесты
- `frontend/` — Vite + React + TypeScript SPA для игроков (VK Mini App)

## Авторизация

- Игроки авторизуются через JWT (`token_type=player`); вход через подпись launch-параметров VK (`VkAuthService.VerifyLaunchParams`).
- Сотрудники (staff/admin) работают через VK-бот: PIN-проверка и роли (ZoneStaff / IssuanceStaff / Administrator). Роли задаются константами `RoleIds`/`RoleNames`.

## Конфигурация

Ключевые секции в `appsettings.json` / user-secrets:

- `Vk` — приложение VK (AppId, Secret, AllowUnsignedLaunchParams и др.). Разрешение неподписанного входа допустимо только в Development.
- `Jwt` — Issuer, Audience, SigningKey для токенов игроков.
- `VkBot` — параметры бота (ConfirmationKey, Secret, GroupId, AccessToken).
- Строка подключения `Quest` — PostgreSQL для приложения.

## Запуск

```
docker compose up
```

или локально через `dotnet run` в проекте `Quest.Api`. При старте автоматически применяются EF Core-миграции.

### Тесты

Для интеграционных/конкурентных тестов задайте подключение к Postgres через `TESTS_CONNECTION` (или `Quest/Quest.Tests/test.runsettings`):

```
set TESTS_CONNECTION=Host=localhost;Database=paremo_quest_tests;Username=postgres;Password=postgres
dotnet test Quest/Quest.slnx
```

Если Postgres недоступен, интеграционные (SkippableFact) тесты пропускаются, модульные продолжают выполняться.