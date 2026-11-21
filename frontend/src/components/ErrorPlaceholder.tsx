import { Button, Placeholder } from '@vkontakte/vkui';
import { apiErrorText } from '../shared/statusText';
import type { ApiError } from '../api/types';

interface ErrorPlaceholderProps {
    error: ApiError | null;
    onRetry?: () => void;
}

export function ErrorPlaceholder({ error, onRetry }: ErrorPlaceholderProps) {
    return (
        <Placeholder
            header="Что-то пошло не так"
            action={
                onRetry ? (
                    <Button size="l" onClick={onRetry}>
                        Повторить
                    </Button>
                ) : undefined
            }
        >
            {apiErrorText(error)}
        </Placeholder>
    );
}