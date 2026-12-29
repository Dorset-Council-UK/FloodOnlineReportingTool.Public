using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FloodOnlineReportingTool.Database.Migrations;

/// <inheritdoc />
public partial class _20261223121053_CorrectBcpCouncilResponsibility : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "FloodResponsibilities",
            keyColumns: new[] { "AdminUnitId", "OrganisationId" },
            keyValues: new object[] { 175926, new Guid("018fe5b2-0400-7281-b27e-87ba8cbbec3a") });

        migrationBuilder.InsertData(
            schema: "fortpublic",
            table: "FloodResponsibilities",
            columns: new[] { "AdminUnitId", "OrganisationId", "Description", "LookupDate", "Name" },
            values: new object[] { 175926, new Guid("d57001c9-8ce2-43e4-9f11-d412baa46097"), "Unitary Authority", new DateOnly(2024, 6, 24), "Bournemouth, Christchurch and Poole" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "FloodResponsibilities",
            keyColumns: new[] { "AdminUnitId", "OrganisationId" },
            keyValues: new object[] { 175926, new Guid("d57001c9-8ce2-43e4-9f11-d412baa46097") });

        migrationBuilder.InsertData(
            schema: "fortpublic",
            table: "FloodResponsibilities",
            columns: new[] { "AdminUnitId", "OrganisationId", "Description", "LookupDate", "Name" },
            values: new object[] { 175926, new Guid("018fe5b2-0400-7281-b27e-87ba8cbbec3a"), "Unitary Authority", new DateOnly(2024, 6, 24), "Bournemouth, Christchurch and Poole" });
    }
}
