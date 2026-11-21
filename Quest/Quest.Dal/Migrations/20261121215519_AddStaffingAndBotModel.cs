using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Quest.Dal.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffingAndBotModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Roles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<string>(
                name: "CancellationReason",
                table: "Reservations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAt",
                table: "Reservations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CancelledByUserId",
                table: "Reservations",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "MoscowDate",
                table: "Reservations",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<DateOnly>(
                name: "MoscowDate",
                table: "Issuances",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<string>(
                name: "ReversalReason",
                table: "Issuances",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReversedAt",
                table: "Issuances",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReversedBy",
                table: "Issuances",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "Issuances",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateOnly>(
                name: "MoscowDate",
                table: "AuditLogs",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "ActivityTypes",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ExclusiveGroupKey",
                table: "Activities",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExclusiveGroupKey",
                table: "Accruals",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "MoscowDate",
                table: "Accruals",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.CreateTable(
                name: "BotConversations",
                columns: table => new
                {
                    VkUserId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    State = table.Column<int>(type: "integer", nullable: false),
                    ContextJson = table.Column<string>(type: "text", nullable: true),
                    FailedPinAttempts = table.Column<int>(type: "integer", nullable: false),
                    LockedUntil = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BotConversations", x => x.VkUserId);
                });

            migrationBuilder.CreateTable(
                name: "StaffProfiles",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ZoneId = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    LastSeenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffProfiles", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_StaffProfiles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffProfiles_Zones_ZoneId",
                        column: x => x.ZoneId,
                        principalTable: "Zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VkBotInboxEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EventId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EventType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PayloadJson = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    LastError = table.Column<string>(type: "text", nullable: true),
                    ReceivedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VkBotInboxEvents", x => x.Id);
                });

            migrationBuilder.UpdateData(
                table: "ActivityTypes",
                keyColumn: "Id",
                keyValue: 1,
                column: "Code",
                value: "single");

            migrationBuilder.UpdateData(
                table: "ActivityTypes",
                keyColumn: "Id",
                keyValue: 2,
                column: "Code",
                value: "claw");

            migrationBuilder.UpdateData(
                table: "ActivityTypes",
                keyColumn: "Id",
                keyValue: 3,
                column: "Code",
                value: "purchase");

            migrationBuilder.UpdateData(
                table: "ActivityTypes",
                keyColumn: "Id",
                keyValue: 4,
                column: "Code",
                value: "photo");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_Name",
                table: "Roles",
                column: "Name",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_DailyStocks_Issued",
                table: "DailyStocks",
                sql: "\"Issued\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DailyStocks_Quota",
                table: "DailyStocks",
                sql: "\"Quota\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DailyStocks_Reserved",
                table: "DailyStocks",
                sql: "\"Reserved\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DailyStocks_Total",
                table: "DailyStocks",
                sql: "\"Reserved\" + \"Issued\" <= \"Quota\"");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityTypes_Code",
                table: "ActivityTypes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Activities_ExclusiveGroupKey",
                table: "Activities",
                column: "ExclusiveGroupKey");

            migrationBuilder.CreateIndex(
                name: "IX_Accruals_ExclusiveGroupKey",
                table: "Accruals",
                column: "ExclusiveGroupKey");

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_ZoneId",
                table: "StaffProfiles",
                column: "ZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_VkBotInboxEvents_EventId",
                table: "VkBotInboxEvents",
                column: "EventId",
                unique: true);

            // Partial unique index: одна взаимоисключающая группа начислений на пользователя.
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"IX_Accruals_UserId_ExclusiveGroupKey\" ON \"Accruals\" (\"UserId\", \"ExclusiveGroupKey\") WHERE \"ExclusiveGroupKey\" IS NOT NULL;");

            // Partial unique index: не более одной активной брони на пользователя.
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"IX_Reservations_UserId_Active\" ON \"Reservations\" (\"UserId\") WHERE \"Status\" = 0;");

            // Partial unique index: не более одной активной выдачи на пользователя.
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"IX_Issuances_UserId_Active\" ON \"Issuances\" (\"UserId\") WHERE \"Status\" = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Partial unique indexes (raw SQL).
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_Accruals_UserId_ExclusiveGroupKey\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_Reservations_UserId_Active\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_Issuances_UserId_Active\";");

            migrationBuilder.DropTable(
                name: "BotConversations");

            migrationBuilder.DropTable(
                name: "StaffProfiles");

            migrationBuilder.DropTable(
                name: "VkBotInboxEvents");

            migrationBuilder.DropIndex(
                name: "IX_Roles_Name",
                table: "Roles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DailyStocks_Issued",
                table: "DailyStocks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DailyStocks_Quota",
                table: "DailyStocks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DailyStocks_Reserved",
                table: "DailyStocks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DailyStocks_Total",
                table: "DailyStocks");

            migrationBuilder.DropIndex(
                name: "IX_ActivityTypes_Code",
                table: "ActivityTypes");

            migrationBuilder.DropIndex(
                name: "IX_Activities_ExclusiveGroupKey",
                table: "Activities");

            migrationBuilder.DropIndex(
                name: "IX_Accruals_ExclusiveGroupKey",
                table: "Accruals");

            migrationBuilder.DropColumn(
                name: "CancellationReason",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "CancelledAt",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "CancelledByUserId",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "MoscowDate",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "MoscowDate",
                table: "Issuances");

            migrationBuilder.DropColumn(
                name: "ReversalReason",
                table: "Issuances");

            migrationBuilder.DropColumn(
                name: "ReversedAt",
                table: "Issuances");

            migrationBuilder.DropColumn(
                name: "ReversedBy",
                table: "Issuances");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Issuances");

            migrationBuilder.DropColumn(
                name: "MoscowDate",
                table: "AuditLogs");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "ActivityTypes");

            migrationBuilder.DropColumn(
                name: "ExclusiveGroupKey",
                table: "Activities");

            migrationBuilder.DropColumn(
                name: "ExclusiveGroupKey",
                table: "Accruals");

            migrationBuilder.DropColumn(
                name: "MoscowDate",
                table: "Accruals");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Roles",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);
        }
    }
}
