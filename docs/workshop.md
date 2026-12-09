# Workshop: turn on email sign-in

The external tenant already exists. This page is the rest of the demo. Do the Entra steps in that tenant, then deploy the `external-id` branch. The branch already sends email sign-in to Entra. It does not need a code change for a particular tenant.

`main` has Microsoft and Google only. The Email button appears after this branch is deployed.

Copy these from the external tenant. Do not put them in the repo.

| Item | Where |
|---|---|
| Tenant ID | **Entra ID > Overview** |
| Subdomain | The label before `.onmicrosoft.com` on the initial domain |
| Authority | `https://{subdomain}.ciamlogin.com/{tenant-id}/v2.0` |
| Site redirect | `https://{site-host}/signin-externalid`, the `externalIdRedirectUri` output from `infra/main.bicep` |
| Local redirect | `https://localhost:44320/signin-externalid` |

The tenant and the site are separate resources. Deleting one does not delete the other.

## 1. Open the external tenant

1. Open [https://entra.microsoft.com](https://entra.microsoft.com).
2. Use the settings icon, then **Directories + subscriptions**.
3. Switch to the external tenant.
4. On **Entra ID > Overview**, copy the **Tenant ID**.

Stay in this directory for every Entra step below. An app registered in the workforce tenant will not accept these customers.

## 2. Confirm email one-time passcode

1. Go to **Entra ID > External Identities > All identity providers**.
2. Open **Email one-time passcode**.
3. Confirm it is enabled for the tenant.

Email one-time passcode is the first factor on this demo. Leave SMS and authenticator off.

## 3. Register the web app

1. Go to **Entra ID > App registrations > New registration**.
2. Name the app so you can find it again, for example `Portal`.
3. Supported account types: this directory only.
4. Select **Register**.
5. Copy the **Application (client) ID**.

Add the platform and the secret:

1. Open **Authentication > Add a platform > Web**.
2. Add both redirect URIs from the table above. They must match exactly, with no trailing slash and no trailing dot.
3. Under **Implicit grant and hybrid flows**, select **ID tokens**.
4. Save.
5. Open **Certificates & secrets > New client secret**. Copy the secret value now. The portal shows it once.
6. Open **API permissions**. Select **Grant admin consent** for the external tenant. Customers in an external tenant cannot consent for themselves.

The app asks for `openid`, `profile`, and `email`. It does not call Microsoft Graph.

## 4. Create the user flow

1. Go to **Entra ID > External Identities > User flows > New user flow**.
2. Name it `PortalSignUpSignIn`.
3. Under **Identity providers**, select **Email accounts**, then **Email one-time passcode**.
4. Under **User attributes**, collect **Display Name** only.
5. Select **Create**.
6. Open the flow, then **Use > Applications > Add application**.
7. Select the app from step 3, then **Select**.

An application can belong to one user flow. `b2c-extensions-app` is created with the tenant. Leave it alone.

## 5. Check the authority

Open this URL with the subdomain and the tenant ID from the table:

```text
https://{subdomain}.ciamlogin.com/{tenant-id}/v2.0/.well-known/openid-configuration
```

A JSON document means the host and the tenant ID are the pair this site will use. The authority setting is the same URL without `/.well-known/openid-configuration`.

## 6. Store the four values

Add these repository secrets. Do not put the secret value in the repo or in this file.

| Secret | Value |
|---|---|
| `EXTERNAL_ID_CLIENT_ID` | Application (client) ID |
| `EXTERNAL_ID_CLIENT_SECRET` | Client secret value |
| `EXTERNAL_ID_AUTHORITY` | The v2.0 authority from step 5 |
| `EXTERNAL_ID_USER_FLOW` | `PortalSignUpSignIn` |

The workflow writes those four values as site settings only when the client ID, the secret, and the authority are all present. An empty set leaves the current site settings in place. Google and Microsoft stay as they are.

For a local rehearsal, put the same four values in `src/Portal/Web.config` and leave them out of git. `PublicBaseUrl` stays `https://localhost:44320`.

## 7. Deploy this branch

1. Open **Actions > Portal > Run workflow**.
2. Choose branch `external-id`.
3. Let **Publish site** and **Stack what-if** finish.
4. Approve the `sandbox` environment for the deployment stack.
5. Approve `sandbox` again for the site package.

The Email button stays disabled until the client ID, the secret, and the authority are on the site. After the second approval, open `https://{site-host}/api/Account/Providers`. `ExternalId` should have `Enabled` set to `true`.

## 8. Walk the sign-in

1. Open the deployed site.
2. Select **Continue with email**.
3. Use an inbox you can read. Enter the code. Submit a display name on the Microsoft page.
4. Home shows `Provider` as `ExternalId`. `Subject` is the Entra object id.

A second sign-in with the same mailbox returns the same user. Microsoft or Google on the same page creates a different user. This sample does not join those accounts.

How the request moves is in [external-id.md](external-id.md). The domain allow list is in [allowed-domains.md](allowed-domains.md). Authenticator MFA is in [multi-factor.md](multi-factor.md).
