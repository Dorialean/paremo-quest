# ParemoQuest — VK Mini App (frontend)

Фронтенд VK Mini App для проекта ParemoQuest. Работает с бэкендом `Quest.Api`.

## Технологии

- [VKUI](https://vkcom.github.io/VKUI/) (`^6`) + [VK Bridge](https://dev.vk.com/ru/bridge/overview) (`^2.13`)
- React 18 + TypeScript 5 (строгий режим)
- Vite 5 (сборка с `base: './'` для хостинга в VK)
- `qrcode.react` — рендер QR-кода брони

## Переменные окружения

Скопируйте `.env.example` в `.env` (или задайте через CI):

```
VITE_API_URL=https://quest-api.example.com
```

`VITE_API_URL` — публичный базовый URL бэкенда (без trailing slash). Значения имеют префикс `VITE_`, поэтому попадают в клиентский бандл. **Никаких секретов в env быть не должно** — только публичный URL.

## Запуск

```bash
npm install
npm run dev        # локальный dev-сервер (Vite)
npm run build      # tsc -b && vite build
npm run preview    # предпросмотр собранной версии
npm run typecheck  # только проверка типов
```

Mini App должен запускаться **внутри клиента ВКонтакте**, чтобы VK Bridge
вернул подписанные launch params (`VKWebAppGetLaunchParams`), которые бэкенд
проверяет через `VkAuthService`. Вне клиента VK приложение не сможет
авторизоваться (нет подписи). Для локальной разработки можно использовать
VK Tunnel или dev-провайдера VK Bridge.

## API-контракт (сопоставление с бэкендом)

Бэкенд использует ASP.NET Core по умолчанию: JSON в **camelCase**. Enum'ы
`ScanQrStatus` / `ProductAvailability` сериализуются **числами** (не
зарегистрирован `JsonStringEnumConverter`), поэтому фронтенд нормализует их в
строковые литералы (`src/api/normalize.ts`).

| Фронтенд | Эндпоинт | Назначение |
| --- | --- | --- |
| `auth.register` | `POST /api/auth/register` | `{ launchParams }` → JWT + игрок |
| `players.me` | `GET /api/players/me` | баланс, статус приза, история начислений |
| `activities.scan` | `POST /api/activities/scan` | `{ qrToken }` → `ScanQrResponse` |
| `products.getAll` | `GET /api/products` | каталог с `ProductAvailability` |
| `reservations.mine` | `GET /api/reservations/me` | активная бронь или **204** |
| `reservations.create` | `POST /api/reservations` | `{ productId }` → бронь |

Ошибки: `ApiExceptionHandler` возвращает `{ title, status, code, traceId }`.
Типы `code`: `insufficient_points`, `active_reservation_exists`,
`product_out_of_stock`, `prize_already_issued`, `qr_unavailable`,
`activity_already_completed`, `purchase_limit_reached`, `invalid_vk_signature`
и др. Клиент приводит их к `{ status, code, message }` (`src/api/client.ts`) и
отображает понятные сообщения (`src/shared/statusText.ts`).

## Ключевые потоки

- **Авторизация**: `AuthProvider` вызывает `VKWebAppInit` и
  `VKWebAppGetLaunchParams`, отправляет исходную строку `{ launchParams }`, JWT
  хранится в памяти (+ `sessionStorage` как удобство). `vkUserId` — только
  идентификатор, НЕ доказательство подписи. При `401` автоматически
  пере-выполняется регистрация.
- **Скан задания**: `?qr=` извлекается на старте в `sessionStorage`; после
  авторизации автоматически зовётся `POST /api/activities/scan`. При успехе
  токен удаляется; при сетевой ошибке — остаётся, показывается «Повторить».
- **Магазин**: `GET /api/products` + `GET /api/reservations/me` (отдельно,
  при входе в раздел). Кнопка брони доступна только при `Availability ===
  Available`.
- **Бронь**: после создания/перезагрузки показывается QR
  (`paremo-booking:<code>`, собранный клиентски как у
  `BookingQrPayloadBuilder`) и обратный отсчёт до `ExpiresAt`. Итоговое
  решение об истечении всегда принимает сервер.