# ÂmeSensible — Spécification fonctionnelle

## Glossaire

| Sigle | Terme | Code | Définition |
|-------|-------|------|------------|
| AS | Âme Sensible | `SensitiveSoul` | Toute personne inscrite qui apporte son aide |
| AB | Âme dans le Besoin | `SoulInNeed` | Personne dans le besoin, sans compte — signalée par une AS |
| INT | Intermédiaire | — | AS validée par un admin pour redistribuer l'aide |
| PDD | Point De Distribution | `DistributionPoint` | Lieu où une AB peut aller chercher de l'aide (sans compte) |

---

## Acteurs

| Acteur | Rôle Keycloak | Capacités |
|--------|---------------|-----------|
| Visiteur anonyme | — | Chercher un PDD |
| Âme Sensible | `sensitive-soul` | Signaler, aider, donner, s'inscrire en INT |
| Intermédiaire | `intermediary` | + réserver/redistribuer des offres, gérer des PDD |
| Administrateur | `admin` | + valider les demandes INT, modérer tout |
| Système (worker) | — | Libérer les prises en charge échues, expirer les signalements inactifs |

---

## Vue d'ensemble des scénarios

```mermaid
graph LR
    AS((Âme Sensible))
    AB((Âme dans le Besoin))
    INT((Intermédiaire))
    PDD((Point De Distribution))

    AS -->|"① Signale + aide\nAS → AB"| AB
    AS -->|"② Donne un don\nAS → INT → AB"| INT
    INT -->|redistribue| AB
    INT -->|"③ Transfère\nINT → INT → AB"| INT2((Autre INT))
    INT2 -->|redistribue| AB
    AB -->|"④ Se rend\nAB → PDD"| PDD
    INT -->|gère| PDD
```

---

## Scénario ① — Aide directe (AS → AB)

### 1.1 Signaler une AB

Une AS qui rencontre une personne dans le besoin la signale avec sa position et ses besoins.

```mermaid
sequenceDiagram
    actor AS
    participant API
    participant SoulInNeed

    AS->>API: POST /souls-in-need<br/>(position, besoins, description)
    API->>SoulInNeed: SoulInNeed.Report(position, needs, reporter, now)
    Note over SoulInNeed: Vérifie doublon (position floutée)
    alt Doublon détecté
        SoulInNeed-->>API: 409 Conflict — retourne le signalement existant
    else Nouveau signalement
        SoulInNeed-->>API: SoulInNeedReported
        API-->>AS: 201 Created
    end
```

**Règles :**
- Au moins un besoin requis
- Si une AB est peut-être déjà signalée à moins de 10 m, la retourner (anti-doublon). La recherche se fait sur la position **floutée** : la réponse ne permet pas de déduire une position exacte
- L'AS peut forcer un nouveau signalement malgré un doublon potentiel
- Position floutée (~100 m) pour tous sauf le signaleur

---

### 1.2 Prendre en charge un besoin

```mermaid
sequenceDiagram
    actor AS
    participant API
    participant Need

    AS->>API: POST /souls-in-need/{id}/needs/{needId}/take-charge
    API->>Need: Need.TakeCharge(helper, now)
    alt Besoin déjà pris en charge
        Need-->>API: 422 need.not-open
    else OK
        Need-->>API: Status=TakenCharge, TakenChargeUntil=now+72h
        Note over API: Position exacte débloquée pour l'AS
        API-->>AS: 200 — position exacte visible
    end
```

**Règles :**
- Un besoin `Open` → `TakenCharge` : l'AS voit désormais la position exacte
- Engagement de 72 h : passé ce délai sans aide, le besoin repasse `Open` automatiquement
- Reprendre en charge le même besoin prolonge l'engagement (sans changer de statut)
- Une AS s'occupe d'au plus **5 besoins à la fois** (422 `need.too-many-taken-charge`) ; prolonger reste toujours possible
- Au plus 20 prises en charge par jour et par AS (429 `action-limit-reached`), et chaque position exacte révélée est journalisée

---

### 1.3 Remplir un besoin

```mermaid
sequenceDiagram
    actor AS
    participant API
    participant Need

    AS->>API: POST /souls-in-need/{id}/needs/{needId}/fulfil
    API->>Need: Need.Fulfil(helper, now)
    alt Pris par quelqu'un d'autre
        Need-->>API: 403 need.taken-by-someone-else
    else OK
        Need-->>API: Status=Fulfilled
        API-->>AS: 200
    end
```

**Règles :**
- Seule l'AS qui a pris en charge le besoin peut le marquer accompli
- Un besoin `Open` doit d'abord être pris en charge (422 `need.not-taken-charge`)
- Exception : remettre un don (`distribute`) comble directement un besoin `Open`
- La position exacte est perdue dès qu'aucun besoin n'est plus en `TakenCharge`

---

