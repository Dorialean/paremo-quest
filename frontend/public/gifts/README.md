# Галереи подарков

Сюда кладутся фотографии вариантов дизайна для карточек магазина.

## Структура

```
public/gifts/
  badges/        # Значок      (PIN-01)  — 1.jpg … 6.jpg
  keychains/     # Брелок      (KEY-01)  — photo_*.jpg (9 файлов)
  bracelets/     # Браслет     (BRC-01)  — 1.jpg … 4.jpg
  cardholders/   # Картхолдер  (CRD-01)  — photo_*.jpg (7 файлов)
  bottles/       # Бутылка     (BTL-01)  — photo_*.jpg (5 файлов)
  popsockets/    # Попсокет    (PPS-01)  — photo_*.jpg (9 файлов)
```

Список файлов каждого товара задаётся массивом `Images` в
`Quest/Quest.Dal/Contexts/Quest/Configurations/ProductConfiguration.cs`.
Если имена файлов произвольные (`photo_*.jpg`), перечислите их явно через
хелпер `Gallery("папка", "файл1.jpg", ...)`; для схемы `1.jpg … N.jpg`
по-прежнему работает `BuildGallery("папка", N)`.

## Как добавить/заменить фото

1. Положите файлы в нужную папку. Для произвольных имён перечислите их в
   `Gallery(...)`, для имён `1.jpg`, `2.jpg`, … достаточно `BuildGallery(...)`.
   (`.png`, `.webp` тоже подходят — тогда поправьте пути в seed-конфигурации.)
2. Порядок отображения = порядок в массиве `Images` товара.
3. Размер: квадратные 512×512 или 800×800, чтобы в ленте 72×72 выглядели чётко.
   Формат JPEG/WebP, вес до ~300 КБ на файл.

## Что происходит, если файла нет

Фронтенд ловит `onError` миниатюры и показывает фирменную иконку-заглушку —
сломанных рамок и «битых» картинок в интерфейсе не будет. Поэтому список
можно заполнять постепенно.

## Новый товар с галереей

Добавьте товар в `Quest/Quest.Dal/Contexts/Quest/Configurations/ProductConfiguration.cs`
со своим `Images = BuildGallery("badges", 6)` (или явным массивом путей) и
создайте EF-миграцию:

```bash
cd Quest
dotnet ef migrations add AddProductImages<Название> --project Quest.Dal --startup-project Quest.Api
```
