# PAREMO QUEST — план серверной части и API

Выставка Comic Con Игромир 2026, 3–6 декабря, Москва. Версия 3.0.
Ключевая механика: посетитель САМ сканирует QR сотрудника; сервер автоматически начисляет баллы.

Стек (зафиксирован): .NET 10, EF Core + Npgsql (PostgreSQL), QRCoder, проверка подписи параметров запуска ВК.

---

## Текущее состояние заготовки
- В решение `Quest.slnx` включён только `Quest.Api`. Проекты `Quest.Dal`, `Quest.Domain`, `Quest.Common` существуют, но не подключены/пустые.
- `QuestContext` содержит `Users`, `Roles`, `UsersToRoles`. Есть сущности `User`, `Role`, `UserToRole`, `Balance`, `Product`.
- Нет пакетов EF/Npgsql, нет миграций, нет сервисов, контроллеров, DI и авторизации.

---

## Инфраструктура (на уровень выше, чем `Quest`)
- В корне workspace добавить `docker-compose.yml` со сборкой (на данный момент):
  - `db` — PostgreSQL;
  - `api` — сервис `Quest.Api` (собирается из `Quest` via Dockerfile).
- Общая сеть и спецификация сервисов (порты, volumes для `db`, переменные окружения для строки подключения и секретов ВК).

## Фаза A — фундамент проекта
1. Добавить все четыре проекта в `Quest.slnx`.
2. Настроить ссылки проектов: Api → Domain, Dal, Common; Domain → Dal, Common; Dal → Common.
3. Добавить пакеты:
   - `Npgsql.EntityFrameworkCore.PostgreSQL` + `Microsoft.EntityFrameworkCore.Design` → Dal
   - QRCoder в Core НЕ нужен — рендер QR-изображений выполняет view из полученных от API URL/токенов. Core оперирует токенами и ссылками, а не медиа-контентом.
   - Проверка подписи ВК — реализовать в Domain/Common (официальной библиотеки не требуется; HMAC параметров запуска).
4. Зарегистрировать `QuestContext` с PostgreSQL в `Program.cs`; строку подключения вынести в `appsettings*.json` / user-secrets.

## Фаза B — Домен и модель данных
Сущности (новые файлы в `Quest.Dal/Contexts/Entities/`; именование во множественном числе в рамках API):
- Расширить `Users`: `VkId` (уникальный), `RegisteredAt`, `Balance`, `PrizeIssued`.
- `Zones`: Id, Name, Order.
- `Activities`: собственный `Id` (не ZoneId), ZoneId, ActivityTypeId, Name, Points, Enabled.
- `ActivityTypes`: отдельная справочная таблица — Id, Name, MaxTotalPoints (заранее известные виды: Single (одноразовое), Hvatayka (хватайка), Purchase (покупки, лимит 8), Photo). Связь 1-ко-многим: множество активностей привязаны к одному ActivityType.
- `QrCodes`: ActivityId, Token (уникальный непрозрачный), ExpiresAt, RotationDate, Enabled.
- `Accruals`: UserId, ActivityId, QrCodeId, Points, CreatedAt, уникальные ключи.
- `Products`: собственный `Id`, Name, PhotoUrl, ProductTypeId, Sku.
- `ProductTypes`: отдельная справочная таблица — Id, Name (Малый/Средний/Большой/Суперприз) + RequiredLevel (порог баллов). Связь 1-ко-многим: множество товаров привязаны к одному ProductType.
- `DailyStocks`: ProductId, Date (день по Москве), Quota, Reserved, Issued.
- `Reservations`: UserId, DailyStockId, BookingCode (уникальный), ExpiresAt, Status.
- `Issuances`: ReservationId, UserId, ProductId, ConfirmedBy (сотрудник), IssuedAt.
- `AuditLogs`: ActorUserId, Action, EntityType, EntityId, OldValue, NewValue, Reason.
- `Balance` — либо скаляр на `User`, либо отдельная журнальная сущность (решение: скаляр на User + `Accrual` как история).

Конфигурации EF, индексы и уникальные ограничения:
- `Accrual`: уникальный `(UserId, ActivityId)` для одноразового зачёта; хватайка — единая группа исходов; покупки — до предела `MaxTotalPoints`.
- `QrCode.Token` уникальный; `User.VkId` уникальный; `Reservation.BookingCode` уникальный.
- Атомарное бронирование остатка через `FOR UPDATE` / условный UPDATE по `DailyStock` (без отрицательных свободных остатков).

Миграции: начальная схема, затем применение в CI/Docker при старте.

## Архитектура слоёв (правила)
- `Quest.Dal` — только сущности БД (`Entity`).
- `Quest.Domain` — сервисы. Могут оперировать сущностями DAL, но НЕ возвращать их наружу. Единственное исключение — метод `GetQueryable()`, возвращающий `IQueryable<Entity>`. Взаимодействие между сервисами — только через `EntityDto` (например, сущность `User` ↔ DTO `UserDto`). DTO размещаются в `Quest.Domain/Dtos`.
- `Quest.Api` — оперирует исключительно контрактами `Request`/`Response` (`record`), а также `Dto` во внутренней логике. Мапперы — в `Quest.Api/Mappers`. Валидация запросов по бизнес-логике — через `FluentValidation`, валидаторы — в `Quest.Api/Validators`.
- Поток: Api (Request) → валидатор → сервис Domain (оперирует Entity, возвращает Dto) → маппер → Api (Response).

