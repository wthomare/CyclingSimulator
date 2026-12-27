# Historique des versions

[Retour à la présentation de l’application](README.md)

Les guides, décisions et résultats ci-dessous correspondent à chaque version au moment de sa publication.

## 1.6.1 · Néopolis, Canopée et stabilité

- La carte du monde situe Néopolis entre Estuaire et Lagune. Les [quatre départs urbains](docs/CIRCUITS_URBAINS.md) portent le réseau à 24 parcours et 383,84 km de routes distinctes.
- La [Canopée](docs/CANOPEE.md) grimpe de 150 m sur un secteur chronométré de 1,75 km. Elle relie les jardins suspendus et le belvédère avant la descente vers la place.
- Les [Halles et les quais](docs/GALERIES.md) accueillent des commerces, des ateliers cyclistes et des [animations urbaines](docs/VIE_URBAINE.md), dont des tramways et des ascenseurs vitrés.

La boucle de séance et la file de synchronisation sont isolées de l’affichage. Les reconnexions manuelles attendent la fin de la liaison précédente. Les écritures SQLite sont préparées et les calculs des activités terminées sont réutilisés. Les décors utilisent des transferts groupés et le diagnostic F3 suit les images, le chargement du paysage, la mémoire et l’enregistrement.

[Guide et critères de vérification](docs/VERSION_1_6_1.md) · [Résultats de la 1.6.1](docs/VALIDATION_1_6_1.md) · [Audit initial de la 1.6](docs/AUDIT_ARCHITECTURE_1_6.md)

## 1.6.0 · Sillage

- La simulation intègre l’aspiration, le revêtement, les virages, l’altitude, l’équipement et la posture. Le départ et les accélérations sont progressifs.
- Le cycliste articulé change de prise, boit et se met en danseuse. Le visage, les mains et les muscles réagissent à l’effort et aux irrégularités du sol.
- Néopolis associe quartiers, métro, canaux et lumière dynamique. Les routes de montagne alternent crêtes, falaises, bosquets et cascades. Les 28 tronçons bénéficient des nouveaux matériaux et de la météo.
- Les réglages graphiques modulent la portée du décor, les ombres et les reflets. L’édition portable conserve les données du profil Windows.

[Guide de la 1.6](docs/VERSION_1_6.md) · [Physique](docs/PHYSIQUE_16.md) · [Paysages](docs/PAYSAGES.md) · [Tests](docs/VALIDATION_1_6.md)

Le contrôle depuis une copie propre a réussi avec 187 tests .NET. Les essais de démarrage, de reprise et de fin d’entraînement depuis le ZIP ont réussi sur profil isolé. Un premier import à froid a subi un arrêt natif de Godot. Le second essai sur une copie vierge a réussi dès le premier import.

Archive portable Windows x64 testée de 266 971 305 octets, SHA-256 `4088409BAF6C8E946B0419C04A89E627349869F21818BE28ADB45EA7A64C38C3`.

## 1.5.0 · Chrono

[![Le Lagon et ses hélices lumineuses, en immersion](docs/apercus/lagon-1.5.0.jpg)](docs/VERSION_1_5.md)

**[Essayer Chrono](docs/VERSION_1_5.md)** · Sur Les Salines, roule 200 m pour rejoindre la ligne puis donne le rythme sur un kilomètre. Termine la sortie et repars pour battre ta référence. Un chevron doré matérialise ton meilleur passage. L’historique sépare le home trainer Bluetooth et la simulation.

Les **20 secteurs** comprennent huit sprints, huit secteurs d’un kilomètre et les quatre grands cols. Pour planifier un enchaînement, choisis tes sommets sur la carte et ajuste la puissance de prévision. Le jeu estime le temps jusqu’au dernier sommet sans toucher à la résistance.

### Le cycliste en mouvement

Le bassin suit les pédales, le dos accompagne l’effort et la nuque laisse la tête s’orienter vers la route. Le thorax continue de se soulever en roue libre pendant que les jambes se relâchent. [Voir les essais du cycliste et les limites du modèle](docs/CORPS_1_5.md).

[![Mouvement du cou et du regard en selle, extrait animé du jeu](docs/apercus/nuque-1.5.0.webp)](docs/CORPS_1_5.md)

| [Coque et aérations](docs/apercus/casque-1.5.0.jpg) | [Diffuseur arrière](docs/apercus/diffuseur-1.5.0.jpg) | [En danseuse](docs/apercus/danseuse-1.5.0.jpg) |
| --- | --- | --- |
| ![Casque de trois quarts](docs/apercus/casque-1.5.0.jpg) | ![Sorties d’air et molette](docs/apercus/diffuseur-1.5.0.jpg) | ![Appui sur les cocottes](docs/apercus/danseuse-1.5.0.jpg) |

La main s’ouvre pendant le transfert puis les doigts épousent la guidoline. [Voir les deux appuis de face](docs/apercus/prise-haute-1.5.0.jpg) et [le placement du pouce sous le cintre](docs/apercus/pouce-1.5.0.jpg).

[![En prise haute dans la montée de l’Alpe d’Huez après cinq minutes de simulation](docs/apercus/alpe-1.5.0.jpg)](docs/apercus/alpe-1.5.0.jpg)

### Sur la route

