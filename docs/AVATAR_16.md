# Cycliste 1.6

## Essai en sortie virtuelle

Sur Les Salines, démarrer à 220 W et passer en vue extérieure. Tourner la caméra vers le côté droit du vélo pour voir la main et le porte-bidon. Appuyer sur **B** une fois lancé, en position assise et sans forte inclinaison. Le cycliste garde la main gauche au cintre, descend l’épaule droite, sort le bidon, boit et le remet en place. Le geste prend 5,8 s. Une nouvelle pression pendant le geste ne l’interrompt pas. Le bidon revient automatiquement après huit minutes de roulage, dès que la vue extérieure, une pente inférieure à 4 % en valeur absolue, un effort modéré, une position assise et une faible inclinaison le permettent. Cette animation n’est liée à aucune consigne de puissance ou de résistance.

**V** ouvre les quatre curseurs et cadre automatiquement le visage. Fermer le panneau rétablit la caméra précédente. Les flèches permettent d’affiner la valeur du curseur sélectionné. Les réglages modifient la géométrie de la mâchoire, du menton, des joues et du nez. **Neutre** rétablit le maillage livré. **Enregistrer** conserve le réglage pour le prochain lancement dans `%LOCALAPPDATA%\CyclingSimulator\visage.cfg`. Fermer conserve l’aperçu en mémoire. Aucun portrait n’est importé et aucune photo n’est nécessaire. La ressemblance avec une personne précise reste à ajuster manuellement.

## Correction du raccord des bras

Les huit formes des doigts utilisent la convention du maillage importé. En mode normalisé chaque cible conserve les positions, normales et tangentes de repos hors des doigts. En mode relatif, les déplacements sont nuls hors de la zone concernée. Le contrôle verify_avatar16.gd vérifie les deux surfaces des bras, la main opposée et le déplacement local des doigts. Un contrôle des os seul ne détectait pas ce défaut.

![Bras en position assise](apercus/bras-assis.jpg)
![Bras en danseuse](apercus/bras-danseuse.jpg)

## Animation

- L’effort module la contraction des quadriceps, ischio-jambiers, fessiers, mollets et soléaires. La respiration de l’abdomen précède le thorax et reprend progressivement son rythme après un effort.
- Le bassin se déplace davantage à forte charge. En danseuse, les épaules et le cou compensent le balancement du vélo. Les index s’allègent indépendamment, les poignets suivent la prise au cintre ou au bidon. Les quatre autres doigts de chaque main relâchent la prise avec un léger décalage. Huit déformations locales complètent les poses du gant près des pulpes des doigts.
- Les yeux et le cou anticipent la route choisie sur 4 à 24 mètres selon la vitesse. Les manches et les poches du maillot ondulent selon le vent apparent généré par le déplacement. Le modèle reste visuel.
- Une fatigue visuelle bornée augmente avec le carré de l’effort normalisé sur 400 W et diminue à faible charge. Elle influence la posture, les épaules, la respiration, la tête et le bassin. Cet indicateur ne modifie ni les données sportives ni les calculs du vélo.

## Vérification

Après compilation et import, lancer Godot .NET 4.7.2 avec `--headless --path src/Game --script` puis le chemin absolu de chacun des trois scripts.

| Script | Contrôles effectués |
|---|---|
| `tools/art/rider/verify_rider.gd` | Synchronisation des cales, appuis sur le cintre, convergence à 30, 60 et 120 Hz, 2 880 poses dynamiques et 2 400 poses d’effort et récupération. |
| `tools/art/rider/verify_avatar16.gd` | 550 images pour le geste, 63 images de contact à moins de 1 mm des lèvres, glissement de la prise et écart à l’épaule inférieurs à 0,001 mm. Fatigue et déclenchement différé après 480 s simulées. Quatre curseurs dans la fenêtre principale et déplacement maximal du portrait de 10,4 mm à +100, avec les mêmes poids de squelette. |
| `tools/art/rider/verify_drink.gd` | Six cadences de 60 à 110 tr/min. Distance entre le centre du genou et les axes de l’avant-bras et du bidon, continuité du coude et du poignet, retour au porte-bidon. |

Le modèle statique du cadre a été régénéré sans bidon fixe. Le seul bidon sort de son support par la droite avant de monter, pivote près du visage puis retourne dans le support. Les seuils de 100 mm et 85 mm portent sur les axes, pas sur les surfaces de la peau et du bidon.

Les trois scripts ont réussi sur le poste de développement. Les positions de prise, de levage et de boisson ont aussi été inspectées sur RTX 4060 Ti sous Vulkan Mobile. Reste à juger la fluidité sur Arc A380 ainsi que les éventuels contacts entre bras, jambe et cadre aux cadences extrêmes. Le test du bidon suit les repères articulaires et ne constitue pas un contrôle exhaustif des intersections des maillages.
