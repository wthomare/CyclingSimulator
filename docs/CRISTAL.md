# Cristal

## Découvrir la montagne

Dans Préparation, sélectionner le parcours 10 Galibier ou 18 Les Géants. Cristal conserve les distances, les pentes et les temps de référence de ces parcours. Le décor combine trois plans de crêtes, des formations de glace, une mer de nuages et des arches sur viaduc. Les groupes de cristaux sont générés par tronçons de 16 mètres autour du vélo. Un contrôle de proximité écarte les formations trop proches des lacets de la même route.

Dans Préparation, ouvrir Ciel et météo. Le cycle automatique commence de nuit, passe par l’aube après six minutes de roulage, le jour après douze et le crépuscule après dix-huit. Il recommence après vingt-quatre minutes. On peut aussi fixer l’aube, le jour ou la nuit. Les fronts météo sont indépendants du soleil. Choisir le mode variable, le temps sec ou les précipitations. Les flocons remplacent la pluie dans Cristal. En Performance, les particules sont désactivées. Ces réglages visuels restent locaux à la session. Ils ne modifient ni l’adhérence ni le home trainer.

## Mouvement et morphologie

La puissance rapportée au poids du cycliste, la cadence et l’accélération entraînent l’inclinaison du tronc et le transfert des appuis. Une attaque franche peut déclencher une danseuse même sur le plat. L’effet est progressif au-dessus de 3,7 W/kg et s’atténue après onze secondes de forte charge. La montée conserve sa propre règle. Le poids, la prise du bidon et les virages peuvent empêcher un départ en danseuse. Ces valeurs sont des réglages d’animation provisoires. La télémétrie et les limites du trainer sont inchangées.

La distance parcourue et le revêtement pilotent les réactions du bassin, du tronc et des épaules. La nuque compense une partie du déplacement. À faible charge sur une portion sûre, une brève ouverture du buste et une prise en haut du cintre complètent les regards au compteur, la respiration et la fatigue. Le relief des bras et des jambes est travaillé en privilégiant les faces planes de l’ulna, de la rotule et du tibia. Les contractions sont plus localisées.

## Vérification

Les tests RideExpressionTests contrôlent le sprint à 30, 60 et 120 Hz, la récupération, le revêtement et les changements de ciel. Avec un profil virtuel isolé, tools/routes/cristal.gd vérifie les deux tracés, trois éclairages, les précipitations et la transition entre 350 et 140 W. L’option --film enregistre la montée en effort. Vérifier également Néopolis avec tools/routes/neopolis.gd et les raccords du personnage avec tools/art/rider/verify_contacts.gd.

Sur le PC cible, vérifier les temps d’image sur les deux cols, en vue embarquée et extérieure, puis la reprise avec le home trainer connecté. Les tests virtuels ne valident pas ces périphériques.
