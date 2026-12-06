# Lot 1 — Sorties Bluetooth et simulées

## Version 0.2.1 · Raccourci Bureau

Installer la 0.2.1 par-dessus la 0.2.0. La case **Créer un raccourci sur le Bureau** est cochée par défaut. Après installation, double-cliquer sur le cycliste aux roues vertes pour ouvrir la sortie habituelle. Le nom technique reste **CyclingSimulator** en attendant le choix du nom commercial.

Le cycliste a testé la 0.2.0 sur le PC home trainer et a signalé « RAS ». Les scénarios exécutés pendant cet essai n’ont pas été détaillés.

Sur le poste de développement, les 51 tests xUnit passent. Une installation temporaire a vérifié la mise à niveau 0.2.0 → 0.2.1, la cible et l’icône du raccourci Bureau, la reprise d’une sortie simulée interrompue et le retrait du raccourci à la désinstallation. Les 38 fichiers témoins ont conservé leur empreinte. L’installateur 0.2.1 copié sur la clé a la même empreinte SHA-256 que l’original, `A8E7BCDCB07C18ED93CF53B580B52DB13DAEDABAB1B977C0991DD314DB7DDF49`.

## Version 0.2.0 · Rouler avec le Tacx

1. Installer la mise à jour par-dessus la 0.1.0 et ouvrir **CyclingSimulator**. Une ancienne sortie simulée interrompue peut être reprise ou terminée. Une nouvelle sortie démarre sur **Mon home trainer · Bluetooth**.
2. Fermer les applications qui utilisent le trainer, porter la ceinture et pédaler pour réveiller le Tacx. Cliquer sur **Rechercher les capteurs**. Choisir le Tacx Flux-2 dans la première liste et la COOSPO H6M dans la seconde, ou conserver **Sans ceinture**. Cliquer sur **Connecter**. Vérifier les watts, la cadence et la vitesse en pédalant.
3. Cliquer sur **Démarrer** pour enregistrer. L’enregistrement commence en sortie libre. La courbe représente les deux dernières minutes de puissance. Les champs absents portent un tiret. Une perte de FC laisse l’enregistrement actif. Après une coupure du trainer, la recherche de mesures reprend sur le même appareil et il faut cliquer sur **Reprendre**.
4. Pour essayer une consigne physique, rester assis et pédaler régulièrement. Le réglage **Activer la puissance ERG** apparaît si le trainer annonce les capacités et la plage nécessaires. Choisir une petite cible adaptée et cliquer explicitement sur le bouton. La montée part du minimum annoncé, puis progresse de 5 W au plus par seconde. La valeur acquittée apparaît à côté de la commande. **Arrêter l’ERG** permet de continuer à enregistrer en sortie libre. **Pause** et **Terminer** demandent également l’arrêt du pilotage. Si l’arrêt reste inconnu ou si la charge est inattendue, cesser de pédaler et vérifier le frein sur place.
5. Cliquer sur **Terminer**. Les cinq dernières sorties apparaissent avec la date, la source, la durée enregistrée, la distance estimée par intégration de la vitesse reçue, les puissances moyenne et maximale et la FC moyenne. Les moyennes portent sur les mesures disponibles. Les mesures simulées gardent leur provenance.

Le pilote est WinRT dans le processus Godot. Le trainer fournit Indoor Bike Data FTMS ou la puissance Cycling Power selon les services découverts. La ceinture utilise Heart Rate. L’ERG exige FTMS, une cadence récente comprise entre 50 et 250 tr/min, un seul écrivain, des indications de réponse et les notifications d’état machine. Le réglage est borné aux capacités lues, à leur pas et au plafond provisoire de 350 W. Le surveillant indépendant suspend les commandes après perte de cadence, perte de contrôle, absence de signal du worker ou déconnexion. Les consignes sauvegardées sont les valeurs acquittées. La pente physique continue de relever du diagnostic supervisé.

La sélection des capteurs reste sur le PC. Au prochain lancement en mode Bluetooth, l’application recherche les mesures du même trainer et de la même ceinture. La connexion seule laisse le trainer en sortie libre. **Oublier les capteurs** efface cette sélection et conserve les sorties.

Au premier lancement sur une base 0.1.0, l’application crée une sauvegarde SQLite cohérente à côté de la base, puis migre le schéma dans une transaction. Les sorties de la 0.1.0 restent identifiées comme simulées. Les mesures en sortie libre n’ont aucune consigne.

### Vérifications de la 0.2.0

| Fonction | Résultat observé |
|---|---|
| Compilation et distribution | Export Windows x64, 51 tests xUnit réussis. L’empreinte SHA-256 de l’installateur et de sa copie sur la clé est `2285CD333458FFFD90212687D99C4BD2E087E50350DB4698165DA03CB9CFA1A0`. |
| Découverte depuis le jeu | Sur le PC de développement, le bouton de la scène exportée a énuméré cinq périphériques BLE lors du premier passage. Le démarrage de l’enregistrement est resté désactivé sans mesure de trainer. |
| Sortie et historique | Tests sur télémétrie injectée avec zéro réel, champs périmés, perte de ceinture, rupture du trainer, reprise explicite, moyenne, distance et provenance des données. |
| Sécurité ERG | Doubles de transport pour la prise de contrôle, le refus, la progression bornée sur la grille du trainer, la surveillance de cadence, l’arrêt et le blocage après un Stop non confirmé. |
| Données de la version précédente | Une sortie ouverte dans le binaire 0.1.0 installé a été retrouvée en pause, reprise et terminée dans le 0.2.0 installé. La migration a créé sa sauvegarde. Un test SQLite distinct vérifie également le profil, les échantillons et la lisibilité de la sauvegarde. |

