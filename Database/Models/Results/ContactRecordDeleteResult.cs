namespace FloodOnlineReportingTool.Database.Models.Results;

public readonly union ContactRecordDeleteResult(
    ContactRecordDeleted,
    ContactRecordNotFound,
    SubscribeRecordNotFound
);