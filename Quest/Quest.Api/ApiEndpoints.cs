namespace Quest.Api;

public static class ApiEndpoints
{
    private const string ApiBase = "api";

    public static class Auth
    {
        public const string Register = $"{ApiBase}/auth/register";
        public const string Guest = $"{ApiBase}/auth/guest";
    }

    public static class Players
    {
        public const string Me = $"{ApiBase}/players/me";
    }

    public static class Activities
    {
        public const string Scan = $"{ApiBase}/activities/scan";
        public const string Available = $"{ApiBase}/activities";
    }

    public static class Products
    {
        public const string GetAll = $"{ApiBase}/products";
    }

    public static class Reservations
    {
        public const string Create = $"{ApiBase}/reservations";
        public const string Mine = $"{ApiBase}/reservations/me";
    }

    public static class Issuances
    {
        public const string Scan = $"{ApiBase}/issuances/scan";
        public const string Confirm = $"{ApiBase}/issuances/confirm";
        public const string Cancel = $"{ApiBase}/issuances/cancel";
    }

    public static class Admin
    {
        public const string ReportsAccruals = $"{ApiBase}/admin/reports/accruals";
        public const string ReportsScans = $"{ApiBase}/admin/reports/scans";
        public const string ReportsStock = $"{ApiBase}/admin/reports/stock";
        public const string RegisterQr = $"{ApiBase}/admin/activities/{{activityId}}/qr";
        public const string SetDailyStock = $"{ApiBase}/admin/products/{{productId}}/stock";
    }

    public static class VkBot
    {
        public const string Callback = $"{ApiBase}/vk-bot/callback";
    }
}
