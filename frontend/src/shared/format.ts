/** Русская плюрализация баллов. */
export function pluralPoints(value: number): string {
    const n = Math.abs(value) % 100;
    const n10 = n % 10;
    if (n > 11 && n < 19) return 'баллов';
    if (n10 === 1) return 'балл';
    if (n10 >= 2 && n10 <= 4) return 'балла';
    return 'баллов';
}

const dateFormatter = new Intl.DateTimeFormat('ru-RU', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
});

const dateTimeFormatter = new Intl.DateTimeFormat('ru-RU', {
    day: '2-digit',
    month: 'short',
    hour: '2-digit',
    minute: '2-digit',
});

/** "12 мая 2025 г." */
export function formatDate(iso: string): string {
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return iso;
    return dateFormatter.format(d);
}

/** "12 мая, 14:03" */
export function formatDateTime(iso: string): string {
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return iso;
    return dateTimeFormatter.format(d);
}

/**
 * Остаток времени до момента (учитывая, что окончательное решение по
 * истечению брони всегда принимает сервер).
 */
export function formatCountdown(msLeft: number): string {
    if (msLeft <= 0) {
        return 'истекло';
    }
    const totalSeconds = Math.max(0, Math.floor(msLeft / 1000));
    const hours = Math.floor(totalSeconds / 3600);
    const minutes = Math.floor((totalSeconds % 3600) / 60);
    const seconds = totalSeconds % 60;

    const pad = (n: number): string => String(n).padStart(2, '0');

    if (hours > 0) {
        return `${hours}:${pad(minutes)}:${pad(seconds)}`;
    }
    return `${pad(minutes)}:${pad(seconds)}`;
}