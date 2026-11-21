import { Button, Group, Placeholder, SimpleCell } from '@vkontakte/vkui';

interface OnboardingProps {
    onStart: () => void;
}

export function Onboarding({ onStart }: OnboardingProps) {
    return (
        <>
            <Group>
                <Placeholder
                    header="Добро пожаловать в ParemoQuest"
                    action={
                        <Button size="l" onClick={onStart}>
                            Начать игру
                        </Button>
                    }
                >
                    Сканируйте QR-коды заданий, зарабатывайте баллы и обменивайте их на подарки в магазине.
                </Placeholder>
            </Group>
            <Group description="Как это работает">
                <SimpleCell multiline>
                    Сканируйте QR-коды активностей из Telegram-бота или спрашивайте у сотрудников, чтобы
                    получать баллы за участие.
                </SimpleCell>
                <SimpleCell multiline>
                    Накапливайте баллы и следите за прогрессом в разделе «Задания».
                </SimpleCell>
                <SimpleCell multiline>
                    Обменивайте баллы на подарки в «Магазине» и предъявляйте QR брони на выдаче.
                </SimpleCell>
            </Group>
        </>
    );
}