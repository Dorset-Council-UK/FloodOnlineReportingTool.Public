
# Developing for Flood Online Reporting Tool - Public

Thank you for your interest in contributing to the Flood Online Reporting Tool - Public! This guide will help you set up your development environment and understand the basic components of the project.

Please ensure you have read our [Code of Conduct](./CODE_OF_CONDUCT.md) and [AI Policy](./AI_POLICY.md) before you start contributing.

## Dependencies

To run Flood Online Reporting Tool - Public with minimal modification, you will need the following:

- **PostgreSQL 13+ with PostGIS extension**: This is the default database provider. The project uses Entity Framework, making it adaptable to other providers with minimal effort.
- **.NET**: Ensure you have the .NET 10 SDK installed.
- **Message system (optional)**: The project includes a messaging system project using Azure Service Bus.
- **GDS Framework**: The project relies on the Government Digital Service (GDS) framework for its front-end.
- **Node**: Used for build scripts.
- **NPM Task Runner extension for Visual Studio (optional)**: This is optional but recommended for running front-end build tasks.

## Getting Started

1. **Clone the repository**:
   ```shell
   git clone <repository-url>
   cd <repository-folder>
   ```

2. **Create a new branch**:
   ```shell
   git checkout -b <branch-name>
   ```

3. **Install front-end dependencies**:

   - [Install Bun](https://bun.com/docs/installation) and run `bun install` from within the `FloodOnlineReportingTool.Public` project to download the dependencies
   - Previously we recommended using the NPM Task Runner extension in Visual Studio. This can still be used for other tasks, but `install` commands should be run against the project rather than the solution using `bun install` in a separate terminal

4. **AI standards module**:
    
   If you are using GitHub Copilot you can choose to import the Dorset Council UK instruction files. 
   This ensures that code suggestions are more likely to follow the coding standards we are trying to follow at Dorset Council.
   
   To update the standards module, navigate to the `FloodOnlineReportingTool.Public` solution folder and run:
   ```shell
   git submodule update
   ```
   You may need to initialize the submodule the first time you load it after cloning from the source repository. Use the init flag as follows:
   ```shell
   git submodule update --init 
   ```
   Should you need to switch the submodule to a different branch, navigate to the `FloodOnlineReportingTool.Public` solution folder and run:
   ```shell
   git submodule set-branch --branch {branch-name} .github/instructions

   git submodule update --remote .github/instructions
   ```
5. **Set up your secrets**:

   Configure the user secrets file for development. See the "User Secrets and Configuration" section below for details.

6. **Run migrations and seed the database**:

   The database schema and seed data are handled by the data project.
   Navigate to the solution folder and run the following command:
   ```shell
   dotnet ef database update --project "Database" --startup-project "FloodOnlineReportingTool.Public" --context PublicDbContext
   ```
   or if using the Package Manager Console in Visual Studio, run:

   ```powershell
   Update-Database -Project Database -StartupProject FloodOnlineReportingTool.Public -Context PublicDbContext
   ```

## Database Setup

Flood Online Reporting Tool - Public uses PostgreSQL as its default database. Migrations and data seeding are automated, so no manual database setup is required.

### User
Create a default user with the following credentials:
- **Username**: `fort`
- **Password**: Any password you choose
- **Permissions**: can log in, can create databases

The username and password is then used in the connection string FloodReportingPublic.

### Connection Strings
The project requires a `ConnectionStrings` section in your user secrets. And a connection string named `FloodReportingPublic`. Ensure the connection string contains `;Search Path=fortpublic,public` for proper functionality.

For an example see `Example secrets file` below.

## User Secrets and Configuration

You must set up user secrets for development. Run the following command in the terminal within the project folder:
- Using Visual Studio:

  Right click the project and select "Manage User Secrets".
- Using .NET CLI:
  ```shell
  dotnet user-secrets init
  ```
Then add your configuration:

- **ConnectionStrings**: Required for the public database (and Service Bus in the messaging worker). Boundary lookups use an API, not a separate database.
- **AzureBlobStorage**: Required for file storage.
- **GIS**: Used to configure the Address API and other mapping related services.
- **GovNotify**: Used to configure the GovNotify service for sending notifications.
- **DownstreamApis**: Used to configure downstream APIs.
- **AzureAd**: Used to configure the existing Entra authentication application.
- **AzureOTP**: Used to configure a separate Entra External ID application for email one-time passcode sign-in.

Example public secrets file:
```json
{
  "ConnectionStrings": {
    "FloodReportingPublic": "Host=localhost;Port=5432;Database=YourDatabaseName;Username=YourUserName;Password=YourPassword;Search Path=fortpublic,public"
  },
  "AzureBlobStorage": {
    "ConnectionString": "DefaultEndpointsProtocol=https;AccountName=YourAccountName;AccountKey=YourAccountKey;EndpointSuffix=core.windows.net",
    "ContainerName": "YourContainerName"
  },
  "GIS": {
    "ApiKey": "YourApiKey",
    "AddressSearchUrl": "YourAddressUrl",
    "NearestAddressesUrl": "YourNearestAddressUrl",
    "AccessTokenIssueDurationMonths": 6,
    "OSApiKey": "Your OS Maps API Key here",
    "DataRetentionYears": 7
  },
  "GovNotify": {
    "ApiKey": "YourGovNotifyAPIKey",
    "TestEmail": "test@example.com",
    "Templates": {
      "TestNotification": "TemplateID",
      "VerifyEmailAddress": "TemplateID",
      "ConfirmContactUpdated": "TemplateID",
      "ConfirmContactDeleted": "TemplateID",
      "RequestDpaUpdate": "TemplateID",
      "Unsubscribe": "TemplateID",
      "RequestFullReport": "TemplateID",
      "SendStatusUpdate": "TemplateID",
      "SendPublicComment": "TemplateID",
      "SendCopyOfReport": "TemplateID",
      "RecordDeletion": "TemplateID"
    }
  },
  "DownstreamApis": {
    "BoundaryApi": {
      "BaseUrl": "https://your-api-gateway.example/",
      "ApiKey": "YourBoundaryApiSubscriptionKey",
      "ApiKeyHeaderName": "Ocp-Apim-Subscription-Key",
      "GetCountyPathTemplate": "geoserver/get/county?x={x}&y={y}"
    },
    "ReportStatusApi": {
      "BaseUrl": "YourReportStatusApiBaseUrl",
      "Scopes": "ScopesRequired"
    }
  },
  "AzureAd": {
    "ClientId": "YourEntraClientID",
    "ClientSecret": "YourEntraClientSecret",
    "Domain": "YourEntraDomain",
    "Instance": "https://YourEntraInstance/",
    "ResponseType": "code",
    "TenantId": "YourEntraTenantID"
  },
  "AzureOTP": {
    "ClientId": "YourOtpEntraClientID",
    "ClientSecret": "YourOtpEntraClientSecret",
    "Domain": "YourEntraDomain",
    "Instance": "https://YourEntraInstance/",
    "ResponseType": "code",
    "TenantId": "YourEntraTenantID"
  }
}
```

### OTP sign-in

Create a separate web application registration in the External ID tenant and associate it with a user flow configured for email one-time passcode accounts. Copy the tenant settings from `AzureAd` where appropriate, but use the OTP application's own client ID and secret in `AzureOTP`. Store secrets in user secrets locally and the deployment secret store in other environments; `AzureOTP` is required at startup.

Register the web redirect URIs `https://<host>/<path-base>/signin-oidc-otp` and `https://<host>/<path-base>/signout-callback-oidc-otp` on the OTP application, and configure its front-channel logout URL as `https://<host>/<path-base>/signout-oidc-otp`. Replace `<path-base>` with `GIS:PathBase` (normally `report-flooding`) and use the exact host and scheme for each environment. These paths are reserved for the OTP scheme and must not also be used by `AzureAd`.

Configure these paths on the named `MicrosoftIdentityOptions`, not just `OpenIdConnectOptions`: Identity Web copies the nonce and correlation cookie builders from the former. When diagnosing correlation failures, check that the OTP challenge's `redirect_uri` and both cookies' `Path` use `/<path-base>/signin-oidc-otp`. With the HTTPS launch profile the callback is `https://localhost:7039/report-flooding/signin-oidc-otp`. After changing callback configuration, restart the application and start a fresh sign-in rather than reusing an old callback.

Send users to `/<path-base>/account/signinotp` to start the OTP application's sign-in flow. An optional `redirectUri` query parameter selects a local destination after sign-in; otherwise users return to the application root. An optional `loginHint` can prefill the sign-in name. Encode query parameter values and consider that a login hint in a URL can appear in browser history and server logs. External ID may reuse an existing session or ask the user to enter their email and verify the one-time code; navigating to the endpoint does not authenticate a user without verification.

On the flood report confirmation page, anonymous session owners can choose account or OTP sign-in. Both lead to `floodreport/contacts/subscribe?Me=true&Owns=true` after authentication. An authenticated contact owner is sent there directly, with the verified report ID saved in session storage.

To test the anonymous confirmation journey, sign in as an admin, open the test page and select **Test confirmation as an anonymous session owner** under Flood report sources. It creates or reuses the test confirmation report, replaces the current report ID in the browser's protected session storage, signs out, and opens the confirmation page in the same tab. Creating the report writes to the database and publishes the usual report-created message; use an appropriate test environment. Signing in again requires the normal configured identity flow.

Both sign-in methods use the same application session cookie and existing authorization policies. The OTP application must issue the required roles for role-protected features; merely using OTP does not grant those roles. Downstream API token acquisition remains configured for the original `AzureAd` application and must be configured separately if OTP users need that API.

### MFA for contact and media management

Configure the `c1` authentication context and an associated Conditional Access policy requiring MFA in the External ID tenant. Make the context available to both application registrations and ensure both user flows can satisfy the policy. Users can create reports, set up their own contact and upload new media after signing in. Adding additional contacts, changing or deleting contacts, and renaming or deleting previously saved media require `c1`. The challenge uses the current sign-in application, requests `c1` in the ID token and verifies the returned `acrs` claim. If the context is not returned, the user is sent to access denied rather than repeatedly challenged. Save any pending uploads before starting MFA for an existing file.

Example messaging secrets file:
```json
{
  "ConnectionStrings": {
    "FloodReportingPublic": "Host=localhost;Port=5432;Database=YourDatabaseName;Username=YourUserName;Password=YourPassword;Search Path=fortpublic,public",
    "service-bus": "Endpoint=YourEndpoint;SharedAccessKeyName=YourKeyName;SharedAccessKey=YourKey",
  },
  "DownstreamApis": {
    "BoundaryApi": {
      "BaseUrl": "https://your-api-gateway.example/",
      "ApiKey": "YourBoundaryApiSubscriptionKey",
      "ApiKeyHeaderName": "Ocp-Apim-Subscription-Key",
      "GetCountyPathTemplate": "geoserver/get/county?x={x}&y={y}"
    }
  },
  "Messaging:TopicSuffix": "-test",
  "Inbox:SubscriptionName": "testing"
}
```

### Boundary API

Configure `DownstreamAPIs:BoundaryApi` in both the web application and messaging worker.
Configuration is validated at startup. `BaseUrl` must be an absolute HTTPS URL, `ApiKey`
must be non-empty, and `GetCountyPathTemplate` must be a relative path containing `{x}`
and `{y}`. Keep the key in user secrets or your deployment secret store, not source control.

The boundary client uses a typed `HttpClient`, independently of Microsoft Identity, and
inherits the hosts' standard HTTP resilience configuration. Redirects are disabled to avoid
forwarding the subscription key to another endpoint.
Each GET request includes the API key in the header named by `ApiKeyHeaderName`, which
defaults to `Ocp-Apim-Subscription-Key` when omitted. Set it to another valid HTTP header
name, such as `X-Api-Key`, if required by your endpoint. Requests use British National
Grid easting/northing coordinates, formatted independently of the server culture. No Entra
scopes or signed-in user are needed for this API. Responses must be GeoJSON
`FeatureCollection` objects with `features[].properties.admin_unit_id` as a positive integer;
geometry is ignored and may be null. All distinct IDs are used to find responsible
organisations. An empty features array means no matching county. HTTP errors, invalid
responses, and cancellation are propagated rather than treated as an empty result.

## Authentication

The project uses Microsoft Identity with OpenID Connect for Authentication.
Authentication is not required to create a flood report. However, certain areas of the application (such as staff/admin views) do require users to be signed in.

## Other Customizations

The project integrates with the Dorset Council Address API. This is customizable via the `GIS` section in your configuration.

For messaging, the separate `Messaging` project allows you to optionally choose if you want to run the inbox and outbox.

## Further Help

For further help, please reach out to the maintainers or consult the documentation. 
