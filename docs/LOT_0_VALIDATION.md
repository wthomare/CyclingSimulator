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

## 3. Rendu et régularité des commandes

Sur N100, 16 Go, Arc A380 6 Go, lancer une vidéo 1080p sur le deuxième écran. Noter version Windows/pilote, résolution et fréquence réelles des écrans, état de la vidéo. Depuis PowerShell, exécuter chaque commande séparément et attendre le résultat avant la suivante.

```powershell
.\CyclingSimulator.exe --fullscreen --resolution 1920x1080 --rendering-method mobile -- --benchmark
.\CyclingSimulator.exe --fullscreen --resolution 1920x1080 --rendering-method gl_compatibility -- --benchmark
```

Le banc écrit un nouveau fichier dans `%LOCALAPPDATA%\CyclingSimulator\logs` à chaque lancement. Relever `BENCH_READY`, `BENCH_SAMPLE` et `BENCH_RESULT`. Contrôler le moteur et la taille effectivement rapportés. Après 5 s de chauffe, le banc relève 60 s d’intervalles muraux entre appels de rendu, le p95, l’état du trainer virtuel et l’écart maximal entre deux réveils de son worker (période nominale 200 ms). FPS moyen approximatif sur la minute = nombre de frames / 60. Relever également la mémoire dédiée du processus dans le Gestionnaire des tâches, en particulier si l’estimation graphique vaut zéro.

Objectifs de la cible : 60 FPS, p95 ≤ 16,7 ms, RAM et VRAM applicatives chacune < 1,5 Go, démarrage < 5 s, trainer en état Active sans suspension. Refaire trois passages par moteur dans des conditions identiques, puis un essai prolongé avec la vidéo. Une scène 2D vide établit un coût de base. La charge du monde fera l’objet d’une mesure ultérieure.

## 4. Tredict et préservation des données

- Dans Tredict, créer un jeton personnel avec `activityRead` et disposer d’une séance cycliste dans la période J−7 à J+21. Ouvrir `.\tools\TredictProbe\TredictProbe.exe` dans une console locale. Saisir le jeton au clavier masqué. La sonde le garde en mémoire pendant la requête HTTPS vers Tredict. Vérifier le compteur de séances et l’en-tête du premier fichier FIT. Un calendrier vide valide uniquement la lecture du calendrier. Le contrôle de signature ne valide ni le CRC ni les étapes FIT.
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
