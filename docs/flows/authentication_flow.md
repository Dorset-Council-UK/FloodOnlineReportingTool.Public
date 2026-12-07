```mermaid
flowchart LR
    A["Anonymous user submits a report"] --> B{"Sign-in choice"}
    B --> OTP["One-time passcode: light account"]
    B --> FULL["Regular account: full OIDC sign-in"]
    OTP --> OWN["Manage own contact and report"]
    FULL --> OWN
    FULL --> EXTRA["Add up to two additional contacts"]
    EXTRA --> NOTIFY["Additional contacts may receive notifications after email verification"]
    EXTRA --> NOLOGIN["Additional contacts cannot sign in or edit the report"]
```

The report owner's email is established through Azure sign-in. Additional-contact email verification is separate and does not provide report access. The existing additional-contact verification link is not yet implemented.

<!-- TODO: Determine how to assign Public.* and OTP.* roles automatically on first use and ensure they are included in sign-in claims before relying on them to identify account types. -->