using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Quest.Dal.Migrations
{
    /// <inheritdoc />
    public partial class UpdateParemoQuestQuotas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
                column: "Quota",
                value: 650);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 9,
                column: "Quota",
                value: 450);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 13,
                column: "Quota",
                value: 650);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 15,
                column: "Quota",
                value: 450);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 19,
                column: "Quota",
                value: 650);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 21,
                column: "Quota",
                value: 450);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
                column: "Quota",
                value: 750);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 9,
                column: "Quota",
                value: 500);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 13,
                column: "Quota",
                value: 750);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 15,
                column: "Quota",
                value: 500);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 19,
                column: "Quota",
                value: 750);

            migrationBuilder.UpdateData(
                table: "DailyStocks",
                keyColumn: "Id",
                keyValue: 21,
                column: "Quota",
                value: 500);
        }
    }
}