| [Poursuivre sa référence](docs/apercus/chrono-1.5.0.jpg) | [Comparer ses chronos](docs/apercus/records-1.5.0.jpg) | [Enchaîner les cols](docs/apercus/itineraire-1.5.0.jpg) |
| --- | --- | --- |
| ![Repère doré sur Les Salines](docs/apercus/chrono-1.5.0.jpg) | ![Deux passages et record battu](docs/apercus/records-1.5.0.jpg) | ![Alpe d’Huez et Ventoux à puissance constante](docs/apercus/itineraire-1.5.0.jpg) |

[![Premier chrono sur Les Douze en vue guidon, 70 minutes après le départ de la Grande Traversée](docs/apercus/eclipse-1.5.0.jpg)](docs/apercus/eclipse-1.5.0.jpg)

**F3** affiche la cadence du rendu et l’échelle 3D pendant la sortie. **F11** bascule entre cockpit et immersion. [Consulter les décisions et les résultats des essais](docs/VALIDATION_1_5.md).

## 1.4.0 · Horizons

[![Départ de la Grande Traversée sur Le Lagon en immersion](docs/apercus/lagon-1.4.0.jpg)](docs/VERSION_1_4.md)

**[Guide de la sortie et méthodes de calcul](docs/VERSION_1_4.md)** · Les 20 départs donnent accès à **372,71 km de routes distinctes**. Les nouveaux circuits ajoutent 150,86 km au réseau des vallées. La Grande Traversée les enchaîne sur 172,27 km avec 2 861 m de D+. [Voir la sélection dans le jeu](docs/apercus/traversee-1.4.0.jpg).

[![Carte des quatre boucles extérieures et profils des itinéraires](docs/apercus/horizons-1.4.0.png)](docs/apercus/horizons-1.4.0.svg)

Le Lagon traverse un plateau de près de 25 km. Les Douze enchaîne les bosses. Les Géants offre deux longues ascensions et Les Falaises quatre côtes. Chaque boucle a son propre éclairage et ses ouvrages, des anneaux inclinés du Lagon aux doubles sommets des Géants.

### Avant de rouler

- En sortie libre Bluetooth, pédale entre 50 et 250 tr/min avec une mesure de puissance puis choisis **Suivre la pente** dans le cockpit ou en immersion. Le relief complet détermine toujours la vitesse. **Pente confirmée** indique la consigne acceptée par le Tacx. Avec la difficulté initiale de 25 % dans **Préparation → Matériel**, +2,2 % donne environ +0,55 % après la montée progressive. Le plafond reste à ±2 %. Après une pause, le suivi reste désactivé jusqu’au prochain clic.
- Dans **Affichage**, choisis l’écran, le mode de fenêtre, la qualité, les halos et la portée de la mini-carte (650 m, 1,3 km par défaut ou 2,6 km). Clique sur **Appliquer** pour conserver ces préférences. F11 permet aussi de rouler en immersion dans une fenêtre.
- En immersion, les épaules accompagnent l’effort, les manivelles se placent à l’horizontale en roue libre et le faisceau éclaire la chaussée. La physique tient compte de l’inertie des roues et lisse le freinage en virage.
- **Performance** compare la charge récente à quatre semaines de référence et les puissances sur deux périodes de 28 jours. Sélectionner une sortie affiche sa régularité, la précision ERG et la dérive du rapport watts/bpm si les mesures sont suffisantes.

| Vue guidon et mini-carte large | Choix du moniteur | Couronne de fourche |
| --- | --- | --- |
| ![Vue guidon](docs/apercus/immersion-1.4.0.jpg) | ![Réglages graphiques](docs/apercus/affichage-1.4.0.jpg) | ![Jonction du cadre et de la fourche](docs/apercus/fourche-1.4.0.jpg) |

### Le vélo en détail · révision de la 1.4.0

![Cadre affiné et transmission, de profil sans perspective](docs/apercus/profil-1.4.0.jpg)

La douille est plus fine côté triangle et la fourche plus droite. Le tube de selle conserve une section étroite près du pédalier. Les haubans rejoignent les pattes par une double courbe et les bases asymétriques conservent 445 mm d’entraxe. La potence forme une seule surface avec les ailes en carbone. Le cycliste garde le poignet dans l’axe sur le haut du cintre et replie l’index en bas.

| Casque aéro | Diffuseur et feu arrière |
| --- | --- |
| ![Coque et prises d’air](docs/apercus/casque-1.4.0.jpg) | ![Sorties du diffuseur](docs/apercus/diffuseur-1.4.0.jpg) |

Les [traînées lumineuses](docs/apercus/sillage-1.4.0.jpg) partent tangentiellement de la jante arrière. Deux sources locales colorent les chaussures, la transmission et la fourche. Les aurores et ces deux éclairages se désactivent en qualité Performance. Les effets suivent les valeurs affichées et ne produisent aucune commande Bluetooth.

