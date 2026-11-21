using Quest.Domain.Security;
using Quest.VkBot.Contracts;

namespace Quest.VkBot.Keyboards;

/// <summary>Построение inline-клавиатур бота. Каждая кнопка несёт JSON payload с действием;
/// навигация в боте ведётся строго по payload, никогда по тексту кнопки.</summary>
public static class BotKeyboards
{
    /// <summary>Клавиатура выбора роли после PIN-кода.</summary>
    public static BotKeyboard RoleSelection() => new BotKeyboard()
        .AddRow(new[]
        {
            new BotButton(RoleNames.ZoneStaff, new { action = BotActions.SelectRole, roleId = RoleIds.ZoneStaff }),
            new BotButton(RoleNames.IssuanceStaff, new { action = BotActions.SelectRole, roleId = RoleIds.IssuanceStaff }),
            new BotButton(RoleNames.Administrator, new { action = BotActions.SelectRole, roleId = RoleIds.Administrator })
        });

    /// <summary>Меню сотрудника зоны.</summary>
    public static BotKeyboard ZoneStaffMenu() => new BotKeyboard()
        .AddRow(new[]
        {
            new BotButton("QR-коды", new { action = BotActions.ZoneQrCodes }),
            new BotButton("Моя роль", new { action = BotActions.ZoneMyRole })
        });

    /// <summary>Меню сотрудника выдачи.</summary>
    public static BotKeyboard IssuanceStaffMenu() => new BotKeyboard()
        .AddRow(new[]
        {
            new BotButton("Проверить бронь", new { action = BotActions.IssuanceCheck }),
            new BotButton("Моя роль", new { action = BotActions.CommonMyRole })
        });

    /// <summary>Меню администратора — верхний уровень.</summary>
    public static BotKeyboard AdminMenu() => new BotKeyboard()
        .AddRow(new[]
        {
            new BotButton("Сотрудники", new { action = BotActions.AdminEmployees }),
            new BotButton("Активности и QR", new { action = BotActions.AdminActivities })
        })
        .AddRow(new[]
        {
            new BotButton("Остатки", new { action = BotActions.AdminStocksToday }),
            new BotButton("Брони и выдачи", new { action = BotActions.AdminReservations })
        })
        .AddRow(new[]
        {
            new BotButton("Участники", new { action = BotActions.AdminPlayers }),
            new BotButton("Отчёты", new { action = BotActions.AdminReports })
        })
        .AddRow(new[] { new BotButton("Моя роль", new { action = BotActions.CommonMyRole }) });

    /// <summary>Кнопки «Выдано» / «Отменить» для активной брони.</summary>
    public static BotKeyboard IssueActions(string bookingCode) => new BotKeyboard()
        .AddRow(new[]
        {
            new BotButton("Выдано", new { action = BotActions.IssuanceConfirm, bookingCode }),
            new BotButton("Отменить", new { action = BotActions.IssuanceCancel, bookingCode })
        });

    /// <summary>Подтверждение физической выдачи.</summary>
    public static BotKeyboard IssueConfirm(string bookingCode) => new BotKeyboard()
        .AddRow(new[]
        {
            new BotButton("Да, подарок передан", new { action = BotActions.IssuanceConfirmYes, bookingCode }),
            new BotButton("Назад", new { action = BotActions.IssuanceConfirmNo, bookingCode })
        });

    /// <summary>Меню администрирования сотрудников.</summary>
    public static BotKeyboard EmployeesMenu() => new BotKeyboard()
        .AddRow(new[]
        {
            new BotButton("Список сотрудников", new { action = BotActions.AdminEmployeeList }),
            new BotButton("Изменить роль", new { action = BotActions.AdminEmployeeRole })
        })
        .AddRow(new[]
        {
            new BotButton("Назначить зону", new { action = BotActions.AdminEmployeeZone }),
            new BotButton("Разблокировать", new { action = BotActions.AdminEmployeeUnblock })
        })
        .AddRow(new[] { new BotButton("Заблокировать", new { action = BotActions.AdminEmployeeBlock }) })
        .AddRow(new[] { new BotButton("Назад", new { action = BotActions.AdminMenu }) });

    /// <summary>Выбор целевой роли при смене роли сотрудника.</summary>
    public static BotKeyboard RolePick(long staffVkUserId) => new BotKeyboard()
        .AddRow(new[]
        {
            new BotButton(RoleNames.ZoneStaff, new { action = BotActions.AdminEmployeeRolePick, staffVkUserId, roleId = RoleIds.ZoneStaff }),
            new BotButton(RoleNames.IssuanceStaff, new { action = BotActions.AdminEmployeeRolePick, staffVkUserId, roleId = RoleIds.IssuanceStaff }),
            new BotButton(RoleNames.Administrator, new { action = BotActions.AdminEmployeeRolePick, staffVkUserId, roleId = RoleIds.Administrator })
        });

