# Vélo de route

Le cadre, les composants et les textures ont été dessinés pour le projet. `build-bike.mjs` contient les profils du cadre, de la fourche et du cintre, les tracés de peinture, les sections de jante et les paramètres des pièces de transmission. `glb.mjs` construit les surfaces indexées, leurs normales et leurs UV puis écrit un glTF binaire. Les cartes de couleur et de relief du carbone tissé et de la guidoline sont incluses dans le GLB.

Depuis la racine du dépôt, `node tools/art/bike/build-bike.mjs` régénère `src/Game/bike/aero_assembly.glb`. Ce traitement a été exécuté avec Node 24.11.1. Godot importe le modèle avant le lancement de la séance et génère ses niveaux de détail. Les pièces statiques qui partagent un matériau sont regroupées. Le fichier contient 105 636 triangles et 64 surfaces répartis sur douze objets, en comptant chaque modèle de maillon une seule fois.

`controls.mjs` construit les deux cocottes, les leviers et les palettes. Leurs volumes s’inspirent des [leviers de route Shimano](https://bike.shimano.com/fr-CH/products/components/pdp.P-ST-R9270-L.html) et les faces des manivelles du [pédalier FC-R9200](https://bike.shimano.com/en-UK/products/components/pdp.P-FC-R9200.html). Les maillages sont originaux. `saddle.mjs` calcule le canal, la coque, les rails et les fixations de la selle. Deux cartes procédurales de 128 × 128 pixels donnent le relief alvéolé.

`transmission.mjs` construit les flancs chanfreinés de la chape, ses articulations, les galets de 12 et 16 dents, la cassette 11–32 à onze pignons, les plateaux 50/34 et les disques ajourés. Le rapport visuel fixe de 50 × 20 suit la cadence. Aucune commande ne remonte vers le trainer.

Au chargement, le script Godot calcule les arcs et tangentes dans le plan de chaîne à 51 mm du centre. Le galet supérieur inverse le sens d’enroulement. Les 128 maillons alternent entre deux modèles instanciés par deux `MultiMesh`. Les 64 positions précalculées couvrent deux pas de 12,7 mm et occupent 384 Kio de matrices hors frais du moteur. À chaque changement de position, deux tampons sont réutilisés. La distance parcourue commande uniquement les roues. La phase du pédalier commande la chaîne, les galets et la cassette, y compris au passage de 2π à zéro.

`res://bike/AeroBike.tscn` utilise le mètre, avec Y vers le haut et −Z vers l’avant. Les axes des roues sont à 34 cm du sol, espacés de 1,02 m. Les manivelles mesurent 172,5 mm d’axe à axe. La phase zéro place la pédale droite en haut. Les extrémités du cintre route sont à 396 mm d’axe à axe. La courbe se prolonge par deux sections droites presque parallèles. La caméra guidon réutilise le cintre et ses leviers dans leur position physique.

Après l’import Godot, la commande suivante vérifie la largeur et le profil du cintre en trois endroits par côté, les contacts au sol, les pédales, la continuité des 128 maillons aux 64 positions, le contact avec les quatre engrenages, le passage par zéro, la roue libre et les changements de caméra.

```powershell
godot --headless --path src/Game --script (Resolve-Path tools/art/bike/verify-bike.gd)
```

Pour enregistrer les dix-huit vues de contrôle avec l’éclairage du circuit, utiliser Godot .NET après compilation du jeu. Le cycliste est masqué pour les gros plans mécaniques. La vue `profile` est orthographique.

```powershell
$env:CYCLING_ART_OUTPUT = (New-Item -ItemType Directory -Path "artifacts/velo-$([guid]::NewGuid())").FullName
godot --path src/Game --rendering-method mobile --resolution 1440x810 --script (Resolve-Path tools/art/bike/studio.gd)
```
