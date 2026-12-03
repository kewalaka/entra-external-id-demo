# Issued tokens

The API returns its own access token and refresh token in the URL fragment. The page stores both in `sessionStorage`. The page sends the access token as `Authorization: Bearer`. This is not a recommended design pattern.

The access token lasts 1 hour. The refresh token lasts 14 days. `POST /api/Account/Refresh` accepts the refresh token from script. The response is a new pair. Each refresh issues another refresh token.

## Script on the site

Any script on this origin can read `sessionStorage`. That script can call the API as that person. A copied refresh token stays valid for up to 14 days after the tab closes. The script has to run while the person is signed in. Examples:

- a value the app renders
- a compromised script dependency
- a browser extension

The response has no `Content-Security-Policy` header.

## Shared computer

The script reads the tokens from the fragment. The script then changes the address to `/#/home`. The browser can keep the fragment in history. Logout clears `sessionStorage`. Logout also revokes the refresh tokens held in memory for that user. The history entry remains after logout. The next person on that computer can open history. That person can reuse a token that is still valid.

This API creates the token in the page. On the `external-id` branch, the Entra refresh token stays on the server. The middleware redeems the authorization code. The middleware then drops that Entra token.

A .NET Framework 4.8 change can stop putting the refresh token in the fragment. A second change on the same framework can stop this API from issuing tokens.
