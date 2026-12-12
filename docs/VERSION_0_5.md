# CyclingSimulator 0.5.0 • Édition nocturne

## Un seul essai sur le PC du vélo

1. Ferme l’application puis lance **CyclingSimulator-0.5.0-win-x64.exe** depuis la clé. Conserve le dossier d’installation habituel. Tu peux reprendre une activité en pause avant de choisir un autre parcours.
2. Ouvre le raccourci habituel du bureau. L’ambiance nocturne est active dès le départ. Garde **Élevé** pour commencer. En cas de saccades, le menu en haut de la route permet de passer à **Performance** sans interrompre la sortie.
3. Choisis **Les Balcons** dans **Parcours** et démarre. Tu peux utiliser le home trainer simulé. Appuie sur **F11** ou clique sur **Immersion**. Le tunnel violet débute à environ 170 m. Essaie **Vue guidon**, puis **Vue arrière**.
4. Appuie sur **Pause** et vérifie que la traînée disparaît. **Reprendre** relance la sortie. **Échap** ou **F11** ramène au cockpit. Termine quand tu veux et vérifie la présence d’une seule activité dans l’historique.

Pour tester le rendu, aucune activation du pilotage du Tacx n’est nécessaire. Les boutons de pause et de fin restent disponibles en immersion. Si le pilotage est actif, tu conserves aussi la commande d’arrêt de l’ERG ou de la pente. Le choix du rendu ne réarme aucun mode.

## Ambiances

![Sortie nocturne dans les Balcons](apercus/balcons-0.5.0.jpg)

Les 221,85 km et les identifiants des 15 parcours sont inchangés. Les couleurs des bordures extérieures renseignent sur la pente, ou sur la cible de la séance en ERG. Les lignes intérieures, le ciel et les sculptures changent selon la route empruntée, y compris lors d’un détour.

| Secteur | Repères |
|---|---|
| Réseau central | Éclipse ambrée, anneaux cyan, relief bleu nuit |
| Les Salines | Horizon bas, ondes turquoise et pont lumineux |
| Les Vallons | Ondulations vert émeraude, structures hexagonales |
| Cinq Cols | Crêtes anguleuses, cristaux orange et rouge |
| Les Balcons | Aurore violette, anneaux carrés, tunnel magenta |
| Alpe d’Huez | Lacets bleu glacier et crêtes hautes |
| Mont Ventoux | Relief doux, blanc et or, structures triangulaires |
| Tourmalet | Pics cyan et cristaux suspendus |
| Galibier | Ciel étoilé, aurore bleue et anneaux octogonaux |

## Réglages

- **Performance** réduit la résolution 3D à 82 % par axe sous Vulkan et enlève ombres portées, anticrénelage MSAA, particules et grands monuments. La signalisation, les portiques, les néons et la traînée restent en place.
- **Élevé** est le réglage initial du raccourci classique. Il active les structures, les effets de vitesse, les ombres et le MSAA 2×.
- **Ultra** ajoute le MSAA 4× et une brume de profondeur. Le raccourci **CyclingSimulator Ultra** dans le menu Démarrer lance le moteur Forward+ avec, en plus, les reflets à l’écran et l’occlusion ambiante. Ces deux effets sont réservés au niveau Ultra sur ce moteur. Pour changer de moteur, ferme d’abord le jeu. Le raccourci du bureau garde le moteur Vulkan Mobile.
- Le niveau du lancement classique est mémorisé dans `user://graphics.cfg`, séparément du profil sportif et des activités. Le lancement Forward+ démarre en Ultra. Les tests isolés ne modifient pas cette préférence.
- **Parcours** ouvre la carte et permet de modifier le prochain col. **Retour au cockpit** retrouve la sortie. Les touches de bifurcation et **U** fonctionnent en immersion. La fermeture du mode immersif restaure la taille de référence et le mode de fenêtre précédents.

## Décisions et vérification

Les shaders du prototype sont intégrés dans Godot 4 .NET. Les reflets du vélo au sol sont simulés par le matériau de la route. Le rendu utilise les mesures du cycliste et les positions interpolées. Il ne dispose d’aucun accès au canal de commande du trainer. Les structures sont instanciées par groupes à partir des stations du pack atlas-v2 pendant le chargement. Aucune modification du graphe, du format de sauvegarde, du FIT ou des liaisons Bluetooth.

| Lot | Critère d’acceptation | Contrôle |
|---|---|---|
| Nuit | Jantes et tenue visibles, pente et zones ERG distinctes | Captures du cockpit, des ascensions et contrôle de la scène en séance |
| P2 | La traînée suit le mouvement, disparaît en pause et en vue guidon | Sortie virtuelle, pause et passage dans le tunnel. Les particules suivent les accélérations et la vitesse en descente |
| P3 | Palette correspondant à chaque route | Lecture du paramètre de ciel aux huit départs et captures |
| P4 | Groupes de structures chargés, tunnel franchissable | Comptage des groupes et passage simulé dans les Balcons |
| P5 | Accès aux commandes pendant la sortie, maintien de la séance | Reprise, navigation vers la carte, retour, fin et contrôle ERG simulé |
| P6 | Les trois niveaux changent les paramètres du rendu | Vérification du MSAA, des monuments et des reflets sur chaque moteur |

Le scénario graphique de développement `tools/routes/night.gd` requiert une base isolée, le marqueur `isolated-ui-test` et le mode `--ride-smoke`. Il vérifie la composition immersive dans une fenêtre de test sans changer le mode du bureau. L’option `--passage` teste les deux caméras dans le tunnel et `--cross` mesure 18 secondes de déplacement. Les contrôles du changement de mode Windows sur le PC du vélo et de la fluidité sur Arc A380 avec vidéo restent à faire.
