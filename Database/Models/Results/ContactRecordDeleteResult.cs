namespace FloodOnlineReportingTool.Database.Models.Results;

public readonly union ContactRecordDeleteResult(
    bool,
    ContactRecordNotFound,
    SubscribeRecordNotFound
);