# Validation sur Windows 11 x64 — lot 0

Utiliser l’installateur `CyclingSimulator-lot0-win-x64.exe`. Le menu Démarrer donne accès au banc virtuel et aux deux sondes indépendantes. Les commandes ci-dessous partent du répertoire d’installation, habituellement `C:\Program Files\CyclingSimulator`. Tenir le compte rendu sur la cible. Relever versions, unités, états et codes de réponse. Omettre noms de périphériques personnels, adresses BLE, identifiants sportifs, titres de séances et secrets.

## 1. Capteurs, sans consigne

1. Relever modèle exact de la ceinture, micrologiciel du Flux 2 Smart et pilote Bluetooth Windows. Préparer le vélo et la ceinture, réveiller les deux capteurs. Fermer les autres applications susceptibles de se connecter. Utiliser Garmin pour la calibration éventuelle.
2. Exécuter `.\tools\BleProbe\BleProbe.exe`. La sonde cherche les périphériques associés et les annonces des appareils non associés pendant 8 s. Choisir le trainer par son nom. Si absent, rapprocher, réveiller, vérifier les autorisations Windows et réessayer. Une sélection ne déclenche aucune consigne de résistance.
3. Relever UUID des services/caractéristiques, propriétés, octets des plages FTMS et statut des abonnements. Pédaler puis passer en roue libre pendant la fenêtre de 15 s. Chercher puissance en W (Cycling Power 1818 ou FTMS 1826), cadence en tr/min et vitesse en km/h si transmises. Un champ vide signifie que la notification ne contenait pas cette mesure. Cycling Power seul donne ici les watts. Si le trainer n’émet que les révolutions de manivelle/roue, conserver le constat pour le décodeur correspondant.
4. Relancer sur la ceinture. Attendre des notifications Heart Rate (180D/2A37) et vérifier les bpm face à un affichage de référence. Noter perte de portée et reconnexion après relance. La perte de FC doit laisser fonctionner le banc virtuel.
5. Avec une autre application déjà connectée, répéter uniquement l’inventaire et noter accès refusé, indisponibilité ou coexistence. Un refus WinRT seul ne prouve pas quelle application contrôle le trainer.

## 2. Essai actif sur le Flux 2 avec le cycliste présent

Poursuivre après identification du trainer et lecture de son inventaire. FTMS, contrôle de puissance et simulation de pente ont chacun leur propre résultat. La présence de Cycling Power ou du Bluetooth ne suffit pas.

- Pour l’ERG, lancer `.\tools\BleProbe\BleProbe.exe --erg`. Une plage FTMS cohérente doit permettre un départ entre 0 et 25 W et deux pas de 1 à 5 W. Pour la pente, utiliser `--grade` dans une connexion distincte après avoir vérifié que 0 à +0,20 % se situe dans les limites documentées du modèle. La pente simulée et l’inclinaison mécanique sont des grandeurs distinctes.
- Lire les trois paliers affichés. Pédaler régulièrement, garder la console accessible. La saisie locale de `ERG` ou `PENTE` engage uniquement cet essai. Les caractéristiques de données, état machine et point de contrôle ainsi que leurs abonnements sont requis. Une cadence FTMS fraîche est nécessaire. Arrêt volontaire à tout moment par Ctrl+C. Cesser de pédaler si le comportement physique est inattendu.
- Relever la réponse à la demande de contrôle, à chaque consigne et au Stop. Vérifier le retour au minimum puis l’arrêt lors d’un déroulement normal. Un ACK valide rapporte l’acceptation par le serveur. Confirmer séparément le comportement du frein. Si le changement est trop faible pour être perceptible, consigner « effet physique indéterminé ».
- Répéter séparément avec Ctrl+C en cours de palier puis baisse de cadence. Le garde abandonne à moins de 50 tr/min ou après plus de 2 s sans cadence récente (seuils provisoires du banc). Aucune nouvelle augmentation ne doit suivre. En cas de perte de liaison, relever l’état de l’arrêt, qui peut rester inconnu. Rétablir la liaison puis vérifier qu’il faut relancer, resélectionner et confirmer le mode pour une nouvelle charge.
- Si le service 1826, le bit du mode, les indications ou une plage sûre manquent, consigner le motif d’incompatibilité. Relever les UUID propriétaires. Examiner un transport Tacx FE-C sur BLE avec une spécification ou une implémentation compatible identifiée et des droits vérifiés. Ne pas transposer des trames ANT+ directement sur une caractéristique BLE inconnue.

### Coupure et reconnexion supervisées

Ouvrir **Diagnostic coupure Tacx** dans le menu Démarrer ou lancer `.\tools\BleProbe\BleProbe.exe --link-loss`. Préparer les réglages Bluetooth de Windows à portée de main, idéalement avec une seconde personne au clavier. Sélectionner le Flux 2 par son nom, vérifier les deux puissances affichées et saisir `COUPURE` en pédalant. Sur ce modèle les deux consignes attendues sont 0 et 1 W.

