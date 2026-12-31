# Trademark Policy

This Trademark Policy governs the use of the **Newbytes Labs** name, wordmark, and logo assets in connection with **Community Monitor**.

While the source code of Community Monitor is licensed under the **GNU Affero General Public License v3.0 (AGPL-3.0-or-later)** (see [LICENSE](../LICENSE)), that license grants rights in copyright — **it does not grant a license to use Newbytes Labs trademarks** except as required for reasonable and customary attribution.

## What You Must Do (Required Attribution)

In accordance with [NOTICE](../NOTICE) and AGPLv3 Section 7(b), forks and deployments **must** preserve the factual, nominative attribution:

- `"Powered by Community Monitor by Newbytes Labs · AGPL-3.0"` (or its localized equivalent), linking to the upstream repository and `https://newbyteslabs.com`.

## What You May Not Do

Without prior written permission or a commercial agreement with Newbytes Labs, you may **not**:

1. Use the **Newbytes Labs logo or wordmark** as the operator logo, favicon, app icon, or primary brand of a third-party deployment or fork.
2. Name a fork, service, product, or domain in a way that suggests it is officially operated, endorsed, sponsored, or affiliated with Newbytes Labs.
3. Use Newbytes Labs contact details (`contacto@newbyteslabs.com`, phone numbers, or legal controller information) in a third-party deployment's privacy notice, terms of service, or cookie policy.

## Operator Branding for Deployments

Deployments should configure their own operator identity using environment variables:

- `APP_NAME` / `VITE_APP_NAME` — Application display name
- `APP_COMPANY` / `VITE_APP_COMPANY` — Operating entity / data controller
- `VITE_APP_COMPANY_URL` — Operator website URL
- `VITE_APP_LOGO_URL` — Operator logo URL (leave unset to display the operator name as text)
- `VITE_CONTACT_EMAIL` / `VITE_CONTACT_PHONE` — Operator privacy & legal contact details

## Contact

For trademark permissions, partnership inquiries, or commercial white-label licensing:

- Email: `contacto@newbyteslabs.com`
- Website: https://newbyteslabs.com
