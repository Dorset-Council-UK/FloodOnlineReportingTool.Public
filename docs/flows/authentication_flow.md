```mermaid
flowchart LR
    A["Anonymous user submits a report"] --> EMAIL["Continue with your email address"]
    EMAIL --> SIGNIN["Single External ID sign-in: email OTP for new accounts"]
    SIGNIN --> OWN["Manage own report, contact and media without MFA step-up"]
    OWN --> INVITE["Invite up to two additional contacts without MFA"]
    INVITE --> CHOICE{"Recipient opens protected invitation and chooses"}
    CHOICE --> ACCEPT["Accept: verify and subscribe"]
    CHOICE --> DECLINE["Decline: remove subscription details"]
    OWN --> MFA["Request authentication context c1 when needed"]
    MFA --> EXTRA["View or change other people's contact details"]
    MFA --> ADMIN["Administrative access with Admin role"]
```

The report owner's email is established through the single External ID sign-in flow. Existing password accounts keep their existing authentication method. Email-only registration choices are configured in the tenant user flow, not through a second OTP route or an unverified domain hint.

Recipient consent is separate from authentication and gives no report access. Invitations expire after three days, require an explicit accept/decline action and are single-use. Deleting the owner's contact also requires MFA if it would delete additional contacts. Exact sensitivity and retention rules remain subject to data-protection review; see [development setup](../DEVELOPING.md#selective-mfa-and-additional-contact-consent).