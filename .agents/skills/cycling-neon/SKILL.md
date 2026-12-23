---
name: cycling-neon
description: Concevoir et tester les parcours, le HUD et les effets lumineux de CyclingSimulator dans Godot .NET. Utiliser pour la direction artistique, le level design ou les graphismes de ce simulateur.
---

# Direction artistique de CyclingSimulator

Partir d’une capture du jeu en vue arrière et au guidon. Lire les consignes du dépôt et les choix de [décor](../../../docs/DECORS_16.md). Identifier le changement attendu depuis la selle, à vitesse de croisière.

## Design et interface

Réserver le centre de la chaussée à la lecture des trajectoires. Conserver les couleurs des pentes et des zones ERG. Distinguer les indices interactifs par une forme et un texte. Contrôler dans RideLayout et RideImmersion la place disponible quand une fourche, la carte, le meneur et les boutons de pause sont visibles ensemble.

## Conception des parcours

Dans RoadBook, vérifier les deux sens, les fourches, les sommets et les raccordements. Attacher le revêtement à RoadDynamics.Surface. Préparer l’approche d’un repère par sa silhouette puis sa lumière. Éviter les motifs de même fréquence que les bandes de pente. Vérifier la lisibilité à chaque palier de SceneryRange, en descente rapide et après demi-tour.

## Graphisme

Construire des formes originales à partir des lignes de fuite et de la palette de NightRegion. Le sillage ambre identifie le meneur, le cyan souligne les contours du vélo. Évaluer les effets sans halo puis avec halo. Réutiliser les matières et les textures filtrées. Conserver une seule source d’ombres mobiles pour le cycliste. Pour les gestes lire [avatar](../../../docs/AVATAR_16.md).

## Contrôle en jeu

Compiler avec tools/build.ps1, importer src/Game dans Godot .NET et exécuter tools/routes/ride16.gd selon [le protocole 1.6](../../../docs/VERSION_1_6.md). Examiner les captures et les erreurs de shader. Distinguer le GPU de développement de la cible Arc A380. Comparer les temps d’image sur le même trajet et garder le pilotage du trainer indépendant du rendu.
