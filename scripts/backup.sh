#!/bin/sh
set -eu

: "${BACKUP_INTERVAL:=86400}" "${BACKUP_KEEP:=14}"
: "${PGHOST:?}" "${PGUSER:?}" "${PGDATABASE:?}" "${PGPASSWORD:?}"

case "$BACKUP_INTERVAL" in
    ''|*[!0-9]*)
        echo "ERROR: BACKUP_INTERVAL must be a positive integer (got '$BACKUP_INTERVAL')." >&2
        exit 1
        ;;
esac
if [ "$BACKUP_INTERVAL" -lt 1 ]; then
    echo "ERROR: BACKUP_INTERVAL must be a positive integer (got '$BACKUP_INTERVAL')." >&2
    exit 1
fi
case "$BACKUP_KEEP" in
    ''|*[!0-9]*)
        echo "ERROR: BACKUP_KEEP must be a non-negative integer (got '$BACKUP_KEEP')." >&2
        exit 1
        ;;
esac

# Multi-line commands arrive base64-encoded (see src/.env.example).
if [ -n "${BACKUP_UPLOAD_CMD_B64:-}" ]; then
    if ! BACKUP_UPLOAD_CMD="$(printf %s "$BACKUP_UPLOAD_CMD_B64" | base64 -d 2>/dev/null)"; then
        echo "ERROR: BACKUP_UPLOAD_CMD_B64 is not valid base64." >&2
        exit 1
    fi
fi

# TRUSTED OPERATOR CONFIG ONLY: BACKUP_UPLOAD_CMD is executed via `sh -c`.

if [ -z "${BACKUP_UPLOAD_CMD:-}" ]; then
    echo "WARNING: BACKUP_UPLOAD_CMD is empty - backups stay on this host only (no off-site copy)." >&2
fi

mkdir -p /backups
rm -f /backups/cm-*.dump.partial
while :; do
    ts="$(date +%Y%m%d-%H%M%S)"
    out="/backups/cm-${ts}.dump"
    # Dump to a temp name, verify it is a readable archive, then publish atomically
    # so retention/upload never see a partial or corrupt file.
    if ! pg_dump -Fc -f "$out.partial" || ! pg_restore -l "$out.partial" >/dev/null; then
        rm -f "$out.partial"
        echo "backup failed or failed verification for $out" >&2
        exit 1
    fi
    mv -f "$out.partial" "$out"
    find /backups -name 'cm-*.dump' -mtime "+${BACKUP_KEEP}" -delete
    if [ -n "${BACKUP_UPLOAD_CMD:-}" ]; then
        sh -c "$BACKUP_UPLOAD_CMD" sh "$out" || echo "upload failed for $out" >&2
    fi
    sleep "$BACKUP_INTERVAL"
done
