#!/usr/bin/env bash
# Post-deploy smoke test.
#
# Env:
#   BASE_URL        target (default http://localhost:18091)
#   RESOLVE_IP      if set, pin the BASE_URL host to this IP (curl --resolve) so
#                   the origin is tested directly, bypassing CDN/DNS
#   SMOKE_ATTEMPTS  health-wait attempts (default 24)
#   SMOKE_INTERVAL  seconds between attempts (default 5)
#   SMOKE_INSECURE  1 = skip TLS verification (-k); default 0
set -euo pipefail

BASE_URL="${BASE_URL:-http://localhost:18091}"
BASE_URL="${BASE_URL%/}"
RESOLVE_IP="${RESOLVE_IP:-}"
SMOKE_ATTEMPTS="${SMOKE_ATTEMPTS:-24}"
SMOKE_INTERVAL="${SMOKE_INTERVAL:-5}"
SMOKE_INSECURE="${SMOKE_INSECURE:-0}"

fail() { echo "SMOKE FAIL [$BASE_URL${RESOLVE_IP:+ via $RESOLVE_IP}]: $*" >&2; exit 1; }

CURL=(curl -sS --max-time 10 --proto '=http,https')
if [ "$SMOKE_INSECURE" = "1" ]; then
    CURL+=(-k)
fi
if [ -n "$RESOLVE_IP" ]; then
    hostport="${BASE_URL#*://}"
    hostport="${hostport%%/*}"
    host="${hostport%%:*}"
    CURL+=(--resolve "$host:443:$RESOLVE_IP" --resolve "$host:80:$RESOLVE_IP")
    if [ "$hostport" != "$host" ]; then
        CURL+=(--resolve "$host:${hostport##*:}:$RESOLVE_IP")
    fi
fi

TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

# On a 3xx: follow (bounded) to tell a redirect loop from a plain redirect.
redirect_fail() {
    local url="$1" code="$2" loc rc=0
    loc="$(awk 'tolower($1)=="location:" {print $2}' "$TMP/headers" | tr -d '\r' | tail -n1)"
    "${CURL[@]}" -L --max-redirs 10 -o /dev/null "$url" 2>/dev/null || rc=$?
    if [ "$rc" = "47" ]; then
        fail "$url: redirect loop (HTTP $code -> ${loc:-?}, >10 hops) — check CDN SSL mode (e.g. Cloudflare 'Flexible' with origin HTTPS redirect; use 'Full (strict)')"
    fi
    fail "$url: unexpected redirect HTTP $code -> ${loc:-<no Location>}"
}

# request PATH [curl args...] -> sets CODE; body in $TMP/body, headers in $TMP/headers
request() {
    local url="$BASE_URL$1"
    shift
    : > "$TMP/body"
    : > "$TMP/headers"
    CODE="$("${CURL[@]}" -o "$TMP/body" -D "$TMP/headers" -w '%{http_code}' "$@" "$url" 2>"$TMP/err")" || true
    CODE="${CODE:-000}"
    case "$CODE" in
        3??) redirect_fail "$url" "$CODE" ;;
    esac
}

is_2xx() { case "$1" in 2??) return 0 ;; *) return 1 ;; esac; }

echo "SMOKE target: $BASE_URL${RESOLVE_IP:+ (pinned to $RESOLVE_IP)}"

ready=0
last=""
for ((i = 1; i <= SMOKE_ATTEMPTS; i++)); do
    request /api/healthz
    if is_2xx "$CODE" && grep -qi 'healthy' "$TMP/body"; then
        ready=1
        break
    fi
    last="HTTP $CODE $(head -c 300 "$TMP/err" | tr '\n' ' ')"
    sleep "$SMOKE_INTERVAL"
done
[ "$ready" = "1" ] || fail "api /healthz never became healthy after $SMOKE_ATTEMPTS attempts (last: $last)"

request /
is_2xx "$CODE" || fail "web / returned HTTP $CODE"
cp "$TMP/headers" "$TMP/root-headers"

request /api/public/reports
if ! is_2xx "$CODE" || ! grep -q '\[' "$TMP/body"; then
    fail "public reports (HTTP $CODE)"
fi

request /api/public/categories
if ! is_2xx "$CODE" || ! grep -q 'electricity' "$TMP/body"; then
    fail "public categories (HTTP $CODE)"
fi

request /api/admin/reports
[ "$CODE" = "401" ] || fail "admin endpoint unauthenticated expected 401 got $CODE"

request /api/auth/login -X POST -H 'Content-Type: application/json' \
    -d '{"identifier":"nobody@x.mx","password":"wrong-pass-1"}'
[ "$CODE" = "401" ] || [ "$CODE" = "429" ] || fail "bad login expected 401/429 got $CODE"

grep -qi '^x-content-type-options:[[:space:]]*nosniff' "$TMP/root-headers" || fail "missing nosniff"
grep -qi '^content-security-policy' "$TMP/root-headers" || fail "missing CSP"

echo "SMOKE OK: $BASE_URL${RESOLVE_IP:+ (via $RESOLVE_IP)}"
