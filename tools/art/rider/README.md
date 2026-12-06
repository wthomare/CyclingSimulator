# Cycliste de route

Le fichier `src/Game/rider/peloton.glb` contient le cycliste, son casque, ses lunettes, son maillot, ses gants, son cuissard et ses chaussures. La tête et le cou proviennent du maillage anatomique MakeHuman hm08 sous CC0. L’atlas de peau provient de la texture Bronze de Margaret Toigo sous CC0. Les vêtements, les accessoires, les yeux, les sourcils et le cycle de pédalage ont été dessinés pour ce projet. Le jeu charge directement la scène importée par Godot. Python 3 sert uniquement à reconstruire la source graphique.

```powershell
python tools/art/rider/build.py
```

Le modèle utilise le mètre, Y vers le haut et −Z vers l’avant. Le boîtier de pédalier se trouve à 31 cm du sol. Chaque manivelle mesure 17 cm. À la phase zéro, la pédale droite se trouve en haut. Le contrôleur reçoit la phase depuis le vélo et échantillonne une animation d’une seconde pour un tour. En vue guidon, il conserve les bras et les gants et masque les cinq autres maillages.

La reconstruction utilise l’extrait local `portrait/head.obj` et son atlas de 768 × 1 056 pixels. Les boucles d’arêtes des paupières, des lèvres, des narines et des oreilles sont conservées et subdivisées. Le générateur ajuste la nuque au col, incline le regard et applique des sourcils sur le relief de l’arcade. Pour refaire l’extraction à partir de la base hm08 et de la peau Bronze d’origine, utiliser `prepare_portrait.py` avec leurs deux chemins en arguments et Pillow dans l’environnement de création.

## Vérification dans Godot

À la racine du dépôt, remplacer la valeur de `$godot` par le chemin local du binaire console Godot .NET 4.7.2.

```powershell
$godot = 'C:\chemin\Godot_console.exe'
& $godot --headless --path src/Game --import
$test = (Resolve-Path tools/art/rider/verify_rider.gd).Path
& $godot --headless --path src/Game --script $test
```

Le test charge le GLB importé, vérifie les six maillages, l’inclusion des yeux dans le volume de la tête, la transparence du verre, le squelette et la présence du cycle. Il calcule ensuite la position de chaque cale depuis la transformation de la cheville et la compare au centre de la pédale correspondante sur 97 phases, dont les deux extrémités du cycle. Le seuil d’acceptation pour chaque pied est de 2 mm. Godot renvoie le code 1 si un contrôle échoue.

Exécution du 6 décembre 2026 avec Godot .NET 4.7.2 sur une copie isolée du GLB final. Le test a terminé avec le code 0. L’écart maximal mesuré sur 194 contacts était de **1,699 mm**. Pour reproduire cet essai dans un projet d’inspection où le modèle est à la racine, ajouter `-- res://peloton.glb` à la commande de vérification.
