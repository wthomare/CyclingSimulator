# CyclingSimulator

Simulateur cycliste solo pour Windows 11. Pars en sortie libre, enchaîne deux cols ou suis une séance d’intervalles sur ton home trainer Bluetooth. Le **mode virtuel** permet d’explorer toutes les routes sans capteur ni compte.

[![Néopolis sur l’Estuaire](docs/apercus/neopolis-2.2.jpg)](docs/apercus/neopolis-2.2.jpg)

**Version 1.6.1** · [Circuits de Néopolis](docs/CIRCUITS_URBAINS.md) · [Canopée](docs/CANOPEE.md) · [Stabilité et diagnostic F3](docs/VERSION_1_6_1.md) · [Résultats des tests](docs/VALIDATION_1_6_1.md) · [Physique et coefficients](docs/PHYSIQUE_16.md)

Depuis la 1.5, le cycliste change d’appui, se met en danseuse et prend son bidon. Les revêtements, l’altitude et la posture modifient l’effort. Les 32 tronçons partagent un cycle jour/nuit, une météo dynamique et des paysages adaptés au relief.

[![Le Tourmalet sous la neige](docs/apercus/tourmalet-1.6.jpg)](docs/apercus/tourmalet-1.6.jpg)

## Premier kilomètre

1. Ferme le jeu, extrais `CyclingSimulator-1.6.1-portable-win-x64.zip` dans un nouveau dossier et ouvre `CyclingSimulator.exe`. Les données restent dans le profil Windows.
2. Dans **Préparation**, choisis le home trainer virtuel et une sortie libre. Dans **Parcours**, sélectionne **Les Salines**.
3. Règle la puissance virtuelle à **220 W** et démarre. Le premier secteur commence après 200 m. Passe sous le portique, roule un kilomètre et termine la sortie pour enregistrer ta référence.
4. Repars à une autre puissance. Un chevron doré indique la position de ton meilleur passage quand il est devant toi. Les chronos virtuels et Bluetooth sont classés séparément.

