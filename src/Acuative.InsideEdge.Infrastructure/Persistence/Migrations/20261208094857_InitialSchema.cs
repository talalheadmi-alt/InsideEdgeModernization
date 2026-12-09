using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Acuative.InsideEdge.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261208094857_InitialSchema : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "log");

        migrationBuilder.EnsureSchema(
            name: "auth");

        migrationBuilder.CreateTable(
            name: "app_log",
            schema: "log",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Message = table.Column<string>(type: "nvarchar(max)", nullable: true),
                MessageTemplate = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Level = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                TimeStamp = table.Column<DateTime>(type: "datetime", nullable: false),
                Exception = table.Column<string>(type: "nvarchar(max)", nullable: true),
                LogEvent = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_app_log", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "refresh_token",
            schema: "auth",
            columns: table => new
            {
                refresh_token_id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                emp_id = table.Column<int>(type: "int", nullable: false),
                token_hash = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: false),
                family_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                auth_mode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                pw_change_required = table.Column<bool>(type: "bit", nullable: false),
                created_at_utc = table.Column<DateTime>(type: "datetime2", nullable: false),
                expires_at_utc = table.Column<DateTime>(type: "datetime2", nullable: false),
                created_by_ip = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                revoked_at_utc = table.Column<DateTime>(type: "datetime2", nullable: true),
                revoked_by_ip = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                revoked_reason = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                replaced_by_token_hash = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: true),
                row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_refresh_token", x => x.refresh_token_id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_app_log_TimeStamp",
            schema: "log",
            table: "app_log",
            column: "TimeStamp");

        migrationBuilder.CreateIndex(
            name: "IX_refresh_token_emp_id_revoked_at_utc",
            schema: "auth",
            table: "refresh_token",
            columns: new[] { "emp_id", "revoked_at_utc" });

        migrationBuilder.CreateIndex(
            name: "IX_refresh_token_family_id",
            schema: "auth",
            table: "refresh_token",
            column: "family_id");

        migrationBuilder.CreateIndex(
            name: "IX_refresh_token_token_hash",
            schema: "auth",
            table: "refresh_token",
            column: "token_hash",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "app_log",
            schema: "log");

        migrationBuilder.DropTable(
            name: "refresh_token",
            schema: "auth");
    }
}
