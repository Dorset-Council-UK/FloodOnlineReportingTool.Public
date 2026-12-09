```mermaid
flowchart LR
    A["Anonymous user submits a report"] --> B{"Sign-in choice"}
    B --> OTP["One-time passcode sign-in"]
    B --> ACCOUNT["Account sign-in"]
    OTP --> OWN["Add own contact and media"]
    ACCOUNT --> OWN
    OWN --> MFA["Verify identity using authentication context c1"]
    MFA --> EXTRA["Add up to two additional contacts or edit contacts and existing media"]
    EXTRA --> NOTIFY["Additional contacts may receive notifications after email verification"]
    EXTRA --> NOLOGIN["Additional contacts cannot sign in or edit the report"]
```

The report owner's email is established through Azure sign-in. Both sign-in routes require the c1 authentication context for contact management and editing existing media. Additional-contact email verification is separate and does not provide report access. The existing additional-contact verification link is not yet implemented.