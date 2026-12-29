namespace FloodOnlineReportingTool.GovNotify.Exceptions;

public sealed class GovNotifyConfigurationException : Exception
{
    public GovNotifyConfigurationException() { }

    public GovNotifyConfigurationException(string message) : base(message) { }

    public GovNotifyConfigurationException(string message, Exception inner) : base(message, inner) { }
}