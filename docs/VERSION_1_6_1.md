# CyclingSimulator 1.6.1 · Néopolis, Canopée et stabilité

Depuis **Parcours**, ouvrir la carte du monde ou choisir l’un des [quatre départs de Néopolis](CIRCUITS_URBAINS.md). Les [galeries et les quais](GALERIES.md) accueillent les [animations urbaines](VIE_URBAINE.md). La [Canopée](CANOPEE.md) monte jusqu’aux jardins suspendus.

## Installation

Fermer le jeu et extraire l’archive dans un dossier distinct. Le profil de la 1.6 est conservé. Aucun changement de schéma SQLite. Utiliser un profil temporaire pour les tests automatisés.

## Diagnostiquer une sortie

La touche **F3** dans le cockpit ouvre ou ferme le panneau, y compris en immersion. Le panneau se déplace à l’approche d’une bifurcation pour laisser les choix accessibles.

| Indicateur | Interprétation |
| --- | --- |
| FPS, P95 et P99 | Fréquence moyenne et durée des images au 95e et au 99e centile sur les 120 dernières images au maximum. À 60 images/s le budget moyen est de 16,67 ms. |
| 3D et VRAM | Échelle de rendu et mémoire vidéo estimée par Godot, en Mio. Ce chiffre dépend du moteur de rendu. |
| Décor | Nombre d’instances régionales sélectionnées avant le masquage par la caméra et temps CPU de la dernière mise à jour des lots, avec son maximum. |
| .NET | Débit approximatif d’allocations gérées du processus en Mio/s. La valeur peut augmenter sans fuite de mémoire. |
| Cycle et file | Temps entre les deux derniers passages de la boucle de séance, pic depuis le lancement de la boucle et commandes en attente. L’intervalle attendu est de 200 ms. |
| SQLite | Durée de la dernière transaction d’échantillon, sérialisation comprise, et maximum depuis l’ouverture de la base. |

Le panneau se met à jour deux fois par seconde. Les pics cumulés incluent le démarrage. Pour isoler une saccade, relever le parcours, la distance, le réglage de qualité, la météo et les valeurs au moment du problème. Les durées d’image incluent la présentation et l’ordonnancement. Elles ne mesurent pas uniquement le GPU.

## Ce qui change

- La boucle d’acquisition et d’enregistrement appartient à RideController. La fenêtre publie ses commandes et lit des instantanés. La fermeture attend la mise au repos du contrôle. La cadence des commandes reste indépendante des images.
- Les changements manuels de capteur attendent la libération de la liaison précédente. Une demande devenue obsolète est ignorée. Si l’arrêt FTMS n’a pas été confirmé, le verrou persiste pendant les reconnexions manuelles de ce panneau. Vérifier le trainer avant de relancer le jeu.
- Les commandes SQLite d’écriture sont préparées une fois par connexion. Les mesures, la position, les intervalles et les passages restent enregistrés dans la même transaction, une fois par seconde active. WAL et synchronisation complète sont conservés.
- La page Performance conserve en mémoire les résultats de 2 048 activités locales terminées au maximum, sans leurs mesures brutes. Les notes de ressenti sont relues. Un changement de profil renouvelle le cache. Les imports restent lus séparément et un import illisible est signalé sans effacer le fichier.
- Les transferts Tredict sont réservés avant envoi. Après interruption, vérifier si l’activité existe déjà sur Tredict avant de renvoyer manuellement une sortie marquée « Réponse à vérifier ».
- Les décors utilisent des tampons réutilisables par type de maillage. Le cockpit masqué suspend les deux reflets et l’animation urbaine. Le moteur de calcul et l’enregistrement restent actifs.

## Matrice de validation

| Fonction | Contrôle du dépôt | Critère |
| --- | --- | --- |
| Séance | RideTests | Ordre des commandes, publication, fermeture et récupération en pause |
| Capteurs | LiveRideTests, Endurance --control | Arrêt retardé, refus de réarmement après arrêt non confirmé, mesures périmées, annulation d’une reconnexion intermédiaire |
| Données | PerformanceTests, SyncTests | Cache isolé par profil, notes à jour, import illisible conservé, transfert interrompu sans renvoi automatique |
| Endurance | Endurance --four-hours, --recoveries | 14 400 mesures de temps virtuel et trois réouvertures, puis 20 arrêts de processus sur une base distincte |
| Image | tools/routes/survey.gd et neopolis.gd | 28 tronçons, masquage, reflets, retour au cockpit, diagnostic et bifurcations |
| Export | tools/test-portable.ps1 | Démarrage, reprise et fin d’entraînement depuis une extraction temporaire |

Pour une mesure reproductible, lancer les commandes suivantes à la racine du dépôt avec le SDK du projet.

```powershell
dotnet run --project tools/Endurance -c Release -r win-x64 -- --profile
dotnet run --project tools/Endurance -c Release -r win-x64 -- --four-hours
dotnet run --project tools/Endurance -c Release -r win-x64 -- --control
dotnet run --project tools/Endurance -c Release -r win-x64 -- --recoveries
```

Le script Godot tools/routes/telemetry.gd utilise un dossier CYCLINGSIMULATOR_DATA_DIR neuf avec un fichier vide isolated-ui-test et l’option utilisateur --ride-smoke. CYCLING_TEST_SECONDS règle la durée réelle entre 120 et 14 400 secondes. Utiliser Forward+ en 1920 × 1080. Vérifier ensuite cette base avec Endurance --audit suivi du chemin du dossier isolé. Le script survey.gd accepte --profile-scenery en développement pour tracer les durées des mises à jour.

## Sur le poste du vélo

Valider la connexion du Tacx et de la ceinture, la perte de cadence, l’arrêt, le retour de liaison et le passage lecture seule vers contrôle explicite. Vérifier la disponibilité réelle des capacités FTMS. Prévoir une séance de quatre heures en temps réel avec vidéo sur le second écran. Comparer les temps d’image et la mémoire à intervalles réguliers. Les simulations sur transport en mémoire ne valident pas ces conditions matérielles.
