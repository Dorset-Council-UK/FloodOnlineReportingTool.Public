using FloodOnlineReportingTool.Database.Models.Contact;

namespace FloodOnlineReportingTool.Database.Models.Results;

public readonly union ContactRecordCreateResult(
    ContactRecord,
    ContactRecordAlreadyExists,
    FloodReportSourceNotFound,
    FloodReportSourceInvalidId
);