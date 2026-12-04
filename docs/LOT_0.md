# Lot 0 — rapport de faisabilité du 4 décembre 2026

**Le socle logiciel fonctionne sur le poste de développement. La compatibilité du Flux 2 et de la ceinture reste ouverte.** L’installateur Windows x64 réunit un banc 2D de capteurs virtuels, une sonde WinRT et une sonde Tredict en lecture. Le banc fonctionne localement. Les manipulations physiques et le benchmark sur le N100 sont détaillés dans la [fiche de validation](LOT_0_VALIDATION.md).

Installateur vérifié : `artifacts/CyclingSimulator-lot0-win-x64.exe`. Empreinte SHA-256 de la livraison : `D0CB099F7A43E48A79B1874014C72C42D92B1D4EDEA6C4667DDBD49328D6566A`.

## Inventaire du poste

| Élément | Constat initial | État utilisé pour ce lot |
|---|---|---|
| OS et processeur | Windows 11 Famille 10.0.26300, i5-14600KF | Développement x64 |
| GPU | GeForce RTX 4060 Ti, pilote 32.0.16.2114 | Essais Vulkan et OpenGL à 1920 × 1080 |
| BLE | Intel Wireless Bluetooth, périphérique Windows en état OK | Sonde WinRT exécutée, radio LE disponible |
| .NET | Hôte 10.0.15, runtimes 6/8/10, aucun SDK | SDK Microsoft x64 10.0.404 dans `%LOCALAPPDATA%\CyclingSimulator-Dev\sdk-10.0.404`, archive vérifiée SHA-512 |
| Godot | Éditeur et modèles absents des emplacements vérifiés | 4.7.2 stable .NET, révision ed1daf0bf, sous `CyclingSimulator-Dev\godot-4.7.2`. Archives vérifiées SHA-256, modèles Windows x64 debug/release de même version |
| Git, Inno Setup | Indisponibles à l’inventaire initial | Git for Windows 2.56.1, dépôt local sur main. Inno Setup 6.7.3, sortie x64 non signée |
| Édition | VS Code 1.139.1, Codex CLI 0.173.0-alpha.4.1, WinGet disponibles | Aucun de ces outils requis sur le vélo |
| Blender | Non détecté dans le PATH, les installations usuelles ou les logiciels enregistrés | Installation différée, aucun asset 3D dans le lot |

