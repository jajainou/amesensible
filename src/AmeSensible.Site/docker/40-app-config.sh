#!/bin/sh
# Writes the runtime configuration of the SPA from environment variables.
set -eu
cat > /usr/share/nginx/html/config.json <<JSON
{
  "keycloak": {
    "url": "${KEYCLOAK_PUBLIC_URL}",
    "realm": "${KEYCLOAK_REALM}",
    "clientId": "${KEYCLOAK_CLIENT_ID}"
  },
  "defaultPosition": { "latitude": ${DEFAULT_LATITUDE}, "longitude": ${DEFAULT_LONGITUDE} }
}
JSON

# The search engines and the link previews need absolute addresses.
sed -i "s|__PUBLIC_URL__|${PUBLIC_URL%/}|g" /usr/share/nginx/html/index.html /usr/share/nginx/html/robots.txt
