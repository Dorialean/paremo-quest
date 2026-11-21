import { Group, SimpleCell, Separator } from '@vkontakte/vkui';

export function Rules() {
    return (
        <Group header="Правила игры">
            <SimpleCell multiline>
                За каждое выполненное задание начисляются баллы. Одно задание можно выполнить только один
                раз.
            </SimpleCell>
            <SimpleCell multiline>
                Баллы можно потратить в магазине на подарки. Доступность товара зависит от остатка, уровня
                и вашего баланса.
            </SimpleCell>
            <SimpleCell multiline>
                Бронь подарка действует до указанного времени. Окончательное решение об истечении брони
                всегда принимает сервис.
            </SimpleCell>
            <Separator />
            <SimpleCell multiline>Один посетитель может иметь только одну активную бронь.</SimpleCell>
        </Group>
    );
}