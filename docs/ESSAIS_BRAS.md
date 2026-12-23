> Prototype interne de la 1.6. Les identifiants et empreintes ci-dessous concernent cet essai. Voir le [bilan de publication](VALIDATION_1_6.md).

# Validation de la prise du bidon · 1.7.1

Archive Windows x64, 253 204 016 octets. SHA-256 `6F8FC85386DCF4C23CB3279170F00B109339D3DEA5C71C5B52D15050927EA725`.

Le [modèle du bras et les observations vidéo](BRAS.md) expliquent les choix. Les valeurs suivantes concernent le personnage du jeu, dans le repère du vélo.

| Essai | Résultat |
|---|---|
| Compilation, tests et export | 75 tests Core et 99 tests Infrastructure réussis, sept scripts de contrôle Godot intégrés au build |
| Neuf gestes, 30/60/120 Hz et 60/87/110 tr/min | Écart entre l'axe de charnière et la normale au plan des deux segments inférieur à 0,001°. Rotation maximale des cinq repères contrôlés de 3,80° par 1/60 s après normalisation temporelle |
| Débattement sur ces neuf gestes | Rotation axiale du haut du bras ≤ 76,23°, de la partie haute de la manche ≤ 18,30°. Descente de l'épaule ≤ 17,36 cm depuis sa position de référence |
| Contrôle indépendant à six cadences | 60 à 110 tr/min. Pas du coude inférieur à 15 mm à 60 images/s. Distance de l'axe de l'avant-bras au centre du genou supérieure à 105 mm. Dérive angulaire de prise inférieure à 0,06° |
| Surface et appuis | 104 points de couture sans écart mesurable, main gauche maintenue. 63 images de contact à moins de 1 mm des lèvres sur le scénario de référence |
| ZIP extrait, profil isolé | Interruption, reprise, fin de sortie et entraînement réussis avec tools/test-portable.ps1 |
| Sortie virtuelle | Commande B en situation, vues, pause et fin de sortie vérifiées sur RTX 4060 Ti, Vulkan, 1080p |

La comparaison côte à côte montre la 1.7.0 à gauche, la 1.7.1 à droite. Les deux séquences sont jouées à demi-vitesse. Les vues de profil et de face utilisent les mêmes caméras. Le dernier plan suit la position du bidon de chaque version. Les 60 images/s de la vidéo à vitesse normale sont une cadence d'encodage.

Sur i5-12400F et Arc A380, contrôler les temps d'image avec le second écran en lecture vidéo, tester plusieurs départs du geste en sortie, l'approche du genou en vue de face, le contact avec un visage personnalisé et la reprise du cintre. Tacx et ceinture BLE non testés sur ce poste.
