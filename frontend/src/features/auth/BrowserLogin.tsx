import { useState, type FormEvent } from 'react';
import { Button, FormItem, Group, Input, Placeholder } from '@vkontakte/vkui';
import { Icon24Qr } from '@vkontakte/icons';
import { useAuth } from '../../auth';
import { apiErrorText } from '../../shared/statusText';
import { normalizeVkProfile } from './vkProfile';

/**
 * Экран входа для браузерного игрока (обычный Safari/Chrome, без клиента ВК).
 * Игрок вводит ссылку/ник профиля ВК, мы нормализуем значение и просим бэкенд
 * выдать сессию (POST /api/auth/guest).
 */
export function BrowserLogin() {
    const { phase, error, loginGuest } = useAuth();
    const [value, setValue] = useState('');
    const [localError, setLocalError] = useState<string | null>(null);
    const [submitting, setSubmitting] = useState(false);

    const busy = submitting || phase === 'initializing';

    const handleSubmit = async (event: FormEvent) => {
        event.preventDefault();
        if (busy) {
            return;
        }

        const normalized = normalizeVkProfile(value);
        if (!normalized) {
            setLocalError('Укажите корректную ссылку или ник профиля ВК (минимум 2 символа).');
            return;
        }

        setLocalError(null);
        setSubmitting(true);
        try {
            await loginGuest(normalized);
        } catch {
            // Текст ошибки берём из контекста (apiErrorText).
        } finally {
            setSubmitting(false);
        }
    };

    return (
        <Group className="pq-clean pq-screen">
            <Placeholder
                icon={<Icon24Qr width={40} height={40} />}
                header="Добро пожаловать в ParemoQuest"
            >
                Введите ссылку на ваш профиль ВКонтакте, чтобы начать копить баллы.
            </Placeholder>

            <form onSubmit={handleSubmit} noValidate>
                <FormItem
                    top="Укажите ссылку на ваш профиль ВК"
                    status={localError ? 'error' : undefined}
                    bottom={localError ?? undefined}
                >
                    <Input
                        name="profile"
                        type="text"
                        inputMode="url"
                        autoComplete="off"
                        autoCapitalize="none"
                        spellCheck={false}
                        placeholder="https://vk.com/... или @username"
                        value={value}
                        onChange={(event) => {
                            setValue(event.target.value);
                            if (localError) {
                                setLocalError(null);
                            }
                        }}
                        disabled={busy}
                    />
                </FormItem>

                {!localError && error ? (
                    <FormItem status="error" bottom={apiErrorText(error)} />
                ) : null}

                <FormItem>
                    <Button type="submit" size="l" stretched loading={busy} disabled={busy}>
                        Начать игру
                    </Button>
                </FormItem>
            </form>
        </Group>
    );
}