### 1.4 Maintien de la fiabilité des signalements

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Active : Report()
    Active --> Active : ConfirmPresence() / TakeCharge() / Fulfil() / AddNeed()
    Active --> Gone : 2 absences distinctes sans présence confirmée entre les deux
    Active --> Expired : Aucune activité pendant 30 jours (worker)
    Active --> Closed : Close() — reporter ou admin
    Gone --> [*] : position exacte effacée
    Expired --> [*] : position exacte effacée
    Closed --> [*]
```

| Action | Compte comme activité | Efface les absences |
|--------|----------------------|---------------------|
| Prise en charge | ✅ | ❌ |
| Besoin accompli | ✅ | ❌ |
| Confirmation de présence | ✅ | ✅ |
| Déplacement | ✅ | ✅ |
| Signalement d'absence | ❌ | — |
| Libération de prise en charge échue | ❌ | — |

---

### 1.5 États d'un besoin

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Open : création
    Open --> TakenCharge : TakeCharge()
    TakenCharge --> Open : Release() ou ReleaseOverdue() (72h, worker)
    TakenCharge --> Fulfilled : Fulfil()
    Open --> Fulfilled : remise d'un don
    Open --> Cancelled : Cancel() — reporter ou admin
    TakenCharge --> Cancelled : Cancel() — reporter ou admin
    Fulfilled --> [*]
    Cancelled --> [*]
```

---

## Scénario ② — Don via intermédiaire (AS → INT → AB)

```mermaid
sequenceDiagram
    actor AS
    actor INT
    actor AB
    participant Offer
    participant Need

    AS->>Offer: Publish(titre, catégorie, position de retrait)
    Note over Offer: Status=Available
    INT->>Offer: Reserve()
    Note over Offer: Status=Reserved<br/>INT voit la position exacte
    AS->>Offer: HandOver(code donné par l'INT)
    Note over Offer: Status=InStock chez INT<br/>position de retrait effacée
    INT->>HelpDistribution: Distribute(offre, besoin)
    HelpDistribution->>Offer: MarkDistributed()
    HelpDistribution->>Need: Fulfil(offre.Id)
    Note over Offer,Need: Même transaction — les deux ou aucun
    Note over Offer: Status=Distributed
    Note over Need: Status=Fulfilled, FulfilledWithOfferId=offre.Id
```

**Règles :**
- Seul un INT peut réserver une offre
- L'INT qui réserve voit la position exacte de retrait ; les autres voient la position floutée
- La catégorie de l'offre doit correspondre à celle du besoin (`distribution.category-mismatch`)
- `HelpDistribution` est un **domain service** : il modifie les deux agrégats dans la même transaction

---

## Scénario ③ — Chaîne d'intermédiaires (INT → INT → AB)

```mermaid
sequenceDiagram
    actor INT1 as INT A
    actor INT2 as INT B
    participant Offer

    Note over Offer: Status=InStock chez INT A
    INT1->>Offer: Republish(nouvelle position de retrait)
    Note over Offer: Status=Available
    INT2->>Offer: Reserve()
    Note over Offer: Status=Reserved
    INT1->>Offer: HandOver(code donné par INT B)
    Note over Offer: Status=InStock chez INT B
    Note over Offer: Handovers=[A→B] (historique complet)
    INT2->>Offer: Distribute(besoin)
    Note over Offer: Status=Distributed — Handovers=[A→B]
```

**États d'une offre :**

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Available : Publish()
    Available --> Reserved : Reserve() — INT
    Reserved --> Available : CancelReservation() — holder ou réservant
    Reserved --> Available : 72 h sans remise, ou INT suspendu
    Reserved --> InStock : HandOver() — holder
    InStock --> Available : Republish() — holder (INT→INT)
    InStock --> Distributed : Distribute() — holder
    Available --> Distributed : Distribute() — holder (AS→AB direct)
    InStock --> Distributed : DistributeAtPoint() — holder, via un PDD qu'il gère
    Available --> Withdrawn : Withdraw() — donateur, avant toute remise
    InStock --> Lost : DeclareLost(motif) — INT
    Available --> Lost : DeclareLost(motif) — INT, don republié
    Distributed --> [*]
    Lost --> [*]
    Withdrawn --> [*]
```

---

## Scénario ④ — Point de distribution (AB → PDD)

Une AB sans compte peut trouver les PDD proches sans s'identifier.

```mermaid
sequenceDiagram
    actor AB as AB (anonyme)
    participant API
    participant DistributionPoint

    AB->>API: GET /distribution-points?lat=&lon=&radius=&category=
    API->>DistributionPoint: Recherche géographique + filtre catégorie
    Note over DistributionPoint: Seuls les PDD actifs sont retournés
    API-->>AB: Liste des PDD (nom, adresse, horaires, contact)
