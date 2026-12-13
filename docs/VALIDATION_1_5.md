# Dossier technique 1.5.0 · Chrono

Ce relevé concerne le premier installateur du dossier **CHRONO**. Pour la révision du cycliste au même numéro de version, voir les [contrôles et empreintes du dossier CORPS](CORPS_1_5.md).

## Décisions du 13 décembre 2026

**D01 · Temps de référence.** Le domaine C# suit le décalage sur le tronçon orienté et la distance cumulée de la sortie. Un franchissement fractionne la seconde de mesure et pondère les watts sur la durée réellement passée dans le secteur. La référence est classée par révision du tracé, lien et source de mesure. Le champion simulé et le champion Bluetooth peuvent donc différer. Un nouveau tracé nécessitera une autre révision. La position du chevron vient de l’interpolation inverse des temps enregistrés. Cette trace compacte sert de repère de rythme, sans prétendre reproduire chaque mouvement.

**D02 · Persistance locale.** La version 5 de SQLite ajoute une table de passages attachée à la mesure finale. Les opérations partagent la transaction de la mesure et du point de reprise. Sur une base 4, la sauvegarde en ligne est contrôlée par `PRAGMA quick_check` avant tout changement de schéma. Les migrations précédentes conservent leur copie d’origine. Un incident d’écriture invalide la transaction. L’ordre des records vient de la séquence d’insertion au lieu de l’horloge du PC. Une trace intermédiaire illisible laisse le résultat final consultable et le guidage choisit la trace exploitable suivante.

**D03 · Prévision.** Le catalogue calcule la durée sur un worker, avec une seule prévision en cours et prise en compte des changements de sélection. Même modèle de forces que la simulation, intégration au point milieu à 4 Hz pour la carte et 30 Hz pour la sortie, avec vitesse initiale, gabarit, posture, courbure et relances. L’estimation devient indisponible si le cycliste ne peut plus redémarrer. Les projections ne pilotent jamais le matériel.

**D04 · Commande.** Un seul propriétaire FTMS. Une valeur de puissance hors de la plage de cohérence du modèle (0–3 000 W) ou une cadence invalide efface le champ concerné. Un champ absent peut encore arriver par une seconde notification. L’ancienneté reste contrôlée séparément pour chaque champ. Une pente non finie annule le pilotage. La cible affichée est distincte du dernier acquittement. Les limites de charge, les délais de surveillance et la reprise explicite sont conservés. Une perte de liaison peut empêcher la transmission de l’arrêt.

**D05 · Graphisme.** Maintien de Godot 4.7.2 .NET et du rendu Mobile par défaut. Les hélices suivent les repères 3D de la chaussée. Chaque hélice utilise une seule surface indexée pour ses trois brins. Animation dans le shader, éclairage au sol approché, sans lumière dynamique supplémentaire. L’éclipse et son anneau partagent le repère du ciel. Les portiques restent fixes et le texte est masqué à moins de 6 m. Les détails sont désactivables. Le panneau F3 calcule les intervalles réels entre images sur une fenêtre de 120 valeurs, cesse d’échantillonner quand il est masqué et n’alimente jamais le contrôle.

**D06 · Corps et casque.** Le [modèle de mouvement](../tools/art/rider/README.md) sépare le bassin, le thorax, les deux clavicules, les bras, la nuque et le crâne. Le solveur à amortissement critique suit la phase du pédalier, la prise des mains et l’inclinaison réelle du vélo dans la scène. Les cibles des poignets et des chaussures sont imposées dans le repère du vélo. Le casque est reconstruit hors ligne, sans dépendance de création au lancement du jeu.

**D07 · Prise haute.** Une position ouverte intermédiaire et une prise modelée autour de la guidoline remplacent la rotation rigide de la main. Le gant possède cinq doigts distincts. La manchette suit le poignet et l’orientation de l’avant-bras. Les deux côtés se déplacent à tour de rôle.

## Matrice d’acceptation