Les versions retenues ont compilé et exporté ensemble. Le ZIP du SDK est isolé de l’installation .NET système. Les modèles Godot résident dans `%APPDATA%\Godot\export_templates\4.7.2.stable.mono`. La recette compile à partir de la racine du dépôt. [Archive Godot](https://godotengine.org/download/archive/) · [Prérequis C#](https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/c_sharp_basics.html)

## Journal de décisions

| Décision | Mise en œuvre et raison |
|---|---|
| Monolithe C# | Le banc Godot référence Infrastructure puis Core dans un processus. Core définit les contrats et la politique de fraîcheur sans dépendance Godot, WinRT ou réseau. Les deux exécutables de diagnostic servent aux essais indépendants sur la cible. |
| Versions | SDK exact dans `global.json`, Godot.NET.Sdk 4.7.2 dans le projet, xUnit 2.9.3 et runner VS 3.1.5. Les fichiers de verrouillage NuGet couvrent les configurations de développement et de publication. |
| Simulation | Horloge monotone injectée, mesures virtuelles identifiées, puissance/cadence/vitesse et FC. Les refus, pertes, cadence basse, reconnexions et une période de latence de la mesure de charge sont reproductibles. Les limites et le comportement de la charge virtuelle servent uniquement au banc. |
| Sécurité | Un worker à 200 ms pilote la simulation, le rendu lit les instantanés. Les consignes virtuelles sont bornées et limitées en variation. La pause efface la cible, la reconnexion impose une reprise explicite après mesure fraîche. La sonde réelle a un seul écrivain, un verrou entre instances, une commande à la fois et une indication FTMS correspondante. Sur refus, abandon. Sur erreur après prise de contrôle, tentative de Stop à délai borné. Aucun redémarrage automatique. |
| BLE | Découverte WinRT, prise en compte des appareils non associés, sélection locale puis GATT non mis en cache. Inventaire par défaut, lecture des capacités et des notifications HRS/Cycling Power/Indoor Bike Data. L’essai actif demande un mode et une confirmation explicites. Le protocole du Flux 2 dépend du matériel observé. |
| Rendu | Mobile par défaut pour le spike, Compatibility disponible en ligne de commande. Choix final après mesures sur Arc A380. La scène ne contient qu’un libellé et trois mesures. |
| Données | Inno installe les binaires dans Program Files par défaut. Les logs appendent des événements techniques et mesures du banc dans un fichier distinct par lancement sous `%LOCALAPPDATA%\CyclingSimulator\logs`. L’installateur et le désinstalleur ne ciblent pas cette arborescence. |
| Secrets | La sonde Tredict reçoit un jeton masqué à durée de vie du processus, envoie le bearer uniquement à l’hôte officiel et refuse les redirections. Aucun jeton sauvegardé. Le stockage persistant futur passera par Credential Manager ou DPAPI utilisateur. |
| Périmètre | SQLite, enregistrement d’activité, entraînement FIT, uploads et mondes relèvent des lots suivants. Le test FIT actuel examine seulement l’en-tête du fichier téléchargé. |

Références pour l’inventaire et les essais protocolaires. [Client GATT Windows](https://learn.microsoft.com/windows/apps/develop/devices-sensors/gatt-client) · [UUID Bluetooth SIG](https://www.bluetooth.com/wp-content/uploads/Files/Specification/HTML/Assigned_Numbers/out/en/index-en.html) · [Fitness Machine Service](https://www.bluetooth.com/specifications/specs/fitness-machine-service-1-0-1/) · [Connexions des Tacx](https://support.garmin.com/en-US/?faq=M5MTV06bYDAXEFj7CbFn96)

## Faisabilité Tredict

Pour ce projet personnel, Tredict propose un jeton par utilisateur. La lecture demande `activityRead`, l’envoi futur `activityWrite`. Une visite de l’interface réactive un jeton mis en sommeil après deux semaines d’inactivité. Les droits du compte et le consentement au traitement des données de santé conditionnent la réponse. [Personal API](https://www.tredict.com/faq/personal-api---connect-your-own-scripts-or-personal-applications/)

| Usage | Contrat sous `https://www.tredict.com/api/oauth/v2/` | État |
|---|---|---|
| Calendrier cycliste | GET `plannedTrainingList`, dates UTC et `sportType=cycling` | Adaptateur direct et fixture de contrat testés |
| Séance FIT | GET `plannedTraining/file/fit/{trainingId}`, corps binaire | Test local d’en-tête. Appel direct avec jeton personnel à effectuer sur cible |
| Historique | GET `activityList`, détail d’activité, et `activity/file/{activityId}` pour le fichier source avec jeton personnel | Vérifier les séries de puissance effectivement disponibles dans les activités autorisées |
| Envoi FIT | POST `activity/upload`, multipart champ `file`, réponse avec `trainingId` ou `FILE_EXISTS` | Étude documentaire. Après timeout ambigu, réconcilier avant tout nouvel envoi |
| RPE | `perceivedEffort` décrit en lecture de 1 à 10. Le contrat de mise à jour consulté documente titre et notes | Écriture RPE à confirmer, conserver localement au lot concerné |

Quotas publiés par IP : 8 requêtes/s pour upload, 10 pour download d’activité et 20 pour le point de jeton. La sonde remonte les refus sans rejouer la requête. [Contrats et limites Tredict](https://www.tredict.com/blog/oauth_docs/)

Une lecture du calendrier via le connecteur Tredict du poste a fourni la structure d’une entrée cycliste. La fixture JSON reproduit cette structure avec identifiant, dates et fuseau artificiels. Les titres, notes et mesures personnelles sont exclus. L’enveloppe HTTP suit le contrat publié. Ce prélèvement de développement ne teste ni l’authentification directe du binaire ni sa lecture d’un vrai fichier FIT. Le connecteur est absent des dépendances de l’application.

## Matrice des exigences et état des tests

| Exigence du lot 0 | Preuve et critère | Résultat |
|---|---|---|
| Build reproductible | Restauration verrouillée, compilation des sept projets, deux projets xUnit | 0 erreur, 0 avertissement. 9 tests Core et 23 Infrastructure réussis |
| Capteurs virtuels indépendants | Une heure accélérée par mode ERG, pente et résistance, garde de cadence et ancienneté, rampe après retard, perte/refus, FC indépendante | Passé en temps simulé |
| Séquence de contrôle | Octets/plages vérifiés sur fixtures. Séquence de production exercée avec transport simulé, refus concurrent, timeout, péremption, annulation et Stop non confirmé | Passé sur doubles de test |
| Accès Bluetooth Windows | Sonde radio autonome et scan de 8 s, sans écrire de consigne | Radio accessible, 6 périphériques nommés recensés, aucun identifié comme le matériel cible |
| Flux 2 et ceinture | Inventaire GATT réel, notifications cohérentes, ERG/pente acceptés, effet et Stop observés | Non exécuté sur les appareils. Risque principal du lot |
| Tredict | Fixture anonymisée calendrier et faux en-tête FIT, réponses 401/403/429/503, aucun renvoi automatique ni fuite de corps d’erreur | Tests locaux passés. Fixture FIT authentique et droits directs du compte à vérifier |
| Godot Windows | Import et smoke headless, export x64 autonome, télémétrie virtuelle dans le binaire installé | Passé sur le poste de développement |
| Installation et données | Installation utilisateur isolée, relance, réinstallation, désinstallation. Empreintes SHA-256 des logs avant et après | Passé sur l’installateur final, six journaux conservés à empreinte identique. Une mise à niveau de schéma SQLite demandera ses propres témoins |
| Performance cible | Comparer les moteurs avec vidéo sur second écran sur le N100/A380 | Banc prêt. Essais de développement ci-dessous ; cible à mesurer |

## Mesures graphiques réellement exécutées

Un passage par moteur avec le projet Godot sur i5-14600KF et RTX 4060 Ti, fenêtre 1920 × 1080. Chaque passage comprend 5 s de chauffe et environ 60 s de collecte. La condition vidéo sur second écran n’a pas été vérifiée. Mémoire en Mio, photographiée en fin de passage. La mémoire graphique est une estimation du moteur.

| Moteur | Frames | p95 inter-frame | Démarrage | RAM processus | Mémoire graphique estimée | Écart max worker |
|---|---:|---:|---:|---:|---:|---:|
| Mobile, Vulkan | 3 600 | 16,689 ms | 1 874 ms | 565,9 | 21,5 | 201,59 ms |
| Compatibility, OpenGL | 3 597 | 16,716 ms | 1 236 ms | 268,4 | 22,1 | 201,33 ms |

Le trainer virtuel a terminé les deux passages en état actif. Le p95 de Compatibility dépasse de 0,016 ms l’objectif de 16,7 ms lors de cet essai. La reproductibilité et le choix du moteur restent à établir sur la cible avec la vidéo. Un test long en temps réel, un démarrage sur Windows dépourvu de runtime installé, une coupure électrique et les essais sportifs réels restent à effectuer.
