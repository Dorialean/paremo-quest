using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Quest.Dal.Migrations
{
    /// <inheritdoc />
    public partial class UpdatePricesAndAddPopsocket : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1) Сначала создаём справочные записи (типы товаров и товар «Попсокет»),
            //    чтобы последующие ссылки в DailyStocks/Products не нарушали FK.
            migrationBuilder.UpdateData(
                table: "ProductTypes",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Name", "RequiredLevel" },
                values: new object[] { "Уровень 3", 3 });

            migrationBuilder.UpdateData(
                table: "ProductTypes",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Name", "RequiredLevel" },
                values: new object[] { "Уровень 5", 5 });

            migrationBuilder.InsertData(
                table: "ProductTypes",
                columns: new[] { "Id", "Name", "RequiredLevel" },
                values: new object[,]
                {
                    { 5, "Уровень 7", 7 },
                    { 6, "Уровень 4", 4 }
                });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4,
                column: "ProductTypeId",
                value: 5);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5,
                column: "ProductTypeId",
                value: 5);

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "Images", "Name", "PhotoUrl", "ProductTypeId", "Sku" },
                values: new object[] { 7, new[] { "/gifts/popsockets/1.jpg", "/gifts/popsockets/2.jpg", "/gifts/popsockets/3.jpg", "/gifts/popsockets/4.jpg" }, "Попсокет", null, 6, "PPS-01" });

            // 2) Теперь безопасно переназначаем квоты и товары в DailyStocks.
            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 1,
                column: "Quota",
                value: 750);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 3,
                column: "Quota",
                value: 500);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "Date", "ProductId", "Quota" },
                values: new object[] { new DateOnly(2026, 12, 3), 7, 500 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 1, 750 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 2, 350 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 3, 500 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 11,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 4, 100 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 12,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 5, 25 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 13,
                columns: new[] { "Date", "ProductId", "Quota" },
                values: new object[] { new DateOnly(2026, 12, 4), 6, 100 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 14,
                columns: new[] { "Date", "ProductId", "Quota" },
                values: new object[] { new DateOnly(2026, 12, 4), 7, 500 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 1, 750 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 16,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 2, 350 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 17,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 3, 500 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 18,
                column: "ProductId",
                value: 4);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 19,
                columns: new[] { "Date", "ProductId", "Quota" },
                values: new object[] { new DateOnly(2026, 12, 5), 5, 25 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 20,
                columns: new[] { "Date", "ProductId", "Quota" },
                values: new object[] { new DateOnly(2026, 12, 5), 6, 100 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 21,
                columns: new[] { "Date", "ProductId", "Quota" },
                values: new object[] { new DateOnly(2026, 12, 5), 7, 500 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 22,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 1, 750 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 23,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 2, 350 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 24,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 3, 500 });

            migrationBuilder.InsertData(
                table: "DailyStocks",
                columns: new[] { "Id", "Date", "Issued", "ProductId", "Quota", "Reserved" },
                values: new object[,]
                {
                    { 25, new DateOnly(2026, 12, 6), 0, 4, 100, 0 },
                    { 26, new DateOnly(2026, 12, 6), 0, 5, 25, 0 },
                    { 27, new DateOnly(2026, 12, 6), 0, 6, 100, 0 }
                });

            migrationBuilder.InsertData(
                table: "DailyStocks",
                columns: new[] { "Id", "Date", "Issued", "ProductId", "Quota", "Reserved" },
                values: new object[] { 28, new DateOnly(2026, 12, 6), 0, 7, 500, 0 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 25);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 26);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 27);

            migrationBuilder.DeleteData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 28);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 1,
                column: "Quota",
                value: 650);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 3,
                column: "Quota",
                value: 450);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "Date", "ProductId", "Quota" },
                values: new object[] { new DateOnly(2026, 12, 4), 1, 650 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 2, 350 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 3, 450 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 4, 100 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 11,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 5, 25 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 12,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 6, 100 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 13,
                columns: new[] { "Date", "ProductId", "Quota" },
                values: new object[] { new DateOnly(2026, 12, 5), 1, 650 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 14,
                columns: new[] { "Date", "ProductId", "Quota" },
                values: new object[] { new DateOnly(2026, 12, 5), 2, 350 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 3, 450 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 16,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 4, 100 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 17,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 5, 25 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 18,
                column: "ProductId",
                value: 6);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 19,
                columns: new[] { "Date", "ProductId", "Quota" },
                values: new object[] { new DateOnly(2026, 12, 6), 1, 650 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 20,
                columns: new[] { "Date", "ProductId", "Quota" },
                values: new object[] { new DateOnly(2026, 12, 6), 2, 350 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 21,
                columns: new[] { "Date", "ProductId", "Quota" },
                values: new object[] { new DateOnly(2026, 12, 6), 3, 450 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 22,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 4, 100 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 23,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 5, 25 });

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 24,
                columns: new[] { "ProductId", "Quota" },
                values: new object[] { 6, 100 });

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
                table: "Products",
                keyColumn: "Id",
                keyValue: 4,
                column: "ProductTypeId",
                value: 4);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5,
                column: "ProductTypeId",
                value: 4);

            // Удаляем созданные этой миграцией категории только после того,
            // как на них больше не ссылаются товары (FK ProductTypes.Restrict).
            migrationBuilder.DeleteData(
                table: "ProductTypes",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "ProductTypes",
                keyColumn: "Id",
                keyValue: 6);
        }
    }
}
