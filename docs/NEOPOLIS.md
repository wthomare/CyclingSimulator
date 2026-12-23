# Néopolis

Choisir **Grand anneau** en sortie libre, activer l’immersion avec F11, puis conserver **Lagune** à la première bifurcation. Le quartier couvre les 130 derniers mètres de l’Estuaire puis 870 m sur Lagune. Les limites visuelles sont prolongées pour la transition. Le métro rouge passe périodiquement sur le premier des quatre viaducs.

## Décisions

Forward+ devient le moteur par défaut. Choisir Ultra pour activer le brouillard volumétrique natif, les réflexions écran et l’occlusion ambiante. Le mode Performance désactive le quartier. Pour revenir au moteur précédent, utiliser `CyclingSimulator.exe --rendering-method mobile`. La comparaison des moteurs porte maintenant sur Mobile et Forward+.

La scène mêle des façades éclairées par texture, des néons émissifs et de la brume. La chaussée utilise des reflets stylisés en plus des reflets écran en Ultra. Les tours partagent trois maillages organisés en lots géographiques. La végétation possède une limite de visibilité. Le prototype ne comprend pas de précalcul global de lumière ni de substitution des quartiers éloignés par des imposteurs. Les objectifs de 1080p60 sur RTX 3060 12 Go restent à valider sur cette carte.

## Production hors ligne

Avec Python 3.11 dans un environnement de création séparé, installer `bpy==4.3.0` et `numpy==1.26.4`, puis exécuter `python tools/art/neopolis/bake.py` à la racine du dépôt. Le répertoire artifacts doit exister. Le script crée Neopolis.blend, trois tours, une couronne végétale par Geometry Nodes et un atlas de bureaux 2K. Les sorties OBJ et PNG alimentent le dossier src/Game/neopolis. Conserver les mipmaps du PNG. La composante U des tours code le matériau par multiples de 1/8. Réimporter avec Godot .NET avant export. Le jeu fonctionne sans Blender ni Python.

Neopolis.cs place les modules suivant les données de RoadBook, vérifie les distances aux voies et instancie les rames sur la courbe du premier viaduc. Les coordonnées longitudinales négatives précèdent le carrefour. Le modèle d'entraînement et la commande du home trainer sont inchangés.

## Matrice de validation

| Fonction | Essai | Critère |
|---|---|---|
| Tours et métro | tools/routes/neopolis.gd | Au moins 141 instances de tours, déplacement de la rame, captures arrière et guidon |
| Caméra | tools/routes/film_city.gd | Parcourir 1 km simulé, examiner l’entrée, les changements de vue et la sortie |
| Repli | tools/routes/night.gd | Profils et contrôles accessibles, autres itinéraires et reprise de séance fonctionnels |
| Cible | F3 et compare-renderers.ps1 | Comparer les temps après chauffe, à 1080p avec vidéo sur le second écran |

Utiliser les scénarios Godot avec --ride-smoke et un profil temporaire distinct marqué isolated-ui-test. Définir CYCLINGSIMULATOR_DATA_DIR et CYCLING_ART_OUTPUT vers ce profil. Le film enregistre des séquences de JPEG horodatées dans ce dossier. Le P95 de 300 trames est un contrôle court, pas une certification de la machine cible.
