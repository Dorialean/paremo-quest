using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Quest.VkBot.Client;
using Quest.VkBot.Configuration;
using Quest.VkBot.Contracts;
using Quest.VkBot.Handlers;
using Quest.VkBot.Services;
using Quest.VkBot.State;
using Quest.VkBot.Workers;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Регистрация инфраструктуры VK-бота: опции, типизированный HttpClient,
/// состояние диалогов, сервисы и обработчик событий + inbox-воркер.</summary>
public static class VkBotServiceCollectionExtensions
{
    public static IServiceCollection AddVkBot(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<VkBotOptions>(configuration.GetSection(VkBotOptions.SectionName));
        services.Configure<VkBotInboxWorkerOptions>(configuration.GetSection(VkBotInboxWorkerOptions.SectionName));

        services.AddHttpClient<IVkMessagesClient, VkMessagesClient>(client =>
        {
            client.BaseAddress = new Uri("https://api.vk.com/");
        });

        // Состояние диалога и вспомогательные сервисы бота.
        services.AddScoped<IBotConversationStore, BotConversationStore>();
        services.AddScoped<IStaffRegistrationService, StaffRegistrationService>();

        // Центральный обработчик диалога.
        services.AddScoped<IBotUpdateHandler, BotUpdateHandler>();

        services.AddHostedService<VkBotInboxWorker>();

        return services;
    }
}