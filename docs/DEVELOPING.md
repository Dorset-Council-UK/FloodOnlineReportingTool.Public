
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

### Public site URL

Set `FortPublic__BaseUrl` for each Azure Web App and in your local environment or launch profile. Use the public HTTPS host with a trailing slash and no application path:

```text
FortPublic__BaseUrl=https://your-public-host/
```

Email links automatically append `FortPublic:PathBase`; leave it blank when hosting at the root. Missing or invalid URL configuration prevents startup.

### User secrets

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
- **FortPublic**: Used to configure the Address API (under `Addressing`) and other mapping related services.
- **GovNotify**: Used to configure the GovNotify service for sending notifications.
- **DownstreamApis**: Used to configure downstream APIs.
- **AzureAd**: Used to configure the single Entra External ID application. Email one-time passcode is selected in its tenant user flow, not through a separate application provider.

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
  "FortPublic": {
    "Addressing": {
      "ApiKey": "Your OS Places API Key",
      "AddressSearchUrl": "",
      "NearestAddressesUrl": ""
    },
    "AccessTokenIssueDurationMonths": 6,
    "OSApiKey": "Your OS Maps API Key here",
    "DataRetentionYears": 7
  }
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
  }
}
```

### Email sign-in

Use the existing `AzureAd` application registration and its External ID sign-up/sign-in user flow. Under **Identity providers > Email accounts**, select **Email one-time passcode** for new accounts. Existing password accounts continue to use their existing authentication method; the application does not add a separate password route. Store credentials in user secrets locally and the deployment secret store elsewhere.

Keep the desired social providers (such as Google and Apple) enabled in the same application's External ID user flow. The anonymous report confirmation page offers, in order: **Already got an account? Sign in here**, **Use a verified email address**, and **Create an account using a social provider**. All three use the same `account/signin` endpoint, OIDC scheme, application registration and callback.

Only the email-registration link adds `prompt=create`. The sign-in endpoint forwards it using `OpenIdConnectChallengeProperties.Prompt` to request the sign-up dialog. Existing-account sign-in, social-provider selection and the normal returning-user Sign in link omit the prompt. All three confirmation-page choices preserve the pending report session. The endpoint rejects prompt values other than `create` when supplied.

No local-account domain hint configuration is required. Microsoft documents `prompt=create` as requesting sign-up, but whether it skips provider selection or hides social options must be verified against the External ID tenant; the application does not guarantee those service-controlled details. See [prompt behavior](https://learn.microsoft.com/en-us/entra/msal/javascript/browser/prompt-behavior#supported-prompt-values). The existing optional `domainHint` sign-in parameter remains available for configured organisational federation. No tenant settings are changed by the application.

See Microsoft's [user-flow setup](https://learn.microsoft.com/en-us/entra/external-id/customers/how-to-user-flow-sign-up-sign-in-customers) and [authentication methods](https://learn.microsoft.com/en-us/entra/external-id/customers/concept-authentication-methods-customers).

Register web redirect URIs `https://<host>/<path-base>/signin-oidc` and `https://<host>/<path-base>/signout-callback-oidc`, and front-channel logout URL `https://<host>/<path-base>/signout-oidc`. Replace `<path-base>` with `FortPublic:PathBase` (normally `report-flooding`). With the HTTPS launch profile the callback is `https://localhost:7039/report-flooding/signin-oidc`.

When diagnosing correlation failures, check that the challenge's `redirect_uri` and the nonce and correlation cookie paths all use `/<path-base>/signin-oidc`. If overriding callbacks, configure the named `MicrosoftIdentityOptions`, not just `OpenIdConnectOptions`: Identity Web copies its cookie builders from the former. Restart and start a fresh sign-in after changes. Remove the former separate OTP application's secrets, callback registrations and deployment configuration once no deployed version uses them; its handler and routes have been removed.

Send users to `/<path-base>/account/signin`. Optional `redirectUri` selects a local destination and `loginHint` can prefill the email address. Encode values and remember that hints in URLs may appear in browser history and logs. A sign-in request alone is not proof of verification; External ID may reuse a valid existing session.

Initial reporting remains anonymous. Each confirmation-page sign-in or registration choice saves the report session and returns to `floodreport/contacts/subscribe` after authentication. If the session owner is already signed in, confirmation sends them directly to the same subscription setup. Setup links an existing contact record or asks for contact details before creating one; it rejects a report owned by another user. Returning owners see a single **Sign in** link and use the same External ID flow to manage their own reports. Signing in does not grant roles; configure the existing app-role assignments and downstream API permissions on the single application.

To test the anonymous confirmation journey, sign in as an MFA-verified admin, open the test page and select **Test confirmation as an anonymous session owner**. This creates or reuses a test report, saves its ID in protected browser session storage, signs out and opens confirmation in the same tab. It writes to the database and publishes the usual report-created message; use a suitable test environment.

### Selective MFA and additional-contact consent

Configure authentication context `c1` and an associated Conditional Access policy requiring MFA for the application. Do not apply a blanket MFA policy to routine public sign-in if that would defeat selective step-up.

| Action | Requirement |
| --- | --- |
| Submit an initial flood report | Anonymous access |
| Return to an owned report; create or edit own contact; add, rename or delete own report media | Signed-in owner; no application MFA step-up |
| Invite up to two additional contacts | Signed-in owner; recipient consent, no application MFA step-up |
| View or change saved additional-contact details | Signed-in owner with `c1`; pending invitations cannot be edited |
| Cancel a pending invitation and delete the additional contact | Signed-in owner with `c1` |
| Delete own contact when that would also delete additional contacts | Signed-in owner with `c1` |
| View other reports' contact details | Admin role, `c1`, and personal-data role; read-only |
| Manage media for other reports | Admin role and `c1` |
| Administrative access to other reports or administrative test functions | Admin role and `c1` |

