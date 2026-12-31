# Security Policy

## Reporting a Vulnerability

If you discover a security vulnerability in **Community Monitor**, please report it privately so we can investigate and address it before public disclosure.

Do **not** open a public GitHub issue for security reports.

Instead, report vulnerabilities via either:

1. **GitHub Security Advisories** (preferred once enabled): *Security → Advisories → Report a vulnerability* in this repository.
2. **Email**: `contacto@newbyteslabs.com` with subject line `[SECURITY] Community Monitor — <brief summary>`.

Please include:
- A description of the vulnerability and its potential impact.
- Steps to reproduce or a proof of concept.
- Affected files, endpoints, or configuration (if known).

## Response Timeline

- **Initial acknowledgment**: within 3 business days.
- **Triage & status update**: within 7 business days.
- **Fix & coordinated disclosure**: prioritized by severity (Critical/High fixes released as soon as verified).

## Deployment Security Best Practices

When deploying your own instance or fork:

- Never commit `.env` files or secrets to version control.
- Manage all secrets (`JWT_SECRET`, `POSTGRES_PASSWORD`, cloud credentials, OAuth secrets, API tokens) strictly via a secret manager or runtime environment variables.
- Keep production containers behind TLS using `caddy-docker-proxy` or an equivalent reverse proxy, and avoid exposing database or internal API ports on public network interfaces.
