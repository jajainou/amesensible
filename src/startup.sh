#!/usr/bin/env bash
# Démarre l'API .NET et le frontend Angular, et affiche leurs deux sorties
# dans le même terminal, préfixées par [api] et [site]. Ctrl+C arrête les deux.
# Les conteneurs PostgreSQL et Keycloak sont démarrés au besoin, et laissés actifs.
set -uo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.." || exit 1 # racine du dépôt

api_color='' site_color='' warn_color='' reset=''
if [[ -t 1 && -z "${NO_COLOR:-}" ]]; then
  api_color=$'\e[35m' site_color=$'\e[36m' warn_color=$'\e[33m' reset=$'\e[0m'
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
      echo "${warn_color}$name ne répond pas après 120 s (voir docker compose logs).${reset}" >&2
      return 1
    fi
    sleep 1
  done
  echo "$name est prêt."
}

start_infra() {
  local running service missing=()
  running=$(docker compose ps --services --status running) || return 1
  for service in postgres keycloak; do
    grep -qx "$service" <<<"$running" || missing+=("$service")
  done
  if ((${#missing[@]})); then
    echo "Démarrage des conteneurs : ${missing[*]}"
    docker compose up -d "${missing[@]}" || return 1
  fi
  wait_for PostgreSQL docker compose exec -T postgres pg_isready -h localhost -U amesensible -d amesensible &&
    wait_for Keycloak curl -fs http://localhost:8080/realms/amesensible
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

start_infra || exit 1

# Job control : chaque service a son propre groupe de processus, ce qui permet
# d'arrêter aussi ses enfants (dotnet run -> API, npm -> ng).
set -m
run "${api_color}[api]${reset} " dotnet run --project src/AmeSensible.Api &
pids+=($!)
run "${site_color}[site]${reset}" start_site &
pids+=($!)
set +m

# Si l'un des deux s'arrête, arrêter l'autre.
wait -n "${pids[@]}"
status=$?
echo "${warn_color}Un des deux services s'est arrêté (code $status), arrêt de l'autre.${reset}" >&2
exit "$status"
