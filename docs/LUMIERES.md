# Les lumières de Néopolis

## Parcourir le canal

Sur le Grand anneau, choisir Ultra sous Forward+. Pour observer les reflets des tours et des bateaux indépendamment de la chaussée, essayer le temps sec puis la pluie. Les bateaux sont visibles sur le côté, en particulier en tournant la caméra vers le canal. La ville évolue à mesure que le cycliste avance.

| Secteur | Repère visuel | Critère de contrôle |
| --- | --- | --- |
| Quai 01 | Fenêtres ambrées et première navette à droite | Vérifier le sillage, la réflexion des piles et les reflets du métro sur la chaussée mouillée. |
| Lagune | Balises de plus en plus hautes, verre turquoise et arches | Le changement de teinte est progressif dans les deux sens de circulation. |
| Solstice | Teintes cuivrées et cadran solaire | Les lumières chaudes gagnent les tours avant le cadran et s’atténuent à la sortie. |

## Décisions de rendu

Le canal utilise une caméra réfléchie par rapport à la surface horizontale située à −3,20 m. À 16/9, sa texture mesure 640 × 360. L’ondulation et la dispersion sont calculées par le matériau de l’eau. La caméra voit les structures urbaines, les bateaux et le dessous du viaduc. La caméra de l’asphalte exclut ce dernier. Aucun de ces miroirs ne rend la surface du canal. Le reflet du canal reste actif par temps sec. Les réglages sans le miroir Ultra conservent une approximation animée.

Les trois navettes à double extrémité desservent chacune un court tronçon. Le sillage s’estompe à l’arrêt et change de côté au retour. Leurs mouvements et la teinte des quartiers sont indépendants des commandes du home trainer.

## Validation

Le script tools/routes/neopolis.gd contrôle le plan du miroir, les couches visibles, le temps sec, le retour en Éco et les navettes. Avec --extended, la mesure porte sur 900 images en roulant. Le script tools/routes/terraces.gd produit 15 vues à trois heures. Avec --film --harbour, la caméra libre suit deux navettes et traverse les approches de la Lagune et de Solstice. Les conditions de capture sont décrites dans le [guide des terrasses](TERRASSES.md).

Sur ce PC, sous Godot 4.7.2 Forward+ avec une RTX 4060 Ti, le départ de nuit en Ultra à 1920 × 1080 a donné 60,1 images/s en moyenne sur 900 images. Temps médian de 15,73 ms et 95e centile de 29,58 ms sur cette passe. Une seconde passe de 900 images affiche 60,1 images/s, une médiane de 15,68 ms et un 95e centile de 29,89 ms. La cadence reste donc irrégulière sur ce PC. Contrôler aussi les temps d’image sur le PC de déploiement avec une vidéo sur le second écran.