| Besoin | Critère | Vérification |
| --- | --- | --- |
| Chronométrage | Départ et arrivée interpolés, quatre sommets, pause ou coupure sans faux record | SectionTests, SectionStorageTests |
| Reprise et migration | Une copie lisible de la base 4, échec sans perte, aucun doublon | SectionStorageTests, RideTests |
| Puissance | Trois secondes contiguës, zéro inclus, remise à zéro après pause | SectionTests, SectionStorageTests |
| Prévision de cols | Écart de durée inférieur à 1 % sur la campagne de parcours | ExpeditionTests, ForecastSweep |
| Contrôle | Pas d’écriture de charge après annulation, respect du pas et de la plage, tentative d’arrêt après contrôle | LiveRideTests, ControlSweep |
| Lisibilité | Portiques sans masquage, chrono visible puis bilan mis à jour, commandes accessibles | tools/routes/chrono.gd, night.gd, verify.gd |
| Endurance | Une mesure et une position par seconde, intégrité SQLite, reprise sans réactivation | tools/Endurance, tools/routes/endurance.gd |
| Cycliste | Écart des articulations inférieur à 1 mm, cales à moins de 2 mm, roulis maximal de la tête en danseuse inférieur à 2° sur le scénario | tools/art/rider/verify_rider.gd, motion.gd |
| Mains en haut | Transfert indépendant, appui du pouce sous la guidoline, ≥ 15 échantillons par zone à moins de 1 mm | prepare_tops.py, verify_rider.gd et vues de studio |
| Cible | 1080p avec vidéo, p95 ≤ 16,7 ms en régime stable, comportement du Tacx | À confirmer sur N100 et Arc A380 |

## Essais reproductibles

Utiliser le SDK .NET verrouillé. Les outils de durée utilisent une source virtuelle et des dossiers temporaires. Aucun compte distant ni matériel n’est nécessaire.

```powershell
.\tools\build.ps1
dotnet restore tools/Endurance --locked-mode
dotnet build tools/Endurance --no-restore
$bench = '.\tools\Endurance\bin\Debug\net10.0\Endurance.exe'
& $bench --forecast
& $bench --control
& $bench --recoveries
& $bench 9000 10
# Remplacer le chemin par celui affiché sur la ligne ENDURANCE
& $bench --audit '<dossier de test>'
# Sur une sortie virtuelle de la 1.4 enregistrée dans un dossier cycling-endurance- du répertoire temporaire
& $bench --upgrade-copy '<dossier de test en version 4>'
```

Le test Godot se lance depuis la racine du dépôt avec l’exécutable console Godot .NET défini dans `$godot`. Utiliser un dossier neuf pour chaque essai.

```powershell
$dir = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString('N')))
$env:CYCLINGSIMULATOR_DATA_DIR = $dir.FullName
$env:CYCLING_ART_OUTPUT = $dir.FullName
New-Item -ItemType File -Path (Join-Path $dir.FullName 'isolated-ui-test')
& $godot --path src/Game --rendering-method mobile --resolution 1920x1080 --script (Resolve-Path tools/routes/endurance.gd).Path -- --ride-smoke --duration=5400 --route=19
.\tools\routes\summarize.ps1 -Folder $dir.FullName
& $bench --audit $dir.FullName
```

Lancer ces exemples dans une console réservée aux essais puis la fermer pour écarter les variables de test. Pour tester le regard en sortie, remplacer les deux derniers arguments de l’essai Godot par `--duration=120 --route=9 --gaze`. Pour suivre le franchissement du Galibier, utiliser `--duration=2700 --route=9 --summit`.

Le test de regard compare, deux fois par seconde, la rotation du crâne et la variation de cap de la route au cours de la seconde suivante. Au-delà de 2° de changement de cap, les deux doivent aller dans le même sens dans au moins 80 % des observations, avec au moins cinq observations. Ces relevés se chevauchent et peuvent appartenir à un même virage. Ce contrôle vérifie la direction, sans évaluer la qualité artistique.

## Mesures et portée

