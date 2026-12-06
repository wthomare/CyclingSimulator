# Vélo de route

Le cadre, les composants et les textures ont été dessinés pour le projet. `build-bike.mjs` contient les profils du cadre, de la fourche et du cintre, les tracés de peinture, les sections de jante et les paramètres des pièces de transmission. `glb.mjs` construit les surfaces indexées, leurs normales et leurs UV puis écrit un glTF binaire. Les cartes de couleur et de relief du carbone tissé et de la guidoline sont incluses dans le GLB.

Depuis la racine du dépôt, `node tools/art/bike/build-bike.mjs` régénère `src/Game/bike/aero_assembly.glb`. Ce traitement a été exécuté avec Node 24. Godot importe le modèle avant le lancement de la séance et génère ses niveaux de détail. Les pièces statiques qui partagent un matériau sont regroupées. Le modèle complet compte 51 292 triangles et 34 surfaces répartis sur sept objets.

`res://bike/AeroBike.tscn` utilise le mètre, avec Y vers le haut et −Z vers l’avant. Les axes des roues sont à 34 cm du sol, espacés de 1,02 m. Le pédalier a des manivelles de 17 cm. La phase zéro place la pédale droite en haut. La caméra guidon réutilise le cintre et ses leviers dans leur position physique.

Après l’import Godot, la commande suivante vérifie les contacts au sol, les pédales sur cinq phases, la roue libre et les changements de caméra.

```powershell
godot --headless --path src/Game --script (Resolve-Path tools/art/bike/verify-bike.gd)
```
