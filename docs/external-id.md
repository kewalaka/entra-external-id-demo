# External ID on this branch

This branch adds email sign-in as a second OWIN provider. This intentionally illustrates an issue, not a recommended design approach. After Entra accepts the person, this API still issues its own access token and refresh token. The browser does not call `ciamlogin.com`.

`main` has Google only. This branch is `external-id`.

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

Google sign-in is still available. A person who uses both gets two users. This branch does not join those users. To join them, the person signs in with the existing account first, then proves the new mailbox. Do not merge two accounts because the email addresses match.

## Risks of the current approach

This intentionally illustrates an issue, not a recommended design approach.

The page stores both tokens in `sessionStorage` and sends the access token on each API call. `POST /api/Account/Refresh` accepts the refresh token from script and returns a new pair. This sample does not send an agency header.

### Script on the site

Any script on this origin can read `sessionStorage` and call the API as that person. This sample accepts the refresh token for 14 days. Each refresh issues another refresh token. Closing the tab does not end that access after the token has been copied. The script has to run while the person is signed in. That can be a value the app renders, a compromised script dependency, or a browser extension. The copy does not require a new Entra sign-in. The page has no `Content-Security-Policy` header.

### Shared computer

The tokens are in the fragment before the script changes the address to `/#/home`. The fragment can remain in browser history. Logout clears `sessionStorage`. In this sample, logout also revokes the refresh tokens held in memory. Logout does not delete the history entry. The next person on that computer can open history and reuse a token that is still valid.

The Entra refresh token stays on the server. The middleware redeems the authorization code and drops the Entra token. The token in the page is one this API created. Email sign-in changes who proved they can read the mailbox.

### Mailbox

Email one-time passcode shows that the person can read that address now. It does not show that they still work for the partner. Disabling the person in the partner tenant leaves this session active. This branch has no domain allowlist. Any mailbox that can receive the code can register. A shared mailbox can register. A forward can register.

### Second account

The Google subject and the Entra `oid` are different keys. Email sign-in after a Google sign-in creates a new user with no agencies and no roles from the first sign-in.

### Employer tenant

The Email button keeps the browser on this API and on the external tenant. It does not show the workforce "Approval required" page. A Microsoft work-account button would. This branch does not add that button.

### Second factor

Email one-time passcode is the first factor. It cannot be the second factor as well. Passkeys are unavailable when email one-time passcode is the first factor. An authenticator app can be required in the external tenant later. This project does not turn that on.

Removing the refresh token from the fragment, and replacing the tokens this API issues, can both be done on .NET Framework 4.8. This branch only adds the provider.
