using FloodOnlineReportingTool.Contracts.Shared;
using System;
using System.Collections.Generic;
using System.Text;

namespace Messaging.Options;

public class PublicOptions
{
    public const string SectionName = "RiskManagement";

    public required Customer Customer { get; init; }
}
