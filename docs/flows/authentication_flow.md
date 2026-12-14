```mermaid
flowchart LR
    A["Anonymous user submits a report"] --> REGISTER{"Initial registration only"}
    REGISTER --> EXISTING["Already got an account? Sign in here"]
    REGISTER --> EMAIL["Verified email: prompt=create"]
    REGISTER --> SOCIAL["Social account: normal provider choices"]
    EXISTING --> SIGNIN["One External ID application and sign-in endpoint"]
    EMAIL --> SIGNIN
    SOCIAL --> SIGNIN
    RETURN["Returning user: single Sign in link, no registration choice"] --> SIGNIN
    SIGNIN --> OWN["Manage own report, contact and media without MFA step-up"]
    OWN --> INVITE["Invite up to two additional contacts without MFA"]
    INVITE --> CHOICE{"Recipient opens protected invitation and chooses"}
    CHOICE --> ACCEPT["Accept: verify and subscribe"]
    CHOICE --> DECLINE["Decline: remove subscription details"]
    OWN --> MFA["Request authentication context c1 when needed"]
    MFA --> EXTRA["View or change other people's contact details"]
    MFA --> ADMIN["Administrative access with Admin role"]
```

The report owner's email is established through the single External ID flow. The initial anonymous confirmation page offers existing-account sign-in, email registration and social registration. Only email registration passes `prompt=create` to request sign-up; whether the tenant skips provider selection requires verification. Other choices and returning-user sign-in omit this prompt. Existing password accounts keep their existing authentication method. No local-account domain hint, second application, OTP route or returning-user choice page is introduced.

Recipient consent is separate from authentication and gives no report access. Invitations expire after three days, require an explicit accept/decline action and are single-use. Deleting the owner's contact also requires MFA if it would delete additional contacts. Exact sensitivity and retention rules remain subject to data-protection review; see [development setup](../DEVELOPING.md#selective-mfa-and-additional-contact-consent).