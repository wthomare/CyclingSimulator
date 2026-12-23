# Néopolis · Architecture, eau et cycliste

Dans Sortie libre, choisir **Grand anneau** et conserver **Lagune** au premier carrefour. Activer Ultra avec Forward+ pour les reflets dans la chaussée. Au départ sur l’Estuaire, observer la halle à droite et la cascade à gauche avant la première ligne de métro. Pour inspecter le cycliste, utiliser la caméra extérieure et le zoom.

## Décisions graphiques

Les trois maillages de tours de la 2.1 sont complétés par des volumes circulaires à étages suspendus, des plateaux en torsion et deux ailes effilées reliées par des passerelles. Le générateur réserve les emprises des voies et des observatoires. Les halles de rive utilisent des nervures courbes, des vitrages, des terrasses et des plantations. Les lots des jardins et des cascades sont limités en distance.

Les nappes d’eau quittent les déversoirs avec une vitesse horizontale et une chute quadratique. Une texture animée calculée sur le maillage fractionne les filets. Une couche de brume marque les impacts dans les bassins. C’est une représentation graphique locale, sans simulation hydrodynamique ni effet sur l’adhérence.

La peau et la tenue réagissent progressivement à l’effort affiché et à la pluie. Les plis, coutures et déformations des mollets et cuisses utilisent les coordonnées de repos et les charges musculaires existantes. La mâchoire suit la respiration dans le repère du crâne. Ces déformations de rendu ne modifient pas les contraintes des mains et des pieds ni le pilotage du home trainer.

## Production et vérifications

Utiliser l’environnement Blender décrit dans NEOPOLIS.md. Le script tools/art/neopolis/bake.py génère six tours, le feuillage et le fichier de travail artifacts/Neopolis-2.2.blend. Les halles et les bassins sont assemblés dans Neopolis.cs. Les shaders du cycliste sont dans src/Game/rider. La production hors ligne reste indépendante du runtime.

| Fonction | Contrôle | Critère |
|---|---|---|
| Bâtiments | tools/routes/neopolis.gd | Six familles chargées, observatoires présents, quatre lignes de métro |
| Eau | Même scénario et tools/art/rider/lookbook.gd | Un impact par nappe, lecture du déversoir jusqu’au bassin |
| Cycliste | lookbook.gd et contrôles de modèles de tools/build.ps1 | Vues face, dos, profil et effort, continuité des contacts et de la prise du bidon |
| En mouvement | tools/routes/film_city.gd | Traversée virtuelle de 1 km avec plans de profil et de face, pluie coupée en galerie |
| Performances | 300 trames à échelle native puis sortie longue sur cible | Contrôler le P95 à 1080p, refaire sur RTX 3060 avec vidéo sur le second écran |

Les essais de rendu utilisent des profils isolés avec home trainer virtuel. Aucun essai Bluetooth n’est déduit des tests de rendu.
