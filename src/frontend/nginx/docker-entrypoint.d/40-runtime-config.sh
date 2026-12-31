#!/bin/sh
set -eu

RUNTIME_DIR="${RUNTIME_CONFIG_DIR:-/tmp/runtime}"
HTML_ROOT="${RUNTIME_HTML_ROOT:-/usr/share/nginx/html}"
KEYS="VITE_APP_NAME VITE_APP_COMPANY VITE_APP_COMPANY_URL VITE_APP_LOGO_URL VITE_LOCALITY_NAME VITE_CONTACT_EMAIL VITE_CONTACT_PHONE VITE_CURRENCY VITE_MAP_DEFAULT_LAT VITE_MAP_DEFAULT_LNG VITE_MAP_DEFAULT_ZOOM VITE_MAP_MIN_ZOOM VITE_MAP_MAX_ZOOM VITE_MAP_COUNTRY VITE_MAP_BOUNDS_WEST VITE_MAP_BOUNDS_SOUTH VITE_MAP_BOUNDS_EAST VITE_MAP_BOUNDS_NORTH VITE_THEME_PRIMARY_COLOR VITE_THEME_SECONDARY_COLOR VITE_MAPBOX_ACCESS_TOKEN VITE_RECAPTCHA_SITE_KEY VITE_CF_BEACON_TOKEN"

mkdir -p "$RUNTIME_DIR"

AWK_LIB='
function init_escapes(   i) {
  for (i = 1; i < 32; i++) ctrl[sprintf("%c", i)] = sprintf("\\u%04x", i)
  ctrl["\177"] = "\\u007f"
}
function json_escape(s,   out, i, c) {
  out = ""
  for (i = 1; i <= length(s); i++) {
    c = substr(s, i, 1)
    if (c == "\\") out = out "\\\\"
    else if (c == "\"") out = out "\\\""
    else if (c == "<") out = out "\\u003c"
    else if (c == ">") out = out "\\u003e"
    else if (c == "&") out = out "\\u0026"
    else if (c in ctrl) out = out ctrl[c]
    else out = out c
  }
  return out
}
function html_escape(s,   out, i, c) {
  out = ""
  for (i = 1; i <= length(s); i++) {
    c = substr(s, i, 1)
    if (c == "&") out = out "&amp;"
    else if (c == "<") out = out "&lt;"
    else if (c == ">") out = out "&gt;"
    else if (c == "\"") out = out "&quot;"
    else if (c == "\047") out = out "&#39;"
    else out = out c
  }
  return out
}
function trim(s) {
  sub(/^[ \t\r\n]+/, "", s)
  sub(/[ \t\r\n]+$/, "", s)
  return s
}
function replace_tokens(s, tokens,   out, rest, tok) {
  out = ""
  rest = s
  while (match(rest, /__(APP_NAME_JSON|APP_NAME|APP_DESCRIPTION|THEME_COLOR|PRICE_CURRENCY)__/)) {
    tok = substr(rest, RSTART, RLENGTH)
    out = out substr(rest, 1, RSTART - 1)
    out = out tokens[tok]
    rest = substr(rest, RSTART + RLENGTH)
  }
  return out rest
}
'

tmp_js="$RUNTIME_DIR/config.js.tmp"
awk -v keys="$KEYS" "$AWK_LIB"'
BEGIN {
  init_escapes()
  n = split(keys, k, " ")
  printf "window.__APP_CONFIG__ = {"
  for (i = 1; i <= n; i++) {
    printf "%s\n  \"%s\": \"%s\"", (i > 1 ? "," : ""), k[i], json_escape(ENVIRON[k[i]])
  }
  printf "\n};\n"
}' > "$tmp_js"
mv "$tmp_js" "$RUNTIME_DIR/config.js"

tmp_html="$RUNTIME_DIR/index.html.tmp"
awk "$AWK_LIB"'
BEGIN {
  init_escapes()
  name = trim(ENVIRON["VITE_APP_NAME"])
  if (name == "") name = "Community Monitor"
  locality = trim(ENVIRON["VITE_LOCALITY_NAME"])
  if (locality != "") {
    description = "Reporta y sigue incidencias urbanas de " locality " en el mapa: baches, alumbrado, basura y más."
  } else {
    description = "Reporta y sigue incidencias urbanas en el mapa: baches, alumbrado, basura y más."
  }
  theme_color = trim(ENVIRON["VITE_THEME_PRIMARY_COLOR"])
  if (theme_color !~ /^#[0-9a-fA-F]{6}$/) theme_color = "#8c52ff"
  currency = toupper(trim(ENVIRON["VITE_CURRENCY"]))
  if (currency !~ /^[A-Z]{3}$/) currency = "USD"
  tokens["__APP_NAME_JSON__"] = json_escape(name)
  tokens["__APP_NAME__"] = html_escape(name)
  tokens["__APP_DESCRIPTION__"] = html_escape(description)
  tokens["__THEME_COLOR__"] = html_escape(theme_color)
  tokens["__PRICE_CURRENCY__"] = json_escape(currency)
}
{
  print replace_tokens($0, tokens)
}' "$HTML_ROOT/index.html" > "$tmp_html"
mv "$tmp_html" "$RUNTIME_DIR/index.html"

NGINX_CONF_DIR="${RUNTIME_NGINX_CONF_DIR:-/etc/nginx/conf.d}"
SECURITY_HEADERS_FILE="$NGINX_CONF_DIR/security-headers.inc"
if [ -f "$SECURITY_HEADERS_FILE" ]; then
  logo_origin="$(awk '
    BEGIN {
      raw = tolower(ENVIRON["VITE_APP_LOGO_URL"])
      sub(/^[ \t\r\n]+/, "", raw)
      sub(/[ \t\r\n]+$/, "", raw)
      if (raw ~ /^https?:\/\/[a-z0-9.-]+(:[0-9]{1,5})?([\/?#]|$)/) {
        match(raw, /^https?:\/\/[a-z0-9.-]+(:[0-9]{1,5})?/)
        origin = substr(raw, RSTART, RLENGTH)
        if (match(origin, /:[0-9]+$/)) {
          port_str = substr(origin, RSTART + 1)
          port = port_str + 0
          if (port < 1 || port > 65535) exit 0
          base = substr(origin, 1, RSTART - 1)
          if ((base ~ /^http:\/\// && port == 80) || (base ~ /^https:\/\// && port == 443)) {
            origin = base
          }
        }
        print origin
      }
    }
  ')"
  if [ -n "$logo_origin" ]; then
    tmp_csp="$SECURITY_HEADERS_FILE.tmp"
    awk -v origin="$logo_origin" '
      {
        if (match($0, /img-src [^;]+;/)) {
          directive = substr($0, RSTART, RLENGTH - 1)
          if (index(" " directive " ", " " origin " ") == 0) {
            $0 = substr($0, 1, RSTART - 1) directive " " origin ";" substr($0, RSTART + RLENGTH)
          }
        }
        print
      }
    ' "$SECURITY_HEADERS_FILE" > "$tmp_csp"
    mv "$tmp_csp" "$SECURITY_HEADERS_FILE"
  fi
fi

echo "$0: wrote $RUNTIME_DIR/config.js and $RUNTIME_DIR/index.html"