- 159 tests .NET, dont 61 du cœur et 98 de l’infrastructure. Aucune erreur. Vérification des maillages du vélo, des deux manivelles de 172,5 mm et de 97 poses du cycliste avec une erreur maximale de 1,734 mm entre chaussure et pédale.
- 4 200 poses dynamiques à 30, 60 et 120 Hz. Décalage maximal des pivots du cou, des clavicules et des bras de 0,211 mm. La position finale du point de contrôle du casque varie de 1,05 mm au plus entre deux fréquences successives. Ces écarts portent sur les pivots du squelette.
- 2 880 poses supplémentaires à 60 Hz. Le premier essai révélait un écart de 18,89 mm à la pédale en danseuse. Après correction de l’orientation 3D des jambes, écart maximal inférieur à 0,001 mm dans le calcul des cales. Roulis maximal du crâne par rapport à la route de 0,71° en danseuse stabilisée. Inspection de vues extraites du film de 1 440 images. Le naturel du geste reste à apprécier en jeu.
- 400 enchaînements accélérés, 20 départs, quatre ordres de passage et cinq gabarits/efforts. 60 443,32 km et 3 371,03 heures de jeu simulées en 257,7 s. Écart relatif moyen de durée 0,0731 %, maximal 0,1184 %. Il s’agit d’une comparaison interne à puissance constante. Le modèle ne prédit ni la fatigue ni le temps sur route réelle.
- 5 000 scénarios FTMS en mémoire. 1 393 635 cycles, 885 965 écritures de cible simulées, 5 000 tentatives d’arrêt. Coupures, puissance absente ou aberrante, cadence basse, refus et arrêts non confirmés. Aucun accès radio pour ce banc.
- 20 fins brutales de processus de test après validation de blocs de 180 secondes, journal WAL encore présent. Reprise à vitesse nulle et en pause, profil, trace et position conservés. Une fois la sortie terminée, l’audit externe en lecture seule retrouve 3 600 mesures consécutives et autant de positions, 32 598,38 m, un record et aucune violation d’intégrité. Le processus s’interrompt après validation de la transaction. Un autre test provoque une erreur avant validation et vérifie son annulation.
- Deux passages réels dans le jeu sur Les Salines avec trainer virtuel. Première référence en 1 min 42,9 s. Au retour, le cycliste a d’abord pris du retard puis gagné 9,1 s. Le test vérifie l’écran de bilan, le compteur de deux essais et le statut de record en 1 min 33,8 s.
- Les mesures graphiques sont prises sur la RTX 4060 Ti du poste de développement. Les captures et leur lecture GPU sont exclues des intervalles. Les percentiles sont calculés séparément par minute. La mémoire rapportée par Godot couvre une partie des allocations du processus.
- Aucune validation physique du Tacx, de la ceinture ou de la cible Arc A380 pendant cette campagne. Aucun envoi réel à Tredict ou Strava. La résistance, la coupure électrique et les performances avec vidéo restent à confirmer sur le poste du vélo.

- Prise haute sur le cintre du jeu. Le modèle géométrique approché relève 114 points de contact pour la paume, 246 pour le pouce et 438 pour les autres doigts. La pénétration maximale estimée est de 0,351 mm sur le haut et de 0,390 mm sur les cocottes. Le test des cibles de déformation indépendantes passe. Les mesures sont faites sur le maillage de création aux positions finales.

### Rendu et endurance

Sur les deux premières minutes de Cinq Cols, aucun changement de cap n’a atteint le seuil prévu. Ce test a donc échoué par manque de virages. Sur les deux premières minutes du Galibier avec les mêmes seuils, le regard était orienté dans le sens attendu sur 107 relevés sur 107, avec une rotation maximale de 7,82°.

Une copie instantanée de la sortie en cours sous 1.4.0 a permis d’exercer la mise à niveau de la base 4 vers 5. Les 8 539 mesures et leurs positions (83 931,70 m), la sortie et son point de reprise sont identiques dans la copie source, la sauvegarde et la nouvelle base. Le jeu retrouve la sortie en pause. Aucun chrono rétroactif. Le test ouvre le fichier d’origine en lecture seule et migre uniquement un duplicata isolé.

Godot Mobile en 1 920 × 1 080, mode Auto · 60, sans vidéo externe. Le contrôle automatique de la carte, le changement de puissance prévisionnelle et le panneau F3 passent. Vérification du vélo complet en mouvement réussie sur Mobile, Compatibility et Forward+, avec une distance maximale de 0,346 mm entre la cale du squelette et le centre de la pédale en coordonnées monde. Ces observations portent sur le poste de développement. La sortie de 90 minutes a précédé la dernière révision du cycliste.

| Mesure par fenêtre de 60 s | Grande Traversée |
| --- | ---: |
| Durée du relevé | 90 min |
| Images mesurées | 323 970 |
| Fenêtres avec p95 ≤ 16,7 ms | 82 sur 90 |
| Médiane des p95 | 16,688 ms |
| Pire p95 | 16,760 ms |
| Images de plus de 33,33 ms | 5 |
| Durée de la pire image | 98,35 ms |
| Échelle 3D minimale | 100 % |
| Mémoire vidéo maximale aux relevés | 266,84 Mio |
| Mémoire statique Godot aux premier et dernier relevés | 224,68 → 225,93 Mio |

