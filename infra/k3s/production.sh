#!/usr/bin/env bash
# Installe ou met à jour ÂmeSensible, SUR le serveur de production (k3s installé avec --docker).
# Les images amesensible/{api,migrations,web}:<version> et amesensible/keycloak:<version keycloak> doivent déjà y être.
# Usage : infra/k3s/production.sh <version> <version keycloak> [options de helm…]     Voir infra/k3s/README.md
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/../.."
export KUBECONFIG=${KUBECONFIG:-/etc/rancher/k3s/k3s.yaml}
NS=amesensible-production
[[ $# -ge 2 ]] || { sed -n '2,4s/^# \{0,1\}//p' "$0" >&2; exit 2; }
version=$1 keycloak=$2
shift 2

[[ -f production.yaml ]] || { echo 'Créer d’abord production.yaml (infra/k3s/README.md).' >&2; exit 1; }
kubectl -n $NS get secret amesensible-tunnel >/dev/null 2>&1 || grep -q '^tunnel: false' production.yaml ||
  { echo 'Enregistrer d’abord le jeton du tunnel : infra/server.sh tunnel' >&2; exit 1; }
for ref in api:$version migrations:$version web:$version keycloak:$keycloak; do
  docker image inspect "amesensible/$ref" >/dev/null 2>&1 || { echo "Image absente : amesensible/$ref" >&2; exit 1; }
done

# Créé une seule fois : les bases gardent leurs mots de passe. Lu sur l'entrée, donc absent de la liste des processus.
kubectl create namespace $NS --dry-run=client -o yaml | kubectl apply -f - >/dev/null
if ! kubectl -n $NS get secret amesensible-secrets >/dev/null 2>&1; then
  for key in POSTGRES_PASSWORD KEYCLOAK_DB_PASSWORD KEYCLOAK_ADMIN_PASSWORD KC_BACKEND_CLIENT_SECRET; do
    echo "$key=$(openssl rand -hex 32)"
  done | kubectl -n $NS create secret generic amesensible-secrets --from-env-file=/dev/stdin
fi

helm upgrade --install amesensible infra/k3s/chart -n $NS -f infra/k3s/chart/values-production.yaml -f production.yaml \
  --set-file realm=infra/keycloak/realm-amesensible.prod.json \
  --set-string "images.api=amesensible/api:$version,images.migrations=amesensible/migrations:$version" \
  --set-string "images.web=amesensible/web:$version,images.keycloak=amesensible/keycloak:$keycloak" \
  --wait --timeout 5m "$@" | grep -E 'STATUS|REVISION'
kubectl -n $NS get pods
