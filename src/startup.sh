#!/usr/bin/env bash
# Démarre l'API .NET et le frontend Angular, et affiche leurs deux sorties
# dans le même terminal, préfixées par [api] et [site]. Ctrl+C arrête les deux.
# PostgreSQL et Keycloak sont ceux du k3s local (sudo infra/k3s/local.sh).
# --phone : sert aussi l'app en HTTPS pour un téléphone du même réseau, préfixe [tel]
#           (PHONE_IP=... pour imposer l'adresse du PC sur ce réseau).
set -uo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.." || exit 1 # racine du dépôt

phone=false
case "${1:-}" in
  '') ;;
  --phone) phone=true ;;
  *)
    echo "Usage : $0 [--phone]" >&2
    exit 2
    ;;
esac

api_color='' site_color='' tel_color='' warn_color='' reset=''
if [[ -t 1 && -z "${NO_COLOR:-}" ]]; then
  api_color=$'\e[35m' site_color=$'\e[36m' tel_color=$'\e[32m' warn_color=$'\e[33m' reset=$'\e[0m'
  # Les sorties passent par un pipe : forcer les couleurs de Node et de .NET.
  export FORCE_COLOR=1 DOTNET_SYSTEM_CONSOLE_ALLOW_ANSI_COLOR_REDIRECTION=1
fi

# run <préfixe> <commande...>
run() {
  local prefix=$1
  shift
  # sed ignore les signaux pour afficher aussi les derniers logs d'arrêt.
  "$@" 2>&1 </dev/null | (trap '' INT TERM; exec sed -u "s/^/$prefix /")
}

start_site() {
  cd src/AmeSensible.Site || return 1
  if [[ ! -d node_modules ]]; then
    npm install || return 1
  fi
  npm start
}

# wait_for <nom> <commande...> : attend que la commande réussisse (120 s max).
wait_for() {
  local name=$1 limit=$((SECONDS + 120))
  shift
  until "$@" >/dev/null 2>&1; do
    if ((SECONDS >= limit)); then
      echo "${warn_color}$name ne répond pas après 120 s (voir kubectl -n amesensible-local get pods).${reset}" >&2
      return 1
    fi
    sleep 1
  done
  echo "$name est prêt."
}

check_infra() {
  export KUBECONFIG=${KUBECONFIG:-/etc/rancher/k3s/k3s.yaml}
  if ! kubectl -n amesensible-local get deploy/keycloak >/dev/null; then
    echo "${warn_color}Déployer d'abord le k3s local : sudo infra/k3s/local.sh${reset}" >&2
    return 1
  fi
  # L'adresse d'un service du cluster est joignable depuis le nœud, donc depuis ce poste.
  local postgres
  postgres=$(kubectl -n amesensible-local get svc postgres -o jsonpath='{.spec.clusterIP}') || return 1
  export ConnectionStrings__AmeSensible="Host=$postgres;Port=5432;Database=amesensible;Username=amesensible;Password=amesensible"
  wait_for PostgreSQL bash -c "</dev/tcp/$postgres/5432" &&
    wait_for Keycloak curl -fs http://amesensible.localhost/auth/realms/amesensible
}

phone_port=4443

# Prépare l'adresse, le certificat et, sous WSL, l'accès depuis le réseau local.
prepare_phone() {
  local system32=/mnt/c/Windows/System32 cert_dir=${XDG_CACHE_HOME:-$HOME/.cache}/amesensible
  local wsl=false ip=${PHONE_IP:-}
  grep -qi microsoft /proc/version && wsl=true
  if [[ -z "$ip" ]] && $wsl; then
    ip=$("$system32/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -Command \
      "(Get-NetIPConfiguration | Where-Object { \$_.IPv4DefaultGateway -and \$_.NetAdapter.Status -eq 'Up' } | Select-Object -First 1).IPv4Address.IPAddress" \
      </dev/null 2>/dev/null | tr -d '\r')
  elif [[ -z "$ip" ]]; then
    ip=$(ip -4 route get 1.1.1.1 | sed -n 's/.* src \([0-9.]*\).*/\1/p')
  fi
  if [[ ! "$ip" =~ ^[0-9]+(\.[0-9]+){3}$ ]]; then
    echo "${warn_color}Adresse du PC introuvable : relancer avec PHONE_IP=192.168.x.x${reset}" >&2
    return 1
  fi

  # Certificat auto-signé, gardé hors du dépôt pour ne l'accepter qu'une fois sur le téléphone.
  phone_cert=$cert_dir/phone-$ip
  if ! openssl x509 -checkend 86400 -noout -in "$phone_cert.crt" >/dev/null 2>&1; then
    mkdir -p "$cert_dir" &&
      (umask 077 && openssl req -x509 -newkey rsa:2048 -nodes -days 365 -subj "/CN=$ip" \
        -addext "subjectAltName=IP:$ip" -addext "extendedKeyUsage=serverAuth" \
        -keyout "$phone_cert.key" -out "$phone_cert.crt" 2>/dev/null) || return 1
  fi

  phone_origin=https://$ip:$phone_port
  phone_listen=$ip
  if $wsl; then
    phone_listen=127.0.0.1 # Windows relaie le réseau local vers WSL (portproxy).
    if ! "$system32/netsh.exe" interface portproxy show v4tov4 </dev/null | tr -d '\r' |
      grep -qE "^${ip//./\\.} +$phone_port +127\.0\.0\.1 +$phone_port *$"; then
      cat <<EOF
${warn_color}À faire une fois, dans un PowerShell administrateur, pour ouvrir l'accès au téléphone :${reset}
  netsh interface portproxy add v4tov4 listenaddress=$ip listenport=$phone_port connectaddress=127.0.0.1 connectport=$phone_port
  New-NetFirewallRule -DisplayName "AmeSensible dev" -Direction Inbound -Protocol TCP -LocalPort $phone_port -RemoteAddress LocalSubnet -Action Allow
EOF
    fi
  fi
}

pids=()
cleanup() {
  trap '' INT TERM HUP
  trap - EXIT
  local pid
  for pid in "${pids[@]}"; do kill -TERM -- "-$pid" 2>/dev/null; done
  # Laisser 10 s pour un arrêt propre, puis forcer.
  for pid in "${pids[@]}"; do
    while kill -0 -- "-$pid" 2>/dev/null; do
      if ((SECONDS >= deadline)); then
        kill -KILL -- "-$pid" 2>/dev/null
        break
      fi
      sleep 0.2
    done
  done
}
trap 'deadline=$((SECONDS + 10)); cleanup' EXIT
trap 'exit 130' INT
trap 'exit 143' TERM HUP

check_infra || exit 1
if $phone; then prepare_phone || exit 1; fi

# Job control : chaque service a son propre groupe de processus, ce qui permet
# d'arrêter aussi ses enfants (dotnet run -> API, npm -> ng).
set -m
run "${api_color}[api]${reset} " dotnet run --project src/AmeSensible.Api &
pids+=($!)
run "${site_color}[site]${reset}" start_site &
pids+=($!)
if $phone; then
  run "${tel_color}[tel]${reset} " node src/phone-proxy.mjs \
    "$phone_listen" "$phone_origin" "$phone_cert.key" "$phone_cert.crt" &
  pids+=($!)
fi
set +m

# Si l'un des services s'arrête, arrêter les autres.
wait -n "${pids[@]}"
status=$?
echo "${warn_color}Un des services s'est arrêté (code $status), arrêt des autres.${reset}" >&2
exit "$status"
