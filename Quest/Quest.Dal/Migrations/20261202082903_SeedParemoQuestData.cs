using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Quest.Dal.Migrations
{
    /// <inheritdoc />
    public partial class SeedParemoQuestData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "ProductTypes",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Name", "RequiredLevel" },
                values: new object[] { "Уровень 2", 2 });

            migrationBuilder.UpdateData(
                table: "ProductTypes",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Name", "RequiredLevel" },
                values: new object[] { "Уровень 6", 6 });

            migrationBuilder.UpdateData(
                table: "ProductTypes",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Name", "RequiredLevel" },
                values: new object[] { "Уровень 7", 7 });

            migrationBuilder.UpdateData(
                table: "ProductTypes",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Name", "RequiredLevel" },
                values: new object[] { "Уровень 8", 8 });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "Name", "PhotoUrl", "ProductTypeId", "Sku" },
                values: new object[,]
                {
                    { 1, "Значок", null, 1, "PIN-01" },
                    { 2, "Брелок", null, 3, "KEY-01" },
                    { 3, "Браслет", null, 2, "BRC-01" },
                    { 4, "Картхолдер", null, 4, "CRD-01" },
                    { 5, "Бутылка", null, 4, "BTL-01" },
                    { 6, "Фигурка", null, 4, "FIG-01" }
                });

            migrationBuilder.InsertData(
                table: "Zones",
                columns: new[] { "Id", "Name", "Order" },
                values: new object[,]
                {
                    { 1, "Фотокуб-A", 1 },
                    { 2, "Фотокуб-B", 2 },
                    { 3, "Подписка MAX", 3 },
                    { 4, "Фото в соцсетях", 4 },
                    { 5, "Хватайка", 5 },
                    { 6, "Лайк Фесту", 6 },
                    { 7, "Лаунж", 7 },
                    { 8, "Игрушка", 8 }
                });

            migrationBuilder.InsertData(
                table: "Activities",
                columns: new[] { "Id", "ActivityTypeId", "Enabled", "ExclusiveGroupKey", "Name", "Points", "ZoneId" },
                values: new object[,]
                {
                    { 1, 4, true, null, "Фото в кубе, Сторона 1", 1, 1 },
                    { 2, 4, true, null, "Фото в кубе, Сторона 2", 1, 2 },
                    { 3, 1, true, null, "Подписка в MAX", 1, 3 },
                    { 4, 4, true, null, "Фото в соцсетях", 1, 4 },
                    { 5, 2, true, null, "Хватайка", 1, 5 },
                    { 6, 1, true, null, "Лайк Фесту", 1, 6 },
                    { 7, 1, true, null, "Лаунж", 1, 7 },
                    { 8, 3, true, null, "Игрушка", 1, 8 }
                });

            migrationBuilder.InsertData(
                table: "DailyStocks",
                columns: new[] { "Id", "Date", "Issued", "ProductId", "Quota", "Reserved" },
                values: new object[,]
                {
                    { 1, new DateOnly(2026, 12, 3), 0, 1, 750, 0 },
                    { 2, new DateOnly(2026, 12, 3), 0, 2, 350, 0 },
                    { 3, new DateOnly(2026, 12, 3), 0, 3, 500, 0 },
                    { 4, new DateOnly(2026, 12, 3), 0, 4, 100, 0 },
                    { 5, new DateOnly(2026, 12, 3), 0, 5, 25, 0 },
                    { 6, new DateOnly(2026, 12, 3), 0, 6, 100, 0 },
                    { 7, new DateOnly(2026, 12, 4), 0, 1, 750, 0 },
                    { 8, new DateOnly(2026, 12, 4), 0, 2, 350, 0 },
                    { 9, new DateOnly(2026, 12, 4), 0, 3, 500, 0 },
                    { 10, new DateOnly(2026, 12, 4), 0, 4, 100, 0 },
                    { 11, new DateOnly(2026, 12, 4), 0, 5, 25, 0 },
                    { 12, new DateOnly(2026, 12, 4), 0, 6, 100, 0 },
                    { 13, new DateOnly(2026, 12, 5), 0, 1, 750, 0 },
                    { 14, new DateOnly(2026, 12, 5), 0, 2, 350, 0 },
                    { 15, new DateOnly(2026, 12, 5), 0, 3, 500, 0 },
                    { 16, new DateOnly(2026, 12, 5), 0, 4, 100, 0 },
                    { 17, new DateOnly(2026, 12, 5), 0, 5, 25, 0 },
                    { 18, new DateOnly(2026, 12, 5), 0, 6, 100, 0 },
                    { 19, new DateOnly(2026, 12, 6), 0, 1, 750, 0 },
                    { 20, new DateOnly(2026, 12, 6), 0, 2, 350, 0 },
                    { 21, new DateOnly(2026, 12, 6), 0, 3, 500, 0 },
                    { 22, new DateOnly(2026, 12, 6), 0, 4, 100, 0 },
                    { 23, new DateOnly(2026, 12, 6), 0, 5, 25, 0 },
                    { 24, new DateOnly(2026, 12, 6), 0, 6, 100, 0 }
                });

            migrationBuilder.InsertData(
                table: "QrCodes",
                columns: new[] { "Id", "ActivityId", "Enabled", "ExpiresAt", "RotationDate", "Token" },
                values: new object[,]
                {
                    { 1, 1, true, null, null, "33bff03a6257461db9c28301e6896d38" },
                    { 2, 2, true, null, null, "16daab952c9c49c1abf7031f18286a73" },
                    { 3, 3, true, null, null, "6fcd81d60ef349f697180dea4a322ddb" },
                    { 4, 4, true, null, null, "ddf3dcef03b4432cafb60e240a4c1aa4" },
                    { 5, 5, true, null, null, "1f536afa99b2418d99c3b6b29465ae7c" },
                    { 6, 6, true, null, null, "8755d29263ff4cfc9726bfd356e6e413" },
                    { 7, 7, true, null, null, "b5dd0b996b4047b3850ca9e522d094e4" },
                    { 8, 8, true, null, null, "576ade16eb974a54abea9d66ab77c8f9" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 17);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 18);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 19);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 20);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 21);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 22);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 23);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 24);

            migrationBuilder.DeleteData(
                table: "QrCodes",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "QrCodes",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "QrCodes",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "QrCodes",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "QrCodes",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "QrCodes",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "QrCodes",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "QrCodes",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.UpdateData(
                table: "ProductTypes",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Name", "RequiredLevel" },
                values: new object[] { "Малый", 4 });

            migrationBuilder.UpdateData(
                table: "ProductTypes",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Name", "RequiredLevel" },
                values: new object[] { "Средний", 12 });

            migrationBuilder.UpdateData(
                table: "ProductTypes",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Name", "RequiredLevel" },
                values: new object[] { "Большой", 22 });

            migrationBuilder.UpdateData(
                table: "ProductTypes",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Name", "RequiredLevel" },
                values: new object[] { "Суперприз", 32 });
        }
    }
}