[Nouveautés et commandes 1.6](docs/VERSION_1_6.md) · [Détail des appuis](docs/CORPS.md) · [Guide de démarrage et essai avec le Tacx](docs/VERSION_1_5.md) · [Compiler depuis les sources](#compiler-depuis-les-sources)

## Carte du monde

**24 départs et environ 383,84 km de routes distinctes** relient Néopolis, quatre vallées, six boucles centrales, quatre circuits extérieurs et quatre grands cols. Les parcours partagent des tronçons, comptés une seule fois dans la distance totale.

[![Carte des routes et profils des quatre boucles extérieures](docs/apercus/horizons-1.4.0.png)](docs/apercus/horizons-1.4.0.svg)

| Pour ta sortie | Parcours | Profil |
| --- | --- | --- |
| Monter sur les toits | Néopolis · Canopée | 4,49 km, 150 m de dénivelé positif |
| Rouler en ville | Néopolis · Double huit | 6,04 km, 30 m de dénivelé positif |
| Tenir une allure régulière | Les Salines | 28,99 km à 0 % |
| Relancer au sommet de chaque bosse | Les Douze | 38,87 km, 500 m de dénivelé positif |
| Travailler les montées courtes | Cinq Cols | Cinq ascensions de 1,8 à 2,3 km |
| Gravir deux grands cols | Alpe d’Huez puis Mont Ventoux | 55,5 km jusqu’au deuxième sommet |
| Partir pour la journée | La Grande Traversée | 172,27 km, 2 861 m de dénivelé positif |

Pour **enchaîner deux cols**, choisis ton premier départ puis ouvre **Parcours → Enchaîner**. Sélectionne le deuxième sommet, avant de partir ou en roulant. La carte estime le temps de trajet selon la puissance prévue. Le guidage choisit les embranchements et toute la sortie reste dans une seule activité.

Les **23 secteurs chronométrés** comprennent huit sprints, dix kilomètres chronométrés, l’ascension de la Canopée et les quatre grands cols.

| Poursuivre sa référence | Comparer ses chronos | Planifier deux ascensions |
| --- | --- | --- |
| ![Repère doré sur Les Salines](docs/apercus/chrono-1.5.0.jpg) | ![Deux passages et record battu](docs/apercus/records-1.5.0.jpg) | ![Itinéraire de l’Alpe d’Huez au Ventoux](docs/apercus/itineraire-1.5.0.jpg) |

## Rouler avec ses capteurs

Ferme les autres applications qui pilotent le home trainer. Dans **Préparation**, connecte le Tacx Flux 2 Smart et ta ceinture cardiaque Bluetooth. Vérifie la puissance, la cadence et le cardio avant de démarrer.

**La pente agit sur la vitesse dès le départ.** Pour la ressentir dans les pédales, active **Suivre la pente** en sortie libre. Le jeu vérifie les capacités du trainer avant de lui envoyer une consigne. Avec la difficulté initiale de 25 %, une montée à 4 % correspond à une consigne de 1 %. Le mode **ERG** permet de viser une puissance constante.

Les consignes restent limitées à ±2 % et 350 W, dans les limites du matériel. Après une pause, vérifie les mesures et réactive le pilotage si tu le souhaites. Si le trainer ne confirme pas l’arrêt, cesse de pédaler et vérifie l’appareil.

## S’entraîner et suivre ses progrès

Choisis une séance locale ou charge celle du jour depuis **Tredict**. Le bilan compare tes watts à la cible de chaque intervalle. Dans **Performance**, retrouve ta charge récente, tes courbes de puissance et la régularité de tes sorties.

Tes activités restent dans `%LOCALAPPDATA%\CyclingSimulator`. L’onglet **Synchro** permet de configurer séparément Tredict et Strava. L’envoi automatique est désactivé par défaut. Les sorties virtuelles sont exclues de Strava. Tu peux aussi utiliser ChatGPT via Tredict pour préparer ou analyser une séance.

[Configurer les connexions sportives](docs/VERSION_0_9.md#avant-de-rouler)

## Le cycliste et les vues

Le cycliste change de prise selon le relief. En danseuse, les épaules accompagnent le transfert de poids et les coudes absorbent le mouvement. La tête anticipe les virages. En roue libre, les jambes se relâchent et le souffle se calme progressivement.

[![La nuque et les cheveux sous le casque, en mouvement](docs/apercus/nuque-1.5.0.webp)](docs/NUQUE_1_5.md)

Choisis la **vue guidon** ou la **vue arrière**. Dans **Affichage**, règle le moniteur, le mode plein écran ou fenêtré, la qualité, les halos et la portée de la mini-carte.

| Commande | Action |
| --- | --- |
| **F11** | Passer du cockpit à l’immersion et inversement |
| **1 à 4** | Choisir une direction au carrefour |
| **U** | Faire demi-tour |
| **Glisser avec le bouton gauche**, puis **molette** | Tourner autour du vélo et zoomer en vue extérieure |
| **Double-clic** | Recentrer la caméra |
| **F3** | Afficher la fréquence d’images et l’échelle de rendu |

[![Vue guidon sur Les Douze, pendant la Grande Traversée](docs/apercus/eclipse-1.5.0.jpg)](docs/apercus/eclipse-1.5.0.jpg)

## Compiler depuis les sources

Le projet utilise **C#**, le **SDK .NET x64 10.0.404** et **Godot 4.7.2 .NET**. Ouvre `CyclingSimulator.slnx` pour la solution complète ou `src/Game/project.godot` dans l’éditeur Godot.

Depuis la racine du dépôt, lance dans PowerShell la commande qui correspond à ton objectif.

| Commande | Résultat |
| --- | --- |
| `.\tools\build.ps1` | Restauration, compilation et tests |
| `.\tools\build.ps1 -Portable` | Archive autonome pour Windows x64 dans `artifacts/` |
| `.\tools\build.ps1 -Package` | Export Windows x64 et installateur dans `artifacts/` |
| `.\tools\test-install.ps1` | Vérification de l’installation et de la conservation des données sur un poste équipé du Bluetooth LE |

Pour produire l’installateur, ajoute les modèles d’export Windows x64 de la même version de Godot .NET et Inno Setup. Au besoin, indique les chemins avec `-Godot` et `-Iscc`.

## Documentation

[Architecture](docs/TECHNICAL_SPEC.md) · [Entraînement et physique](docs/WORKOUT_AND_PHYSICS.md) · [Modèle du cycliste](tools/art/rider/README.md) · [Feuille de route et tests](docs/ROADMAP_AND_TESTS.md) · [Historique des versions](HISTORIQUE.md)
