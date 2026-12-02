import { useCallback, useState } from 'react';
import type { MouseEvent } from 'react';
import { Icon24GiftOutline } from '@vkontakte/icons';
import { showImages } from '../../vk/bridge';

interface ProductGalleryProps {
    /** Относительные или абсолютные пути к фото. */
    images: string[];
    /** Название товара — для alt и подписи. */
    name: string;
}

/** Превращает /gifts/... в абсолютный URL для нативного просмотрщика VK. */
function toAbsolute(url: string): string {
    if (/^https?:\/\//i.test(url)) {
        return url;
    }
    if (typeof window === 'undefined') {
        return url;
    }
    return `${window.location.origin}${url.startsWith('/') ? url : `/${url}`}`;
}

/**
 * Горизонтальная лента миниатюр в карточке товара.
 * Тап по миниатюре открывает нативный просмотрщик ВКонтакте (свайпы + зум).
 */
export function ProductGallery({ images, name }: ProductGalleryProps) {
    // Какие индексы уже не загрузились — для них рисуем заглушку вместо картинки.
    const [failed, setFailed] = useState<Set<number>>(() => new Set());

    const handleError = useCallback((index: number) => {
        setFailed((prev) => {
            if (prev.has(index)) {
                return prev;
            }
            const next = new Set(prev);
            next.add(index);
            return next;
        });
    }, []);

    const handleOpen = useCallback(
        (event: MouseEvent, index: number) => {
            // Не даём клику «провалиться» в кнопку/ссылку карточки.
            event.preventDefault();
            event.stopPropagation();
            void showImages(images.map(toAbsolute), index);
        },
        [images],
    );

    if (images.length === 0) {
        return null;
    }

    const hint = images.length > 3 ? `${images.length} видов · листайте вбок` : null;

    return (
        <div className="pq-gallery">
            <div className="pq-gallery__strip" role="list" aria-label={`Варианты дизайна: ${name}`}>
                {images.map((src, index) => (
                    <button
                        key={`${src}-${index}`}
                        type="button"
                        role="listitem"
                        className="pq-gallery__item"
                        onClick={(event) => handleOpen(event, index)}
                        aria-label={`${name}, вариант ${index + 1} из ${images.length}`}
                    >
                        {failed.has(index) ? (
                            <span className="pq-gallery__fallback" aria-hidden="true">
                                <Icon24GiftOutline />
                            </span>
                        ) : (
                            <img
                                src={src}
                                alt={`${name}, вариант ${index + 1}`}
                                loading="lazy"
                                decoding="async"
                                onError={() => handleError(index)}
                            />
                        )}
                    </button>
                ))}
            </div>
            {hint ? <div className="pq-gallery__hint">{hint}</div> : null}
        </div>
    );
}
