# Audit de CyclingSimulator 1.6.0 · 24 décembre 2026

Référence Git `e05f1bb`. Passe locale de fiabilité et de performance. La comparaison porte sur les chemins examinés et les scénarios ci-dessous. Elle ne constitue ni une certification du matériel ni un audit exhaustif de sécurité.

## Décision

Conserver le monolithe modulaire. Un processus Windows et un seul propriétaire des écritures SQLite conviennent à une sortie solo. Séparer progressivement la conduite de séance, les opérations de synchronisation et la présentation. Le premier découpage réalisé concerne la file d’envois. Il permet de tester les interruptions et l’alternance entre fournisseurs sans Godot ni réseau.

## Trajet d’une mesure

| Étape | Responsable | Invariant et observations |
| --- | --- | --- |
| Acquisition | WindowsRideSensors, BluetoothFeed, VirtualTrainer | Le flux réel conserve un âge par champ et une génération de liaison. Un changement de génération suspend la séance. Une notification de vitesse seule ne rafraîchit pas une ancienne cadence. |
| Commande | WindowsErg, LiveErg, BluetoothFeed | Les indications FTMS confirment les écritures. Surveillance indépendante du dessin, rampes, arrêt et retour explicite au contrôle. Disponibilité FTMS et arrêt physique à vérifier sur appareil. |
| Séance | RideScreen.Run, RideSession | Un travailleur interroge la séance toutes les 200 ms. Un échantillon est enregistré par seconde active. Une période manquante ne génère pas une série de valeurs de remplacement. |
| Physique | Training, RoadDynamics, RoadBook, JoltRoadMotor | Trente sous-pas par seconde simulée. La pente, le revêtement, le matériel, le meneur et le freinage alimentent le calcul longitudinal. La prévision utilise quatre sous-pas par seconde et un intégrateur analytique. |
| Entraînement | TrainingProgress, WorkoutPlanReader, Fitness, TrainingInsights | Les intervalles progressent selon le temps ou la distance. Les interruptions cassent les fenêtres de puissance. Les analyses de performance lisent une autre connexion en lecture seule. |
| Persistance | RideStore, TrainingStore, SectionStore | Verrou exclusif de l’écrivain, WAL, synchronisation complète et transaction par échantillon avec point de reprise et éventuel passage. Garder ces garanties avant d’essayer des écritures groupées. |
| Restitution | RideView, CircuitView, NightBike, PelotonRider | L’écran lit le dernier instantané et interpole les positions. Un monde Jolt distinct anime le cycliste. Les déformations de peau restent visuelles. |
| Monde | AtlasView, Landscapes, Neopolis, CityWeather | Décor régional par lots, cache spatial et deux passes de reflets indépendantes. Les animations urbaines peuvent être suspendues hors champ. |
| Échanges | DeliveryQueue, StravaSession, TredictUpload, ActivityFile | Une seule requête d’envoi à la fois. Les réservations sont locales. Le réseau utilise une tâche séparée de la boucle de contrôle. Les archives FIT restent disponibles pour une reprise manuelle. |

## Changements vérifiés

- **Cockpit masqué.** Avant correction, l’ouverture de Performance laissait le reflet du canal en mode permanent et les bateaux avançaient encore. Le test Godot échouait sur les deux assertions. Désormais les deux rendus de reflets sont désactivés et les animations 3D suspendues pendant que la séance reste indépendante. Le retour au cockpit réactive les effets. Le poids du reflet routier est envoyé aux matériaux uniquement quand il change.
- **Historique.** SQLite renvoie directement un booléen pour le contrôle ERG. La fenêtre cumulée de 7 201 valeurs réutilise un tampon remis à zéro après chaque analyse. La fermeture de l’onglet ou une nouvelle demande annule le calcul précédent. Les imports JSON cassés sont comptés et conservés sur disque. Un test couvre deux fichiers illisibles avec une sortie locale valide.
- **Synchronisation.** Une coupure entre un envoi Tredict et sa réponse pouvait laisser le fichier dans la file active. La réservation est désormais persistée avant le départ. Au redémarrage, la sortie passe à « Réponse à vérifier ». Le renvoi manuel conserve le même FIT. Une réponse tardive ne peut plus remettre une sortie Tredict synchronisée en attente. Les réponses réseau transitoires gardent leur politique de nouvelles tentatives. Une livraison exactement une fois dépend également du service distant.
- **Charge de la boucle de sortie.** La file d’envois quitte RideScreen. Si un envoi se termine en roulant, le résultat est enregistré immédiatement et la reconstruction complète de la liste attend la pause. Pour l’altitude, la simulation évite de calculer et de normaliser le vecteur latéral. L’espacement des stations est calculé une fois par route.

## Mesures reproductibles

Windows, .NET 10, Release win-x64. Le nouveau scénario `tools/Endurance/ProfileSweep.cs` a été exécuté aussi sur une copie de la référence avec le même outil. Chaque série comprend un échauffement puis sept passages. Les nombres sont les médianes de la deuxième comparaison appariée, sur données synthétiques locales.

| Charge | Avant | Après | Contrôle |
| --- | ---: | ---: | --- |
| 20 prévisions | 50,12 ms | 49,37 ms | Somme des durées identique. Écart de temps trop faible pour conclure |
| 20 sorties analytiques de 1 800 secondes | 110,07 ms | 96,55 ms | Somme distance et dénivelé identique, environ 12 % de temps en moins |
| Lecture et analyse de 30 sorties de 3 600 mesures | 140,82 ms | 96,07 ms | Total des secondes ERG et des puissances normalisées identique |
| Allocations gérées du fil d’analyse | 6 121 216 octets | 75 200 octets | Réduction de 98,8 % après échauffement |

