# Issued tokens

This branch removed portal-issued bearer tokens from the browser.

## Before

The API returned its own access token and refresh token in the URL fragment. The page stored both in `sessionStorage`. The page sent the access token as `Authorization: Bearer`.

## Now

After Google or Microsoft sign-in completes on the server, the portal signs in an HttpOnly application cookie (`.Portal.App`). The redirect goes to `/#/home` with no tokens in the URL. The page calls the API with `credentials: "same-origin"` and does not attach bearer headers.

Server-side refresh records remain in `RefreshTokenStore` for logout revocation. They are not passed to script. `POST /api/Account/Refresh` is retired (HTTP 410).

`POST /api/Account/Logout` requires the `X-Portal-Csrf` header. The token is returned from `GET /api/Account/UserInfo`.

`Content-Security-Policy` is set in `Web.config` for this origin.

## Scaling

Users and refresh sessions are still in memory. A restart clears them. Multiple instances without a shared session store still need affinity or an external store.

## `external-id`

When Entra External ID lands, complete sign-in the same way: establish the application cookie on the server after the IdP callback. Do not return portal tokens in the fragment.