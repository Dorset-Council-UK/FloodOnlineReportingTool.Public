using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FloodOnlineReportingTool.Database.Migrations;

/// <inheritdoc />
public partial class _20261223120914_CorrectWessexResponsibilities : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "FloodResponsibilities",
            keyColumns: new[] { "AdminUnitId", "OrganisationId" },
            keyValues: new object[] { 175926, new Guid("018fe5b3-d8c0-7bc1-95fa-7dcc50ee866d") });

        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "FloodResponsibilities",
            keyColumns: new[] { "AdminUnitId", "OrganisationId" },
            keyValues: new object[] { 175988, new Guid("018fe5b3-d8c0-7bc1-95fa-7dcc50ee866d") });

        migrationBuilder.InsertData(
            schema: "fortpublic",
            table: "FloodResponsibilities",
            columns: new[] { "AdminUnitId", "OrganisationId", "Description", "LookupDate", "Name" },
            values: new object[,]
            {
                { 175926, new Guid("018fe5b2-ee60-7347-aa68-16b8f528dab0"), "Unitary Authority", new DateOnly(2024, 6, 24), "Bournemouth, Christchurch and Poole" },
                { 175988, new Guid("018fe5b2-ee60-7347-aa68-16b8f528dab0"), "Unitary Authority", new DateOnly(2024, 6, 24), "Dorset" }
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "FloodResponsibilities",
            keyColumns: new[] { "AdminUnitId", "OrganisationId" },
            keyValues: new object[] { 175926, new Guid("018fe5b2-ee60-7347-aa68-16b8f528dab0") });

        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "FloodResponsibilities",
            keyColumns: new[] { "AdminUnitId", "OrganisationId" },
            keyValues: new object[] { 175988, new Guid("018fe5b2-ee60-7347-aa68-16b8f528dab0") });

        migrationBuilder.InsertData(
            schema: "fortpublic",
            table: "FloodResponsibilities",
            columns: new[] { "AdminUnitId", "OrganisationId", "Description", "LookupDate", "Name" },
            values: new object[,]
            {
                { 175926, new Guid("018fe5b3-d8c0-7bc1-95fa-7dcc50ee866d"), "Unitary Authority", new DateOnly(2024, 6, 24), "Bournemouth, Christchurch and Poole" },
                { 175988, new Guid("018fe5b3-d8c0-7bc1-95fa-7dcc50ee866d"), "Unitary Authority", new DateOnly(2024, 6, 24), "Dorset" }
            });
    }
}
