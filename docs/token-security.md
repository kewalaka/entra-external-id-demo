# Token security

This change moves portal authentication off bearer tokens in the browser and onto an HttpOnly session cookie.

## Problem

Login used to put portal access and refresh tokens in the URL fragment. The page stored them in `sessionStorage` and sent `Authorization: Bearer` on API calls. Any script on the origin could read those values. A refresh token stayed valid for 14 days. The fragment could remain in browser history after logout.

## What we changed

Sign-in still starts at `GET /api/Account/Login` with Google or Microsoft through OWIN. When the IdP callback finishes, the server creates the user record, signs in the application cookie, signs out the short-lived external cookie, and redirects to `/#/home`. The redirect has no tokens.

The application cookie is `.Portal.App`. It is HttpOnly, uses a 14 day sliding expiration, and is the only credential the page needs for the API.

The page calls the API with `fetch` and `credentials: "same-origin"`. It does not use `sessionStorage` for auth.

`RefreshTokenStore` still records server-side refresh sessions per user when they sign in. Those values are not sent to the client. Logout calls `RefreshTokenStore.RevokeUser` and clears the application cookie.

`POST /api/Account/Refresh` returns HTTP 410. Clients must sign in again if the cookie expires.

`POST /api/Account/Logout` requires the `X-Portal-Csrf` header. `GET /api/Account/UserInfo` returns a `csrf` field when the session is valid.

`Web.config` adds a `Content-Security-Policy` header for this origin.

We removed `AccessTokens` and OAuth bearer middleware. The API host authentication filter uses `ApplicationCookie` only.

Login now requires `response_type=session`. The old `response_type=token` flow is gone.

## Files

- `src/Portal/Startup.cs`: application cookie middleware.
- `src/Portal/Controllers/AccountController.cs`: session login, CSRF on logout, retired refresh.
- `src/Portal/Auth/CsrfTokens.cs`: per-user CSRF tokens in memory.
- `src/Portal/Scripts/app.js`: cookie-based API calls.
- `src/Portal/Web.config`: CSP header.
- `docs/issued-tokens.md`: notes the previous design and the current model.

## Test on Windows

1. Configure Google or Microsoft client id and secret in `Web.config` or site settings.
2. Start the Portal project under IIS Express at `https://localhost:44320/`.
3. Sign in with a configured provider.
4. Confirm the address bar shows `/#/home` with no `access_token` or `refresh_token` in the hash.
5. Confirm the profile loads.
6. Sign out and confirm sign-in appears again.
7. Open devtools Application cookies and confirm `.Portal.App` is present after sign-in and gone after sign-out.

## Scaling

Users, refresh sessions, and CSRF tokens are in memory. An app pool restart clears them. Multiple instances without a shared store still need session affinity or external session storage.

## Entra external-id

Complete Entra sign-in the same way after the IdP callback on the server. Do not return portal tokens in the fragment on that branch.