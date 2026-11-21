import { Placeholder, Spinner } from '@vkontakte/vkui';

export function LoadingPlaceholder({ text = 'Загрузка…' }: { text?: string }) {
    return (
        <Placeholder>
            <Spinner size="large" aria-label={text} />
        </Placeholder>
    );
}