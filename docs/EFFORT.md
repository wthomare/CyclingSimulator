# Le cycliste à l’effort

## Observer les changements

En mode virtuel, partir sur le Grand anneau. Monter la consigne à 350 W et attendre la montée en puissance. Observer les joues et les lèvres de trois quarts, les mollets en vue latérale puis les plis du maillot depuis l’arrière. Relâcher l’effort et contrôler la fermeture progressive de la bouche. Vérifier également le passage en danseuse et le geste de prise du bidon.

| Zone | Mouvement attendu |
| --- | --- |
| Visage | L’ouverture des lèvres suit le cycle du souffle. Les joues se tendent avec la puissance et la fatigue. Le mouvement de la mâchoire s’atténue lors de la prise du bidon. |
| Avant-bras et mollets | Le relief dépend de l’appui de chaque bras et de la charge de chaque jambe. Les poignets et les chevilles restent stables. |
| Vêtement | Les plis se concentrent sur les flancs, à la taille et près des manches. La respiration et les appuis modulent la tension. |

## Décisions

Les coordonnées anatomiques du maillage au repos servent à localiser les volumes musculaires et les plis. Le matériau modifie la position des sommets et les normales. La mâchoire suit le repère du crâne après la correction de hauteur du portrait. L’ouverture et les tensions faciales utilisent les variables lissées de puissance, de ventilation et de fatigue du cycliste virtuel. Ces effets sont visuels. Ils ne mesurent pas la physiologie du joueur et ne modifient ni la résistance ni la vitesse.

## Contrôles

Avec le profil isolé du [guide des terrasses](TERRASSES.md), tools/routes/effort.gd compare repos, charge et récupération. Il vérifie les bornes de l’ouverture, son alternance et la différence des charges gauche et droite. Sur la sortie de contrôle, le signal normalisé de ventilation est passé de 0,81 en charge à 0,36 en récupération. tools/routes/finish.gd avec --film --sustained produit une séquence de cinq plans après la montée en puissance.

Le départ de contrôle sous Godot 4.7.2 Forward+ sur RTX 4060 Ti, en Ultra à 1920 × 1080, a donné 60,1 images/s sur 900 images. Temps médian de 15,68 ms et 95e centile de 29,88 ms. Vérifier la régularité des images sur la machine de déploiement avec une vidéo sur le second écran.
