# Corps articulé

En vue extérieure pendant une sortie, appuyer sur **F4** pour parcourir les trois vues du cycliste. Le premier appui affiche les os et articulations, le deuxième ajoute les faisceaux musculaires et le troisième rétablit la peau et la tenue. Les faisceaux passent du rouge sombre au rouge clair à mesure que leur tension augmente. **B** déclenche une prise de bidon en roulant assis en ligne droite. La vue subjective conserve les bras habillés.

## Décisions du 22 décembre 2026

Le squelette importé est réorganisé au chargement. Le bassin est la racine des jambes et du rachis. Les épaules dépendent du thorax. La clavicule, l'omoplate et le bras partagent un centre de rotation. Les transformations locales préservent les repères de liaison des textures, des gants et du visage. Les influences de la peau sont recalculées sur le maillage commun du torse et des manches avant découpe et export dans peloton.glb.

Le bassin est contraint par les deux pédales. Les rotations entre segments du rachis et la course des clavicules sont bornées. Le coude suit une charnière et un plan de flexion amorti. La position du coude tient compte du poignet, du genou et du thorax. Le porte-bidon est fixé sur la face intérieure du tube diagonal, dans le plan médian du cadre. La hanche droite s’ouvre pendant la prise et la repose, sans décoller la chaussure de la pédale. Le bidon conserve les contacts Jolt.

Les 42 faisceaux simplifiés ont deux attaches, une longueur de référence, une activation retardée, une réponse à la vitesse et une tension passive. Les appuis et les longueurs changent pendant le pédalage. La tension intervient dans le relief du maillot, la préférence de flexion du coude et la correction de l'équilibre au pas suivant. Le centre de masse est une moyenne pondérée des segments.

Les os visibles sont des maillages texturés procéduraux qui suivent les mêmes poses. Les côtes, les mains, le crâne et les pieds sont schématiques. Les doigts suivent la prise et les déformations du gant. Les articulations fines, les ligaments, chaque muscle individuel et les collisions de tous les tissus ne sont pas modélisés. Les coefficients sont des réglages de jeu. Aucun calcul de cette vue ne commande le home trainer.

## Prise et repose

Le centre du bidon est à 615 mm de hauteur, à 171 mm en avant du pédalier et sans décalage latéral. Deux ailes courbes entourent le bas du bidon. Les doigts se déplient avant que la main quitte la cocotte. La main passe derrière le bas du cintre, puis le bidon remonte dans le dégagement entre le cintre et le cycliste. Les trajectoires sont adaptées à la géométrie du vélo fourni.

## Quatre prises automatiques

- En montée, la paume s’appuie sur la partie haute. Les quatre doigts se replient devant le cintre et le pouce passe derrière.
- Sur le plat, les mains reviennent sur les cocottes avec l’index au levier.
- En descente, les doigts se referment dans le creux sous les cocottes. L’index reste à portée de frein.
- En descente modérée au-dessus de 9 m/s, les mains reculent successivement vers les extrémités. L’index rejoint les autres doigts. La sélection utilise une temporisation de 0,65 s et une hystérésis autour de −4 %. Ces seuils sont des choix d’animation.

Les repères des doigts sont communs au gant et à la vue anatomique. Chaque main présente huit os du carpe, cinq métacarpiens et quatorze phalanges. Dix faisceaux supplémentaires modulent la pression des doigts. Les tendons visibles sont des tracés simplifiés. La prise utilise des formes de gant interpolées et des repères articulaires. Les doigts ne sont pas chacun un corps rigide Jolt.

Les références photographiques sont consultables sur [ENJOY SPORTS BICYCLE](https://www.sbaa-bicycle.com/article/4233), [Bicycle Club](https://funq.jp/bicycle-club/article/10415/) et [PubMed Central](https://pmc.ncbi.nlm.nih.gov/articles/PMC4262815/). Le jeu ne contient aucune de ces photos.

## Révision des mains et des appuis

Les cinq doigts et la paume partagent désormais un maillage fermé par main. Le calcul des prises se fait lors de la fabrication du modèle. La déformation locale conserve autant que possible les longueurs des arêtes du gant. Les articulations visibles en vue anatomique suivent le déplacement des sommets voisins. La flexion du coude ralentit à l’approche de l’extension. Le poignet accompagne la prise dans le creux sans suivre toute la courbure du cintre.

Les photos du [Basso Piuma](https://grundtner.com/products/basso-piuma-carbon-flaschenhalter-17-g-bottle-cage) et du [BMC Roadmachine](https://edelrad.de/en/sale/bicycles/road/5567/bmc-roadmachine-01-four-pearl-river/black-2024/2025-ultegra-di2-2x12) ont servi de références visuelles. Le centre du bidon descend de 48 mm et recule de 65 mm sur le tube diagonal. Ces valeurs sont réglées sur le cadre du jeu.

## Contrôles

| Fonction | Vérification |
|---|---|
| Deux bras et quatre prises | verify_grip_axes.gd |
| Hiérarchie, ancrage de l'épaule, longueurs musculaires et vues | verify_anatomy.gd |
| Limites de rotation, appui gauche, proximité du genou, repose du bidon | verify_joint_axes.gd, verify_contacts.gd, verify_drink.gd |
| Pédales, colonne, cou, visage et gants | verify_rider.gd et verify_avatar16.gd |
| Contacts physiques et géométrie du vélo | verify_jolt.gd et verify-bike.gd |

Le contrôle hors ligne cockpit_scan.gd enregistre dans le chemin de fichier CYCLING_SCAN les triangles du cintre, le gant, ses déformations et les poses successives. Exécuter ensuite check_cockpit.py avec NumPy et SciPy sur la même variable. Le contrôle échantillonne les surfaces et la partie centrale de la cocotte, sans simuler les contacts de chaque doigt.

Pour la séquence de quatre prises, ajouter `-- 90 --grips` à la commande Godot de cockpit_scan.gd puis relancer check_cockpit.py. Pour filmer les quatre prises, utiliser motion.gd avec `-- --grips`.

Pour filmer la démonstration depuis le dépôt, utiliser le script Godot tools/art/rider/motion.gd avec --body-test --anatomy et un dossier de rendu isolé.
