# CLAUDE.md

Ce fichier guide Claude Code (claude.ai/code) lors du travail sur ce dépôt.

## 1. Contexte du projet

**ÂmeSensible** est une application solidaire qui met en relation des personnes souhaitant aider avec des personnes dans le besoin, afin de réduire — ne serait-ce qu'une fois — le déséquilibre entre ceux qui ont et ceux qui n'ont pas de quoi se nourrir, se vêtir, se loger, se soigner, etc.

### Langage métier (Ubiquitous Language)

| Abréviation | Terme | Terme code (EN) | Définition |
|-------------|-------|-----------------|------------|
| AS | Âme Sensible | `SensitiveSoul` | Particulier ou professionnel qui apporte son aide |
| AB | Âme dans le Besoin | `SoulInNeed` | Toute personne dans le besoin, sans restriction de catégorie ou statut social |
| INT | Intermédiaire | — | Particulier, entreprise ou association qui redistribue l'aide |
| PDD | Point De Distribution | — | Établissement, distributeur automatique, etc. où l'AB reçoit de l'aide |

Utiliser ces termes de manière cohérente dans le code, les scénarios BDD et l'UI.

### Scénarios métier principaux

1. **AS → AB** : l'AS rencontre l'AB et apporte une aide matérielle ou immatérielle (nourriture, vêtement, hygiène, livre, médicament, couverture, compétence…).
2. **AS → INT → AB** : un INT distribue à l'AB l'aide reçue d'un ou plusieurs AS.
3. **INT → INT → AB** : un INT distribue à l'AB l'aide reçue d'un ou plusieurs autres INT.
4. **AB → PDD** : l'AB se rend à un PDD pour recevoir de l'aide.

Cas d'usage déclencheurs : signaler une AB à un réseau, donner un surplus (nourriture, vêtements…), proposer des compétences, ou simplement aider.

### Organisation du dépôt

```
src/                         # Backend .NET (solution AmeSensible.slnx) + frontend Angular
├── AmeSensible.Domain/
├── AmeSensible.Application/
├── AmeSensible.Infrastructure/
├── AmeSensible.Api/
├── AmeSensible.Specs/       # BDD Reqnroll (Features/*.feature + StepDefinitions/)
├── AmeSensible.Site/        # Frontend Angular 22 (e2e Cucumber + Playwright dans e2e/)
├── Directory.Build.props    # net10.0, nullable, implicit usings
└── Directory.Packages.props # Versions NuGet centralisées — ne pas mettre de Version dans les .csproj
infra/k3s/                   # Chart Helm et scripts de déploiement (local et production)
infra/keycloak/              # Realms Keycloak : dev (users de test) et prod (placeholders ${PUBLIC_URL}…)
```

MediatR est volontairement figé en **12.5.0** (dernière version Apache-2.0 ; v13+ est sous licence commerciale).

### Commandes

```bash
sudo infra/k3s/local.sh                                 # stack complète sur http://amesensible.localhost (console Keycloak /auth/admin, admin/admin ; users dev/dev, intermediaire/intermediaire, admin/admin)
src/startup.sh                                          # API et site sur le poste, avec PostgreSQL et Keycloak du k3s local
# Avant « dotnet run » ou « dotnet ef database update » lancés à la main : base du k3s local (src/startup.sh le fait seul)
export ConnectionStrings__AmeSensible="Host=$(kubectl -n amesensible-local get svc postgres -o jsonpath='{.spec.clusterIP}');Database=amesensible;Username=amesensible;Password=amesensible"
dotnet tool restore                                     # dotnet-ef (outil local)
dotnet build src/AmeSensible.slnx
dotnet test src/AmeSensible.slnx                        # scénarios Reqnroll (SQLite en mémoire, pas besoin de Docker)
dotnet run --project src/AmeSensible.Api                # https://localhost:5001/swagger
dotnet ef migrations add <Nom> -p src/AmeSensible.Infrastructure -s src/AmeSensible.Api -o Persistence/Migrations
dotnet ef database update -p src/AmeSensible.Infrastructure -s src/AmeSensible.Api

cd src/AmeSensible.Site
npm install                                             # Node >= 24.15 et npm >= 11 (npm 10.8 plante sur ce projet)
npm start                                               # http://amesensible.localhost:4200, proxy /api -> :5001 (npm run start:k3s : API du k3s local)
npm test                                                # unit tests Vitest
npm run e2e:install && npm run e2e                      # Cucumber + Playwright (app servie sur :4200)
```

### Déploiement

Local et production tournent sur k3s, avec le même chart Helm (`infra/k3s/chart`) ; plus de docker compose. Guide : `infra/k3s/README.md`.

Quatre images : `api`, `migrations` (bundle EF Core, exécuté par un init container avant l'API), `web` (Angular servi par nginx, qui relaie `/api` vers l'API et `/auth` vers Keycloak : une seule origine publique) et `keycloak` (Keycloak + thème).

