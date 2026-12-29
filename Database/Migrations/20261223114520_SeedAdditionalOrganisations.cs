using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FloodOnlineReportingTool.Database.Migrations;

/// <inheritdoc />
public partial class _20261223114520_SeedAdditionalOrganisations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            schema: "fortpublic",
            table: "Organisations",
            columns: new[] { "Id", "DataProtectionStatement", "Description", "EmergencyPlanning", "FloodAuthorityId", "GettingInTouch", "LastUpdatedUtc", "Logo", "Name", "SubmissionReply", "Website" },
            values: new object[,]
            {
                { new Guid("49cba01a-77c4-4071-a1dd-c25d55712fe1"), null, "The Environment Agency is a Risk Authority and we are consulted in relation to planning applications and other statutory duties relating to flooding from main rivers and the sea.", null, new Guid("018fd118-9400-76d5-a61a-9ff695c06588"), null, new DateTimeOffset(new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://assets.publishing.service.gov.uk/government/uploads/system/uploads/organisation/logo/199/environment-agency-logo-480w.png", "Environment Agency (West Midlands)", null, "https://www.gov.uk/government/organisations/environment-agency" },
                { new Guid("538c697b-9ae3-42b9-b7a8-b107dc2af4e8"), null, "The Environment Agency is a Risk Authority and we are consulted in relation to planning applications and other statutory duties relating to flooding from main rivers and the sea.", null, new Guid("018fd118-9400-76d5-a61a-9ff695c06588"), null, new DateTimeOffset(new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://assets.publishing.service.gov.uk/government/uploads/system/uploads/organisation/logo/199/environment-agency-logo-480w.png", "Environment Agency (Thames Area)", null, "https://www.gov.uk/government/organisations/environment-agency" },
                { new Guid("9913b37e-bfff-48ed-8b76-761d2f050f4c"), "<p>South Gloucestershire Council is defined as a Lead Local Flood Authority under the Flood and Water Management Act of 2010. We collect data via FORT to inform our Section 19 flood reports and as a starting point for detailed flood investigations and property level grants and protection schemes.</p><p>We may download and keep a copy of personal data submitted via the FORT website to use within our standard working practices. This data will only be used for the management of particular flood reports and personal data will be removed from the systems once there is no longer a need to contact you regarding your submission and once you agree that you no longer wish to provide updates to the record.</p>", "South Gloucestershire Council is the Lead Local Flood Authority and we are consulted in relation to planning applications and other statutory duties relating to flooding. We also undertaken Section 19 flood investigations where a flood incident meets our significance criteria.", null, new Guid("018fd119-7e60-7384-bb2b-c157b8b576c6"), null, new DateTimeOffset(new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.southglos.gov.uk/themes/custom/lgd/logo.svg", "South Gloucestershire Council", "<p>The South Gloucestershire Council flood risk team will be notified of your flood report and will review it in line with their prioritisation criteria.</p><p>The FORT system provides a convenient single location to notify multiple organisations of property level flooding as there is no single body responsible for <a href=\"http://www.local.gov.uk/local-flood-risk-management/-/journal_content/56/10180/3572186/ARTICLE\" target=\"_blank\">managing flood risk in the UK</a>.The FORT system aims to ensure that reports of flooding are passed on to the correct organisation(s).</p><p>The management of any further actions will be from the organisation(s) receiving the record. It is important to realise that each recipient will apply their own plans and policies to the records received and prioritise reports accordingly. You may not receive a response and your record will not trigger any emergency action(s). The level of feedback added to your record, by partner organisations using FORT, shall again depend upon their own policies.</p>", "https://www.southglos.gov.uk/" },
                { new Guid("b85b8e15-ccca-4ca5-81a9-7185f75919a5"), null, "The Environment Agency is a Risk Authority and we are consulted in relation to planning applications and other statutory duties relating to flooding from main rivers and the sea.", null, new Guid("018fd118-9400-76d5-a61a-9ff695c06588"), null, new DateTimeOffset(new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://assets.publishing.service.gov.uk/government/uploads/system/uploads/organisation/logo/199/environment-agency-logo-480w.png", "Environment Agency (Solent and South Downs)", null, "https://www.gov.uk/government/organisations/environment-agency" },
                { new Guid("ce829110-0a94-441e-864f-b682aaa5abeb"), "<p>Gloucestershire County Council is defined as a Lead Local Flood Authority under the Flood and Water Management Act of 2010. We collect data via FORT to inform our Section 19 flood reports and as a starting point for detailed flood investigations and property level grants and protection schemes.</p><p>We may download and keep a copy of personal data submitted via the FORT website to use within our standard working practices. This data will only be used for the management of particular flood reports and personal data will be removed from the systems once there is no longer a need to contact you regarding your submission and once you agree that you no longer wish to provide updates to the record.</p>", "Gloucestershire County Council is the Lead Local Flood Authority and we are consulted in relation to planning applications and other statutory duties relating to flooding. We also undertaken Section 19 flood investigations where a flood incident meets our significance criteria.", null, new Guid("018fd119-7e60-7384-bb2b-c157b8b576c6"), null, new DateTimeOffset(new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.gloucestershire.gov.uk/media/k1sfyzdi/gcc-logo-clipped.svg?v=1db1fd528182e10", "Gloucestershire County Council", "<p>The Gloucestershire County Council flood risk team will be notified of your flood report and will review it in line with their prioritisation criteria.</p><p>The FORT system provides a convenient single location to notify multiple organisations of property level flooding as there is no single body responsible for <a href=\"http://www.local.gov.uk/local-flood-risk-management/-/journal_content/56/10180/3572186/ARTICLE\" target=\"_blank\">managing flood risk in the UK</a>.The FORT system aims to ensure that reports of flooding are passed on to the correct organisation(s).</p><p>The management of any further actions will be from the organisation(s) receiving the record. It is important to realise that each recipient will apply their own plans and policies to the records received and prioritise reports accordingly. You may not receive a response and your record will not trigger any emergency action(s). The level of feedback added to your record, by partner organisations using FORT, shall again depend upon their own policies.</p>", "https://www.gloucestershire.gov.uk/" },
                { new Guid("d57001c9-8ce2-43e4-9f11-d412baa46097"), "<p>BCP Council is defined as a Lead Local Flood Authority under the Flood and Water Management Act of 2010. We collect data via FORT to inform our Section 19 flood reports and as a starting point for detailed flood investigations and property level grants and protection schemes.</p><p>We may download and keep a copy of personal data submitted via the FORT website to use within our standard working practices. This data will only be used for the management of particular flood reports and personal data will be removed from the systems once there is no longer a need to contact you regarding your submission and once you agree that you no longer wish to provide updates to the record.</p>", "BCP Council is the Lead Local Flood Authority and we are consulted in relation to planning applications and other statutory duties relating to flooding. We also undertaken Section 19 flood investigations where a flood incident meets our significance criteria.", null, new Guid("018fd119-7e60-7384-bb2b-c157b8b576c6"), null, new DateTimeOffset(new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://gistaticprod.blob.core.windows.net/static/logos/bcp/bcp_council_square.svg", "BCP Council", "<p>The BCP Council flood risk team will be notified of your flood report and will review it in line with their prioritisation criteria.</p><p>The FORT system provides a convenient single location to notify multiple organisations of property level flooding as there is no single body responsible for <a href=\"http://www.local.gov.uk/local-flood-risk-management/-/journal_content/56/10180/3572186/ARTICLE\" target=\"_blank\">managing flood risk in the UK</a>.The FORT system aims to ensure that reports of flooding are passed on to the correct organisation(s).</p><p>The management of any further actions will be from the organisation(s) receiving the record. It is important to realise that each recipient will apply their own plans and policies to the records received and prioritise reports accordingly. You may not receive a response and your record will not trigger any emergency action(s). The level of feedback added to your record, by partner organisations using the FORT system, shall again depend upon their own policies.</p>", "https://www.bcpcouncil.gov.uk/" }
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "Organisations",
            keyColumn: "Id",
            keyValue: new Guid("49cba01a-77c4-4071-a1dd-c25d55712fe1"));

        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "Organisations",
            keyColumn: "Id",
            keyValue: new Guid("538c697b-9ae3-42b9-b7a8-b107dc2af4e8"));

        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "Organisations",
            keyColumn: "Id",
            keyValue: new Guid("9913b37e-bfff-48ed-8b76-761d2f050f4c"));

        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "Organisations",
            keyColumn: "Id",
            keyValue: new Guid("b85b8e15-ccca-4ca5-81a9-7185f75919a5"));

        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "Organisations",
            keyColumn: "Id",
            keyValue: new Guid("ce829110-0a94-441e-864f-b682aaa5abeb"));

        migrationBuilder.DeleteData(
            schema: "fortpublic",
            table: "Organisations",
            keyColumn: "Id",
            keyValue: new Guid("d57001c9-8ce2-43e4-9f11-d412baa46097"));
    }
}
