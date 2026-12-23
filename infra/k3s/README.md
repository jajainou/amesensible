# ÂmeSensible sur k3s

Un seul chart Helm (`chart/`) pour le poste de développement et la production : PostgreSQL, Keycloak, API (précédée de ses
migrations), site (nginx) et, en production, le tunnel Cloudflare.

```
Internet → Cloudflare (HTTPS) → cloudflared → web (nginx) ─ /api, /sitemap.xml → api ─┐
Poste    → Traefik (amesensible.localhost) ─┘             └ /auth → keycloak ─────────┴→ postgres
```

## Poste de développement

```bash
curl -sfL https://get.k3s.io | INSTALL_K3S_EXEC="--docker --write-kubeconfig-mode 644" sh -   # une fois
sudo infra/k3s/local.sh               # construit les images et déploie ; --no-build pour redéployer seulement
```

- Site : http://amesensible.localhost (comptes `dev`, `intermediaire` et `admin`, mot de passe = identifiant).
- Console Keycloak : http://amesensible.localhost/auth/admin (`admin` / `admin`).
- Sous WSL2, Windows n'atteint le cluster que par un vrai port : ouvrir 127.0.0.1:80 avec
  `kubectl port-forward -n kube-system svc/traefik 80:80 --address 127.0.0.1` (à garder ouvert, ou en service systemd ; demande `socat`
  sur le poste s'il échoue).
- Base (`amesensible` / `amesensible`) : port 5432 de l'adresse donnée par `kubectl -n amesensible-local get svc postgres`,
  joignable depuis le poste ; ou `kubectl -n amesensible-local exec -it deploy/postgres -- psql -U amesensible`.
- Le realm n'est importé qu'à sa création. Tout remettre à zéro, base comprise :
  `kubectl delete namespace amesensible-local`, puis `local.sh`.

Pour développer avec rechargement à chaud, au choix :

- `src/startup.sh` : API et site sur le poste, PostgreSQL et Keycloak du cluster ;
- `npm run start:k3s` dans `src/AmeSensible.Site` : site sur le poste, API du cluster.

Ouvrir alors http://amesensible.localhost:4200 et non `localhost:4200` : le navigateur bloquerait les cookies de Keycloak,
servi par un autre site.

## Production

Namespace `amesensible-production`. Sur le serveur, dans une copie du dépôt (au moins `infra/`) :

1. Écrire `production.yaml` à la racine de cette copie (jamais dans Git) :

   ```yaml
   publicUrl: https://example.org
   # Facultatif : console Keycloak à son adresse, qui DOIT être protégée (Cloudflare Access, VPN…).
   # La donner aussi au realm master : kcadm.sh update realms/master -s attributes.frontendUrl=<cette adresse>
   keycloakAdminUrl: https://keycloak.example.org/auth
   ```

   Sans tunnel Cloudflare : `tunnel: false`, et un proxy TLS vers le service `web`.
2. `infra/server.sh tunnel` : enregistre le jeton du tunnel. Chez Cloudflare, le domaine mène à `http://web:80` et
   l'adresse de la console à `http://keycloak:8080`.
3. Construire les images `amesensible/{api,migrations,web}:<version>` et `amesensible/keycloak:<version keycloak>`
   (commandes dans `local.sh`), ou les envoyer par `docker save | ssh … docker load`.
4. `infra/k3s/production.sh <version> <version keycloak>`. Les mots de passe sont créés au premier passage, puis jamais
   changés. Si la nouvelle version ne démarre pas, l'ancienne reste en ligne.

Administration : `infra/server.sh` (e-mails, administrateurs, thème, règles des comptes).

### Sauvegarder et restaurer

```bash
k() { kubectl -n amesensible-production "$@"; }
for db in amesensible keycloak; do k exec deploy/postgres -- pg_dump -U amesensible -Fc $db > $db.dump; done

k scale deploy api keycloak --replicas=0        # la base ne doit plus être utilisée
for db in amesensible keycloak; do
  k exec -i deploy/postgres -- pg_restore -U amesensible -d $db --clean --if-exists --exit-on-error --single-transaction < $db.dump
done
k scale deploy api keycloak --replicas=1
```

Le volume survit à `helm uninstall` et à la suppression du namespace (`reclaimPolicy: Retain`).