Validation physique à réaliser sur le vélo avec la version 0.2.0 : simultanéité Tacx et COOSPO, courte sortie libre, réaction et arrêt du frein en ERG, coupure et reprise explicite. Les validations physiques déjà communiquées par le cycliste portaient sur la sonde de diagnostic.

## Version 0.1.0 · Première sortie simulée

## Utiliser la version Windows

1. Installer `CyclingSimulator-lot1-win-x64.exe` par-dessus la version précédente. Ouvrir **CyclingSimulator** dans le menu Démarrer.
2. Ouvrir **Profil cycliste** si souhaité. Saisir taille, masse, FTP déclarée, fréquence cardiaque au repos et maximale, choisir l’avatar puis enregistrer.
3. Dans **Sortie simulée**, sélectionner la puissance ERG en watts, la résistance en pourcentage ou la pente en pourcentage. Régler la cible puis cliquer sur **Démarrer**. La puissance, la cadence, la vitesse et la fréquence cardiaque affichées proviennent des capteurs virtuels.
4. Changer de mode pendant la sortie, mettre en **Pause**, puis **Reprendre**. Fermer la fenêtre pendant une activité la laisse disponible au prochain lancement. Cliquer sur **Terminer** clôt définitivement cette activité et permet d’en créer une nouvelle.

Les diagnostics matériels du Tacx, de la ceinture et de Tredict restent disponibles dans le menu Démarrer. Le raccordement des capteurs BLE réels à cette nouvelle vue est la prochaine étape matérielle du lot.

## Décisions

Le moteur Godot Mobile/Vulkan reste le choix de travail. Le cycliste confirme que son N100 et son Arc A380 font déjà fonctionner Zwift avec une vidéo dans Chrome. Il accepte cette puissance comme hypothèse de développement. Le comparatif local est facultatif. Sur un autre PC, le banc d’essai de Tom’s Hardware situe l’A380 près de 60 images/s sur sa sélection de jeux en 1080p moyen. La performance du futur monde 3D reste à mesurer sur son propre contenu. [Mesures originales en 1080p](https://www.tomshardware.com/reviews/intel-arc-a380-review/4)

Le worker de sortie traite les commandes et les capteurs virtuels toutes les 200 ms. L’affichage lit ses instantanés. Les consignes suivent les rampes et les plages du simulateur. Une interruption suspend la charge. La reprise requiert un clic et une mesure fraîche.

Le fichier `%LOCALAPPDATA%\CyclingSimulator\activities.sqlite3` contient le profil, les sorties et les échantillons horodatés. SQLite est fourni par Windows via winsqlite3. Chaque seconde active observée est validée dans une transaction avec journal WAL et synchronisation FULL. La clé activité/position empêche les doublons. Les pauses et interruptions laissent des trous dans les horodatages. Le compteur affiche le temps échantillonné. Un verrou exclut un second écrivain. Le schéma initial est versionné et une version inconnue est refusée. Aucune purge automatique.

## Critères et couverture

| Fonction | Vérification |
|---|---|
| Sortie virtuelle | Une heure en temps simulé, trois modes, 3 600 mesures, une seule activité |
| Pause et reprise | Horodatages séparés par un trou, reprise explicite et absence de doublons |
| Profil local | Conservation après réouverture et rejet des valeurs incohérentes |
| Application installée | Démarrage via la scène normale, interruption forcée du processus, réinstallation, reprise puis clôture, conservation après désinstallation |

Cette première livraison couvre la simulation et le stockage. Le pilotage matériel dans la sortie, les zones du profil et les essais de sortie avec le Tacx restent ouverts. La synchro des activités et l’exécution des séances Tredict appartiennent au lot 2.

## Résultats du 6 décembre 2026

Compilation et export Windows x64 réussis sur le poste de développement. Les 42 tests xUnit passent (9 Core et 33 Infrastructure). L’essai d’installation a mis à niveau la 0.0.3 vers la 0.1.0, démarré une sortie avec le bouton de la scène installée, interrompu le processus pendant l’enregistrement puis réinstallé le logiciel. L’activité a été retrouvée en pause, reprise et terminée via cette même scène. La désinstallation a conservé la base témoin et les journaux antérieurs, soit 23 fichiers vérifiés par empreinte. Cet essai couvre un arrêt de processus sur le poste de développement. La coupure électrique sur la cible reste non mesurée.

Installateur `CyclingSimulator-lot1-win-x64.exe`, SHA-256 `6955434D3B923574B43B1070F294E2CD1F7B8F46CB0E7FF3CC222A3A4A2F75A0`. La copie sur la clé de transfert a la même empreinte.