- Local : namespace `amesensible-local`, `sudo infra/k3s/local.sh`, http://amesensible.localhost.
- Production : namespace `amesensible-production`, `infra/k3s/production.sh` sur le serveur. Les adresses sont dans `production.yaml` (serveur seulement, jamais dans Git), les mots de passe dans le secret `amesensible-secrets`.
- Les services `web` (80) et `keycloak` (8080) sont les cibles réglées dans le tunnel Cloudflare : ne pas les renommer.
- Keycloak en production : seuls `/auth/realms/amesensible/` et `/auth/resources/` sont publics (ni console, ni realm `master`). Administrer avec `kubectl -n amesensible-production exec deploy/keycloak -- /opt/keycloak/bin/kcadm.sh … --server http://localhost:8080/auth`.
- Comptes `admin` : ajouter l'action requise `CONFIGURE_TOTP` pour imposer la double authentification.
- Le fichier de realm n'est importé qu'à la création : sur un realm existant, appliquer les changements avec `kcadm.sh`.
- Pages de connexion et e-mails de Keycloak : thème `infra/keycloak/themes/amesensible` (CSS et textes seulement, aucun modèle de page de connexion copié). Mêmes couleurs que `styles.scss` ; augmenter `?v=` dans `login/theme.properties` à chaque modification du CSS. Sur un realm existant : `infra/server.sh theme`.
- Le nom d'utilisateur est visible dans l'application : le profil utilisateur des deux realms y interdit « @ » (jamais d'adresse e-mail). Sur un realm existant : `infra/server.sh profile`.
- En-têtes de sécurité (CSP…) dans `docker/default.conf.template` : pas de script inline, et ne pas utiliser `add_header` dans les `location` du site.
- Référencement : pas de prerender ni de SSR (choix assumé). Chaque route a un `title` (clé de traduction) et, si elle est publique, `data.description` ; `SeoService` en tire titre, description, canonical et hreflang (`?lang=xx`). Toute nouvelle page privée s'ajoute à `$robots_tag` (`noindex`) dans `docker/default.conf.template`, pas à `robots.txt`. `/sitemap.xml` est généré par l'API (points de distribution ouverts, une adresse par langue : garder `SitemapController.Languages` identique à `LANGUAGES` côté site). Google Search Console se pilote avec `python infra/search-console.py` (clé du compte de service hors du dépôt).
- La CI GitHub Actions construit et teste à chaque PR, et publie les images sur `ghcr.io/<owner>/<repo>/{api,migrations,web,keycloak}` à chaque push sur `master`.

---

## 2. Stack Technique

| Couche | Tech | Contraintes |
|--------|------|-------------|
| Backend | .NET 10 + PostgreSQL | Architecture Onion + DDD strict |
| Frontend | Angular 22 (Node >= 24.15) | Standalone components, signals préférés, détection de changement `Eager` conservée par la migration v22 |
| Tests | Reqnroll (.NET) / Cucumber + Playwright (Angular) | BDD obligatoire pour scénarios métier |
| IA | Python (FastAPI) | Modèles TTS/STT/Translation |
| Auth | Keycloak 26.5 (Docker) | Toute auth passe par l'IDP |
| Infra | k3s + Docker | Images Docker, k3s + Helm (dev et prod), CI GitHub Actions → GHCR |

**Langues UI** : FR (défaut), EN, NL, DE — fichiers `src/AmeSensible.Site/public/i18n/*.json` (ngx-translate). Pas de Tarifit ni d'arabe pour l'instant.

---

## 3. Architecture

### Backend .NET — Onion + DDD

```
Project.Domain/           # Centre — ZERO dépendance externe
├── Entities/
├── ValueObjects/
├── Aggregates/
├── DomainEvents/
└── RepositoryInterfaces/

Project.Application/      # Cas d'utilisation
├── Commands/Queries/ (CQRS)
├── DTOs/
├── Validators/ (FluentValidation)
└── ServiceInterfaces/

Project.Infrastructure/   # Implémentations
├── Persistence/ (EF Core)
├── Services/
└── DI.cs

Project.Api/              # Entry point
├── Controllers/
├── Middlewares/
└── Program.cs
```

**Règles strictes** :
- `Domain` ne référence RIEN d'autre
- `Application` ne référence que `Domain`
- Pas de logique métier dans les controllers
- Repository pattern obligatoire (pas de `DbContext` direct dans Application)
- Repository par **Aggregate Root** uniquement — pas par entity
- Pas d'`IQueryable` exposé par les repositories — encapsuler les requêtes
- Multi-aggregate updates → transaction explicite ou Unit of Work

### Frontend Angular

```
src/AmeSensible.Site/src/app/
├── core/           # Singletons (services, guards, interceptors)
├── shared/         # Composants/pipes/directives réutilisables
└── features/       # Modules fonctionnels lazy-loaded
```

**Conventions** :
- Standalone components (pas de `NgModule` sauf absolument nécessaire)
- Fichiers templates externes uniquement (`templateUrl`, jamais `template` inline)
- Signals préférés aux Observables pour l'état local
- `async` pipe pour les streams, pas de subscribe manuel dans les composants

### Règles métier transverses (à respecter)

- **Contenu des utilisateurs** : toujours affiché comme du texte. Leaflet interprète les chaînes comme du HTML : lui passer un élément (`textContent`), jamais une chaîne.
- **Vie privée des AB** : la position exacte d'une AB n'est visible que du signaleur et des AS qui prennent en charge un de ses besoins ; les autres voient `PublicPosition` (≈ 100 m). Les recherches géographiques, détection de doublons comprise, se font sur la position floutée. Prendre en charge est limité à 20 par jour (`RateLimits`) et journalisé. Les paramètres d'URL (positions GPS) ne sont jamais écrits dans les logs nginx. Un signalement sans activité depuis `SoulInNeed.InactivityPeriod` (30 j) expire et sa position exacte est effacée (comme pour tout signalement terminé : `Closed`, `Gone`, `Expired`).
- **Suivi des AB** : un besoin peut être urgent (`Need.IsUrgent`, les AB concernées sortent en tête des recherches). Une prise en charge dure `Need.TakeChargeDuration` (72 h) ; reprendre en charge prolonge, sinon le besoin redevient `Open`. Une AS a au plus `Need.MaxTakenChargePerHelper` (5) prises en charge actives, et un besoin doit être pris en charge avant d'être comblé (sauf remise d'un don). `MaintenanceWorker` (horaire) expire les signalements inactifs et libère les prises en charge échues — ni l'un ni l'autre n'est une « activité ». Après `SoulInNeed.AbsenceReportsToEnd` (2) signalements d'absence d'AS distinctes sans confirmation de présence intermédiaire, le signalement passe `Gone`. Seuls ceux qui voient la position exacte (ou un admin) peuvent déplacer un signalement (`Move`), ce qui efface les absences.
- **Lutte contre la revente des dons** : elle porte sur l'INT, jamais sur l'AB (aucun justificatif, photo ou signature à demander). Un don reçu ne peut pas être retiré (`Withdraw` est réservé au donateur) : l'INT le distribue à une AB ou via un PDD ouvert qu'il gère, le republie, ou le déclare `Lost` avec un motif. Une réservation dure `Offer.ReservationDuration` (72 h), puis `MaintenanceWorker` la libère. Un INT a au plus 3, 10 puis 30 dons en main selon le nombre de dons d'autrui distribués (`IntermediaryStanding.ProgressiveAllowance`, ou plafond fixé par un admin) ; un don republié compte toujours. Toute réservation doit passer par `IntermediaryStanding.AuthorizeReservation`, dont l'écriture empêche les réservations simultanées. La suspension d'un INT est en base (effet immédiat), pas dans Keycloak : elle bloque les réservations et libère celles en cours. Un signalement d'abus (`AbuseReport`) n'a aucun effet automatique, et l'identité de son auteur n'est visible que des admins.
- **Charte et médicaments** : un INT accepte la charte (`shared/charter`) en candidatant, ou avant sa première réservation s'il a été accepté plus tôt (`IntermediaryStanding.CharterAcceptedAt`). Seule exception à la gratuité : une épicerie sociale acceptée par un admin peut demander une petite participation sans profit, annoncée dans sa demande et sur son PDD. Les médicaments ne se donnent pas (`Offer.CanBeDonated`, `DONATION_CATEGORIES` côté site) ; le besoin reste signalable et un PDD de santé peut en distribuer.
- **Code de remise** : une réservation crée un code à 6 chiffres (`Offer.HandoverCode`), visible du seul INT qui a réservé (ni du détenteur, ni des admins). Le détenteur le saisit pour confirmer la remise ; les essais sont limités (`RateLimits.HandOver`). Les preuves se demandent entre donateur et INT, jamais à l'AB.
- **Suivi des dons** : le donateur sait si son don a été distribué et par qui, jamais à quelle AB. Un INT qui garde un don plus de `Offer.DistributionDelayOf` (7 j pour la nourriture, 30 j sinon, comptés depuis `ReceivedAt` : republier ne remet pas à zéro) est relancé dans « Mon activité » ; au double de ce délai, les admins sont alertés. Les alertes (`IntermediaryActivity.GetAlerts`) ne sont ni des preuves ni des sanctions, et ne sont jamais montrées à l'INT (`IntermediaryOverviewDto` est réservé aux admins). L'application n'envoie pas d'e-mail : toute relance passe par la liste « choses à faire ». Une association ou une entreprise candidate donne son numéro officiel (forme vérifiée seulement : l'admin contrôle au registre, via `registryUrl` pour la Belgique et la France) ; un particulier ou un collectif sans numéro reste admis.
- **Rôles** (realm roles Keycloak, claim plat `roles`) : `sensitive-soul` (défaut), `intermediary` (accordé par un admin via l'API Admin Keycloak), `admin`. Contrôles de rôle dans les handlers (`ICurrentUser`), contrôles de propriété dans le domaine (`DomainForbiddenException`).
- **Erreurs** : `DomainException` → 422, `*Forbidden*` → 403, `ConflictException` (dont concurrence `xmin`) → 409, validation → 400. Chaque erreur porte un `code` traduit côté UI sous `errors.<code>`.
- **Value objects** (`GpsCoordinate`, `SensitiveSoul`) mappés en *complex types* EF ; les index sur leurs colonnes sont créés en SQL dans la migration.
