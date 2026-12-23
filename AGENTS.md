# Instructions pour Codex

Construire un simulateur cycliste solo Windows 11, selon les spécifications de `docs/`. Aucun nom commercial n'est arrêté : utiliser `CyclingSimulator` comme identifiant technique provisoire. Ne pas copier les ressources, marques ou interfaces propriétaires de Zwift.

## Règles impératives
- Monolithe modulaire C# / Godot 4 .NET ; logique métier indépendante du moteur graphique. Choisir et verrouiller les versions compatibles après un spike technique.
- Cible réelle : Intel Core i5-12400F, 32 Go DDR5, Arc A380 6 Go, 1080p 60 FPS, avec vidéo sur un second écran.
- Priorité absolue : valider BLE Tacx Flux 2 et ceinture Decathlon avant la 3D. Ne jamais supposer que FTMS est disponible.
- Aucun serveur, Python, Docker, compte cloud ou LLM obligatoire à l'exécution.
- Ne jamais coupler la commande de résistance au rendu. Un seul propriétaire du canal de commande du trainer ; arrêt/pause sûrs, limites matérielles, surveillance de données périmées, reconnexion sans reprise brutale.
- Ne jamais transmettre de jeton dans le dépôt ou les logs. Stockage Windows protégé.
- Ne jamais effacer les données utilisateur lors d'une installation, migration ou mise à niveau.
- Toute fonctionnalité doit disposer de tests et critères d'acceptation. Ne pas prétendre avoir testé le matériel réel sans l'avoir fait.
- Ne pas inventer d'API externes : vérifier les contrats officiels et leurs droits d'accès. Isoler les adaptateurs.
- Favoriser le MVP ; pas de fonctionnalités hors périmètre sans validation.

## Workflow
Lire `docs/PRODUCT_SPEC.md`, `docs/TECHNICAL_SPEC.md`, `docs/WORKOUT_AND_PHYSICS.md`, `docs/WORLD_AND_UI.md`, `docs/INTEGRATIONS.md`, `docs/ROADMAP_AND_TESTS.md`. Commencer par le lot 0, puis avancer lot par lot. Maintenir une matrice des exigences, un journal de décisions et un état des tests. Exécuter build et tests à chaque changement. Produire des versions installables et documenter les tests manuels à réaliser sur la cible. Les choix provisoires sont marqués comme tels ; ne pas les présenter comme des exigences utilisateur.
