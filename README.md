# ÂmeSensible
Le pauvre ou le nécessiteux, ou encore le miséreux, qu'est-ce qui les distingue ? La richesse.
L'un est plus riche que l'autre, tous sont plus pauvres que le commun de la société.
Pire encore, leur avenir alimentaire est menacé. Un avenir plus ou moins proche.
Quoi de plus stressant et angoissant ? Que fait-on lorsqu'on est sous cette menace ?
Quoi penser lorsque le ou les prochains repas ne sont pas garantis ? Quel est le sens de la vie si l'on meurt de faim ?
Un déséquilibre entre ceux qui ont et ceux qui n'ont pas de quoi se nourrir, se vêtir, se loger, se réchauffer, se laver, se soigner, se protéger, s'éduquer...

Sans vouloir chercher les causes complexes, ÂmeSensible propose de réduire ce déséquilibre ne serait-ce qu'une seule fois pour chaque âme dans le besoin.
L'utilisateur est une âme charitable, sensible, aidant une âme dans le besoin.

## Dans quelle situation utiliser ÂmeSensible ?
- Je vois une âme dans le besoin, je sollicite un réseau pour que quelqu'un s'en occupe
- J'ai du surplus à la maison (nourriture, vêtements, etc.) et je ne sais pas quoi en faire
- J'ai des compétences pouvant être utiles à une âme dans le besoin
- J'ai seulement envie d'aider une âme dans le besoin
- J'ai moi-même besoin d'aide et je cherche où la trouver près de chez moi

## Fonctionnement
### Abréviations
- AS = Âme Sensible, peut être un particulier ou un professionnel
- AB = Âme dans le Besoin, peut être n'importe qui à la condition d'être dans le besoin, non limité à une catégorie ou un statut social particulier
- INT = Intermédiaire, peut être un particulier, une entreprise ou une association
- PDD = Point De Distribution (un établissement, un distributeur automatique, etc.)

### Scénarios simplifiés
|#|Cas|Description|
|-|-|-|
|1|![](img/cas_1.png)|AS rencontre AB et apporte son aide sous forme diverse (matérielle ou immatérielle) : nourriture, vêtement, produit d'hygiène, livre, médicament, couverture, etc.|
|2|![](img/cas_2.png)|INT se charge de distribuer à AB l'aide reçue d'un ou plusieurs AS|
|3|![](img/cas_3.png)|INT se charge de distribuer à AB l'aide reçue d'un ou plusieurs INT|
|4|![](img/cas_4.png)|AB visite un PDD pour recevoir de l'aide|

## Fonctionnalités

| Scénario | Dans l'application |
|-|-|
| AS → AB | Une AS **signale** une AB (position + besoins, sans nom ni photo), ou consulte les AB autour d'elle, **prend en charge** un besoin puis le marque **comblé**. Elle peut aussi remettre directement un de ses dons. |
| AS → INT → AB | Une AS **publie un don** (surplus, objet, compétence). Un INT le **réserve**, l'AS confirme la **remise**, l'INT le **remet** à une AB dont le besoin correspond. |
| INT → INT → AB | Un INT **republie** un don qu'il détient ; un autre INT le réserve et le récupère. Le **parcours du don** (AS ♥ → INT ♥ → INT → AB) est conservé. |
| AB → PDD | Page **publique, sans compte** : les points de distribution autour de soi (carte, horaires, itinéraire). Les INT déclarent et gèrent leurs PDD. |

### Suivi des âmes dans le besoin
Un signalement n'est utile que s'il reste à jour. ÂmeSensible aide le réseau à le tenir à jour :

- **Pas de doublon** : si quelqu'un a déjà été signalé au même endroit, l'AS est invitée à compléter ses besoins plutôt qu'à créer un nouveau signalement.
- **Besoins urgents** : un besoin peut être marqué **urgent** (froid, santé, faim…). Les AB ayant un besoin urgent apparaissent en premier dans la liste.
- **Prise en charge limitée dans le temps** : l'AS qui prend en charge un besoin s'engage pour **3 jours**. Elle peut **prolonger** son engagement ; sinon, le besoin redevient disponible pour quelqu'un d'autre, afin que personne n'attende une aide qui ne viendra pas. Une AS s'occupe de **5 besoins à la fois** au maximum, et un besoin doit être pris en charge avant d'être marqué comblé (sauf remise d'un don).
- **Toujours là ?** : toute AS peut **confirmer la présence** de l'AB, ce qui prolonge le signalement. Si elle ne la trouve pas, elle le **signale** : quand **deux AS différentes** ne la trouvent pas (sans confirmation de présence entre-temps), le signalement est clôturé comme « introuvable ».
- **Déplacement** : quand l'AB a changé d'endroit, la personne qui l'a signalée ou celles qui l'aident **déplacent** le signalement.
- **Expiration** : un signalement sans aucune activité pendant **30 jours** expire.
- **Rapprochement offres / besoins** : dons correspondant à un besoin, besoins correspondant à un don.

### Vie privée des AB
- Aucun nom ni photo : seulement une courte description pour la reconnaître.
- La position exacte n'est visible que de la personne qui a signalé l'AB et de celles qui prennent en charge un de ses besoins ; les autres ne voient qu'une position approximative (≈ 100 m).
- Dès qu'un signalement se termine (clôturé, introuvable ou expiré), sa position exacte est effacée.

### Rôles
- **AS** : toute personne inscrite.
- **INT** : une AS en fait la demande en ligne ; un administrateur la valide.
- **Administrateur** : valide les intermédiaires et modère les signalements.

### Langues
Français, anglais, néerlandais, allemand.