    /// <summary>Меню активностей и QR.</summary>
    public static BotKeyboard ActivitiesMenu() => new BotKeyboard()
        .AddRow(new[]
        {
            new BotButton("Список", new { action = BotActions.AdminActivities, list = true }),
            new BotButton("Изменить баллы", new { action = BotActions.AdminActivityPoints }),
            new BotButton("Вкл/выкл", new { action = BotActions.AdminActivityEnable })
        })
        .AddRow(new[]
        {
            new BotButton("Создать QR", new { action = BotActions.AdminActivityQrCreate }),
            new BotButton("Отключить QR", new { action = BotActions.AdminActivityQrDisable }),
            new BotButton("Перевыпустить QR", new { action = BotActions.AdminActivityQrReissue })
        })
        .AddRow(new[] { new BotButton("Назад", new { action = BotActions.AdminMenu }) });

    /// <summary>Выбор действия для конкретной активности.</summary>
    public static BotKeyboard ActivityActions(int activityId) => new BotKeyboard()
        .AddRow(new[]
        {
            new BotButton("Изменить баллы", new { action = BotActions.AdminActivityPoints, activityId }),
            new BotButton("Включить", new { action = BotActions.AdminActivityEnable, activityId, enable = true }),
            new BotButton("Выключить", new { action = BotActions.AdminActivityEnable, activityId, enable = false })
        })
        .AddRow(new[]
        {
            new BotButton("Создать QR", new { action = BotActions.AdminActivityQrCreate, activityId }),
            new BotButton("Перевыпустить QR", new { action = BotActions.AdminActivityQrReissue, activityId })
        });

    /// <summary>Меню остатков.</summary>
    public static BotKeyboard StocksMenu() => new BotKeyboard()
        .AddRow(new[]
        {
            new BotButton("На сегодня", new { action = BotActions.AdminStocksToday }),
            new BotButton("По дате", new { action = BotActions.AdminStocksDates }),
            new BotButton("Установить квоту", new { action = BotActions.AdminStockSetQuota })
        })
        .AddRow(new[] { new BotButton("Назад", new { action = BotActions.AdminMenu }) });

    /// <summary>Меню броней и выдач.</summary>
    public static BotKeyboard ReservationsMenu() => new BotKeyboard()
        .AddRow(new[]
        {
            new BotButton("Активные брони", new { action = BotActions.AdminReservations }),
            new BotButton("Последние выдачи", new { action = BotActions.AdminIssuances }),
            new BotButton("Реверс выдачи", new { action = BotActions.AdminIssuanceReverse })
        })
        .AddRow(new[] { new BotButton("Назад", new { action = BotActions.AdminMenu }) });

    /// <summary>Меню участников.</summary>
    public static BotKeyboard PlayersMenu() => new BotKeyboard()
        .AddRow(new[]
        {
            new BotButton("Найти по VK ID", new { action = BotActions.AdminPlayerFind }),
            new BotButton("История начислений", new { action = BotActions.AdminPlayerAccrualHistory }),
            new BotButton("История бронирований", new { action = BotActions.AdminPlayerReservationHistory })
        })
        .AddRow(new[]
        {
            new BotButton("История выдач", new { action = BotActions.AdminPlayerIssuanceHistory }),
            new BotButton("Скорректировать баланс", new { action = BotActions.AdminPlayerBalanceAdjust })
        })
        .AddRow(new[] { new BotButton("Назад", new { action = BotActions.AdminMenu }) });

    /// <summary>Меню отчётов.</summary>
    public static BotKeyboard ReportsMenu() => new BotKeyboard()
        .AddRow(new[]
        {
            new BotButton("Ежедневный свод", new { action = BotActions.AdminReportDaily }),
            new BotButton("CSV: начисления", new { action = BotActions.AdminReportAccrualsCsv }),
            new BotButton("CSV: регистрации", new { action = BotActions.AdminReportRegistrationsCsv })
        })
        .AddRow(new[]
        {
            new BotButton("CSV: брони", new { action = BotActions.AdminReportReservationsCsv }),
            new BotButton("CSV: выдачи", new { action = BotActions.AdminReportIssuancesCsv }),
            new BotButton("CSV: остатки", new { action = BotActions.AdminReportStocksCsv })
        })
        .AddRow(new[] { new BotButton("Назад", new { action = BotActions.AdminMenu }) });
}