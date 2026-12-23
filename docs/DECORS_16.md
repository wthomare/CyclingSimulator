# Décors et portée en version 1.6

En sortie libre, choisis **Auto · 60** pour laisser le jeu réduire la portée en cas de ralentissement. Pour comparer à l’œil depuis le même virage, utilise **Performance**, **Élevé** puis **Ultra**. Regarde les portiques, la chaussée et les silhouettes des ponts sur les lacets opposés. Les panneaux restent limités à 95 m pour conserver leur lisibilité.

## Portée

Les valeurs indiquent les distances de visibilité en mètres du centre des groupes de géométrie à la caméra. Le relief et l’orientation déterminent la distance réellement visible.

| Réglage | Chaussée | Portiques | Architecture | Cascades | Hélices | Plan lointain |
|---|---:|---:|---:|---:|---:|---:|
| Performance | 1 450 | 730 | — | — | — | 1 700 |
| Élevé | 2 175 | 1 095 | 1 275 | 1 080 | 510 | 2 550 |
| Ultra et Auto stable | 2 900 | 1 460 | 1 700 | 1 440 | 680 | 3 400 |
| Auto intermédiaire | 2 175 | 1 095 | 1 275 | 1 080 | 510 | 2 550 |
| Auto minimal | 1 450 | 730 | 320 | 300 | 340 | 1 700 |

Le doublement concerne les routes et les portiques par rapport à la 1.5. Les repères architecturaux ont leur propre budget. Le brouillard et le fondu des structures suivent la portée. Auto conserve l’anticrénelage d’Élevé au départ. Le budget observe des fenêtres de trois secondes. Si plus de 18 % des images dépassent 19 ms, il baisse d’un cran. Après quinze secondes de bonne fluidité, il remonte d’un cran. Ces décisions sont indépendantes de la commande de résistance.

## Direction visuelle

Les circuits imprimés de chaque accotement reçoivent une onde lumineuse qui suit le sens de parcours. L’intensité varie avec l’effort, la teinte secondaire avec la région. La ligne centrale, les flèches, les bandes de pente et les zones d’entraînement restent distinctes. Les circuits disparaissent en Performance et au palier Auto minimal.

La matière de la chaussée est définie par les mêmes secteurs que la physique. Une interpolation sur un pas de maillage, environ 2 m, adoucit la transition visuelle. Le faisceau souligne les joints des pavés. Deux textures partagées entre toutes les routes limitent le coût de ce détail.

- `road_relief.png` contient quatre masques de 2 048 × 2 048 pixels, un par canal, pour l’asphalte, l’enrobé rugueux, les pavés et le gravier. Le canal alpha contient des données de surface.
- `road_traces.png` mesure 512 × 2 048 pixels. Le dessin se répète tous les quatre mètres. Le filtrage par niveaux de détail réduit le scintillement à distance.

Les cartes originales sont produites hors ligne par `tools/art/road-materials.ps1` et `RoadBaker.cs` sous Windows PowerShell. Le jeu charge directement les ressources importées. Aucun générateur ne tourne pendant une sortie.

## Vérification

Les deux tests de `SceneryRangeTests` ont réussi en isolation. Ils vérifient les distances, le plan lointain, la cohérence du brouillard et les transitions automatiques sous charge puis en récupération. En scène synthétique sur RTX 4060 Ti, Godot 4.7.2 a chargé les quatre shaders et les deux textures avec mipmaps sous Vulkan Mobile, Forward+ et OpenGL Compatibility. La vue Mobile des pavés montre les joints dans le faisceau.

Pour rejouer le contrôle après import des ressources, exécuter Godot depuis la racine du dépôt avec `--path src/Game --rendering-method mobile --script ../../tools/art/road-materials-check.gd` ou fournir le chemin absolu du script. Attendre `Road materials: 0 failures` et vérifier l’absence d’erreur de shader.

Sur le poste i5-12400F et Arc A380, il reste à mesurer les temps d’image en 1080p avec vidéo sur le second écran. Vérifier la lisibilité des bandes en changeant de zone, le sens de l’onde après demi-tour et l’absence de coupure de la route devant la caméra. Pour comparer les revêtements en vue guidon, les liens 0 et 2 comportent des pavés entre 850 et 1 050 m, le lien 15 du gravier entre 1 500 et 2 200 m. Les distances sont comptées depuis l’origine propre à chaque lien.