Les cinq images longues sont groupées aux minutes 32 et 33. Leur cause reste indéterminée. Le seuil de 16,7 ms n’est donc pas atteint dans toutes les fenêtres. La sortie complète inclut trois secondes de lancement avant le relevé. L’audit SQLite retrouve 5 403 secondes consécutives, 52 820,87 m, 352,10 m de D+ et deux chronos. Les vues changent toutes les cinq minutes.

Le deuxième essai avec rendu a couvert 45 min sur le Galibier. Le chronomètre de montée s’arrête en 33 min 42,7 s. Le bandeau d’arrivée disparaît et la descente commence. L’audit retrouve 2 703 secondes, 17 881,46 m, 584,13 m de D+ et un résultat. Sur 161 979 intervalles, 41 minutes sur 45 respectent le seuil de p95. Le plus long intervalle a duré 66,54 ms. Le modèle du cycliste était celui du début de cet essai. D’autres travaux graphiques et des compilations se déroulaient sur le même poste.

### Deux sorties en temps réel sans rendu

| Version et parcours | Temps écoulé | Mesures et positions | Distance | D+ | Reprises vérifiées | Plus long appel à Tick |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1.4.0 · Grande Traversée | 2 h 45 | 9 899 | 92 685,14 m | 982,56 m | 5 | 11,66 ms |
| 1.5.0 · Les Salines | 2 h 30 | 8 999 | 94 410,30 m | 0 m | 4 | 10,32 ms |

Les processus ont fonctionné en parallèle dans deux dossiers temporaires. Le banc interroge la session toutes les 50 ms jusqu’à la durée prévue et n’ajoute pas de mesure après l’échéance. Le premier créneau enregistré est 1. Sur les deux parcours le dernier créneau est égal au nombre de lignes, sans trou ni doublon. Les contrôles SQLite d’intégrité et de clés étrangères passent. Les Salines comportent quatre passages et une meilleure référence. Ces durées ne constituent pas une mesure de la latence Bluetooth.

Après clôture de la sortie en 1.4, la migration d’une nouvelle copie passe aussi. Les 9 899 observations, la même quantité de positions, l’historique et l’état de la sortie correspondent à la source dans la sauvegarde et dans la base 5. Les valeurs sont comparées champ par champ.

### Installation Windows

L’export autonome et l’installateur Inno Setup sont reconstruits après la révision des mains. Contrôle de l’installation 1.4.0 vers 1.5.0 dans un répertoire temporaire, avec activité simulée interrompue, reprise et fin de la sortie, vérification des raccourcis et de l’icône, lancement des deux rendus depuis le raccourci PowerShell, séance, file de transfert hors ligne et désinstallation. Les empreintes des fichiers témoins sont préservées. La découverte BLE installée s’est achevée. Aucun appareil n’a été piloté.

L’installateur `CyclingSimulator-1.5.0-win-x64.exe` pèse 209 618 726 octets. Son empreinte SHA-256 est `AD1252C6763518D2CD0B597D11E581A6180E8A5082427DD3750027D4E8B9C3C4`. La vidéo de démonstration a été décodée intégralement avec FFmpeg sans erreur. Elle reste hors du dépôt et de l’installateur.

### Dernier contrôle en jeu avec la nouvelle prise haute

Le 13 décembre 2026, parcours Alpe d’Huez, `--duration=540 --route=6 --gaze`, 1 920 × 1 080, rendu Mobile en Auto · 60, trainer virtuel. [Capture en montée à 10,5 %](apercus/alpe-1.5.0.jpg). Les vues arrière et guidon ont été exercées. La rotation de la tête va dans le sens de la courbe sur 109 relevés admissibles sur 109, avec une amplitude maximale de 14,55°.

Les neuf minutes mesurées couvrent 32 386 intervalles. Les neuf p95 sont inférieurs ou égaux à 16,692 ms. Médiane des neuf p95 de 16,681 ms, intervalle maximal de 17,678 ms. Échelle 3D maintenue à 100 %, mémoire vidéo rapportée jusqu’à 268,78 Mio. Après clôture, l’audit SQLite retrouve 544 secondes consécutives en incluant le démarrage, 1 636,04 m et 155,48 m de D+. La sortie s’est terminée avant le sommet et n’a donc pas produit de chrono de col. Résultats sur la RTX 4060 Ti, sans diffusion vidéo externe.
