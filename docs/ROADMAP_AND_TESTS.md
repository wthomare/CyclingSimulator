# Roadmap et critères d'acceptation

## Lot 0 — Faisabilité et outillage
Créer dépôt, solution, versions verrouillées, build Godot .NET export Windows, tests xUnit, logs techniques. Spike Bluetooth sur cible : inventorier services du Tacx et ceinture, valider lectures, contrôle ERG et pente et retour état sûr. Spike rendu Mobile/Compatibility à 1080p avec vidéo second écran. Documenter résultats réels, ne pas bloquer développement Core sur absence matériel. Vérifier API Tredict et obtenir des fixtures anonymisées. Sortie : rapport de faisabilité, décisions et risques. Aucun résultat matériel n'est encore disponible.

## Lot 1 — MVP matériel et activité
VirtualTrainer et VirtualHR, BLE réel, interface 2D de test, profil, ERG/résistance, pause, transitions et persistance SQLite. Acceptation : 60 min sans blocage en simulation ; test manuel de connexion réelle, changement de cible et pente, roue libre, perte de connexion, reprise sûre. Enregistrer 1 Hz, crash/reprise sans doublon. Installer et réinstaller une version de test sans perdre activité ni profil.

## Lot 2 — MVP entraînement Tredict
Calendrier, FIT parser, moteur d'étapes, UI entraînement, ajustement 1 %, réussite binaire, RPE, upload et cache hors ligne. Acceptation : exécuter une séance répétée de type 3×10 min en temps simulé, correspondance cible/temps/FTP et transitions ; ne pas sauter d'étape ; pause/reprise et toggle ERG ; export valide ; tester réseau coupé, 401, 429, 5xx, timeout ambigu ; aucune perte ou duplication. Test manuel d'une séance Tredict réelle si autorisations disponibles.

## Lot 3 — MVP 3D utilisable
Circuit simple connecté, route flottante, avatar, deux caméras, animation et physique, HUD. Acceptation : vitesse cohérente en plat/montée/descente, zéro W en roue libre, aucun NaN, pas de téléportation, tours illimités, switch libre/ERG dans même activité, couleur et repères corrects. Benchmark 1080p sur i5-12400F + A380 avec vidéo sur second écran ; 60 FPS cible, mesurer frame time, mémoire et stabilité des commandes.

## Lot 4 — Monde complet
Dix parcours, routes mythiques validées, intersections, demi-tour, descente, choix de parcours en ERG, segments et records. Acceptation : parcours connectés et sans rupture de maillage, distances/D+ conformes aux données sources selon tolérance définie, branchement correct, packs vérifiés et installables sans effacer historique, identifiants stables.

## Lot 5 — Analyse sportive
Tests FTP 20 min et ramp, suggestions confirmables, import historique, courbes de puissance, zones, tableaux de bord et records. Acceptation : fixtures analytiques avec résultats attendus, gestion trous de données et FTP historique, aucune modification FTP automatique, imports idempotents, récapitulatif statistique. Ajouter Strava/Garmin uniquement si accès officiel validé.

## Lot 6 — Version stable
Installateur Windows, migrations et sauvegarde, FR/EN, plein écran/fenêtre, notifications, tests longs et documentation utilisateur. Acceptation : mise à niveau depuis ancienne version avec conservation des données ; lancement offline ; reprise après arrêt processus et test de coupure sur cible avec consentement ; session longue + vidéo ; diagnostics désactivables ; tous tests et limitations externes documentés.

## Stratégie de test
Tests unitaires déterministes avec horloge virtuelle ; property tests physique et graphes ; fixtures FIT et HTTP ; tests d'intégration SQLite et migrations ; tests de reconnexion et sécurité sur simulateur ; smoke tests Godot headless et graphiques réels ; mesures sur matériel cible. Aucun test matériel dangereux automatisé sans présence utilisateur. Le rapport de chaque lot distingue tests passés, non exécutés et bloqués. Critères quantitatifs de performance sont objectifs, pas résultats acquis.

## Points à arbitrer sans bloquer le MVP
Nom définitif ; choix précis des dix parcours ; formule CdA, règles anti-spirale/danseuse/pause ; protocole FTP et critères de confiance ; seuil réussite ±10 %/80 % provisoire ; détails HUD et raccourcis ; politique de rétention brute ; accès aux API et caractéristiques BLE réelles. Toute modification des exigences confirmées nécessite validation utilisateur.
