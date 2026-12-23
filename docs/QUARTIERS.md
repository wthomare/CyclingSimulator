# Les quartiers de Néopolis

## Parcours et contrôles visuels

En mode virtuel, partir sur le Grand anneau en qualité Ultra. Vérifier de jour puis de nuit les trois points de repère. Les distances suivantes prennent comme origine la jonction entre l’Estuaire et la Lagune.

| Emplacement | Choix artistique | Contrôle en roulant |
| --- | --- | --- |
| Quai 01, 103 m avant la jonction | Éclairage ambre et gare sur pilotis | Lire la signalétique, suivre les deux cabines sur le canal et vérifier les reflets. |
| Lagune, 352 m après la jonction | Quinze arches asymétriques turquoise et or | Suivre la courbure de la route à travers les nervures. |
| Solstice, 565 m après la jonction | Cadran mobile à lamelles entre deux ailes | Vérifier la lisibilité du soleil sous trois éclairages. |

## Décisions et validation

Chaque ensemble fixe partage une géométrie instanciée par quartier. Le mouvement des cabines suit le profil parabolique des câbles et ralentit à chaque extrémité. Le cadran est une sculpture cinétique décorative. Sa rotation est indépendante de l’heure de la sortie. Ces animations ne pilotent ni le cycliste ni le home trainer.

Le script tools/routes/neopolis.gd vérifie la présence des trois repères, la rotation du cadran, le mouvement des cabines, leur symétrie et leur écart. Au départ sur RTX 4060 Ti, Godot 4.7.2 Forward+ en Ultra à 1920 × 1080 donne 60,1 images/s sur 900 images, avec un temps médian de 16,67 ms et un 95e centile de 16,69 ms. Répéter la mesure sur le PC de déploiement avec une vidéo sur le second écran.

Le script tools/routes/terraces.gd reprend les consignes de capture du [guide des terrasses](TERRASSES.md). Il inclut les trois quartiers à l’aube, de jour et de nuit. Les options --film --day enregistrent le départ de jour.
