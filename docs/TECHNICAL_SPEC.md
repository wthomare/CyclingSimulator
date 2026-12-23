# Architecture et environnement

## Poste de développement
Windows natif ; Git, Codex CLI, VS Code, Godot 4 .NET et export templates, .NET SDK compatible, Blender, Inno Setup. Python/uv facultatifs pour fabrication hors ligne des routes. Épingler les versions après preuve de compilation/export. Développement possible sur un autre PC, mais benchmark final sur i5-12400F / 32 Go DDR5 / Arc A380. Aucun besoin d'installer Godot ou SDK sur la cible finale si export autonome validé.

## Structure proposée
- src/Core : .NET pur, AthleteProfile, WorkoutEngine, SessionStateMachine, CyclingPhysics, RouteGraph, MetricsEngine.
- src/Infrastructure : Bluetooth WinRT, SQLite, FIT, Tredict, notifications, stockage sécurisé.
- src/Game : Godot C#, scènes, HUD, rendu, avatar, menus.
- tests : xUnit, simulateurs trainer/HR, fixtures FIT et HTTP, tests de reprise.
- tools : fabrication routes/meshes, benchmark, packaging.
- assets : ressources originales/licences vérifiées, routes versionnées.

Un processus applicatif, appels typés et événements internes, pas de REST/WebSocket obligatoire. Boucles métier basées sur temps monotone, simulation fixe 30 Hz proposée, interpolation graphique 60 Hz. I/O asynchrones annulables, aucun blocage du thread de rendu. Échantillonnage activité 1 Hz avec horodatage réel ; distinguer mesures brutes, filtrées et virtuelles. Une mesure manquante n'est pas zéro.

## Bluetooth
Interfaces ITrainer et IHeartRateSensor. Découverte GATT Windows, lecture des services/caractéristiques, abonnement notifications. Tester FTMS (service 0x1826), Cycling Power et Heart Rate (0x180D). Si FTMS absent, étudier Tacx FE-C over BLE documenté/implémentations compatibles, sans inventer des commandes. Vérifier contrôle ERG, simulation pente, résistance, capacités, unités et acquittements. Ne pas exposer une commande non supportée. Détecter accès concurrent d'une autre application. Calibration exclusivement via Garmin. VirtualTrainer déterministe : latence, pertes, puissance/cadence, résistance, reconnexion, refus de commande. VirtualHR analogue.

## Sécurité opérationnelle
Respecter limites annoncées par trainer, borner et limiter les variations de consigne. Stop toujours accessible. Sur arrêt/pause/déconnexion, tenter un état de résistance sûre selon protocole ; sans liaison aucun ordre ne peut être garanti. À reconnexion, état suspendu et reprise explicite après contrôle des capteurs. Détecter données périmées. Rendre les erreurs visibles. Ne pas augmenter brutalement la résistance quand cadence faible.

## Stockage et packaging
Binaires : Program Files. Données : %LOCALAPPDATA%/CyclingSimulator (identifiant stable), SQLite, cache routes/séances, FIT et file d'envoi, logs, récupération. Transactions SQLite, migrations versionnées et sauvegarde avant migration ; test upgrade depuis version antérieure. Installateur Inno Setup signé si certificat disponible (ne pas prétendre à une signature inexistante). Pas d'effacement automatique des données, même lors d'une désinstallation standard. Jetons via Credential Manager ou DPAPI. Sauvegarde durable toutes les 2 s (objectif), reprise de l'activité avec trou temporel identifié, pas de données fictives. Politique de purge brute à définir, conserver au minimum statistiques, records, activité FIT et données nécessaires à leur recalcul ; aucune purge destructive implicite.

## Performance (objectifs non mesurés)
1080p 60 FPS, p95 frame time <=16,7 ms en régime stable ; RAM et VRAM applicatives <1,5 Go chacune comme objectifs indicatifs ; démarrage <5 s hors capteurs ; perte de données <=5 s lors d'un crash applicatif (coupure électrique à tester, dépend du stockage). Tester Godot Mobile puis Compatibility sur Arc A380 et retenir celui qui satisfait les mesures. Pas de GI dynamique, terrain ni post-traitements coûteux. Maillages segmentés, culling, chargement anticipé, limiter draw calls. Benchmark avec vidéo 1080p sur second écran, sessions longues, monitoring et absence de dégradation de la commande trainer.