## Фаза C — Сервисы (`Quest.Domain/Services`)
- `VkAuthService` — проверка подписанных параметров запуска (app_id, sign, vk_user_id, query), никогда не доверять сырому `vk_user_id`.
- `QrService` — генерация непрозрачных подписанных токенов/URL заданий и расшифровка токена → активность; включение/выключение и срок действия. Возвращает view готовые URL и коды (зашитые значения) для последующего рендера QR во view-приложениях; сам PNG не генерирует.
- `UserService` — получить-или-создать по проверенному VkId (одна карта независимо от повторных входов).
- `AccrualService` — ядро: одна транзакция,
  - «одно задание = один зачёт на пользователя»,
  - хватайка: одна попытка, исходы взаимоисключающие,
  - покупки: совокупный предел до +8 (сначала +4 → потом +4),
  - защита от параллелизма: уникальное ограничение + транзакция.
- `ProductService` — каталог по требуемому уровню баллов.
- `StockService` — квоты по дням Москвы, суточный переход в 00:00 МСК, без отрицательных остатков.
- `ReservationService` — создать бронь на 15 минут атомарно (безопасно даже для последней единицы), QR-код брони, истечение возвращает единицу в остаток дня.
- `IssuanceService` — сотрудник сканирует код брони, подтверждает после физической передачи, блокирует повтор, блокирует выдачу после факта.
- `AuditService` — фиксирует все корректировки администратора.
- `ReportService` — регистрации, начисления по зонам/QR, брони, выдачи, остатки; экспорт CSV/XLSX.

> API реализует только Core (домен и бизнес-логику), не view. Бот сообщества ВК в API не входит.

## Фаза D — API (`Quest.Api/Controllers`, `Models/Requests`, `Models/Responses`, `Mappers`, `Validators` + `ApiEndpoints.cs`)
- Контракты `Request`/`Response` — `record` в `Quest.Api/Models/{Requests,Responses}`; мапперы — `Quest.Api/Mappers`; валидаторы (FluentValidation) — `Quest.Api/Validators`.
- Маршруты во множественном числе; для идентификации текущего пользователя используется `/me`.
- `/api/auth` — обмен параметров запуска → проверенный токен игрока.
- Игрок:
  - `GET /api/players/me` — баланс, статусы заданий, история.
  - `POST /api/activities/scan { qrToken }` — автоматическое начисление, возвращает «+N, баланс».
  - `GET /api/products` — доступные призы.
  - `POST /api/reservations { productId }` — создать бронь → QR брони для текущего пользователя (`/api/reservations/me`).
- Выдача (роль «Сотрудник выдачи», сканер сотрудника):
  - `POST /api/issuances/scan { bookingCode }`, `POST /api/issuances/confirm`, `POST /api/issuances/cancel { reason }`.
- Администратор (роль «Администратор»):
  - CRUD активностей/зон/QR, товаров, дневных квот; корректировки с причиной → AuditLog; назначение ролей; экспорт отчётов.

## Фаза E — Отдача URL/токенов для QR
- API отдаёт view готовые URL и коды (зашитые значения) для всех активностей, регистрации и QR брони.
- Рендер самих QR-изображений выполняет view-приложение (штатный QRCoder/библиотека на стороне view) из полученных URL; в Core медиа-контент не генерируется.

## Фаза TESTS — Автотесты (`Quest.Tests`, xUnit + TestContainers)
- Проект `Quest.Tests` (новый), пакеты: `xunit`, `Testcontainers.PostgreSql` (интеграционные), `FluentAssertions`.
- Юнит-тесты: `Quest.Tests/Units`, классы по названию сервиса (например `UserServiceTests`), методы в формате `MethodName_Should_ResultExplanation_When_CaseExplanation`.
- Интеграционные тесты: `Quest.Tests/Integrations`, классы по названию контроллера (например `UserControllerTests`), методы в том же формате.
- В каждом автотесте обязательные комментарии-разделители: `//Arrange`, `//Act`, `//Assert`.
- Интеграционные тесты прогоняются против реальной PostgreSQL (TestContainers) и покрывают сценарии раздела 12 ТЗ.

## Фаза F — Проверки (раздел 12 ТЗ)
1. Новый VK ID → одна карта; повторный вход без дубля.
2. Скан QR «Фотокуб, сторона 1» → +2.
3. Повторный скан того же QR → без изменений.
4. QR «Фотокуб, сторона 2» → отдельные +2 один раз.
5. Подписка MAX → +3 один раз.
6. Хватайка «0» → позже «Успех +10» даёт 0.
7. «1 игрушка» +4; позже «2+» только +4 до лимита 8.
8. Две одновременные заявки на последнюю бутылку → ровно одна бронь.
9. Бронь без выдачи истекает через 15 минут; товар возвращается в остаток дня.
10. После выдачи повторный скан и новая заявка блокируются.
11. Новый день — новая дневная квота; ранее получивший приз всё равно заблокирован.
12. Отчёт по QR и зонам совпадает с журналом баллов и фактом выдачи.
13. QR открывается штатной камерой iOS/Android; выбранное задание не теряется при входе в ВК.

---

## Дорожная карта за пределами API (ведётся отдельно)
- Меню бота ВК, подключённое к Mini App.
- VK Mini App (React + TS + VKUI/VK Bridge): личный кабинет, задания, баланс, магазин, результат скана, QR брони.
- Экран сканера выдачи для сотрудников.
- Панель администратора (web): настройка, квоты, корректировки, отчёты.
- QR-файлы для печати табличек.