using FloodOnlineReportingTool.Database.Models.Contact;

namespace FloodOnlineReportingTool.Database.Models.Results;

public readonly union LinkContactRecordResult(
    ContactRecord,
    ContactRecordNotFound,
    FloodReportSourceNotFound
);