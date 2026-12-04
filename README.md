# CyclingSimulator — spécifications v0.2

Nom de travail uniquement. Dossier destiné à Codex, consolidé à partir des réponses utilisateur. Le lot 0 ajoute au dossier de spécifications un banc Windows x64, deux sondes et la chaîne de test.

Commencer par AGENTS.md. Les documents distinguent exigences confirmées, choix proposés et points à vérifier. Le MVP privilégie la chaîne capteurs → entraînement → sauvegarde → synchronisation, avant le monde complet. Les dix parcours font partie de la première version complète, pas du premier prototype.

## Démarrer avec le lot 0

Le [rapport de faisabilité](docs/LOT_0.md) regroupe l’inventaire, les décisions, la matrice des exigences et les résultats réellement observés. La [procédure sur cible](docs/LOT_0_VALIDATION.md) accompagne l’installateur.

- Ouvrir `CyclingSimulator.slnx` pour la solution complète ou `src/Game/project.godot` avec Godot 4.7.2 .NET pour le banc. La petite solution voisine du projet Godot est son point d’entrée éditeur.
- Depuis la racine dans PowerShell, lancer `.\tools\build.ps1` pour restaurer, compiler et tester, ou `.\tools\build.ps1 -Package` pour produire également l’export et l’installateur dans `artifacts/`. Si nécessaire, préciser `-Godot <chemin vers l’exécutable console .NET>` et `-Iscc <chemin vers ISCC.exe>`.
- Le SDK x64 10.0.404 est requis au développement. Installer les modèles Windows x64 de la même version .NET que l’éditeur pour le packaging. Git, Godot, les outils de compilation et le réseau ne sont pas requis pour démarrer le banc installé. Le test volontaire `.\tools\test-install.ps1` vérifie la conservation des journaux dans une installation de test temporaire sur un poste doté d’une radio BLE.
- Les dépendances NuGet sont verrouillées pour Debug, les publications x64 et ExportRelease. Pour réviser une version, régénérer explicitement les verrous concernés avec `-p:RestoreLockedMode=false`, puis rejouer le packaging et les tests.

## Sommaire
- PRODUCT_SPEC : exigences et périmètre
- TECHNICAL_SPEC : architecture, matériel, installation
- WORKOUT_AND_PHYSICS : entraînement et simulation
- WORLD_AND_UI : monde, parcours, interfaces
- INTEGRATIONS : Tredict, FIT et plateformes
- ROADMAP_AND_TESTS : jalons et validation
