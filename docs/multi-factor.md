# Authenticator MFA

The email code is the first factor. An authenticator code is a second factor on the Microsoft page, after the email code and before this site sees the person. Enabling a method lets those people register it. A Conditional Access policy is what makes them use it.

Email one-time passcode cannot also be the second factor. SMS is a paid add-on. A passkey is not available to people who sign in with email one-time passcode. Some methods on **Entra ID > Authentication methods > Policies** are not available to external users for self-service.

## Require an authenticator code

1. Open **Microsoft Authenticator**. Under **Enable and Target**, include the same people the Conditional Access policy will include. Under **Configure**, set **Allow use of Microsoft Authenticator OTP** to **Yes**. Save.
2. Open **Software OATH tokens** when you also want a third-party authenticator app. Include the same people. Save. A banner that says software OATH is available to users in scope means this tenant has that method.
3. Go to **Entra ID > Conditional Access > Policies > New policy**.
4. Name the policy, for example `Require authenticator`.
5. Under **Users**, include **All users** or one security group. On **Exclude**, select one admin account that must still be able to sign in.
6. Under **Target resources**, select the portal app only.
7. Under **Grant**, select **Grant access** and **Require multifactor authentication**.
8. Set **Enable policy** to **On**, then select **Create**.

Use a private browser window. An included person gets the email code, then a prompt to register an authenticator app and enter the code from that app. A person outside the included set still finishes with the email code alone.

## Groups

There is no **New users** choice. **All users** covers a sign-up while that account is being created. A security group covers a person only after they are a member. The user flow does not add new customers to a group. A person who is not in the group during sign-up is not covered on that sign-up.

To limit MFA to a chosen set, create a security group, include that group in the method and in the Conditional Access policy, and add each person before the sign-in you want to test.

Microsoft's dynamic group article applies to workforce tenants. An external tenant does not offer dynamic membership. The dynamic membership blade can return 401 with the detail **No access**. Use an ordinary security group and add members by hand.

## Domains

Conditional Access has no email domain condition. The domain allow list decides who may create an account. It does not choose who must use an authenticator. That list is in [allowed-domains.md](allowed-domains.md).

A workforce tenant can build a dynamic group from the mail attribute, for example `user.mail -endsWith "@contoso.com"`. The Conditional Access policy can target that group. An external tenant cannot. A local customer's user principal name uses the tenant domain. A rule on that name does not see the mailbox domain. Membership is calculated after the account exists. The sign-up that creates the account is not in the group yet.

The sign-up extension can block a domain. It cannot assign a group or turn MFA on.
