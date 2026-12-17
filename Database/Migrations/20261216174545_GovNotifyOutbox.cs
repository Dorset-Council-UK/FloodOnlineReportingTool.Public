using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FloodOnlineReportingTool.Database.Migrations;

/// <inheritdoc />
public partial class _20261216174545_GovNotifyOutbox : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "GovNotifyMessages",
            schema: "fortpublic",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Delivered = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Status = table.Column<int>(type: "integer", nullable: false),
                ErrorReason = table.Column<string>(type: "text", nullable: true),
                Priority = table.Column<int>(type: "integer", nullable: false),
                MessageType = table.Column<string>(type: "text", nullable: false),
                Message = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GovNotifyMessages", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "GovNotifyMessages",
            schema: "fortpublic");
    }
}
