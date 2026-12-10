# ÂmeSensible
Le pauvre ou le nécessiteux, ou encore le miséreux, qu'est-ce qui les distingue? La richesse.
L'un est plus riche que l'autre, tous sont plus pauvre que le commun de la société.
Pire encore, leur avenir alimentaire est menacé. Un avenir plus ou moins proche.
Quoi de plus stressant et angoissant? Que fait-on lorsqu'on est sous cette menace?
Quoi penser lorsque le ou les prochains repas ne sont pas garantit? Quel est le sens de la vie si l'on meurt de faim?
Un déséquilibre entre ceux qui ont et ceux qui n'ont pas de quoi se nourrir, se vêtir, se loger, se réchauffer, se laver, se soigner, se protéger, s'éduquer...

Sans vouloir chercher les causes complexes, ÂmeSensible propose de réduire ce déséquilibre ne serait-ce qu'une seule fois pour chaque âme dans le besoin.
L'utilisateur est une âme charitable, sensible, aidant une âme dans le besoin.

## Dans quelle situation utiliser ÂmeSensible?
- Je vois une âme dans le besoin, je sollicite un réseau pour que quelqu'un s'en occupe
- J'ai du surplus à la maison (nourriture, vêtement, etc...) et je ne sais pas quoi en faire
- J'ai des compétences pouvant être utile à une âme dans le besoin
- J'ai seulement envie d'aider une âme dans le besoin

## Fonctionnement
### Abréviations
- AS = Âme Sensible, peut être un particulieur ou un profesionnel
- AB = Âme dans le Besoin, peut être n'importe qui à la condition d'être dans le besoin, non limité à une catégorie ou statut social particulier
- INT = Intermédiaire, peut être un particulier, une entreprise ou une association
- PDD = Point De Distribution (un établissement, un distributeur automatique, etc...)

### Scénarios simplifiés
|#|Cas|Description|
|-|-|-|
|1|![](img/cas_1.png)|AS rencontre AB et apporte son aide sous forme diverse (matérielle ou immatérielle): nourriture, vêtement, produit hygiénique, livre, médicament, couverture, etc...|
|2|![](img/cas_2.png)|INT se charge de distribuer à AB l'aide reçu d'un ou plusieurs AS|
|3|![](img/cas_3.png)|INT se charge de distribuer à AB l'aide reçu d'un ou plusieurs INT|
|4|![](img/cas_4.png)|AB visite un PDD pour recevoir de l'aide|


## Fonctionnalités

| Scénario | Dans l'application |
|-|-|
| AS → AB | Une AS **signale** une AB (position + besoins, sans nom ni photo), ou consulte les AB autour d'elle, **prend en charge** un besoin puis le marque **comblé**. Elle peut aussi remettre directement un de ses dons. |
| AS → INT → AB | Une AS **publie un don** (surplus, objet, compétence). Un INT le **réserve**, l'AS confirme la **remise**, l'INT le **remet** à une AB dont le besoin correspond. |
| INT → INT → AB | Un INT **republie** un don qu'il détient ; un autre INT le réserve et le récupère. Le **parcours du don** (AS ♥ → INT ♥ → INT → AB) est conservé. |
| AB → PDD | Page **publique, sans compte** : les points de distribution autour de soi (carte, horaires, itinéraire). Les INT déclarent et gèrent leurs PDD. |

- **Rapprochement offres / besoins** : dons correspondant à un besoin, besoins correspondant à un don.
- **Vie privée** : position des AB floutée (≈ 100 m) sauf pour qui l'aide ; expiration des signalements après 30 jours sans activité (position exacte effacée).
- **Devenir INT** : demande en ligne, validée par un administrateur (le rôle est attribué dans Keycloak).
- **Langues** : français, anglais, néerlandais, allemand.

## Démarrer en local

Prérequis : .NET 10 SDK, Node 24 + npm ≥ 11, Docker.

```bash
docker compose up -d                       # PostgreSQL + Keycloak (http://localhost:8080)
dotnet tool restore
dotnet ef database update -p src/AmeSensible.Infrastructure -s src/AmeSensible.Api
dotnet run --project src/AmeSensible.Api   # https://localhost:5001/swagger
cd src/AmeSensible.Site && npm install && npm start    # http://localhost:4200
```

Comptes de test (realm `amesensible`) : `dev`/`dev` (AS), `intermediaire`/`intermediaire` (INT), `admin`/`admin` (administrateur).

Tests : `dotnet test src/AmeSensible.slnx` (scénarios Reqnroll), `npm test` et `npm run e2e` dans `src/AmeSensible.Site/` (Vitest, Cucumber + Playwright).

## Déploiement

Trois images : `api`, `migrations` (bundle EF Core exécuté avant l'API) et `web` (Angular servi par nginx, qui relaie `/api` vers l'API et `/auth` vers Keycloak : une seule origine publique).

```bash
cp .env.example .env        # renseigner PUBLIC_URL et tous les secrets
docker compose -f docker-compose.prod.yml up -d --build
```

- Placez un reverse proxy TLS (Caddy, Traefik, load balancer…) devant le port `WEB_PORT` et utilisez l'URL HTTPS dans `PUBLIC_URL`.
- La console d'administration Keycloak n'est pas exposée publiquement (`/auth/admin` → 404) ; y accéder via le réseau interne.
- La CI GitHub Actions construit et teste à chaque PR, et publie les images sur `ghcr.io/<owner>/<repo>/{api,migrations,web}` à chaque push sur `master` (variable `REGISTRY` du `.env`).
