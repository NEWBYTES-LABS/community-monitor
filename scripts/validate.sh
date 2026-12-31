#!/usr/bin/env bash
# Pre-commit validation gate. Run from repo root: ./scripts/validate.sh
# Must be green before committing.
set -euo pipefail
cd "$(dirname "$0")/.."

step() { printf '\n=== %s ===\n' "$1"; }

step "frontend: lint"
(cd src/frontend && npm run lint)

step "frontend: format"
(cd src/frontend && npm run format:check)

step "frontend: typecheck"
(cd src/frontend && npm run typecheck)

step "frontend: tests"
(cd src/frontend && npx vitest run)

step "backend: format"
(cd src/backend && dotnet format --verify-no-changes)

step "backend: restore (locked)"
(cd src/backend && dotnet restore --locked-mode -v q)

step "backend: build"
(cd src/backend && dotnet build --no-restore -v q --nologo)

step "backend: tests"
(cd src/backend && dotnet test --no-build -v q --nologo)

step "semgrep"
SEMGREP_IMAGE="semgrep/semgrep:1.180.0@sha256:529ee8a277ec8adc5b534d7c74eea0a47e9de21d62852b6ba7ac6ba9566845c3"
SEMGREP_ARGS=(scan --metrics=off --config=p/default --config=p/csharp --config=p/typescript --config=p/dockerfile --error)
if command -v pipx >/dev/null 2>&1; then
  pipx run --spec semgrep==1.180.0 semgrep "${SEMGREP_ARGS[@]}"
elif command -v docker >/dev/null 2>&1; then
  docker run --rm -v "$PWD:/src" -w /src "$SEMGREP_IMAGE" semgrep "${SEMGREP_ARGS[@]}"
else
  echo "ERROR: semgrep requires pipx or docker" >&2
  exit 1
fi

step "docker compose: config"
if command -v docker >/dev/null 2>&1; then
  export GHCR_IMAGE_PREFIX="${GHCR_IMAGE_PREFIX:-ghcr.io/example/community-monitor}"
  export IMAGE_TAG="${IMAGE_TAG:-dev}"
  export POSTGRES_PASSWORD="${POSTGRES_PASSWORD:-placeholder}"
  export JWT_SECRET="${JWT_SECRET:-placeholder}"
  export S3_PUBLIC_ORIGIN="${S3_PUBLIC_ORIGIN:-https://bucket.example.com}"
  docker compose --env-file /dev/null -f src/docker-compose.yml -f src/docker-compose.dev.yml config -q
  docker compose --env-file /dev/null -f src/docker-compose.deploy.yml --profile migrate config -q
  echo ok

  step "docker compose: port exposure"
  dev_json="$(mktemp)"
  deploy_json="$(mktemp)"
  trap 'rm -f "$dev_json" "$deploy_json"' EXIT
  docker compose --env-file /dev/null -f src/docker-compose.yml -f src/docker-compose.dev.yml config --format json > "$dev_json"
  docker compose --env-file /dev/null -f src/docker-compose.deploy.yml --profile migrate config --format json > "$deploy_json"
  python3 - "$dev_json" "$deploy_json" <<'PY'
import json, sys

def ports(f):
    cfg = json.load(open(f))
    return {name: svc.get("ports", []) for name, svc in cfg.get("services", {}).items()}

bad = []

# Deploy + dev stacks may publish only on loopback — caddy-docker-proxy is
# the only public ingress; loopback ports serve local smoke tests.
for file, stack in ((sys.argv[1], "dev"), (sys.argv[2], "deploy")):
    for name, plist in ports(file).items():
        for p in plist:
            ip = p.get("host_ip", "")
            if ip not in ("127.0.0.1", "::1", "localhost"):
                bad.append(f"{stack}:{name} publishes {p.get('published')} on non-loopback '{ip or 'all-interfaces'}'")

if bad:
    print("\n".join(bad), file=sys.stderr)
    sys.exit(1)
print("ok - no unsafe port exposure")
PY
else
  echo "docker missing, skipped"
fi

printf '\nAll checks passed.\n'