1. Attendre « Premier palier accepté », puis désactiver le Bluetooth du PC pendant la fenêtre de 25 secondes. Garder le trainer alimenté. En cas de comportement inattendu, cesser de pédaler.
2. La sonde suspend les consignes, consigne la dernière mesure et tente un Stop. Avec le lien coupé, l’acceptation du Stop peut rester inconnue. Vérifier le comportement du frein sur place. Une commande d’arrêt sans acquittement reste signalée comme telle.
3. Quand la console demande de rétablir la liaison, réactiver le Bluetooth. La sonde attend jusqu’à 60 s une nouvelle notification du même trainer en lecture seule. La reprise de télémétrie doit laisser la charge suspendue. Tout nouvel essai actif nécessite une nouvelle sélection et une confirmation au clavier.
4. Relever le motif, le résultat du Stop et le résultat de la reconnexion dans `%LOCALAPPDATA%\CyclingSimulator\logs\coupure-*.log`. Une cadence périmée sans déconnexion signalée par Windows documente une interruption des données. Si l’essai expire, conserver ce résultat.

## 3. Rendu et régularité des commandes

Avec la version 0.0.2 sous Windows PowerShell 5.1, une erreur `Join-Path` à la ligne 3 arrête le script avant toute mesure. Installer la version 0.0.3 puis relancer le raccourci. Pour utiliser immédiatement la version 0.0.2 dans la fenêtre déjà ouverte, exécuter la commande suivante si le dossier d’installation est celui par défaut.

```powershell
& "$env:ProgramFiles\CyclingSimulator\compare-renderers.ps1" -Executable "$env:ProgramFiles\CyclingSimulator\CyclingSimulator.exe"
```

Sur N100, 16 Go, Arc A380 6 Go, lancer une vidéo 1080p sur le deuxième écran. Noter version Windows/pilote, résolution et fréquence réelles des écrans, état de la vidéo. Ouvrir **Comparer les moteurs de rendu** et saisir `VIDEO` quand la vidéo joue sur le second écran. Garder la vidéo active pendant les six passages, environ sept minutes. Vérifier visuellement sa fluidité et relever les interruptions.

Le banc alterne Mobile et Compatibility sur trois passages chacun. Après 5 s de chauffe, chaque passage mesure au moins 60 s en 1920 × 1080. Le fichier `%LOCALAPPDATA%\CyclingSimulator\logs\rendu-*.json` rassemble FPS, p95, démarrage, pics de RAM et de mémoire graphique échantillonnés et intervalle maximal du worker de capteurs. Vérifier la mémoire GPU dédiée dans le Gestionnaire des tâches, l’estimation de Godot peut être partielle.

Le script propose un moteur sur N100/A380 avec deux écrans et vidéo déclarée si tous ses passages respectent les seuils. Objectifs : 60 FPS (tolérance provisoire à 59,9), p95 ≤ 16,7 ms, RAM et mémoire graphique estimée chacune < 1,5 Go, démarrage < 5 s, trainer actif et intervalle maximal ≤ 2 s. Entre moteurs admissibles, retenir le plus petit des deux p95 de pire passage. Le banc mesure la scène minimale. Confirmer sur la cible par un essai prolongé.

## 4. Tredict et préservation des données

- Dans Tredict, créer un jeton personnel avec `activityRead` et disposer d’une séance cycliste dans la période J−7 à J+21. Ouvrir `.\tools\TredictProbe\TredictProbe.exe` dans une console locale. Saisir le jeton au clavier masqué. La sonde le garde en mémoire pendant la requête HTTPS vers Tredict. Vérifier le compteur de séances, la mention « CRC et structure FIT vérifiés », le nombre d’étapes et de répétitions par nombre. Comparer les résultats à la séance planifiée, en tenant compte des étapes de répétition elles-mêmes. Un calendrier vide valide uniquement la lecture du calendrier. Pour tester le FIT, planifier une courte séance cycliste structurée dans la période puis relancer le diagnostic. Le jeton, les identifiants et le fichier téléchargé restent locaux à cet essai. Pour le compte rendu, communiquer uniquement le résultat et les compteurs.
- Pour fournir une fixture FIT authentique, préparer une séance de test sans texte personnel, supprimer les identifiants, horodatages et métadonnées identifiantes avec un outil FIT, puis vérifier le CRC et le contenu avant partage. Le dossier `local-fixtures/` est exclu de Git. Ne joindre aucun jeton ni en-tête Authorization. La sonde ne conserve aucun téléchargement.
- Sur une installation d’essai, créer un fichier témoin de contenu connu dans `%LOCALAPPDATA%\CyclingSimulator`. Relever son SHA-256 avec `Get-FileHash`. Installer, démarrer hors ligne, réinstaller puis désinstaller le lot 0. Le fichier et les logs antérieurs doivent rester accessibles avec leur contenu d’origine. La recette Inno ne contient aucune opération sur ce répertoire. SQLite et ses migrations relèvent des lots ultérieurs.

## Fiche à remplir

| Essai | Matériel / version | Mesure ou code observé | Conforme, échec ou indéterminé |
|---|---|---|---|
| Flux 2, annonce et inventaire | | | |
| Puissance, cadence, vitesse, roue libre | | | |
| Ceinture, modèle, FC, perte de liaison | | | |
| ERG et pente, prise de contrôle, refus concurrent | | | |
| Stop, liaison perdue, reconnexion suspendue | | | |
| 1080p Mobile + vidéo / Compatibility + vidéo | | | |
| Compte personnel Tredict, calendrier et FIT | | | |
| Installation hors ligne et conservation | | | |
