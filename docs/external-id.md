# External ID on this branch

This branch adds email sign-in beside the Microsoft and Google buttons. After Entra accepts the person, this API issues its own access token and refresh token. The browser does not call `ciamlogin.com`. [issued-tokens.md](issued-tokens.md) describes the token handoff. The click path for the workshop is in [workshop.md](workshop.md). The domain allow list is in [allowed-domains.md](allowed-domains.md). Authenticator MFA is in [multi-factor.md](multi-factor.md).

## What you configure in Entra

Use the external tenant.

1. Turn on email one-time passcode.
2. Create a sign-up and sign-in user flow that uses email one-time passcode. Name it `PortalSignUpSignIn`. Collect the display name only.
3. Register an app on the Web platform. Add these redirect URIs.
   - `https://localhost:44320/signin-externalid`
   - the `externalIdRedirectUri` output from `infra/main.bicep`
4. Create a client secret. Enable ID tokens for the Web platform.
5. Add the app to the user flow.

Set the authority to this value.

```text
https://{subdomain}.ciamlogin.com/{tenant-id}/v2.0
```

## What you configure in this repo

Set these keys in `src/Portal/Web.config`, or in the App Service settings the Bicep file writes.

| Key | Value |
|---|---|
| `ExternalIdClientId` | Application (client) ID |
| `ExternalIdClientSecret` | The secret |
| `ExternalIdAuthority` | The v2.0 authority above |
| `ExternalIdUserFlow` | `PortalSignUpSignIn`, or empty when the app is on one flow |
| `PublicBaseUrl` | `https://localhost:44320` on your machine. The Bicep file sets the Azure host. |
| `AllowedRedirectOrigins` | The site origin, with no path |

The Email button stays disabled until the client id, the secret, and the authority are set. The page calls `GET /api/Account/Providers`.

## One sign-in

1. The page sends the browser to `/api/Account/Login?provider=ExternalId&response_type=token&client_id=self&redirect_uri=https://localhost:44320/`.
2. `AccountController` checks the provider, `client_id=self`, and the redirect origin. It then challenges the OWIN middleware named `ExternalId`.
3. `Startup.ConfigureIdentityProviders` sends the browser to the authority with an authorization code and PKCE. The code verifier and the client secret stay on the server. When `ExternalIdUserFlow` is set, the request includes `p` set to that flow name.
4. The person enters an email address, receives a code, and submits the requested name on the Microsoft page.
5. Entra sends the browser to `/signin-externalid` with the authorization code. The middleware redeems the code and reads the ID token.
6. `SecurityTokenValidated` stores the Entra object id, `oid`, as the subject. It reads the email from `email` or `preferred_username`. A token with no `oid` returns the browser to `/#/signin?error=missing-oid`.
7. The browser returns to `/api/Account/Login` with the external cookie. The API finds or creates an in-memory user. The key is `ExternalId` plus that `oid`. The API then redirects to `/#access_token=...&refresh_token=...&token_type=bearer&expires_in=3600`.
8. `Scripts/app.js` copies both tokens into `sessionStorage`, replaces the address with `/#/home`, and calls `/api/Account/UserInfo` with `Authorization: Bearer`.

Home shows `Provider` as `ExternalId`. `Subject` is the Entra object id. That value is the stable key. The email is a label.

Microsoft and Google sign-in stay on the same page. A person who uses more than one provider gets a separate user for each one. This branch does not join those users. Do not merge two accounts because the email addresses match.

## Email one-time passcode

### Mailbox

The code proves the person can read that mailbox now. The code does not prove they still work for the partner. A disable in the partner tenant leaves this session active. This branch does not check the email domain. A shared mailbox can register. A forward can register.

### Second account

The Google subject and the Entra `oid` are different keys. Email sign-in after a Google sign-in creates a new user with no agencies and no roles from the first sign-in.

### Employer tenant

The Email button keeps the browser on this API and on the external tenant. It does not show the workforce "Approval required" page. The Microsoft button on the same page uses the common Microsoft endpoint. A work account in a tenant that blocks user consent can still see that page. A personal Microsoft account does not.

### Second factor

Email one-time passcode is the first factor. It cannot be the second factor. These users cannot register a passkey. SMS can be a second factor. SMS is a paid add-on.

A time-based one-time password from Microsoft Authenticator can be a second factor on the Microsoft-hosted sign-in page. [Microsoft Learn](https://learn.microsoft.com/en-us/entra/external-id/customers/concept-multifactor-authentication-customers) says this method becomes generally available at the end of November 2026. The same page says rollout finishes in early December 2026. That note was still on the page on 4 December 2026. The native authentication API has no time-based one-time password method. This project does not turn that method on.

This branch only adds the provider.