```

**Règles :**
- Accès public (sans compte)
- Filtrable par catégorie (`Food`, `Clothing`, `Hygiene`…)
- Seul un INT peut déclarer un PDD
- Seul le manager du PDD (ou un admin) peut le modifier ou le fermer

---

## Scénario ⑤ — Devenir intermédiaire

```mermaid
sequenceDiagram
    actor AS
    actor Admin
    participant Application as IntermediaryApplication
    participant Keycloak

    AS->>Application: Apply(kind, organizationName, registrationNumber)
    Note over Application: Status=Pending — une seule demande à la fois
    Admin->>Application: Approve()
    Application->>Keycloak: GrantRole("intermediary") via Admin API
    Note over Keycloak: L'AS peut désormais réserver des offres et gérer des PDD
    alt Rejet
        Admin->>Application: Reject(reason)
        Note over Application: Status=Rejected — aucun rôle accordé
    end
```

**Règles :**
- Numéro officiel (BCE, SIRET, RNA…) obligatoire pour une association ou une entreprise ; un particulier n'en a pas
- L'admin voit si d'autres personnes ont candidaté avec le même numéro

---

## Règles transverses

### Lutte contre la revente des dons

Les contrôles portent sur l'INT ; rien n'est demandé à l'AB.

| Règle | Détail |
|-------|--------|
| Dons en main (réservés, en stock ou republiés) | 3 au plus ; 10 à partir de 5 dons distribués ; 30 à partir de 20. Un admin peut fixer un autre plafond (1 à 500). Les propres dons de l'INT ne comptent pas |
| Charte | Acceptée à la candidature, ou avant la première réservation pour les INT plus anciens. Sans elle, pas de réservation. Une épicerie sociale acceptée par un admin peut demander une petite participation sans profit, annoncée dans sa demande et sur son PDD |
| Médicaments | Ne peuvent être ni donnés, ni réservés, ni republiés. Le besoin reste signalable |
| Réservation | 72 h, puis le don redevient disponible |
| Remise | Confirmée par le détenteur avec le code à 6 chiffres que lui donne l'INT. Seul l'INT voit ce code ; 30 essais par heure au plus |
| Don reçu | Ne peut plus être retiré : distribué (AB ou PDD), republié, ou perdu avec un motif visible du donateur |
| Signalement d'abus | Sur un don ou un PDD, par tout membre qui le voit. Aucun effet automatique ; auteur connu des seuls admins |
| Suspension d'un INT | Par un admin, avec motif. Bloque les réservations et libère celles en cours ; l'INT peut toujours écouler son stock |

### Suivi des dons et alertes

| Qui | Ce qu'il sait |
|-----|---------------|
| Donateur | Qui détient son don et depuis quand, puis s'il a été distribué ou perdu. Jamais l'AB aidée |
| INT | Relancé après 7 jours (nourriture) ou 30 jours (reste) sans nouvelles du don reçu |
| Admin | Alerté au double de ce délai (14 ou 60 jours) |

Autres alertes pour les admins, sans effet automatique :

| Alerte | Seuil |
|--------|-------|
| `ManyLosses` | Au moins 3 dons perdus, et 30 % des dons terminés |
| `SelfReportedSouls` | Au moins 5 dons remis à des AB signalées par l'INT lui-même, et 75 % des dons distribués (normal pour une maraude) |
| `AbuseReports` | Au moins un signalement d'abus en attente ou confirmé |

### Vie privée des AB

| Qui | Position visible |
|-----|-----------------|
| Signaleur | Exacte |
| AS avec un besoin `TakenCharge` | Exacte |
| Tous les autres | Floutée (~100 m) |
| Après fin du signalement (`Closed`/`Expired`/`Gone`) | Floutée (position exacte effacée) |

### Maintenance automatique (worker horaire)

```mermaid
flowchart LR
    W[MaintenanceWorker\nhourly]
    W -->|ReleaseOverdueTakenCharges| R{TakenChargeUntil < now ?}
    R -->|Oui| RO[Need → Open\nposition exacte retirée si plus de TakenCharge actif]
    R -->|Non| skip1[skip]
    W -->|ExpireInactiveSoulsInNeed| E{LastActivityAt < now - 30j ?}
    E -->|Oui| EO[SoulInNeed → Expired\nposition exacte effacée]
    E -->|Non| skip2[skip]
    W -->|ReleaseOverdueReservations| O{ReservedUntil < now ?}
    O -->|Oui| OO[Offer → Available]
    O -->|Non| skip3[skip]
```

Ces actions **ne comptent pas** comme activité (elles ne repoussent pas l'expiration).

### Erreurs HTTP

| Exception domaine | HTTP |
|------------------|------|
| `DomainException` | 422 |
| `DomainForbiddenException` | 403 |
| `ConflictException` / concurrence `xmin` | 409 |
| Validation FluentValidation | 400 |

### Catégories d'aide

`Food` · `Clothing` · `Hygiene` · `Book` · `Medicine` · `Blanket` · `Shelter` · `Skill` · `Other`

---

## EventStorming interactif

Un board EventStorming éditable est disponible sur GitHub Pages :
**[https://jajainou.github.io/amesensible](https://jajainou.github.io/amesensible)**

> Pour l'activer : GitHub → Settings → Pages → Source : `master`, dossier `/docs`.
