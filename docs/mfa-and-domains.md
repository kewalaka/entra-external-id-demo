# Email domains and one MFA method

Do this in the external tenant, after the user flow and the app exist. Keep tenant names, domains, and secrets out of the repo.

## New users and MFA

A method can be allowed for a group. MFA can be required for a group. There is no **New users** choice on either blade.

**All users** is the choice that covers a sign-up while that account is being created. A group covers a person only after they are a member. The user flow does not add new customers to a group. A person who is not in the group during sign-up is not covered on that sign-up.

To limit MFA to a chosen set, create a security group, target the policy at that group, and add each person before the sign-in you want to test. To cover every sign-up from the moment you turn the policy on, include **All users** and exclude one break-glass admin.

## Check whether email one-time passcode is open

Customer sign-up has no domain box. An enabled provider and an empty extension slot mean any mailbox that can read a code can start sign-up.

1. Go to **Entra ID > External Identities > All identity providers**.
2. Open **Email one-time passcode**. **Configured** with no domain list means the provider itself is not limited to named domains.
3. Go to **Entra ID > External Identities > User flows** and open the sign-up flow.
4. Open **Identity providers**. **Email one-time passcode** selected, with no domain list, means the flow accepts any domain.
5. Open **Custom authentication extensions**. An empty **Before collecting information from the user** means nothing blocks a domain during sign-up.

**External Identities > External collaboration settings** is a different control. Its allow list and block list apply to invitations. This user flow does not read that list. An empty invitation list does not mean customer sign-up is restricted.

## Allow two domains

Microsoft's article for this extension is still marked preview: [Create a custom authentication extension for attribute collection](https://learn.microsoft.com/en-us/entra/identity-platform/custom-extension-attribute-collection).

The event is `OnAttributeCollectionStart`. It runs after the person has used the email address as the sign-up identity, and before the attribute page. The request includes that email. A blocked domain can still receive the first code. The extension stops account creation. People who already have an account do not go through this event again.

Host a public HTTPS endpoint. The Microsoft article uses an Azure Function. The function reads `data.userSignUpInfo.identities`. It uses the entry whose `signInType` is `email`. The mailbox is `issuerAssignedId`. Compare the domain, in lower case, with the two domains you chose.

For an allowed domain, return:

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

For any other domain, return:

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

Register and attach it:

1. Go to **Entra ID > External Identities > Custom authentication extensions > Create a custom extension**.
2. Choose the **AttributeCollectionStart** event.
3. Set the target URL to the function URL.
4. Create the app registration the wizard offers, then **Create**.
5. Open the extension and select **Grant permission**. Accept the consent for **Receive custom authentication extension HTTP requests**.
6. Open the user flow, then **Custom authentication extensions**.
7. On **Before collecting information from the user**, choose this extension and save.

Sign up with one approved domain and with a mailbox outside the list. The second attempt stops on the block page and does not create a user.

## Require one MFA method

Allowing a method and requiring MFA are separate. **Entra ID > Authentication methods > Policies** shows the allow list. **Enabled** and a target of **All users** mean those people may register the method. It does not make them use it.

On the same page, a note says some listed methods are not available to external users for self-service. For this email one-time passcode flow, the second factor to use is an authenticator code. Email one-time passcode cannot also be the second factor. Leave SMS off unless you intend to pay for it. A passkey is not available to people who sign in with email one-time passcode.

1. Open **Microsoft Authenticator**. Under **Enable and Target**, include the same users the Conditional Access policy will include. Under **Configure**, set **Allow use of Microsoft Authenticator OTP** to **Yes**. Save.
2. Open **Software OATH tokens** if you also want a third-party authenticator app. Include the same users. Save. A banner that says software OATH is available to users in scope means this tenant has that method.
3. Go to **Entra ID > Conditional Access > Policies > New policy**.
4. Name it so the workshop can find it, for example `Require authenticator`.
5. Under **Users**, include **All users** or the chosen group. On **Exclude**, select one break-glass admin.
6. Under **Target resources**, select the portal app only.
7. Under **Grant**, select **Grant access** and **Require multifactor authentication**.
8. Set **Enable policy** to **On**, then **Create**.

Use a private browser window. An included user gets the email code, then a prompt to register an authenticator app and enter the code from that app. A user outside the included set still finishes with the email code alone.
