# Cycliste de route

## Gants 1.8.3

Pour régénérer les données des gants, utiliser Python 3.11 avec NumPy, SciPy, scikit-image et manifold3d 4.0.0. Exécuter dans l’ordre `prepare_tops.py`, `bottle_grip.py`, puis `build.py`. Les fichiers grips.obj, tops.xyz et bottle.xyz sont synchronisés et versionnés. Le dernier script seul suffit pour reconstruire le GLB à partir de ces fichiers. Aucun de ces outils ne tourne pendant le jeu.

La fusion booléenne assemble les six volumes de chaque main avant la découpe des UV. Le solveur local et global ajuste le gant autour de la prise, puis le jeu recalcule les repères internes des doigts. Pour tester une modification, réimporter le GLB et lancer les tests Godot du script de construction.

Le fichier `src/Game/rider/peloton.glb` contient le cycliste, son casque, ses lunettes, son maillot, ses gants, son cuissard et ses chaussures. Le corps, la tête et le cou proviennent du maillage anatomique MakeHuman hm08 sous CC0. L’atlas de peau provient de la texture Bronze de Margaret Toigo sous CC0. Les vêtements, les accessoires, les yeux, les sourcils et le cycle de pédalage ont été dessinés pour ce projet. Le jeu charge directement la scène importée par Godot. Python 3 sert uniquement à reconstruire la source graphique.

```powershell
python tools/art/rider/build.py
```

Le modèle utilise le mètre, Y vers le haut et −Z vers l’avant. Le boîtier de pédalier est à 31 cm dans le repère du squelette. En scène, le cycliste et le vélo sont abaissés ensemble de 42 mm, ce qui le place à 268 mm du sol. Chaque manivelle mesure 172,5 mm. À la phase zéro, la pédale droite se trouve en haut. Le contrôleur reçoit la phase depuis le vélo et échantillonne une animation d’une seconde pour un tour. En vue guidon, il conserve les bras et les gants et masque les cinq autres maillages.

La reconstruction utilise l’extrait local `portrait/head.obj` et son atlas de 768 × 1 056 pixels. Les boucles d’arêtes des paupières, des lèvres, des narines et des oreilles sont conservées et subdivisées. Le générateur ajuste la nuque au col, incline le regard et applique des sourcils sur le relief de l’arcade. Pour refaire l’extraction à partir de la base hm08 et de la peau Bronze d’origine, utiliser `prepare_portrait.py` avec leurs deux chemins en arguments et Pillow dans l’environnement de création.

## Casque et mouvement en 1.5.0

La courbe arrière de la nuque accompagne la base du crâne. `short_cut` construit le volume des cheveux après l’ajustement anatomique, dans le repère du cycliste. Les mèches s’affinent vers le bas grâce à la texture procédurale du matériau. Le masque transparent et la variation d’épaisseur partagent la même distance à la ligne d’implantation.

Le test `_check_nape` compare le profil médian des cheveux à celui de la peau par interpolation dans le GLB importé. Les seuils de contrôle sont propres au modèle. Ils visent un bord entre 0 et 1,5 mm, un relief maximal de 4 à 9 mm et une pente absolue du profil cutané inférieure à 0,85 au-dessus de 1,38 m. Le contrôle visuel complète ces mesures en flexion et de trois quarts.

Pour les cinq cadrages rapprochés, utiliser `tools/art/bike/studio.gd` avec `--ride-smoke --nape` dans le même environnement isolé que le film ci-dessous. Avec `tools/art/rider/motion.gd`, cette option produit 480 images sur 8 secondes. Utiliser un dossier vide pour chaque prise et ajuster `-frames:v` à 480.

