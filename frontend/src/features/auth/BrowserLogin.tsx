import { useId, useRef, useState, type FormEvent } from 'react';
import { useAuth } from '../../auth';
import { apiErrorText } from '../../shared/statusText';
import { normalizeVkProfile } from './vkProfile';

/**
 * Экран входа для браузерного игрока (обычный Safari/Chrome, без клиента ВК).
 *
 * ВАЖНО: здесь намеренно НЕ используются VKUI Input/Group/FormItem/Button.
 * На мобильных VKUI-обёртки (View/Panel/FormField) в отдельных сборках/браузерах
 * оставляют слой с pointer-events: none либо иначе перехватывают тап, из-за чего
 * поле видно, но не принимает ввод/вставку. Нативный <input> и <button> со своей
 * стилизацией гарантированно интерактивны на любом устройстве.
 */
export function BrowserLogin() {
    const { phase, error, loginGuest } = useAuth();
    const [value, setValue] = useState('');
    const [localError, setLocalError] = useState<string | null>(null);
    const [submitting, setSubmitting] = useState(false);
    const inputId = useId();
    const inputRef = useRef<HTMLInputElement>(null);

    const busy = submitting || phase === 'initializing';

    const handleSubmit = async (event: FormEvent) => {
        event.preventDefault();
        if (busy) {
            return;
        }

        const normalized = normalizeVkProfile(value);
        if (!normalized) {
            setLocalError('Укажите корректную ссылку или ник профиля ВК (минимум 2 символа).');
            inputRef.current?.focus();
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

    const errorText = localError ?? (!error ? null : apiErrorText(error));

    return (
        <div className="pq-login">
            <div className="pq-login__brand">ParemoQuest</div>
            <h1 className="pq-login__title">Добро пожаловать в ParemoQuest</h1>
            <p className="pq-login__subtitle">
                Введите ссылку на ваш профиль ВКонтакте, чтобы начать копить баллы.
            </p>

            <form className="pq-login__form" onSubmit={handleSubmit} noValidate>
                <label className="pq-login__label" htmlFor={inputId}>
                    Укажите ссылку на ваш профиль ВК
                </label>
                <input
                    ref={inputRef}
                    id={inputId}
                    className="pq-login__input"
                    name="profile"
                    type="text"
                    inputMode="url"
                    autoComplete="off"
                    autoCapitalize="none"
                    autoCorrect="off"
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
                    aria-invalid={errorText ? true : undefined}
                    aria-describedby={errorText ? `${inputId}-error` : undefined}
                />

                {errorText ? (
                    <div id={`${inputId}-error`} className="pq-login__error" role="alert">
                        {errorText}
                    </div>
                ) : null}

                <button className="pq-login__submit" type="submit" disabled={busy}>
                    {busy ? 'Входим…' : 'Начать игру'}
                </button>
            </form>
        </div>
    );
}
