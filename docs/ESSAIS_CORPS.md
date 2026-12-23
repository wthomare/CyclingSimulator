> Prototype interne de la 1.6. Les identifiants et empreintes ci-dessous concernent cet essai. Voir le [bilan de publication](VALIDATION_1_6.md).

# Contrôles de la version 1.8.3

## Doigts et paume

Les six volumes d’origine ont été réunis en une seule enveloppe fermée par main avant le calcul des poses. Le test Godot retrouve deux composantes connexes sur la paire de gants, après identification des sommets doublés par les coutures UV. Les 21 formes du maillage conservent ces coutures. Cette vérification exclut une base de doigt flottante. Elle ne détecte pas tous les replis ou croisements de triangles lors d’une interpolation.

Sur la séquence de 1 120 images, la plus petite distance à l’axe échantillonné de la partie basse du cintre atteint 13,23 mm pour un rayon de guidoline de 13 mm. Aucun sommet du gant droit ne traverse le noyau testé de la cocotte. Écarts minimaux échantillonnés entre gant et cintre en position stabilisée, en millimètres.

| Haut | Cocotte | Creux | Bas arrière |
|---|---|---|---|
| 0,09 | 0,05 | 0,80 | 0,78 |

## Poignets, coudes et épaules

À 60 Hz, le test verify_grip_axes.gd enchaîne les quatre prises et le retour aux cocottes des deux côtés. L’angle entre l’avant-bras et la ligne poignet–appui reste inférieur à 23° pendant les 30 dernières images de chaque prise et atteint 33,4° au maximum pendant les transitions. En fin de prise dans le creux, le poignet droit passe de 36,4° sur la première mesure à 16,3° sur la version livrée. Ces valeurs décrivent les repères du modèle.

La prise du bidon est contrôlée à 60, 75, 85, 90, 100 et 110 tr/min. Les six captures de 350 images passent les contrôles du gant et du bidon. L’angle poignet–avant-bras atteint 37,75° au plus pendant ce geste. Les essais des axes articulaires à 30, 60 et 120 Hz passent aussi. Sur les 221 arêtes suivies à l’épaule, le rapport maximal de longueur atteint 1,85. La couture reste jointe mais des étirements locaux sont possibles.

## Livraison

La compilation, les 175 tests .NET et les neuf scripts Godot ont réussi. Les vidéos ont été rendues hors ligne avec une RTX 4060 Ti puis décodées intégralement. Restent à tester la fluidité sur Arc A380 avec second écran et la connexion Tacx réelle.

Le test du ZIP sur profil isolé a réussi pour le démarrage, la récupération après interruption et la fin d’entraînement. SHA-256 de la distribution portable 1.8.3 `C1128CA58E9067C0579C566BED5BFF37885894CBDC5663C9B59BC2068EAACF41`.

# Contrôles de la version 1.8.2

## Quatre prises

La capture Godot avec les arguments `-- 90 --grips` fournit 1 120 images de la main droite à 60 Hz. Le contrôle `check_cockpit.py` évalue le maillage déformé. La distance minimale entre les sommets du gant et les points échantillonnés sur le cintre est inférieure à 1 mm dans les quatre poses établies. Aucun sommet ne pénètre le noyau testé de la cocotte sur cette séquence.

| Prise | Écart minimal échantillonné |
|---|---|
| Haut du cintre | 0,09 mm |
| Cocotte | 0,12 mm |
| Creux sous la cocotte | 0,08 mm |
| Partie basse arrière | 0,42 mm |

L’index passe de 7,23 à 45,33 mm de l’axe du bas du levier entre les deux dernières positions. Le contrôle des poses basses donne 13,00 et 13,39 mm de distance minimale à l’axe de la guidoline. Pendant la transition, le minimum atteint 11,43 mm pour un rayon nominal de 13 mm. Un chevauchement local d’environ 1,6 mm reste donc possible. Les mesures par points ne garantissent pas l’absence d’intersection entre triangles.

## Cadre et biomécanique

Le support et le bidon au repos sont centrés en X et leur inclinaison suit le tube diagonal. À 60, 75, 85, 90, 100 et 110 tr/min, le contrôle du geste de boisson passe sur 350 images par cadence. Le minimum entre le centre du genou et l’axe de l’avant-bras est de 108,9 mm. Le test des 42 faisceaux et de l’ancrage des épaules passe sur 520 images. Le rapport maximal de longueur des 221 arêtes suivies sur l’épaule est de 1,86 avant shader.

La compilation Windows et les 175 tests .NET ont réussi, ainsi que les huit scripts de vérification Godot. Le film de 1 756 images est un rendu hors ligne sur RTX 4060 Ti. Restent à vérifier le Tacx et les performances sur la cible Arc A380 avec le second écran actif.

Le ZIP Windows x64 1.8.2 a passé les trois essais sur profil isolé avec `tools/test-portable.ps1`. Le démarrage, la récupération après interruption et la fin d’entraînement ont été vérifiés. SHA-256 du ZIP `4B08C5A8B087F8586F7F7A13C4BEAE5C9300E012656C774BB3896329C50102E2`.

# Contrôles de la version 1.8.1

## Prise du bidon

Le centre du porte-bidon descend de 81 mm. Vérifier en vue extérieure avec B que les doigts s'ouvrent avant la levée, que le gant contourne le levier et que le bidon sort latéralement. Observer aussi le trajet retour. F4 alterne entre le cycliste habillé, le squelette et les faisceaux musculaires.

À 60, 75, 85, 90, 100 et 110 tr/min, le script Godot `tools/art/rider/cockpit_scan.gd` enregistre 350 images par cadence à 60 Hz. Définir CYCLING_SCAN au chemin du fichier binaire à produire, passer la cadence après `--` et exécuter `python tools/art/rider/check_cockpit.py` avec NumPy et SciPy après chaque capture.

Les six séries passent les trois contrôles suivants.

- Aucun sommet du gant dans le volume central modélisé de la cocotte.
- Plus de 6 mm entre les sommets du gant et la surface échantillonnée du cintre aux images 13 à 333 incluses. Le contact aux extrémités du geste est volontaire.
- Plus de 4 mm entre le cintre et les enveloppes du corps du bidon et de sa valve pendant toute la séquence.

Ce contrôle discret peut manquer une intersection entre deux images ou entre des sommets. Les volumes du bidon et de la cocotte sont approximatifs.

## Corps et rendu

Sur 520 images, l'écart maximal mesuré à l'ancrage de l'épaule reste inférieur à 0,001 mm. La rotation interne mesurée par rapport à la pose de référence atteint 44,55° au plus sur les essais à 30, 60 et 120 Hz. La couture reste jointe. Sur 221 arêtes de l'épaule, le rapport maximal de longueur atteint 1,83 avant le shader, ce qui laisse une déformation locale visible possible. Les 32 faisceaux musculaires représentent des groupes simplifiés.

## Distribution Windows

La construction portable avec `tools/build.ps1 -Portable` a validé 174 tests .NET et huit contrôles Godot. Le test `tools/test-portable.ps1` a réussi sur profil isolé. Essai en course virtuelle sous Vulkan en 1080p sur RTX 4060 Ti. Les vidéos à 60 images/s sont rendues hors ligne.

Le contrôle matériel restant consiste à essayer le Tacx en Bluetooth et mesurer la fluidité en 1080p avec le second écran actif sur i5-12400F, 32 Go DDR5 et Arc A380. La cible est de 60 images/s.

SHA-256 du ZIP portable Windows x64 1.8.1 `0E8C569F0B243D15C0AA9F617C803804AA0B99BC65F185C8E43E8979C0ACB52C`.
