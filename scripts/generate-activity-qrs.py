#!/usr/bin/env python3
# =============================================================================
# Генерация 8 печатных QR-кодов для активностей квеста PAREMO.
#
# Контент QR совпадает с тем, что строит приложение:
#   {MINI_APP_URL}?qr={token}
# (см. QrImageService.BuildMiniAppQrLink и seed-миграцию SeedParemoQuestData).
#
# На каждом PNG печатается крупная подпись с названием задания и номером зоны,
# чтобы при печати было видно, к какой активности относится код.
#
# Запуск:
#   pip install "qrcode[pil]"
#   python scripts/generate-activity-qrs.py
#   python scripts/generate-activity-qrs.py --url https://quest.paremo.ru --out ./qrs
# =============================================================================
import argparse
import os

import qrcode
from PIL import Image, ImageDraw, ImageFont
from qrcode.constants import ERROR_CORRECT_M

# Данные из seed-миграции 20261202082903_SeedParemoQuestData:
# Id активности -> (номер зоны, название, token QR-кода).
ACTIVITIES = [
    (1, 1, "Фото в кубе — Сторона 1", "33bff03a6257461db9c28301e6896d38"),
    (2, 2, "Фото в кубе — Сторона 2", "16daab952c9c49c1abf7031f18286a73"),
    (3, 3, "Подписка в MAX", "6fcd81d60ef349f697180dea4a322ddb"),
    (4, 4, "Фото в соцсетях", "ddf3dcef03b4432cafb60e240a4c1aa4"),
    (5, 5, "Хватайка", "1f536afa99b2418d99c3b6b29465ae7c"),
    (6, 6, "Лайк Фесту", "8755d29263ff4cfc9726bfd356e6e413"),
    (7, 7, "Лаунж", "b5dd0b996b4047b3850ca9e522d094e4"),
    (8, 8, "Игрушка", "576ade16eb974a54abea9d66ab77c8f9"),
]

# Каталоги с системными шрифтами (Windows/Linux), чтобы кириллица печаталась.
FONT_CANDIDATES = [
    "C:/Windows/Fonts/arialbd.ttf",
    "C:/Windows/Fonts/arial.ttf",
    "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
    "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
]


def load_font(size: int):
    for path in FONT_CANDIDATES:
        if os.path.exists(path):
            try:
                return ImageFont.truetype(path, size)
            except OSError:
                continue
    return ImageFont.load_default()


def build_link(app_id: int, token: str) -> str:
    # QR ведёт на Mini App ВНУТРИ ВК: vk.ru/app<ID>?qr=<token> (актуальный домен).
    # Иначе (голый домен) VK не добавит launch params, и вход/начисление не сработают.
    # Токен в query (?qr=), а не в hash (#qr=): если VK откроет приложение как
    # внешнюю ссылку (m.vk.ru/https://domain, напр. скан «камерой историй»),
    # query-параметры сохраняются, а hash при таком редиректе теряется.
    return f"https://vk.ru/app{app_id}?qr={token}"


def make_qr(content: str):
    qr = qrcode.QRCode(
        version=None,
        error_correction=ERROR_CORRECT_M,
        box_size=16,
        border=4,
    )
    qr.add_data(content)
    qr.make(fit=True)
    return qr.make_image(fill_color="black", back_color="white").convert("RGB")


def render_card(activity_id: int, zone_no: int, name: str, link: str) -> Image.Image:
    qr_img = make_qr(link)
    qr_w, qr_h = qr_img.size

    pad = 40
    title_font = load_font(52)
    subtitle_font = load_font(36)
    caption_h = 220  # место под подписи снизу

    canvas = Image.new("RGB", (qr_w + pad * 2, qr_h + pad + caption_h), "white")
    canvas.paste(qr_img, (pad, pad))

    draw = ImageDraw.Draw(canvas)

    # Заголовок: номер задания и название по центру.
    title = f"№{activity_id} · Зона {zone_no}"
    subtitle = name
    meta = f"Баллы: 1"

    y = qr_h + pad + 6
    for text, font in ((title, title_font), (subtitle, subtitle_font), (meta, subtitle_font)):
        bbox = draw.textbbox((0, 0), text, font=font)
        tw = bbox[2] - bbox[0]
        x = (canvas.width - tw) // 2
        draw.text((x, y), text, fill="black", font=font)
        y += (bbox[3] - bbox[1]) + 18

    return canvas


def main() -> None:
    parser = argparse.ArgumentParser(description="Генерация печатных QR-кодов активностей PAREMO")
    parser.add_argument("--app-id", type=int, default=54935733,
                        help="ID приложения VK (для ссылки https://vk.ru/app{ID}?qr=...)")
    parser.add_argument("--out", default="qrs", help="Каталог для PNG (по умолчанию ./qrs)")
    args = parser.parse_args()

    os.makedirs(args.out, exist_ok=True)

    manifest_lines = ["# QR-коды активностей PAREMO", f"# VK app_id: {args.app_id}", ""]
    for activity_id, zone_no, name, token in ACTIVITIES:
        link = build_link(args.app_id, token)
        card = render_card(activity_id, zone_no, name, link)
        path = os.path.join(args.out, f"qr_{activity_id:02d}.png")
        card.save(path)
        manifest_lines.append(f"{activity_id:02d}\tЗона {zone_no}\t{name}\t{link}")
        print(f"[OK] {path} -> {name} | {link}")

    manifest_path = os.path.join(args.out, "README.txt")
    with open(manifest_path, "w", encoding="utf-8") as fh:
        fh.write("\n".join(manifest_lines) + "\n")
    print(f"[OK] manifest: {manifest_path}")


if __name__ == "__main__":
    main()
