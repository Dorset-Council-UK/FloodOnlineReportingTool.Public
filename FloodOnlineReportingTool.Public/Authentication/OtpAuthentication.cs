namespace FloodOnlineReportingTool.Public.Authentication;

internal static class OtpAuthentication
{
    public const string ConfigurationSection = "AzureOTP";
    public const string Scheme = "AzureOTP";
    public const string SchemeProperty = ".SignInScheme";
    public const string CallbackPath = "/signin-oidc-otp";
    public const string SignedOutCallbackPath = "/signout-callback-oidc-otp";
    public const string RemoteSignOutPath = "/signout-oidc-otp";
}
