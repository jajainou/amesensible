#!/usr/bin/env bash
# Administration de Keycloak et du tunnel, sur le serveur de production (NS=amesensible-local : k3s du poste).
# Les secrets sont demandés au clavier, jamais en argument.
#   infra/server.sh tunnel   enregistre le jeton du tunnel Cloudflare et le démarre
#   infra/server.sh smtp     configure l'envoi des e-mails de Keycloak (validation, mot de passe oublié)
#   infra/server.sh admin    crée un administrateur ÂmeSensible (double authentification obligatoire)
#   infra/server.sh theme    applique l'habillage ÂmeSensible à un realm Keycloak déjà créé
#   infra/server.sh profile  applique les règles des comptes (nom d'utilisateur, e-mail…) du fichier de realm
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."

export KUBECONFIG=${KUBECONFIG:-/etc/rancher/k3s/k3s.yaml}
k() { kubectl -n "${NS:-amesensible-production}" "$@"; }
kcadm() { k exec -i deploy/keycloak -c keycloak -- /opt/keycloak/bin/kcadm.sh "$@"; }
kc_login() {
  # Le mot de passe est lu dans l'environnement du conteneur : il n'apparaît pas sur le serveur.
  k exec -i deploy/keycloak -c keycloak -- sh -c 'KC_CLI_PASSWORD="$KC_BOOTSTRAP_ADMIN_PASSWORD" /opt/keycloak/bin/kcadm.sh config credentials \
    --server http://localhost:8080/auth --realm master --user "$KC_BOOTSTRAP_ADMIN_USERNAME"' </dev/null 2>/dev/null
}
ask() { read -rp "$1 : " "$2"; }
ask_secret() { read -rsp "$1 (la saisie reste invisible) : " "$2"; echo; }

case "${1:-}" in
  tunnel)
    ask_secret 'Jeton du tunnel Cloudflare' token
    # Accepte aussi la commande complète copiée depuis Cloudflare.
    token=${token##* }
    [[ "$token" =~ ^eyJ[A-Za-z0-9+/=_-]+$ ]] || { echo 'Jeton invalide : il commence par « eyJ ».' >&2; exit 1; }
    kubectl create namespace "${NS:-amesensible-production}" --dry-run=client -o yaml | kubectl apply -f - >/dev/null
    k create secret generic amesensible-tunnel --from-env-file=/dev/stdin --dry-run=client -o yaml \
      <<<"TUNNEL_TOKEN=$token" | k apply -f - >/dev/null
    echo 'Jeton enregistré.'
    # Première installation : le tunnel démarrera avec infra/k3s/production.sh.
    k get deploy/cloudflared >/dev/null 2>&1 || exit 0
    k rollout restart deploy/cloudflared
    # Prêt = au moins une connexion établie avec Cloudflare.
    k rollout status deploy/cloudflared --timeout=90s || { k logs --tail 15 deploy/cloudflared; exit 1; }
    ;;
  smtp)
    ask 'Serveur SMTP' host
    ask 'Port (587 = STARTTLS, 465 = SSL)' port
    ask 'Identifiant' user
    ask_secret 'Mot de passe' password
    ask "Adresse d'expéditeur" from
    kc_login
    H=$host P=$port U=$user W=$password F=$from python3 -I -c '
import json, os
e = os.environ
ssl = e["P"] == "465"
print(json.dumps({"smtpServer": {"host": e["H"], "port": e["P"], "from": e["F"], "fromDisplayName": "ÂmeSensible",
    "auth": "true", "user": e["U"], "password": e["W"], "ssl": str(ssl).lower(), "starttls": str(not ssl).lower()}}))' |
      kcadm update realms/amesensible -f -
    echo 'E-mails configurés.'
    ;;
  admin)
    ask "Nom d'utilisateur" user
    ask 'E-mail' email
    kc_login
    password=$(openssl rand -hex 12)
    U=$user E=$email W=$password python3 -I -c '
import json, os
e = os.environ
print(json.dumps({"username": e["U"], "email": e["E"], "emailVerified": True, "enabled": True,
    "requiredActions": ["UPDATE_PASSWORD", "CONFIGURE_TOTP"],
    "credentials": [{"type": "password", "value": e["W"], "temporary": True}]}))' |
      kcadm create users -r amesensible -f -
    kcadm add-roles -r amesensible --uusername "$user" --rolename admin </dev/null
    echo "Mot de passe provisoire (à changer à la première connexion) : $password"
    ;;
  theme)
    # Les fichiers du thème sont dans l'image de Keycloak ; ceci dit au realm de l'utiliser.
    kc_login || { echo 'Keycloak ne répond pas, ou refuse le compte administrateur.' >&2; exit 1; }
    public_url=$(k exec deploy/keycloak -c keycloak -- printenv PUBLIC_URL)
    U=$public_url python3 -I -c '
import json, os
print(json.dumps({"displayName": "ÂmeSensible", "displayNameHtml": "<a href=\"" + os.environ["U"] + "/\">ÂmeSensible</a>",
    "loginTheme": "amesensible", "emailTheme": "amesensible"}))' |
      kcadm update realms/amesensible -f -
    echo 'Habillage appliqué.'
    ;;
  profile)
    kc_login
    python3 -I -c '
import json
realm = json.load(open("infra/keycloak/realm-amesensible.prod.json", encoding="utf-8"))
print(realm["components"]["org.keycloak.userprofile.UserProfileProvider"][0]["config"]["kc.user.profile.config"][0])' |
      kcadm update users/profile -r amesensible -f -
    echo 'Règles des comptes appliquées.'
    ;;
  *)
    sed -n '2,8s/^# \{0,1\}//p' "$0"
    exit 2
    ;;
esac
