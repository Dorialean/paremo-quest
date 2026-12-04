import { Html5Qrcode } from 'html5-qrcode';

/**
 * Сканер QR для обычного мобильного браузера (Safari/Chrome), где VK Bridge
 * (`VKWebAppOpenCodeReader`) недоступен.
 *
 * Открывает полноэкранный оверлей с камерой (facingMode: "environment") через
 * html5-qrcode. Если getUserMedia заблокирован или камера недоступна —
 * предлагает выбрать фото из галереи (fallback через scanFile).
 *
 * Возвращает считанный текст или null, если пользователь отменил.
 */

let activeScanner: Html5Qrcode | null = null;

export async function scanQrInBrowser(): Promise<string | null> {
    return new Promise<string | null>((resolve) => {
        const overlay = document.createElement('div');
        overlay.className = 'pq-qr-overlay';
        overlay.setAttribute('role', 'dialog');
        overlay.setAttribute('aria-modal', 'true');
        overlay.setAttribute('aria-label', 'Сканирование QR-кода');

        const panel = document.createElement('div');
        panel.className = 'pq-qr-overlay__panel';

        const title = document.createElement('div');
        title.className = 'pq-qr-overlay__title';
        title.textContent = 'Наведите камеру на QR-код';

        const readerId = `pq-qr-reader-${Date.now()}`;
        const reader = document.createElement('div');
        reader.id = readerId;
        reader.className = 'pq-qr-overlay__reader';

        const hint = document.createElement('div');
        hint.className = 'pq-qr-overlay__hint';
        hint.textContent = 'Если камера недоступна — выберите фото с QR-кодом.';

        const fileLabel = document.createElement('label');
        fileLabel.className = 'pq-qr-overlay__file';
        fileLabel.textContent = 'Выбрать фото';
        const fileInput = document.createElement('input');
        fileInput.type = 'file';
        fileInput.accept = 'image/*';
        fileInput.setAttribute('capture', 'environment');
        fileInput.style.display = 'none';
        fileLabel.appendChild(fileInput);

        const cancel = document.createElement('button');
        cancel.type = 'button';
        cancel.className = 'pq-qr-overlay__cancel';
        cancel.textContent = 'Отмена';

        panel.append(title, reader, hint, fileLabel, cancel);
        overlay.append(panel);
        document.body.appendChild(overlay);

        let settled = false;
        let fileScanInProgress = false;

        const finish = async (value: string | null) => {
            if (settled) {
                return;
            }
            settled = true;
            fileScanInProgress = true; // блокируем запуск камеры после выбора файла

            try {
                if (activeScanner) {
                    try {
                        await activeScanner.stop();
                    } catch {
                        // камера могла ещё не запуститься
                    }
                    try {
                        activeScanner.clear();
                    } catch {
                        // игнорируем
                    }
                    activeScanner = null;
                }
            } finally {
                overlay.remove();
                resolve(value);
            }
        };

        cancel.addEventListener('click', () => void finish(null));

        fileInput.addEventListener('change', async () => {
            const file = fileInput.files?.[0];
            if (!file) {
                return;
            }
            fileScanInProgress = true;
            if (activeScanner) {
                try {
                    await activeScanner.stop();
                } catch {
                    // игнорируем
                }
            }
            try {
                const scanner = new Html5Qrcode(readerId, { verbose: false });
                activeScanner = scanner;
                const text = await scanner.scanFile(file, false);
                await finish(text?.trim() ? text.trim() : null);
            } catch {
                hint.textContent = 'Не удалось распознать QR на фото. Попробуйте ещё раз или отмените.';
                fileScanInProgress = false;
            }
        });

        const startCamera = async () => {
            try {
                const scanner = new Html5Qrcode(readerId, { verbose: false });
                activeScanner = scanner;
                await scanner.start(
                    { facingMode: 'environment' },
                    { fps: 10, qrbox: { width: 260, height: 260 } },
                    (decodedText: string) => {
                        if (!settled) {
                            void finish(decodedText.trim());
                        }
                    },
                    () => {
                        // Покадровые ошибки декодирования не критичны — игнорируем.
                    },
                );
            } catch {
                if (fileScanInProgress || settled) {
                    return;
                }
                hint.textContent =
                    'Камера недоступна или доступ запрещён. Выберите фото с QR-кодом или отмените.';
            }
        };

        void startCamera();
    });
}