Les temps varient. Une première comparaison donnait 132,45 puis 127,25 ms pour l’historique, avec les mêmes volumes alloués. Les allocations cumulées sur ce fil ne représentent ni la mémoire totale du jeu ni la VRAM. La simulation accélérée ne chronomètre pas le moteur Jolt natif, le rendu ou les écritures SQLite en séance.

## Bilan de vérification

- **190 tests .NET** réussis, dont 88 Core et 102 Infrastructure. Construction Windows sur copie isolée, contrôles Godot du vélo et du cycliste, démarrage du ZIP, reprise après interruption et fin d’entraînement réussis.
- **400 scénarios de prévision** sur 60 443 km simulés. Écart relatif moyen de 0,0744 % et maximum de 0,1255 % entre prévision et simulation analytique de référence. Les deux utilisent les mêmes lois de résistance. Ce contrôle mesure leur cohérence interne.
- **20 interruptions de processus** sur base temporaire, avec 3 600 mesures contrôlées. **5 000 scénarios FTMS en mémoire**, 1 393 635 cycles et 5 000 tentatives d’arrêt. Aucun test de liaison radio physique ni envoi réel à un service externe.
- **Néopolis en 1080p**, RTX 4060 Ti, Forward+, Ultra, 900 images, échelle 1. Essai isolé à 60,06 images/s de moyenne, 15,92 ms de médiane et 29,74 ms au 95e centile. La répétition sous charge de construction donnait 29,99 ms au 95e centile. La variabilité persiste sans compilation. Le scénario mesure les intervalles entre images côté moteur. Pour isoler la cause, mesurer séparément l’attente de synchronisation, le processeur et le GPU. L’essai initial avant correction sur 300 images donnait déjà 29,79 ms au 95e centile.
- Archive locale de contrôle dans `artifacts/Audit-1.6`. SHA-256 `5AFFE84F3187B95B84455EC5C5F1A2F926E1E99CC793C6F198E9A18E04BE2358`. Version du projet inchangée. Aucun déploiement.

## Priorités suivantes

| Priorité | Risque ou coût restant | Expérience et critère de décision |
| --- | --- | --- |
| Haute | Une reconnexion manuelle lance de nouveaux abonnements sans attendre la fin complète des anciens dans RideSensorPanel. Le recouvrement réel des écritures reste à établir. | Sérialiser la transition après un essai à arrêt retardé. Vérifier qu’aucune consigne de la nouvelle liaison ne part avant la fin confirmée de l’ancienne. Vérifier aussi la déconnexion physique du Tacx. |
| Haute | Un enregistrement lent ou la préparation d’un gros FIT peut retarder le travailleur. Les commandes sont dépilées sans limite de temps. | Journaliser les percentiles des intervalles entre ticks, le temps de transaction et la profondeur de file sans données personnelles. Tester une sortie de plusieurs heures sous charge disque, puis décider si l’encodage doit rejoindre une file de lecture indépendante. Ne pas déplacer la commande FTMS vers la boucle graphique. |
| Haute | Les moyennes graphiques masquent les images longues. Le décor est réévalué par pas de 24 m et les transformations des lots visibles sont réécrites. | Corréler les images lentes avec le chargement des sites, les reflets et les allocations. Évaluer une mise à jour par cellules stables. Comparer les 95e et 99e centiles, la VRAM et les défauts de raccord sur la machine cible avec vidéo sur le second écran. |
| Moyenne | La page Performance relit les mesures de toutes les sorties. La liste des activités reconstruit toutes les légendes. | Tester 1 000 sorties avant d’ajouter des résumés persistants. Versionner le calcul, invalider sur changement de profil, d’import ou de données. Paginer les légendes. |
| Moyenne | RideScreen est réparti sur 11 fichiers partiels. RideStore en occupe 7. Le transport Windows, le contrôle de séance et la présentation restent proches. | Extraire ensuite l’orchestration de séance de RideScreen.Run avec horloge injectée. Garder un seul écrivain, introduire des commandes typées et tester pause, fermeture et erreurs de stockage sans interface. |
| Moyenne | Les instantanés contiennent des tableaux mutables et les états de transfert sont des libellés français persistés. | Stabiliser les identifiants internes, conserver la lecture des données 1.5 et 1.6, tester les migrations sur copies. |
| Moyenne | Un précédent import à froid de Godot avait nécessité une relance. La nouvelle tentative du script ne suffit pas à en expliquer la cause. | Répéter des constructions vierges, conserver les journaux de diagnostic et suivre les codes de sortie de chaque étape. |

## Rejouer les contrôles

Depuis la racine du dépôt avec le SDK du projet, en utilisant les profils temporaires des scripts.

```powershell
.\tools\build.ps1
dotnet run --project tools/Endurance -c Release -r win-x64 -- --profile
dotnet run --project tools/Endurance -c Release -r win-x64 -- --control
dotnet run --project tools/Endurance -c Release -r win-x64 -- --recoveries
dotnet run --project tools/Endurance -c Release -r win-x64 -- --forecast
```

Le scénario Godot `tools/routes/neopolis.gd` requiert une fenêtre 1920 × 1080, Forward+, un profil isolé avec le marqueur `isolated-ui-test`, les variables CYCLING_ART_OUTPUT et CYCLINGSIMULATOR_DATA_DIR et les options utilisateur `--ride-smoke --passage --extended`.
