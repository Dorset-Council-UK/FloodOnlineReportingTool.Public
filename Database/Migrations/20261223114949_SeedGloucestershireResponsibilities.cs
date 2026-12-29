using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FloodOnlineReportingTool.Database.Migrations;

/// <inheritdoc />
public partial class _20261223114949_SeedGloucestershireResponsibilities : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            schema: "fortpublic",
            table: "FloodResponsibilities",
            columns: new[] { "AdminUnitId", "OrganisationId", "Description", "LookupDate", "Name" },
            values: new object[,]
            {
                { 25559, new Guid("018fe5b2-ee60-7347-aa68-16b8f528dab0"), "Unitary Authority", new DateOnly(2024, 6, 24), "South Gloucestershire" },
                { 20616, new Guid("49cba01a-77c4-4071-a1dd-c25d55712fe1"), "County", new DateOnly(2024, 6, 24), "Gloucestershire" },
                { 20616, new Guid("538c697b-9ae3-42b9-b7a8-b107dc2af4e8"), "County", new DateOnly(2024, 6, 24), "Gloucestershire" },
                { 25559, new Guid("9913b37e-bfff-48ed-8b76-761d2f050f4c"), "Unitary Authority", new DateOnly(2024, 6, 24), "South Gloucestershire" },
                { 20616, new Guid("ce829110-0a94-441e-864f-b682aaa5abeb"), "County", new DateOnly(2024, 6, 24), "Gloucestershire" }
            });

        migrationBuilder.UpdateData(
            schema: "fortpublic",
            table: "Organisations",
            keyColumn: "Id",
            keyValue: new Guid("018fe5b2-0400-7281-b27e-87ba8cbbec3a"),
            column: "DataProtectionStatement",
            value: "<p>Dorset Council is defined as a Lead Local Flood Authority under the Flood and Water Management Act of 2010. We collect data via FORT to inform our Section 19 flood reports and as a starting point for detailed flood investigations and property level grants and protection schemes.</p><p>We may download and keep a copy of personal data submitted via the FORT website to use within our standard working practices.This data will only be used for the management of particular flood reports and personal data will be removed from the systems once there is no longer a need to contact you regarding your submission and once you agree that you no longer wish to provide updates to the record.</p>");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "FloodResponsibilities",
            keyColumns: new[] { "AdminUnitId", "OrganisationId" },
            keyValues: new object[] { 25559, new Guid("018fe5b2-ee60-7347-aa68-16b8f528dab0") });

        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "FloodResponsibilities",
            keyColumns: new[] { "AdminUnitId", "OrganisationId" },
            keyValues: new object[] { 20616, new Guid("49cba01a-77c4-4071-a1dd-c25d55712fe1") });

        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "FloodResponsibilities",
            keyColumns: new[] { "AdminUnitId", "OrganisationId" },
            keyValues: new object[] { 20616, new Guid("538c697b-9ae3-42b9-b7a8-b107dc2af4e8") });

        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "FloodResponsibilities",
            keyColumns: new[] { "AdminUnitId", "OrganisationId" },
            keyValues: new object[] { 25559, new Guid("9913b37e-bfff-48ed-8b76-761d2f050f4c") });

        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "FloodResponsibilities",
            keyColumns: new[] { "AdminUnitId", "OrganisationId" },
            keyValues: new object[] { 20616, new Guid("ce829110-0a94-441e-864f-b682aaa5abeb") });

        migrationBuilder.UpdateData(
            schema: "fortpublic",
            table: "Organisations",
            keyColumn: "Id",
            keyValue: new Guid("018fe5b2-0400-7281-b27e-87ba8cbbec3a"),
            column: "DataProtectionStatement",
            value: "<p>Dorset County Council is defined as a Lead Local Flood Authority under the Flood and Water Management Act of 2010. We collect data via FORT to inform our Section 19 flood reports and as a starting point for detailed flood investigations and property level grants and protection schemes.</p><p>We may download and keep a copy of personal data submitted via the FORT website to use within our standard working practices.This data will only be used for the management of particular flood reports and personal data will be removed from the systems once there is no longer a need to contact you regarding your submission and once you agree that you no longer wish to provide updates to the record.</p>");
    }
}
