using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Quest.Dal.Migrations
{
    /// <inheritdoc />
    public partial class LinkGiftGalleries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2,
                column: "Images",
                value: new[] { "/gifts/keychains/photo_2026-12-02_21-56-03.jpg", "/gifts/keychains/photo_2026-12-02_21-56-38.jpg", "/gifts/keychains/photo_2026-12-02_21-56-42.jpg", "/gifts/keychains/photo_2026-12-02_21-56-51.jpg", "/gifts/keychains/photo_2026-12-02_21-57-14.jpg", "/gifts/keychains/photo_2026-12-02_21-57-20.jpg", "/gifts/keychains/photo_2026-12-02_21-57-38.jpg", "/gifts/keychains/photo_2026-12-02_21-57-48.jpg", "/gifts/keychains/photo_2026-12-02_21-57-58.jpg" });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4,
                column: "Images",
                value: new[] { "/gifts/cardholders/photo_2026-12-02_22-27-46.jpg", "/gifts/cardholders/photo_2026-12-02_22-27-59.jpg", "/gifts/cardholders/photo_2026-12-02_22-28-21.jpg", "/gifts/cardholders/photo_2026-12-02_22-28-33.jpg", "/gifts/cardholders/photo_2026-12-02_22-28-54.jpg", "/gifts/cardholders/photo_2026-12-02_22-29-15.jpg", "/gifts/cardholders/photo_2026-12-02_22-29-34.jpg" });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5,
                column: "Images",
                value: new[] { "/gifts/bottles/photo_2026-12-02_22-30-42.jpg", "/gifts/bottles/photo_2026-12-02_22-30-53.jpg", "/gifts/bottles/photo_2026-12-02_22-31-06.jpg", "/gifts/bottles/photo_2026-12-02_22-31-16.jpg", "/gifts/bottles/photo_2026-12-02_22-31-28.jpg" });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 7,
                column: "Images",
                value: new[] { "/gifts/popsockets/photo_2026-12-02_21-58-21.jpg", "/gifts/popsockets/photo_2026-12-02_21-58-25.jpg", "/gifts/popsockets/photo_2026-12-02_21-58-46.jpg", "/gifts/popsockets/photo_2026-12-02_21-59-05.jpg", "/gifts/popsockets/photo_2026-12-02_21-59-22.jpg", "/gifts/popsockets/photo_2026-12-02_21-59-37.jpg", "/gifts/popsockets/photo_2026-12-02_22-00-22.jpg", "/gifts/popsockets/photo_2026-12-02_22-00-58.jpg", "/gifts/popsockets/photo_2026-12-02_22-01-11.jpg" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2,
                column: "Images",
                value: new[] { "/gifts/keychains/1.jpg", "/gifts/keychains/2.jpg", "/gifts/keychains/3.jpg", "/gifts/keychains/4.jpg" });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4,
                column: "Images",
                value: new string[0]);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5,
                column: "Images",
                value: new string[0]);

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 7,
                column: "Images",
                value: new[] { "/gifts/popsockets/1.jpg", "/gifts/popsockets/2.jpg", "/gifts/popsockets/3.jpg", "/gifts/popsockets/4.jpg" });
        }
    }
}
