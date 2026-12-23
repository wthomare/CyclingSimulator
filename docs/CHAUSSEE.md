# Lumière et chaussée

Sur **Estuaire**, observer les reflets des lampadaires et les balises depuis la vue arrière. Sur **Les Balcons**, rouler 200 m à 300 W en mode virtuel et alterner avec la vue guidon. Dans la première galerie, les faisceaux alternent entre les deux côtés. Le sillage au sol se renforce progressivement avec l'effort visuel du vélo.

## Choix de rendu

- **Auto** utilise le moteur Mobile par défaut. Les volumes locaux intègrent la densité sur six points du rayon. Le brouillard coloré est une approximation bornée autour des lampes et des arches. Le rebond de lumière est simulé par des sources locales et les matériaux.
- **Ultra** avec `CyclingSimulator.exe --rendering-method forward_plus` ajoute le brouillard volumétrique natif sur 92 m, les reflets écran et l'occlusion ambiante. Relancer normalement pour retrouver Mobile.
- **Éco** retire les volumes locaux, le mobilier, l'animation des aurores et la couche de détails supplémentaire. Les marquages et le guidage restent actifs.
- Le seuil HDR de 1,05 sélectionne les hautes lumières pour le halo. Les ombres de contact utilisent une projection sous les pneus et le cadre. Les détails de l'asphalte combinent des textures 2K existantes avec des procédés calculés en mètres. Les reflets artistiques des lampes restent visibles sans réflexions écran.

## Budget provisoire et validation

Cible i5-12400F, 32 Go DDR5, Arc A380 6 Go, 1920 × 1080 avec vidéo sur un second écran. Viser 60 images/s, P95 de 16,67 ms et 4,5 à 5 Go de mémoire vidéo maximum. Ces chiffres sont des objectifs. F3 affiche les temps de trame et l'échelle. Comparer après chauffe les deux moteurs, en montée et dans la galerie. Mesurer la mémoire dédiée et les saccades sur dix minutes. Le réglage automatique ajuste déjà la résolution et les distances. Conserver les textures 2K pour cette version, réserver la 4K à un gain mesuré.

La route est affichée sur 1 450 à 2 900 m et les grands repères sur 320 à 1 700 m selon le profil. Le mobilier utilise deux lots réemployés autour du vélo, actualisés tous les 12 m. Le ciel simule le lointain. Un horizon géométrique de 5 à 15 km reste à étudier.

| Exigence | Contrôle | Critère |
|---|---|---|
| Ciel et éclairage | tools/routes/night.gd, central, trois profils | Halo HDR, volumes actifs, bascule du brouillard natif selon moteur et profil |
| Chaussée et lumière | bridge, tunnel, passage | Vérifier les raccords du grain et la lisibilité des bandes en mouvement |
| Appuis | Vue arrière en montée et sur le plat | Zones sombres au contact des deux pneus |
| Confort | Demi-tour, jonction, entrée et sortie du tunnel | Vérifier l'absence de flash et de gêne à la lecture des données |

Les essais de rendu utilisent un profil isolé et un home trainer simulé. Ils ne valident ni la liaison Bluetooth ni la configuration cible. Les concepts d'environnements et de personnage sont des références pour les itérations suivantes.