Références de conception pour les maillages originaux du jeu · [BMC Teammachine R](https://us.bmc-switzerland.com/products/teammachine-r-01-two-bikes-bmc-26a-000007), [Winspace G2](https://winspace.sg/frames/g2-gravel/), [Roval Rapide Cockpit](https://www.specialized.com/us/en/roval-rapide-cockpit/p/218323) et [S-Works Evade 3](https://www.specialized.com/us/en/s-works-evade-3/p/1000208835).

| Ensemble aéro intégré | Triangle arrière |
| --- | --- |
| ![Potence et ailes du cintre](docs/apercus/combo-1.4.0.jpg) | ![Bases et haubans abaissés](docs/apercus/haubans-1.4.0.jpg) |

[Détail du carbone et du cache de direction](docs/apercus/potence-1.4.0.jpg)

| Manettes et palettes | Manivelles de 172,5 mm |
| --- | --- |
| ![Levier et cocotte](docs/apercus/manettes-1.4.0.jpg) | ![Étoile et pédalier](docs/apercus/pedalier-1.4.0.jpg) |
| **Selle courte à canal central** | **Rails et fixation** |
| ![Revêtement alvéolé](docs/apercus/selle-1.4.0.jpg) | ![Rails carbone et chariot](docs/apercus/rails-1.4.0.jpg) |

| Appui sur la cocotte | Cintre route compact |
| --- | --- |
| ![Index sur le levier, trois doigts sous la cocotte](docs/apercus/prise-1.4.0.jpg) | ![Courbe du cintre de profil](docs/apercus/cintre-1.4.0.jpg) |

Le bas du cintre mesure 396 mm d’axe à axe. La guidoline microperforée remonte des [creux du cintre](docs/apercus/courbe-1.4.0.jpg) jusqu’aux deux bagues près de la potence. Le cycliste déplace une seule main à la fois. Sur le plat et en danseuse, les mains reviennent sur les [cocottes](docs/apercus/cocottes-1.4.0.jpg).

| Montée assise | Descente |
| --- | --- |
| ![Mains sur le dessus du cintre](docs/apercus/montee-1.4.0.jpg) | ![Prise basse près du levier](docs/apercus/descente-1.4.0.jpg) |
| [Vue guidon en montée](docs/apercus/guidon-montee-1.4.0.jpg) | [Vue guidon en descente](docs/apercus/guidon-descente-1.4.0.jpg) · [Position du cycliste](docs/apercus/aero-descente-1.4.0.jpg) |

Ces gros plans proviennent de Godot avec des pentes simulées pour comparer les poses. Le changement de prise commence à +2 % ou −2 % après 0,65 s. Le retour sur les cocottes intervient à +1 % ou −1 % en revenant vers le plat. Ces seuils visuels sont provisoires. Le pilotage du home trainer reste indépendant.

| Dérailleur initial | Nouvelle transmission |
| --- | --- |
| ![Premier dérailleur](docs/apercus/derailleur-avant-1.4.0.jpg) | ![Chape ajourée, galets et maillons](docs/apercus/derailleur-1.4.0.jpg) |

Les [vues du vélo](docs/apercus/velo-1.4.0.jpg) et des [chaussures](docs/apercus/chaussure-1.4.0.jpg) sont des captures Godot avec l’éclairage du circuit. La cassette, les galets et les 116 maillons s’arrêtent avec les manivelles en roue libre. Le braquet visible de 50 × 20 reste indépendant du Tacx. [Construction et tests du modèle](tools/art/bike/README.md).

### Contrôles du 13 décembre 2026

Compilation sans avertissement, **129 tests .NET réussis**. Les tests incluent la physique, le pilotage simulé, la séparation des sources, les trous de mesure et les comparaisons de périodes. La révision Horizons a repris une sortie de la précédente 1.4.0 sans migration de schéma dans une installation temporaire. Le test a vérifié l’interruption, la reprise, une séance virtuelle, le bilan, la file hors ligne et la découverte BLE. Les 126 fichiers témoins ont conservé leur empreinte après réinstallation et désinstallation.

Godot 4.7.2 .NET a mesuré les deux manivelles à 172,5 mm d’axe à axe dans le maillage importé. Les tests ont contrôlé les 116 maillons sur 64 positions, les entraxes, les dégagements des pneus, le tube supérieur, les manettes, la courbe du cintre, les quatre appuis par gant, la stabilité sur les cocottes pendant 97 poses, les trois prises et leurs transitions, la selle, les deux caméras, le contact cale–pédale et le bilan. Sur 120 images par moteur (Mobile, Compatibility et Forward+), l’écart maximal mesuré en mouvement est inférieur à 0,4 mm. Le test du modèle seul sur 97 poses donne 1,734 mm au maximum. En immersion sur RTX 4060 Ti, 1 081 images en 18 s sous Mobile Auto à 1920 × 1080, échelle 100 %, p95 de 16,683 ms pour une cible de 16,7 ms. Dernier relevé ponctuel de 263 Mio vidéo et 518 appels de dessin. Le N100 avec Arc A380 et vidéo, la tenue dans la durée et les commandes sur le Tacx physique restent à vérifier.

Un lancement de `tools/routes/tour.gd` a terminé ses vérifications puis signalé une erreur native à la fermeture de Godot (signal 11). Cause non établie. La relance isolée et la fermeture Windows de l’export ont réussi. Les scénarios `tour.gd` et `tools/art/verify_ride.gd` utilisent désormais la notification de fermeture du jeu pour laisser finir le travail de la séance. Les deux ont été rejoués avec succès sur Mobile. Pour reproduire le second, définir `CYCLINGSIMULATOR_DATA_DIR` sur un répertoire neuf contenant uniquement un fichier vide `isolated-ui-test`, puis lancer Godot .NET avec `--path src/Game --resolution 1920x1080 --script <chemin absolu vers tools/art/verify_ride.gd> -- --ride-smoke`.

Installateur Windows x64 non signé `CyclingSimulator-1.4.0-win-x64.exe` · révision Horizons · SHA-256 `93800477F96FA1454D8BE088569285256AD9D02AD5F4D10984886D12D6AC0AF8`

Le scénario `tools/art/verify_display.gd` a vérifié le plein écran en 3440 × 1440 sur le second écran, la restauration au lancement suivant et l’immersion en fenêtre 1920 × 1080 sur le premier écran. Pour le rejouer, utiliser le même principe de dossier isolé que pour `verify_ride.gd`, avec `-- --ride-smoke --display-test`, puis ajouter `--restore` au second lancement dans le même dossier. Les préférences du test restent dans ce dossier.

## 1.0.0 · La nuit des cols

[![Estuaire, les tours et le viaduc devant l’éclipse](docs/apercus/estuaire-1.0.0.jpg)](docs/VERSION_1_0.md)

**[Guide de la 1.0 et plan des six priorités](docs/VERSION_1_0.md)** · [Cockpit](docs/apercus/cockpit-1.0.0.jpg) · [Carte et itinéraires](docs/apercus/plan-0.8.0.jpg) · [Connexions sportives](docs/VERSION_0_9.md)

Pour une première sortie, pars sur **Les Balcons** et appuie sur **F11**. Le tunnel commence vers 170 m. Passe en vue guidon pour voir les reflets des arches, ou fais glisser la souris en vue arrière pour regarder la ville. La molette rapproche la caméra, un double-clic la recentre et Échap quitte l’immersion.

| Les Salines · cascades de lumière | Les Balcons · galerie en Ultra |
| --- | --- |
| ![Traînées et cascades en mouvement](docs/apercus/salines-1.0.0.jpg) | ![Passage sous les arches](docs/apercus/balcons-1.0.0.jpg) |
| **Alpe d’Huez · tenue Solaire et vélo Ion** | **Ventoux · lumière cuivrée** |
| ![Départ de l’Alpe](docs/apercus/alpe-1.0.0.jpg) | ![Départ du Ventoux](docs/apercus/ventoux-1.0.0.jpg) |
| **Galibier · derniers mètres** | **Les Balcons · vue guidon** |
| ![Plateforme du sommet](docs/apercus/galibier-1.0.0.jpg) | ![Vue des mains et du guidon dans la galerie](docs/apercus/guidon-1.0.0.jpg) |

[Vue latérale de la danseuse](docs/apercus/danseuse-1.0.0.jpg) · La pose a été déclenchée à l’arrêt pour inspecter les appuis. Toutes les images viennent du jeu dans Godot avec des données de test isolées. La capture du Galibier part d’une sauvegarde synthétique à 14 m du sommet. Les kilomètres affichés sur cette image sont ceux du point de reprise.

### Validation du 13 décembre 2026

**111 tests .NET réussis** et compilation sans avertissement. Les contrôles de rendu complètent la [matrice P1 à P6](docs/VERSION_1_0.md).

- Godot 4.7.2 .NET a exercé les parcours, les réglages, les deux caméras, le passage en immersion, la pause, la carte et la fin de séance sur Mobile, Forward+ et Compatibility. Le test Forward+ a traversé la galerie des Balcons en Ultra. Les tests de la scène vérifient que les boutons restent dans le cadre 1080p.
- Le test de l’animation intégrée a échantillonné les deux jambes à 97 angles pour trois hauteurs de bassin. Écart maximal cale–pédale inférieur à 0,001 mm avec la correction cinématique. Le cycle brut du GLB conserve son écart maximal de 1,699 mm.
- La reprise virtuelle au Galibier a confirmé le déclenchement puis la disparition du bandeau de sommet et la descente. Pour reproduire cet essai, créer un dossier vide réservé aux tests avec un seul fichier témoin `isolated-ui-test`, définir `CYCLINGSIMULATOR_DATA_DIR` sur ce dossier et `CYCLING_ART_OUTPUT` sur un répertoire de captures existant. Exécuter `dotnet run --file tools/routes/summit.cs -- 9`, puis lancer Godot .NET avec `--path src/Game --script <chemin absolu vers tools/routes/summit.gd> -- --ride-smoke`.
- Sur RTX 4060 Ti, en immersion 1920 × 1080 avec Mobile et Auto, le dernier passage de 18 s sur les Salines a rendu 1 079 images, soit 59,9 images/s. Le 95e centile était de 16,722 ms, légèrement au-dessus de l’objectif de 16,7 ms. À la fin de l’essai, Godot indiquait une échelle 3D de 100 %, 241 Mio de mémoire vidéo et 481 appels de dessin. Ce relevé ponctuel ne mesure pas un pic. Le N100, l’Arc A380, la vidéo simultanée et les capteurs physiques restent à valider sur la cible.

L’essai Windows isolé a repris et terminé une sortie commencée avec la 0.9.0, sans migration SQLite. Il a aussi vérifié l’ouverture depuis les raccourcis, la découverte BLE de trois périphériques, une séance structurée virtuelle, la file hors ligne et la récupération après interruption. Les 94 fichiers témoins ont conservé leur empreinte après réinstallation et désinstallation.

Installateur Windows x64 non signé `CyclingSimulator-1.0.0-win-x64.exe` · SHA-256 `339E18A8FECF662C4BB1B1D55A098EFD2BD370669D7DD2B0D9AB519E4FDA176E`

## 0.9.0 · Du calendrier au bilan

[![Séance du jour sur le cockpit nocturne](docs/apercus/today-0.9.0.jpg)](docs/VERSION_0_9.md)

**[Guide pour le PC du home trainer](docs/VERSION_0_9.md)** · [Configurer Strava](https://www.strava.com/settings/api) · [Connecter ChatGPT à Tredict](https://www.tredict.com/faq/connect-chatgpt-with-tredict/)

Charge la séance Tredict depuis le cockpit. Après la sortie, le bilan compare les objectifs à la puissance réelle, intervalle par intervalle. Dans cet exemple fictif, le second bloc de tempo atteint 169 W de moyenne pour 178 W demandés après ajustement. La moyenne seule masque une baisse de puissance. Seulement 66 % du temps se trouve dans la zone demandée.

| Bilan des cinq intervalles | Destinations et état des envois |
| --- | --- |
| [![Bilan dans Godot](docs/apercus/review-0.9.0.jpg)](docs/apercus/review-0.9.0.jpg) | [![Écran de synchronisation](docs/apercus/sync-0.9.0.jpg)](docs/apercus/sync-0.9.0.jpg) |

### Exigences et validations du 13 décembre 2026

| Priorité | Livraison | Vérification |
| --- | --- | --- |
| P1 | Strava en direct, envoi FIT manuel ou automatique sur option pour les sorties Bluetooth | Retour OAuth sur le PC, état et droits, renouvellement, compte propriétaire, quota et suivi après redémarrage avec serveur simulé |
| P2 | Tredict conserve le FIT en attente et le ressenti en notes | Réponse de doublon avec identifiant, interruption des relances ambiguës après quatre essais, relance manuelle avec le même fichier |
| P3 | Onglet Synchro avec deux destinations indépendantes et lien vers l’activité Strava créée | Une acceptation suivie d’une interrogation après redémarrage, sans second envoi du FIT. Simulation exclue de Strava |
| P4 | Raccourci du jour depuis le cockpit et conservation des téléchargements | Chargement hors ligne d’un FIT synthétique dans Godot, profil et FTP locaux |
| P5 | ChatGPT accompagne la planification et l’analyse via Tredict | Lecture du calendrier par le connecteur Tredict réussie. Parcours FIT testé avec réponses simulées. Création et publication réelles à confirmer sur le compte de l’utilisateur |
| P6 | Bilan prévu et réalisé avec intensité ajustée, temps dans la cible et données absentes | Test avec 25 secondes sans puissance et une étape interrompue. Vérification graphique de cinq étapes dont une hors cible |

### Décisions techniques

- Le jeu communique directement avec [Tredict](https://www.tredict.com/blog/oauth_docs/) et [Strava](https://developers.strava.com/docs/reference/#api-Uploads-createUpload). ChatGPT est facultatif et extérieur à la boucle de contrôle. Les envois démarrent hors pédalage.
- Pour cette version personnelle, l’utilisateur autorise sa propre application [OAuth Strava](https://developers.strava.com/docs/authentication/). Windows protège les accès par utilisateur. Aucun secret partagé n’est intégré à l’exécutable. L’automatisme est désactivé par défaut. Une requête de publication interrompue avant confirmation nécessite une vérification manuelle.
- La migration SQLite v4 sauvegarde la base v3 avant modification. Elle ajoute les deux colonnes facultatives d’étape et de cible ainsi que la file et le réglage Strava. Les anciens enregistrements incomplets restent lisibles avec leur bilan global. Le bilan s’ouvre en lecture seule et affiche douze étapes par page.

Compilation sans avertissement et **108 tests .NET réussis**. Captures issues de Godot 4.7.2 .NET en 1920 × 1080 sur RTX 4060 Ti, avec données fictives. Les tests ne valident ni la régulation physique du Tacx, ni les performances de l’Arc A380, ni la publication sur les services réels.

L’essai Windows isolé a repris une sortie de la 0.8.0 après sauvegarde et migration, vérifié le lancement des deux moteurs par le raccourci PowerShell, détecté trois périphériques BLE et testé la file hors ligne. Après réinstallation et désinstallation, les 91 fichiers témoins vérifiés par SHA-256 sont restés intacts.

Installateur Windows x64 non signé `CyclingSimulator-0.9.0-win-x64.exe` · SHA-256 `2F0B962D8F9134E223D70263ECE5DF0AFFEA37FBDD9DBA44E6C6041B30F92E6D`

## 0.8.0 · De l’Alpe au Ventoux

[![Départ de l’Alpe d’Huez dans Godot, maillot Solaire et vélo Ion](docs/apercus/pass-0.8.0.jpg)](docs/VERSION_0_8.md)

**[Guide de mise à jour et de prise en main](docs/VERSION_0_8.md)** · [Composer un itinéraire](docs/apercus/plan-0.8.0.jpg) · [Bilan d’une sortie virtuelle de trois heures](docs/apercus/performance-0.8.0.jpg)

Choisis un départ parmi les 15 parcours, ajoute des cols dans l’ordre souhaité et consulte l’estimation jusqu’au dernier sommet. La carte suit les liaisons et les descentes. Sur la montée, le profil complet, les prochains 500 m et les W/kg moyens complètent les données instantanées.

| En danseuse | En position aéro |
| --- | --- |
| ![Position haute](docs/apercus/stand-0.8.0.jpg) | ![Position basse](docs/apercus/aero-0.8.0.jpg) |

Les deux poses sont déclenchées par le scénario graphique à l’arrêt pour comparer les articulations. Dans le jeu, la cadence et l’effort pilotent la danseuse, la vitesse et la pente pilotent la position aéro.

![Les Balcons en mouvement sous une galerie éclairée, Godot Forward+](docs/apercus/tunnel-0.8.0.jpg)

### Matrice de validation du 13 décembre 2026

| Lot livré | Vérification réalisée sur le poste de développement | Reste à confirmer sur le PC du vélo |
| --- | --- | --- |
| 0.6 P3, P4 et P6 · profil, repères et enchaînements | 60 combinaisons de départ et de premier choix, guidage, retrait d’étape, montée, mini-carte et estimation | Lisibilité en roulant et durée réelle du parcours choisi |
| 0.6 P5 · postures | 97 phases de pédalage dans trois positions, écart maximal cale-pédale de 1,699 mm | Sensation en montée et en descente |
| 0.6 P7 · commande | Tests FTMS simulés, perte de puissance avec cadence fraîche, arrêt, reconnexion et transition ERG vers effort libre | Tacx Flux 2 et ceinture physiques sur cette version |
| 0.7 · FTP et bilan | Rampe, 20 min, courbe de 1 s à 2 h, zones, pauses, FTP historique, suggestion sans application automatique, lecture SQLite | Mesures d’une sortie réelle |
| 0.7 · import facultatif | Réponses HTTP simulées, pagination, doublons, refus d’un lien externe, exclusion de la file d’envoi | Droit activityRead et séries présentes sur le compte Tredict |
| 0.8 · immersion | Godot 4.7.2 .NET, Mobile, Forward+ et Compatibility en 1080p, huit ambiances régionales et centre, caméras, pause, retour carte, couleurs indépendantes | 1080p sur N100 et Arc A380 avec vidéo, mémoire et stabilité longue |

**96 tests .NET réussis** et compilation sans avertissement. En complément, un essai à horloge accélérée avec le home trainer virtuel a écrit puis relu 10 800 échantillons SQLite en trois heures simulées. Il a parcouru 43,83 km avec 1 758 m de D+. Le tableau de bord a affiché 189 W de puissance normalisée et 202 TSS. Dans un essai graphique distinct sur RTX 4060 Ti, Mobile a rendu 1 081 images en 18 secondes avec un temps d’image au 95e centile de 16,688 ms. La cible Arc A380 reste à mesurer.

Le premier essai de reprise d’une sortie 0.5.1 a révélé une liste de cols absente du point de reprise. Le constructeur JSON initialise maintenant cette liste à vide. Un test de régression vérifie aussi la conservation de la destination existante et l’ajout d’une étape.

L’installateur final a repris puis terminé cette sortie de la 0.5.1. Le scénario Windows a vérifié les raccourcis, le démarrage hors ligne, l’arrêt forcé, la réinstallation, la reprise, la découverte BLE, une séance simulée, la caméra, la file d’envoi hors ligne et la désinstallation. Les 86 fichiers témoins ont gardé leur empreinte. Aucune commande sur un Tacx physique pendant ces tests.

L’installateur Windows x64 non signé `CyclingSimulator-0.8.0-win-x64.exe` et le guide ont été copiés sur la clé de transfert. La copie a été vérifiée par SHA-256.

```text
C5D243608ABE3803EBABE723995C264864253BF1A88D663B931AB90BAF4916F4
```

Les segments et le palmarès de records sont exclus de ce cycle. Les choix provisoires de physique, de calcul et d’import sont consignés dans le [journal de la version](docs/VERSION_0_8.md).

## Le cycliste de nuit · 0.5.1

[![Cycliste en mouvement, vue de trois quarts arrière dans Godot](docs/apercus/cycliste-0.5.1.jpg)](docs/apercus/pedalage-0.5.1.mp4)

[Voir le pédalage en vidéo, 8 s](docs/apercus/pedalage-0.5.1.mp4) · [Vue avant](docs/apercus/pedalage-0.5.1.jpg) · [Guide du PC vélo et résultats](docs/VERSION_0_5_1.md)

Les épaules accompagnent le pédalage et les doigts se replient sur les cocottes. Le maillot épouse les omoplates, se plisse à la taille et porte trois poches en relief. Les coutures cyan soulignent les manches et le cuissard sous la lumière des portiques.

| 0.5.0 | 0.5.1 |
|---|---|
| ![Ancien modèle de dos](docs/apercus/dos-0.5.0.jpg) | ![Nouveau modèle au même angle de pédalier](docs/apercus/dos-0.5.1.jpg) |

Le 12 décembre 2026, compilation sans avertissement et 83 tests .NET réussis. Une installation temporaire a repris la sortie de la 0.5.0 et terminé le cycle de réinstallation et de désinstallation avec 81 fichiers témoins inchangés. Empreinte SHA-256 de `CyclingSimulator-0.5.1-win-x64.exe`
`455E22A2A081633EE8C44F83D3A3EDEAB48FAD8D9E9B186E19BCB452A67095BC`.

## Édition nocturne · 0.5.0

![Les Balcons en immersion, dans le tunnel violet avec le vélo éclairé et les mesures de la sortie](docs/apercus/balcons-0.5.0.jpg)

Le ciel, les lignes de lumière et les structures changent entre les quatre vallées et les quatre grandes ascensions. Le vélo laisse une traînée à mesure qu’il accélère. Les bordures extérieures gardent les couleurs de la pente ou de la cible ERG.

**F11** ouvre le mode immersif. **Échap** revient au cockpit. Pour découvrir le tunnel en quelques coups de pédale, choisis **Les Balcons** dans **Parcours**. Il commence à 168 m du départ. Le menu graphique propose **Performance**, **Élevé** par défaut et **Ultra**. Le raccourci facultatif **CyclingSimulator Ultra** du menu Démarrer lance Forward+.

[Guide et réglages](docs/VERSION_0_5.md) · [Cockpit](docs/apercus/cockpit-0.5.0.jpg) · [Immersion](docs/apercus/immersion-0.5.0.jpg) · [Vue guidon](docs/apercus/guidon-0.5.0.jpg) · [Les Salines](docs/apercus/salines-0.5.0.jpg) · [Cinq Cols](docs/apercus/cinq-cols-0.5.0.jpg)

### Validation de la 0.5.0

Le 12 décembre 2026, compilation sans avertissement et 83 tests .NET réussis. Les essais graphiques ont couvert Vulkan Mobile, Forward+ et OpenGL Compatibility avec le home trainer simulé. La vue immersive 1 920 × 1 080 sur les Salines a produit 1 081 images en 18 s sous Vulkan Mobile, niveau Élevé, sur RTX 4060 Ti. Le 95e centile du temps entre images atteint 16,68 ms. Le passage dans le tunnel des Balcons a été vérifié dans les deux vues. Le plein écran Windows et les performances sur N100 avec Arc A380 et vidéo restent à confirmer sur le PC du vélo. Aucun essai de pilotage sur Tacx physique pour cette version.

La mise à niveau a repris puis terminé une activité interrompue en 0.4.1. Le scénario installé a vérifié la séance ERG simulée, les commandes en immersion, la caméra et la file de synchronisation hors ligne. Les 77 fichiers témoins ont conservé leur empreinte après réinstallation et désinstallation. Copie USB vérifiée. Le SHA-256 de `CyclingSimulator-0.5.0-win-x64.exe` est `19C12ED8E40882125D5E0DCE5DD2ABC0BF00134D1912E7AE69B1E5C6ED1B4BF9`.

## Carte du monde

**372,71 km de routes distinctes** relient quatre vallées, six boucles centrales, quatre circuits extérieurs et quatre grands cols. Les 20 parcours partagent des tronçons. Chaque route compte une fois, même si on peut la parcourir dans les deux sens. La [carte actuelle](docs/apercus/horizons-1.4.0.svg) est générée par [horizons.py](tools/routes/horizons.py) à partir des mêmes stations que le jeu. Le jeu charge deux ressources locales, atlas-v2 et atlas-v3. Les indices historiques de départ et de sortie de carrefour sont conservés.

### Carte des vallées d’origine · 0.4.1

[Carte en grand](docs/apercus/monde.png) · [Guide de la 0.4.1](docs/VERSION_0_4_1.md) · [Choix du deuxième col](docs/apercus/duo-0.4.1.jpg) · [Carte en roulant](docs/apercus/guidage-0.4.1.jpg)

**Pour une sortie plate**, choisis **Les Salines**. La boucle de 28,99 km reste à 0 % et se répète automatiquement. Pour varier les efforts, essaie les huit ondulations des **Vallons**, les cinq montées de 1,8 à 2,3 km de **Cinq Cols** ou le relief mixte des **Balcons**. Le **Tour des piémonts** relie les quatre vallées en 21,40 km sans gravir de grand col.

**Pour enchaîner deux cols**, pars par exemple de **l’Alpe d’Huez**. Dans **Parcours → Enchaîner**, choisis **Mont Ventoux**, avant le départ ou en roulant. Compte **55,5 km jusqu’au deuxième sommet**, avec la descente de l’Alpe et la traversée plate entre les deux massifs. Le guidage choisit les embranchements et conserve une seule activité. Tu peux modifier la destination depuis la carte, ou reprendre la main à chaque carrefour.

La carte est générée à partir des routes embarquées dans le jeu. Les vallées et la disposition des massifs sont imaginaires. Les quatre ascensions sont adaptées des données © IGN, BD TOPO® 2026. [Provenance et méthode](docs/VERSION_0_4.md#provenance-et-fabrication) · [Spécifications](docs/PRODUCT_SPEC.md) · [Contribuer](AGENTS.md)

### Validation de la 0.4.1

Le 12 décembre 2026, compilation sans avertissement, 83 tests .NET réussis et navigation vérifiée sous Vulkan Mobile et OpenGL Compatibility. Les douze duos ont été simulés jusqu’au deuxième sommet. Une installation de test a repris et terminé une activité interrompue en 0.4.0. Les 73 fichiers témoins ont conservé leur empreinte après réinstallation et désinstallation. Le Tacx réel et la fluidité sur N100 avec Arc A380 restent à vérifier.

Copie USB vérifiée. L’empreinte SHA-256 de `CyclingSimulator-0.4.1-win-x64.exe` est `A516CF0FB380B9B4FE30BAD57C4F5E9CCC52D75ABC9142E64E7CE517818FF0FA`.

## Version 0.4.0

L’onglet **Parcours** rassemble six boucles reliées et quatre ascensions adaptées de la BD TOPO® de l’IGN. Le premier carrefour se présente après 130 m sur les boucles. La souris ou les touches **1 à 4** modifient la direction. La touche **U** permet de faire demi-tour. Le profil anticipe le prochain kilomètre, y compris les changements de direction. La mise à jour inclut le correctif Bluetooth de la 0.3.4.

[Guide, variantes et sources](docs/VERSION_0_4.md) · [Sélection des parcours](docs/apercus/parcours-0.4.0.jpg) · [Choix au carrefour](docs/apercus/bifurcation-0.4.0.jpg)

Le 12 décembre 2026, compilation sans avertissement et 78 tests .NET réussis. Les essais graphiques ont couvert Vulkan Mobile et OpenGL Compatibility sur RTX 4060 Ti. En 1080p sous Vulkan, le scénario de carrefour a produit 1 082 images sur 18 s, avec un 95e centile du temps entre images de 16,72 ms pour une cible de 16,7 ms. La mesure concerne le poste de développement. Le Tacx réel et la configuration N100 avec Arc A380 restent à valider.

L’installation directe depuis la 0.3.3 a repris puis terminé une sortie de test interrompue. Le test installé a sélectionné le Galibier en séance, effectué un demi-tour et vérifié la file d’envoi hors ligne. Les 69 fichiers témoins ont conservé leur empreinte après réinstallation et désinstallation. Copie USB vérifiée, SHA-256 de l’installateur `17C1A8005D207BED76E13C185802E67B4EE5933166888A6711C66BEF9E7AAC19`.

## Version 0.3.4

Le suivi de pente et le mode ERG réutilisent la connexion Bluetooth des mesures. Chaque activation vérifie les capacités et les limites du trainer. Le refus simulé d’une seconde découverte FTMS reproduit « Caractéristiques FTMS indisponibles » en 0.3.3. Dans les mêmes conditions, la 0.3.4 passe de la pente à l’ERG puis revient à la pente, avec arrêt entre chaque mode. [Essai à effectuer sur le Tacx Flux 2](docs/VERSION_0_3.md#essai-sur-le-pc-du-vélo)

Les 69 tests .NET passent. La mise à niveau a repris et terminé une sortie de test de la 0.3.3. Les 65 fichiers témoins ont conservé leur empreinte après réinstallation et désinstallation. La copie de l’installateur sur la clé a été vérifiée par SHA-256, `06154363A609F33A45DBBF85664D4F454F83F6AD3BAA24CEDC9ED7DB10D8A50D`.

## Version 0.3.3

La tête du cycliste a été remodelée et les lunettes laissent voir le regard. Dans le cockpit, tourner autour du vélo avec le bouton gauche, puis avancer la molette pour voir le visage de près. Double-cliquer sur la route pour revenir au cadrage de départ. [Portrait en jeu](docs/apercus/visage-0.3.3.jpg) · [Vidéo du modèle](docs/apercus/visage-0.3.3.mp4)

Les 67 tests .NET et les contrôles d’import des modèles passent. La mise à niveau installée a repris et terminé une sortie de la 0.3.2. Le test de séance a exercé la rotation, le zoom, le recentrage et la vue guidon. Les 61 fichiers témoins ont conservé leur empreinte après réinstallation et désinstallation. La copie de l’installateur sur la clé a été vérifiée par SHA-256, `4FB639973090A6B5E97DA637AF534E51C85A436B5D6337F03EFDE955540D3A6F`.

## Version 0.3.2

Le cycliste porte le dossard 07 sur un vélo de route aéro. Depuis la caméra arrière, glisser horizontalement sur le circuit permet de voir le pédalage de côté et les reflets sous les portiques. Un double-clic recentre la caméra. [Aperçu en mouvement](docs/apercus/passage-0.3.2.mp4) · [Guide du PC vélo](docs/VERSION_0_3.md)

Les 67 tests .NET et les contrôles Godot du vélo et du cycliste passent. L’installateur 0.3.2 a repris une sortie ouverte avec la 0.3.1. Le test installé a vérifié la rotation de la caméra à la souris, son recentrage, la vue guidon et l’enregistrement d’une séance simulée. Les 57 fichiers témoins ont conservé leur empreinte après réinstallation et désinstallation. SHA-256 de l’installateur Windows x64 `50D1EC6EAFD864EA865999D35A2D22BDE0B91DB5A2642B897A426C07F25DE81C`.

La révision 0.3.1 introduit le cockpit 1080p, la préparation des capteurs et des séances, et l’historique sous forme de tableau. [Guide du cockpit](docs/VERSION_0_3.md)

Préparer une séance Tredict ou le 3 × 10 min local, la rouler avec le Tacx ou le simulateur sur un premier circuit 3D, puis retrouver sa sortie et son ressenti. [Guide d’entraînement, de synchronisation et du circuit](docs/VERSION_0_3.md)

## Sorties du lot 1

L’installateur 0.2.1 crée par défaut un raccourci Bureau avec l’icône du cycliste. Il peut être installé directement par-dessus la 0.2.0.

Depuis la 0.2.0, ouvrir **CyclingSimulator**, choisir **Mon home trainer · Bluetooth**, rechercher le Tacx et la ceinture, puis les connecter et démarrer. La sortie libre, le réglage de puissance ERG selon capacités, la courbe en direct et l’historique sont intégrés dans la fenêtre. [Guide des sorties Bluetooth](docs/LOT_1.md)

La version 0.1.0 démarre sur une sortie 2D enregistrable avec profil local, puissance ERG, pente, résistance, pause et reprise. Les mesures de cet écran sont virtuelles. Installer `artifacts/CyclingSimulator-lot1-win-x64.exe`, puis ouvrir **CyclingSimulator**. [Guide du lot 1](docs/LOT_1.md)

## Banc et diagnostics du lot 0

La version Windows x64 0.0.3 corrige le lancement du comparatif sous Windows PowerShell 5.1. L’installateur ajoute au menu Démarrer les essais de coupure du Tacx et de comparaison des moteurs de rendu. Le diagnostic Tredict vérifie désormais la séance FIT complète depuis le calendrier. Le jeton de lecture se saisit dans sa fenêtre locale.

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
