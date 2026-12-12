# CyclingSimulator 0.4.1 • Vallées et enchaînements

## Un seul essai sur le PC du vélo

1. Ferme CyclingSimulator, puis lance **CyclingSimulator-0.4.1-win-x64.exe** depuis la clé. Garde le dossier d’installation habituel. Si une ancienne sortie est en pause, reprends-la à ton rythme avant de choisir un nouveau départ.
2. Ouvre **Parcours** et sélectionne **Alpe d’Huez**. Sous la carte, dans **Enchaîner**, clique sur **Mont Ventoux**. La trace en vert indique environ 55,5 km jusqu’au deuxième sommet, descente et liaisons comprises.
3. Démarre la sortie. En roulant, rouvre **Parcours**, sélectionne **Galibier** et vérifie que le tracé et la distance changent. Clique sur **Retour au cockpit**. Le prochain col apparaît en haut de la route. Le guidage choisira les embranchements pour toi.
4. Tu peux terminer après quelques minutes et vérifier qu’une seule sortie apparaît dans l’historique. Aucun besoin de gravir deux cols pour ce contrôle. Un demi-tour avec **U**, le bouton **Annuler** ou une bifurcation différente interrompt le guidage.

Tu peux faire cet essai avec le home trainer simulé. Le choix du col laisse le mode de résistance inchangé. Pour rouler entièrement à plat, pars directement sur **Les Salines** et laisse le choix automatique à la jonction.

## Parcours inclus

![Carte des quatre vallées et des quatre grands cols](apercus/monde.png)

Les **221,85 km** correspondent à la somme des 24 tronçons, comptés une seule fois. Les 15 parcours combinent ces routes. Le réseau conserve les 83,04 km de la version précédente et ajoute 138,81 km. Les deux sens sont praticables.

| Nouveau départ | Distance | D+ | Profil |
|---|---:|---:|---|
| Les Salines | 28,99 km | 0 m | Plat à 0 % sur toute la boucle |
| Les Vallons | 27,32 km | 210 m | Huit ondulations, jusqu’à 4,1 % |
| Cinq Cols | 30,26 km | 372 m | Cinq montées de 1,8 à 2,3 km, jusqu’à 7,1 % |
| Les Balcons | 30,84 km | 252 m | Approche plate puis bosses de hauteurs différentes |
| Tour des piémonts | 21,40 km | 219 m | Les huit liaisons autour du réseau central |

En partant directement sur une vallée, la boucle se répète. Au retour à la jonction, **1** et **3** permettent d’en sortir, **2** de refaire un tour. Depuis les boucles centrales, **4** mène à la liaison puis **2** permet de visiter la vallée. Au retour d’un grand col, **5** et **6** mènent aux vallées voisines. Les options apparaissent à 250 m du carrefour.

### Deux sommets dans une seule sortie

Les quatre grands cols donnent douze enchaînements ordonnés. Après le premier sommet, tu redescends par le même versant. Le guidage emprunte les liaisons sans imposer les boucles de près de 30 km. Entre le Tourmalet et le Galibier, les deux liaisons comportent chacune une petite montée. Entre l’Alpe d’Huez et le Ventoux, la traversée des Salines est plate.

![Guidage en sortie de l’Alpe d’Huez au Ventoux](apercus/guidage-0.4.1.jpg)

La sélection se libère à l’entrée sur la route du deuxième col. Le cockpit suit ensuite l’ascension. Tu peux déjà choisir un autre sommet. La séance, la distance et le dénivelé continuent dans la même activité.

## Décisions techniques et contrôles

- **Tracés.** Les vallées, liaisons et positions relatives des massifs sont fictives. Les profils et lacets des grands cols proviennent de la [BD TOPO®](https://www.data.gouv.fr/datasets/bd-topo-r), © IGN, extraction du 12 décembre 2026 sous Licence Ouverte 2.0. Les courbes autour des sommets sur la carte sont décoratives.
- **Fabrication hors ligne.** À la racine du dépôt, `python tools/routes/valleys.py` conserve les 12 tronçons d’atlas-v1 et ajoute les 12 nouveaux. Les stations sont espacées de 2 m au maximum. `python tools/routes/map.py` lit atlas-v2 et génère le SVG. Le PNG du README est obtenu par rendu de ce SVG à 1 800 × 1 280. L’application lit le pack embarqué, vérifié par SHA-256, sans Python ni connexion.
- **Reprise.** L’identifiant du prochain col est facultatif dans le point de reprise existant. Les identifiants historiques des routes et des choix sont conservés. Une sortie interrompue retrouve sa position et sa destination en pause, à vitesse nulle. Aucune migration SQLite supplémentaire.
- **Pilotage.** Le guidage ne déclenche ni ERG ni suivi de pente. Le suivi, s’il est déjà activé, garde la limite de ±2 % et la variation de 0,10 point par seconde de la version précédente. La pente virtuelle complète reste visible.

| Critère | Vérification |
|---|---|
| Boucles continues et reliefs différents | Dix tours de chaque nouveau parcours, pente nulle aux Salines, limites de pente, choix de sortie dans les deux sens |
| Accès aux grands cols | Douze duos simulés jusqu’au deuxième sommet, distance annoncée contrôlée juste avant et juste après le sommet, accès depuis les deux sens de chaque route |
| Conservation de la séance | Changement de destination, fermeture et réouverture de la base de test, vérification de l’identifiant et de la remise en pause |
| Carte en cours de sortie | Sélection du Ventoux depuis l’Alpe d’Huez, changement pour le Galibier, retour au cockpit dans Godot |

Le 12 décembre 2026, 83 tests .NET ont réussi. Sur le poste de développement équipé d’une RTX 4060 Ti, le passage de carrefour sous Vulkan Mobile en 1080p a produit 1 082 images sur 18 s, avec un 95e centile du temps entre images de 16,70 ms. Les essais utilisent le simulateur. La fluidité sur N100 avec Arc A380 et le comportement du Tacx réel restent à confirmer.
