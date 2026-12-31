# Contributing to Community Monitor

Thank you for your interest in contributing to **Community Monitor**! This document outlines how to contribute code, documentation, and bug reports.

## Code Policy

- **Source code, identifiers, filenames, comments, and commit messages** must be written in **English**.
- **User-facing UI text** must be localized via `src/frontend/src/locales/es/` and `src/frontend/src/locales/en/`.
- **Do not hardcode** operator-specific values (organization names, logos, contact emails/phones, city names, coordinates, or country codes) in source code or compose defaults. Use environment variables (`VITE_*` for frontend runtime config, standard env vars for backend).
- **Keep upstream attribution intact**: do not remove or obscure the `UPSTREAM_ATTRIBUTION` credit in the UI or legal notices.

## Development Workflow

1. Fork the repository on GitHub and clone your fork.
2. Create a feature branch from `main`.
3. Make your changes and add/update tests covering your logic.
4. Run the pre-commit validation gate before committing:

   ```bash
   ./scripts/validate.sh
   ```

   This runs frontend lint/format/typecheck/tests, backend `dotnet format`/build/tests, Semgrep, and `docker compose config`.

5. Open a Pull Request targeting `main` and fill out the PR checklist.

## Contributor License Agreement (CLA)

By submitting a Pull Request or any other contribution to this repository, you agree that:

1. You have the legal right to submit the contribution (it is your original work, or you have permission to submit it under these terms).
2. Your contribution is licensed to the project and all recipients under the **GNU Affero General Public License v3.0 or later (AGPL-3.0-or-later)** (including the Additional Permissions in [NOTICE](./NOTICE)).
3. You grant **Newbytes Labs** a perpetual, worldwide, non-exclusive, royalty-free, irrevocable copyright license to reproduce, prepare derivative works of, publicly display, publicly perform, sublicense, and distribute your contribution under the AGPL-3.0-or-later **and** under separate commercial white-label licenses offered by Newbytes Labs.

If you do not agree to these terms, please do not submit a Pull Request. You may still fork and use the software under the AGPL-3.0 terms in [LICENSE](./LICENSE).

## Reporting Bugs & Suggesting Features

Use the GitHub issue templates in `.github/ISSUE_TEMPLATE/`. For **security vulnerabilities**, do **not** open a public issue — follow [SECURITY.md](./SECURITY.md).
