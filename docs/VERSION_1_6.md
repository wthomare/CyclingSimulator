# CyclingSimulator 1.6 · Sillage

Le [modèle biomécanique](BIOMECANIQUE.md) coordonne les appuis, les changements de prise et le geste du bidon.

Extraire l’archive Windows x64 dans son propre dossier. Fermer toute autre instance et ouvrir CyclingSimulator.exe. L’application continue d’utiliser les données du profil Windows. Le premier lancement sur le PC du vélo doit se faire en mode simulé pour évaluer la fluidité.

Pour explorer les nouveaux paysages, essayer le Tourmalet sous la neige puis les Vallons sous la pluie. [Les paysages](PAYSAGES.md), [les quartiers de Néopolis](QUARTIERS.md) et [la météo](CRISTAL.md) détaillent le rendu. Le [moteur physique](JOLT.md), les [appuis](CORPS.md) et la [danseuse](DANSEUSE.md) font partie de la même version.

## Essayer la version

1. Dans **Préparation**, choisir le home trainer simulé et Les Salines. Dans **Vélo et aspiration**, choisir Route et activer le meneur à 30 km/h.
2. Démarrer à 220 W. La silhouette ambre indique le meneur. Adapter la puissance pour revenir à 2,5 m. Le pourcentage indique la réduction de traînée, qui varie avec la vitesse et l’écart. Dépasser le meneur annule l’aide. Le meneur désactive les chronos de secteur pendant la sortie.
3. En vue arrière, maintenir le clic gauche pour tourner autour du vélo et utiliser la molette pour rapprocher la caméra. **B** déclenche une prise de bidon en roulant assis. **V** ouvre ou ferme les quatre réglages du visage. **F11** bascule en immersion.
4. Essayer ensuite Les Vallons sur les pavés et le gravier. Comparer les vélos Route et Gravel à puissance identique. Pour observer le freinage et la posture aéro, franchir le sommet d’un col puis descendre.

Les détails figurent dans [la physique](PHYSIQUE_16.md), [le cycliste](AVATAR_16.md) et [les décors](DECORS_16.md). Le montage affecte la physique du vélo et conserve le modèle visuel du cadre. La fatigue est visuelle. Le visage est réglable manuellement.

## Image et fluidité

Commencer avec Auto · 60. La portée de la chaussée passe de 1 450 à 2 900 m en trois paliers. Le relief du tracé et le brouillard influent sur la distance effectivement visible. Un seul projecteur mobile calcule les ombres du vélo et du cycliste. Le mode Performance conserve l’ombre de contact et retire la carte d’ombres dynamique. Les accotements pulsent selon l’effort et le sens de circulation.

La cible est un i5-12400F, 32 Go DDR5 et Arc A380 6 Go. Vérifier le temps d’image avec F3 en 1080p, vidéo sur le deuxième écran, sur le Grand anneau puis en descente de col. Viser un 95e centile de 16,7 ms ou moins en régime stable. Les essais sur RTX 4060 Ti ne valident pas cette cible ni le matériel Bluetooth.

## Rejouer le test graphique

Après compilation et import avec Godot 4.7.2 .NET, définir $godot comme chemin de l’exécutable console et lancer depuis le dépôt dans une nouvelle fenêtre PowerShell.

```powershell
$env:CYCLINGSIMULATOR_DATA_DIR = Join-Path $env:TEMP ([guid]::NewGuid().ToString())
New-Item $env:CYCLINGSIMULATOR_DATA_DIR -ItemType Directory
New-Item "$env:CYCLINGSIMULATOR_DATA_DIR\isolated-ui-test" -ItemType File
& $godot --path src/Game --resolution 1920x1080 --script (Resolve-Path tools/routes/ride16.gd).Path -- --ride-smoke
```

Attendre RIDE16 OK et inspecter les cinq captures dans le dossier temporaire. Le test utilise un profil vierge et le simulateur de capteur.
