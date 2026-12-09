# Allowed email domains

Customer sign-up has no domain list. An enabled email one-time passcode provider and an empty extension slot mean any mailbox that can read a code can start sign-up.

## Check whether sign-up is open

1. Go to **Entra ID > External Identities > All identity providers**.
2. Open **Email one-time passcode**. **Configured**, with no domain list, means the provider accepts any domain.
3. Go to **Entra ID > External Identities > User flows** and open the sign-up flow.
4. Open **Identity providers**. **Email one-time passcode** selected, with no domain list, means the flow accepts any domain.
5. Open **Custom authentication extensions**. An empty **Before collecting information from the user** means nothing blocks a domain during sign-up.

**External Identities > External collaboration settings** filters invitations in a workforce tenant. This user flow does not read that list. An empty invitation list does not restrict customer sign-up.

## Set the allow list

This branch answers the check at `POST /api/signup/domains`. The app setting is `AllowedEmailDomains`. Use a comma-separated list, such as `contoso.com, fabrikam.com`. The match is the whole domain, in any case. `contoso.com` does not allow `other.contoso.com`.

An empty setting allows every domain, so this branch can deploy before the list exists. A later deploy that leaves the value empty keeps the list already on the site. Set it in `src/Portal/Web.config` for a local run. In GitHub, set the repository variable `ALLOWED_EMAIL_DOMAINS`. In Azure DevOps, set the plain variable `allowedEmailDomains`. Keep the real domains out of the repo.

Microsoft's setup article is still marked preview. The article is [Create a custom authentication extension for attribute collection](https://learn.microsoft.com/en-us/entra/identity-platform/custom-extension-attribute-collection).

The event is `OnAttributeCollectionStart`. It runs after the person has used the email address as the sign-up identity. It runs before the attribute page. The request puts that email on `data.userSignUpInfo.identities`. `signInType` is `email`. `issuerAssignedId` is the mailbox. A blocked domain can still receive the first code. The endpoint stops account creation. People who already have an account do not go through this event again. The route does not check the caller.

An allowed domain gets this response.

```json
{
  "data": {
    "@odata.type": "microsoft.graph.onAttributeCollectionStartResponseData",
    "actions": [
      {
        "@odata.type": "microsoft.graph.attributeCollectionStart.continueWithDefaultBehavior"
      }
    ]
  }
}
```

Any other domain gets this response.

```json
{
  "data": {
    "@odata.type": "microsoft.graph.onAttributeCollectionStartResponseData",
    "actions": [
      {
        "@odata.type": "microsoft.graph.attributeCollectionStart.showBlockPage",
        "title": "This email domain is not accepted",
        "message": "Use an email address from an approved domain."
      }
    ]
  }
}
```

Register and attach the extension.

1. Go to **Entra ID > External Identities > Custom authentication extensions > Create a custom extension**.
2. Choose the **AttributeCollectionStart** event.
3. Set the target URL to `https://{site-host}/api/signup/domains`.
4. Create the app registration the wizard offers, then select **Create**.
5. Open the extension and select **Grant permission**. Accept the consent for **Receive custom authentication extension HTTP requests**.
6. Open the user flow, then **Custom authentication extensions**.
7. On **Before collecting information from the user**, choose this extension and save.

Sign up with one approved domain and with a mailbox outside the list. The second attempt stops on the block page and does not create a user.

Authenticator MFA is a separate control. See [multi-factor.md](multi-factor.md).
