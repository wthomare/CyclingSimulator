# Cycliste 1.5.0 · Mouvement du corps

## Essai sur le PC du home trainer

Sur la clé USB, ouvre le dossier **CyclingSimulator-1.5.0-CORPS**. Tu peux regarder **01-Cycliste-60fps.mp4** avant d’installer quoi que ce soit. La vidéo dure 30 secondes et utilise six cadrages fixes par rapport au vélo.

| Séquence | Ce qu’il faut regarder |
| --- | --- |
| 0 à 6 s | Le menton s’abaisse puis remonte indépendamment du dos. Le casque et les lunettes suivent la tête. |
| 6 à 10 s | Les mains changent d’appui et les coudes suivent sans allonger l’avant-bras. |
| 10 à 16 s | En danseuse, les épaules et le bassin accompagnent les appuis, la tête amortit le roulis. |
| 16 à 24 s | Le buste s’abaisse. Les cuisses et les mollets travaillent en alternance. |
| 24 à 30 s | En roue libre, observe le maillot entre les omoplates. Le souffle se calme progressivement. |

Ferme le jeu puis lance **CyclingSimulator-1.5.0-win-x64.exe** depuis le dossier **CORPS**. Garde le dossier d’installation habituel et tes activités. L’ancien installateur reste dans le dossier **CHRONO**. Les deux portent le numéro 1.5.0.

Pour vérifier le rendu, une sortie libre virtuelle suffit. Essaie le Galibier en vue extérieure, change de caméra puis reviens en vue arrière. Vérifie que le col reste fermé, que les mains restent en appui une fois la prise établie et que la tête tourne naturellement. En vue guidon, les jambes doivent rester invisibles. Il reste à juger le naturel du geste et la fluidité sur ton Arc A380 en usage habituel. Aucun réglage de résistance nécessaire.

## Décisions du 13 décembre 2026

Le modèle conserve la base anatomique MakeHuman hm08 sous CC0, la tête, le matériel et les gants ajustés au cintre. Le maillage de la nuque et sa jonction avec la mâchoire ont été remodelés. Le squelette passe de 22 à 30 os pour 133 230 triangles et 27 surfaces. Les nouveaux os pilotent deux segments du dos, deux segments cervicaux supplémentaires, les omoplates et les yeux.

Le solveur relie le bassin, le dos, les épaules et le crâne par des pivots en positions anatomiques approximatives. Il répartit le balancement et la flexion entre plusieurs segments. Les deux jambes suivent la nouvelle position des hanches. Les coudes absorbent le déplacement des épaules pendant que les mains gardent leurs points d’appui. Le regard se déplace plus vite que le crâne. Un bref regard vers le cintre est réservé au pédalage assis hors virage et hors position basse.

La posture s’inspire des recherches sur [le tronc et les membres supérieurs en selle et en danseuse](https://pubmed.ncbi.nlm.nih.gov/27136397/) et [la courbure du dos et des cervicales selon la hauteur du cintre](https://pubmed.ncbi.nlm.nih.gov/22317700/). Les amplitudes, déphasages et temps de retour au repos sont des réglages visuels provisoires. Le simulateur ne mesure ni les forces articulaires ni la respiration du joueur.

La puissance et la vitesse angulaire du pédalier modulent quatre enveloppes de contraction de chaque jambe. Le matériau déforme localement la surface des quadriceps, fessiers, ischio-jambiers et mollets. La respiration anime séparément l’abdomen et le thorax. La mise en charge des bras agit aussi sur les manches et le dos. Le modèle simplifie les volumes musculaires sous la peau et le textile, sans simuler les fibres ou les tendons individuels. Ces calculs restent dans le rendu. Le pilotage Bluetooth, la simulation de vitesse et les données de séance sont inchangés.

## Matrice de validation

| Exigence | Contrôle | Résultat |
| --- | --- | --- |
| Garder les prises | Test des gants puis transfert indépendant | Cocottes, haut et bas du cintre validés |
| Continuité des articulations | 4 200 poses à 30, 60 et 120 Hz, écart maximal 1 mm | Moins de 0,20 mm. Écart de position finale entre fréquences inférieur à 0,77 mm |
| Conserver les appuis des pieds | 97 phases du clip et 2 880 poses dynamiques, tolérance 2 mm | Maximum de 1,734 mm sur le clip et moins de 0,001 mm en dynamique |
| Stabiliser la tête en danseuse | Roulis résiduel inférieur à 2° | Maximum de 0,76° dans le scénario de balancement |
| Mobilité de la nuque et des yeux | 2 400 poses, débattement de 8 à 30° entre crâne et thorax en incluant le regard vers le cintre | 13,79° et dérive du centre de l’œil droit inférieure à 0,001 mm |
| Respiration et relâchement | Même séquence, repos puis effort puis roue libre | Amplitude normalisée de 0,34 au repos, 1,00 à l’effort, 0,41 en fin de récupération. Les quatre groupes de chaque jambe se relâchent en moins d’une seconde |
| Construction et rendu | Compilation, tests .NET, contrôles Godot | 159 tests .NET réussis. Vélo et cycliste validés. Contrôle du poids des nouveaux os sur les maillages importés |
| Caméras et affichage | Sortie virtuelle en 1080p avec changement de vue | Mobile, Compatibilité et Forward+ réussis, écart maximal des cales inférieur à 0,55 mm |
| Regard en courbe | Orientation de la tête comparée à la direction de la route une seconde plus tard, seuil de 80 % | Galibier virtuel, 98 relevés sur 106 au premier essai, puis 106 sur 106 après réduction du mouvement latéral en courbe. Rotation maximale de 7,82° |
| Mise à jour | Installation sur le paquet CHRONO, reprise d’une activité interrompue, réinstallation et désinstallation en profil isolé | Reprise et fin de sortie réussies. 142 journaux témoins conservés par empreinte. Détection BLE seule, sans commande du Tacx |

Le deuxième essai du Galibier en 1080p Mobile sur **RTX 4060 Ti** a produit 7 187 images en 120 secondes. Le pire 95e centile par minute atteint 16,681 ms. Aucune image au-dessus de 33 ms. L’audit SQLite confirme une activité terminée de 623,16 m et une base intègre. Ce test ne couvre pas l’Arc A380 avec lecture vidéo sur un autre écran.

## Fichiers vérifiés sur la clé

| Fichier du dossier CORPS | SHA-256 |
| --- | --- |
| `CyclingSimulator-1.5.0-win-x64.exe` | `A614E29C41EB9AEEA803803F2DEF0026D35312E1A57F7904C2102BEF934623AC` |
| `01-Cycliste-60fps.mp4` | `5413696629033261D1DE11E1D7DC25F9D159AF147AC2AA257075F7384FE05ABF` |

Le film H.264 de 1 800 images a été décodé intégralement avec FFmpeg. Il a été généré en studio avant le dernier ajustement de l’anticipation des courbes. Le studio impose la pose et ne fournit aucun virage au solveur. Le test du Galibier utilise la version finale.

[Reconstruction, tests et génération du film](../tools/art/rider/README.md). La vidéo est calculée image par image avec une cadence imposée. Les 60 images/s du fichier ne mesurent pas la vitesse de rendu du PC cible.