`aero.py` interpole treize sections longitudinales. Les ponts entre les quatre entrées et les quatre sorties sont ouverts sur une doublure en retrait. Des lèvres arrondies, une arête centrale, des ailettes arrière, deux lignes rouges et la molette de réglage donnent des repères lisibles en vue arrière. La coque et les lunettes partagent le repère du crâne. Le modèle complet compte 331 604 triangles et 27 surfaces. Le [guide aéro KASK](https://www.kask.com/en-us/aero-guide.html) a servi de référence visuelle pour étudier le profil d’un casque de route. La géométrie est originale.

Le clip GLB sert à vérifier les appuis de base. En course, `PelotonRider.Animate` résout directement les articulations. Les coordonnées sont en mètres. L’animation reste locale au rendu et n’intervient ni dans la vitesse du circuit ni dans les commandes du trainer.

1. Deux impulsions alternées suivent la phase des pédales. Le transfert de poids déplace le bassin et précède la réponse du thorax. Le niveau d’effort module la respiration, avec une décroissance plus lente que la mise en charge.
2. Des ressorts à amortissement critique suivent les cibles de position et d’orientation. Chaque sous-pas dure au plus 1/120 s. L’avancement est plafonné à 100 ms pour éviter un rattrapage brutal après un blocage du rendu.
3. Chaque clavicule pivote près du sternum. Le déplacement de sa main et la charge du côté concerné modifient l’orientation. Le poignet suit la prise calculée sur le cintre. Le coude est placé par intersection de deux sphères avec une direction de flexion préférentielle. La jambe est résolue dans les trois axes, y compris lorsque le bassin oscille de côté.
4. Les pivots lombaire et thoraciques relient le bassin aux épaules. Trois segments cervicaux gardent chacun leur longueur. Le crâne amortit le roulis du vélo et chaque œil pivote autour de son centre. Le regard anticipe la direction sur environ 1,1 s, entre 4 et 19 m, dans la limite du tronçon en cours.
5. Le matériau du maillot déplace les sommets le long des normales. Deux vecteurs décrivent la charge des jambes et un troisième porte la respiration et les appuis des bras. Les coordonnées de repos UV et UV2 localisent les déformations. Les mains et les chaussures conservent leurs matériaux.

La distinction entre posture du tronc et sollicitations des bras s’appuie sur des [travaux sur la posture du haut du corps](https://pubmed.ncbi.nlm.nih.gov/31718522/) et sur [l’influence de la position et de la puissance sur les membres supérieurs](https://pubmed.ncbi.nlm.nih.gov/26575861/). Le solveur constitue une approximation visuelle. Il ne reconstitue ni les forces articulaires du joueur ni une capture de ses gestes.

Après import, `verify_rider.gd` teste aussi 4 200 poses à 30, 60 et 120 Hz et 2 880 poses avec balancement du vélo, prise basse, changement de cadence et roue libre. Pour reproduire la vidéo, préparer le dossier isolé de [l’essai Godot](../../../docs/VALIDATION_1_5.md), puis lancer les commandes suivantes. FFmpeg ne sert qu’à la production de l’aperçu.

```powershell
& $godot --path src/Game --rendering-method mobile --resolution 1920x1080 --script (Resolve-Path tools/art/rider/motion.gd).Path -- --ride-smoke
ffmpeg -n -framerate 60 -i (Join-Path $dir.FullName 'body%04d.jpg') -frames:v 1800 -vf 'scale=in_range=full:out_range=tv:out_color_matrix=bt709' -vcodec libx264 -preset fast -crf 17 -pix_fmt yuv420p -colorspace bt709 -movflags +faststart -an (Join-Path $dir.FullName 'Cycliste.mp4')
```

Le film de 30 s utilise six cadrages fixes et des valeurs de pente et de cadence imposées. Ajouter `--proof` après `--ride-smoke` pour produire seulement vingt vues de contrôle. [Protocole des 2 400 poses supplémentaires](../../../docs/CORPS_1_5.md).

### Les mains sur le haut du cintre

Chaque gant utilise les mêmes sommets dans les trois configurations dessinées, sur la cocotte, main ouverte et sur l’aile. `RoadArms` porte quatre cibles de déformation, deux par main. Le passage par la position ouverte permet au pouce de quitter son appui pendant le transfert. Le poignet suit le mouvement du coude et la manchette absorbe une partie de la rotation. Le haut du cintre n’impose plus une rotation de 79° et un agrandissement de 16 % à la paume.

La reconstruction avec la bibliothèque standard charge `grips.obj` et les positions correspondantes de `tops.xyz` en millimètres. Après une modification de la géométrie du cintre, utiliser les dépendances de création listées plus bas, puis lancer `python tools/art/rider/prepare_tops.py` et `python tools/art/rider/build.py`. Le premier outil reprend les sections de la paume et les cinq chaînes de phalanges définies dans `prepare_gloves.py`. Il projette les appuis sur le champ de distance des cocottes et les sections convexes de la guidoline extraites du GLB. Les triangles qui traversent un angle du cintre sont subdivisés dans toutes les poses.

Contrôle de la prise haute sur les sommets et les centres des faces. Le seuil de pénétration locale autorisée est de 0,8 mm dans ce modèle approché. Les zones de la paume, du pouce et des autres doigts doivent présenter chacune au moins 15 points à moins de 1 mm. Le test Godot vérifie que les deux mains s’ouvrent successivement et reviennent à leur prise. Les vues `tops`, `topspad`, `topsfront`, `topspair`, `topsside`, `topsarm` et `topsview` sont produites par `tools/art/bike/studio.gd` avec `--tops`. Les contrôles ne couvrent pas chaque collision pendant le geste.

## Appui des mains en 1.4.0

La reconstruction habituelle utilise la bibliothèque standard et le gant droit déjà ajusté dans `glove.obj`. Les coordonnées de cet objet sont en millimètres, avec une profondeur positive vers l’avant. `gloves.py` le convertit, le réfléchit pour la main gauche et dessine le tissu et les renforts dans deux zones de la même texture. Les gants partagent une surface. Chaque côté dispose de quatre articulations, `Elbow`, `Cuff`, `Palm` et `Index`. Les poids des sommets relient le poignet à la paume et les bras aux épaules. `HandPlacement` sélectionne la prise selon la pente du circuit. `PelotonRider` fait passer chaque main au-dessus de la cocotte ou à l’extérieur du levier. L’index fléchit autour de sa propre articulation sur le dessus du cintre et en prise basse. Le contrôle vérifie que sa base reste attachée à la main et que le poignet se place dans l’axe de l’appui haut. Le levier reste fixe. La coque du casque comporte deux paires d’entrées d’air et cinq sorties sur un diffuseur court. Le modèle complet compte 115 138 triangles et 24 surfaces.

Après un changement de géométrie des cocottes ou du cintre, reconstruire le vélo puis recalculer la prise dans un environnement de création dédié (Python 3.13).

```powershell
node tools/art/bike/build-bike.mjs
python -m pip install numpy==2.3.4 scipy==1.16.3 scikit-image==0.25.2 fast-simplification==0.1.12
python tools/art/rider/prepare_gloves.py
python tools/art/rider/build.py
```

Le générateur fusionne les volumes de la main sur une grille de 0,85 mm, soustrait le volume du cintre et des commandes, puis réduit le gant à 6 800 triangles. Il échantillonne les sommets et les centres des triangles pour détecter les pertes de contact et les pénétrations importantes. Ce contrôle approché se complète par les vues de profil, de face et de dessous de `studio.gd`. Après import, `verify_rider.gd` vérifie les quatre zones d’appui des deux gants en position neutre pendant un tour de pédale, puis contrôle la position des paumes sur les trois prises. Ces contrôles ne testent pas toutes les collisions entre doigts et leviers pendant les transitions.

## Corps et textile en 0.5.1

Le fichier `athlete.obj` conserve le maillage de travail sans la tête, les mains ni les pieds complets. Pour reproduire cet extrait, placer les trois fichiers indiqués dans [les crédits](../../licenses/MakeHuman-visage.txt) dans un même dossier, nommer la base `hm08.obj` et exécuter `python tools/art/rider/prepare_body.py chemin/du/dossier`. Cette étape est facultative pour reconstruire le GLB.

`athlete.py` subdivise les faces, place le corps sur les appuis du vélo et pondère les articulations. Les trois parties du maillage partagent leurs normales aux raccords. Le matériau « Race cut » transporte les coordonnées de repos dans UV et UV2. Godot les utilise dans `race.gdshader` pour dessiner les découpes, les coutures et les liserés dans le repère du corps. Le GLB ouvert seul dans un logiciel tiers ne restitue donc pas la tenue finale.

Pour les captures, utiliser un répertoire temporaire vide dans `CYCLINGSIMULATOR_DATA_DIR` avec un fichier témoin `isolated-ui-test` et un dossier de sortie distinct dans `CYCLING_ART_OUTPUT`. Lancer Godot avec `--path src/Game --script <chemin absolu vers lookbook.gd> -- --ride-smoke`. Ajouter `--film` après `--ride-smoke` pour produire 240 images à assembler à 30 images/s. La cadence du film est imposée à 82 tr/min. Ce mode ne mesure pas les performances.

## Vérification dans Godot

À la racine du dépôt, remplacer la valeur de `$godot` par le chemin local du binaire console Godot .NET 4.7.2.

```powershell
$godot = 'C:\chemin\Godot_console.exe'
& $godot --headless --path src/Game --import
$test = (Resolve-Path tools/art/rider/verify_rider.gd).Path
& $godot --headless --path src/Game --script $test
```

Le test charge le GLB importé, vérifie les six maillages, l’inclusion des yeux dans le volume de la tête, la transparence du verre, le squelette et la présence du cycle. Il calcule ensuite la position de chaque cale depuis la transformation de la cheville et la compare au centre de la pédale correspondante sur 97 phases, dont les deux extrémités du cycle. Le seuil d’acceptation pour chaque pied est de 2 mm. Godot renvoie le code 1 si un contrôle échoue.

Le contrôle de la 0.5.1 vérifie aussi le second jeu de coordonnées, les poids des articulations, les poignets fixes et le retour des épaules à la position neutre. Exécution du 12 décembre 2026 avec Godot .NET 4.7.2 sur le GLB importé. Le test a terminé avec le code 0. L’écart maximal mesuré sur 194 contacts était de **1,699 mm**. Pour reproduire cet essai dans un projet d’inspection où le modèle est à la racine, ajouter `-- res://peloton.glb` à la commande de vérification.
