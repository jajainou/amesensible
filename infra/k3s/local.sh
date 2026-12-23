#!/usr/bin/env bash
# Déploie ÂmeSensible dans le k3s du poste, installé avec --docker (les images construites ici sont vues par le cluster).
# Usage : sudo infra/k3s/local.sh [--no-build]     Site : http://amesensible.localhost
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/../.."
export KUBECONFIG=${KUBECONFIG:-/etc/rancher/k3s/k3s.yaml}
NS=amesensible-local

BUILD=1
case ${1:-} in
  '') ;;
  --no-build) BUILD= ;;
  *) sed -n '2,3s/^# \{0,1\}//p' "$0" >&2; exit 2 ;;
esac

# Ces mots de passe sont publics : ne jamais les installer sur un autre cluster que celui du poste.
context=$(kubectl config view --minify -o jsonpath='{.clusters[0].cluster.server}')
[[ $context == https://127.0.0.1:* ]] && ! kubectl get namespace amesensible-production >/dev/null 2>&1 ||
  { echo "Ce cluster n'est pas celui du poste de développement ($context)." >&2; exit 1; }

if [[ -n $BUILD ]]; then
  # Une image à la fois, pour ménager la mémoire. Sans attestation (horodatée), une image identique garde son identifiant.
  build() { echo "Image $1…"; docker build -q --provenance=false -t "amesensible/$1:local" "${@:2}" >/dev/null; }
  build keycloak infra/keycloak
  build api -f src/AmeSensible.Api/Dockerfile --target runtime .
  build migrations -f src/AmeSensible.Api/Dockerfile --target migrations .
  build web src/AmeSensible.Site
fi

# Étiquette tirée du contenu : Kubernetes ne redémarre que ce qui a changé.
images=() tags=()
for name in api migrations web keycloak; do
  id=$(docker image inspect -f '{{.Id}}' "amesensible/$name:local")
  tag=local-${id:7:12}
  docker tag "amesensible/$name:local" "amesensible/$name:$tag"
  images+=(--set-string "images.$name=amesensible/$name:$tag")
  tags+=("amesensible/$name:$tag")
done

kubectl create namespace $NS --dry-run=client -o yaml | kubectl apply -f - >/dev/null
# Mots de passe de développement, comme dans appsettings.Development.json et le realm de développement.
kubectl -n $NS create secret generic amesensible-secrets --dry-run=client -o yaml \
  --from-literal=POSTGRES_PASSWORD=amesensible --from-literal=KEYCLOAK_DB_PASSWORD=keycloak \
  --from-literal=KEYCLOAK_ADMIN_PASSWORD=admin --from-literal=KC_BACKEND_CLIENT_SECRET=dev-backend-secret |
  kubectl apply -f - >/dev/null
helm upgrade --install amesensible infra/k3s/chart -n $NS -f infra/k3s/chart/values-local.yaml \
  --set-file realm=infra/keycloak/realm-amesensible.json "${images[@]}" --wait --timeout 10m | grep -E 'STATUS|REVISION'

# Supprime les images des déploiements locaux précédents.
for ref in "${tags[@]}"; do
  docker images --format '{{.Repository}}:{{.Tag}}' "${ref%:*}" | grep ':local-' | grep -vxF "$ref" |
    xargs -r docker rmi >/dev/null 2>&1 || true
done
kubectl -n $NS get pods
echo 'Site : http://amesensible.localhost   Console Keycloak : http://amesensible.localhost/auth/admin (admin / admin)'