Without MFA the contacts summary exposes only an additional-contact count, not their saved details. The step-up challenge requests `c1`, rejects switching to a different account and checks the returned `acrs` claim. Missing context leads to access denied rather than a challenge loop. Ownership checks remain in place independently of MFA. The precise sensitivity categories and retention/legal requirements remain subject to data-protection review.

Additional contacts receive a protected invitation valid for three days. Opening the link does not change anything or disclose report/contact details. **Accept** verifies and subscribes the recipient; **Decline** removes their subscription details. The database consumes the invitation once and rejects expired or replayed responses. An unverified additional contact cannot be edited, including after expiry; an MFA-verified owner can cancel the invitation and delete the contact, then add them again. Changing a verified additional contact's email creates a new invitation. Numeric verification is reserved for the legacy owner flow and cannot bypass recipient consent. An invitation does not give report access.

Configure the invitation email template to explain the accept/decline choice and expiry, using the existing `VerifyLink` placeholder. Sending failures are logged and surfaced; a saved contact is not presented as an unsaved contact. If an invitation cannot be sent, the owner can cancel it and add the contact again. Persist and share ASP.NET Core Data Protection keys across application instances and deployments so links remain usable until expiry. Do not log invitation tokens. Invitation expiry is not a promise of automatic deletion; this change does not alter retention jobs.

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

## Address search

Address search uses OS Places by default. Set `FortPublic:Addressing:ApiKey` to an OS Places key and leave either endpoint URL blank to use OS Places for that operation. OS Places postcode results are not restricted by the Dorset search area.

### Custom API settings

Set `AddressSearchUrl` for postcode search and `NearestAddressesUrl` for nearest lookup. Configure each independently under `CustomAddressSearch` or `CustomNearestAddresses`:

- **`QueryParameters`** maps query parameter names to values. Use `{postcode}` for postcode search, `{easting}` and `{northing}` for nearest lookup (British National Grid), and `{searchArea}` for either operation. Values may be static or combine placeholders, e.g. `"point": "{easting},{northing}"`. The app URL-encodes the substituted values. Existing query parameters in the endpoint URL are kept; don't repeat their names in `QueryParameters`. Only the configured parameters are sent.
- **`ApiKeyName`** is required (e.g. `X-API-Key`). **`ApiKeyLocation`** defaults to `Header`; set it to `Query` if required by the provider. Query keys require HTTPS and can appear in infrastructure or provider logs, so prefer headers. Set **`ApiKey`** in the operation's secret configuration if it differs from `FortPublic:Addressing:ApiKey`. If you mix OS Places and a custom API, set a separate custom key so the custom provider does not receive your OS key.
- **`ResultsPointer`** is an [RFC 6901 JSON Pointer](https://www.rfc-editor.org/rfc/rfc6901.html). Use `""` for a root array or `/results` for a wrapped response. **`Fields`** maps the app's fields to pointers evaluated from each result. Pointer property names are case-sensitive; use `~1` for `/` and `~0` for `~` in property names. Postcode search requires `UPRN`, `ConcatenatedAddress`, `Postcode`, `Easting` and `Northing`; the two classification fields are optional. Nearest lookup only requires `Postcode` and accepts a result object or the first item of a result array. Empty arrays are valid; missing or invalid required values are mapping errors.

### Example: Dorset-compatible custom API

Merge this example into user secrets and replace the example URLs and key. These pointers assume the response is a top-level array with PascalCase properties, such as `[{"UPRN":1000123,"ConcatenatedAddress":"1 High Street","Postcode":"DT1 1AA","Easting":369000,"Northing":90500}]`. If your endpoint emits camelCase instead, use the exact names returned on the wire (e.g. `/uprn`, `/concatenatedAddress`, `/postcode`, `/easting`, `/northing`, `/primaryClassification`, `/secondaryClassification`).

```json
{
  "FortPublic": {
    "Addressing": {
      "ApiKey": "YOUR_DORSET_API_KEY",
      "AddressSearchUrl": "https://address-api.example/search",
      "NearestAddressesUrl": "https://address-api.example/nearest",
      "CustomAddressSearch": {
        "QueryParameters": { "query": "{postcode}", "searchArea": "{searchArea}" },
        "ApiKeyName": "X-API-Key",
        "ApiKeyLocation": "Header",
        "ResultsPointer": "",
        "Fields": {
          "UPRN": "/UPRN",
          "ConcatenatedAddress": "/ConcatenatedAddress",
          "Postcode": "/Postcode",
          "Easting": "/Easting",
          "Northing": "/Northing",
          "PrimaryClassification": "/PrimaryClassification",
          "SecondaryClassification": "/SecondaryClassification"
        }
      },
      "CustomNearestAddresses": {
        "QueryParameters": {
          "x": "{easting}", "y": "{northing}", "maxResults": "1", "epsg": "27700", "searchArea": "{searchArea}"
        },
        "ApiKeyName": "X-API-Key",
        "ApiKeyLocation": "Header",
        "ResultsPointer": "",
        "Fields": { "Postcode": "/Postcode" }
      }
    }
  }
}
```

The footer is customizable through the `Branding` section in the web application's configuration. Set `LogoUrl` to an absolute URL to use an externally hosted logo, or to an asset path such as `images/footer-x2.webp` to use a local static asset. `LogoHref` controls the logo link destination, and `OrganisationName` is used in the footer.

The project integrates with the Dorset Council Address API. This is customizable via the `GIS` section in your configuration.

For messaging, the separate `Messaging` project allows you to optionally choose if you want to run the inbox and outbox.

## Further Help

For further help, please reach out to the maintainers or consult the documentation. 
