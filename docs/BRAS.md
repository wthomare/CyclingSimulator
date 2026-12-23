# Épaule, coude et avant-bras

Appuyer sur **B** en roulant assis en ligne droite. Observer le coude droit de trois quarts, depuis le lâcher de la cocotte jusqu'au retour de la main.

## Observations et décisions du 22 décembre 2026

J’ai examiné les aperçus vidéo [cycliste de face, 0 à 3 s puis 5 à 7 s](https://www.istockphoto.com/fr/vid%C3%A9o/cycliste-professionnel-conduisant-le-v%C3%A9lo-et-leau-potable-de-la-bouteille-de-voyage-gm1286592773-383055263) et [cycliste au coucher du soleil, 3 à 8 s](https://www.istockphoto.com/fr/vid%C3%A9o/un-cycliste-boit-de-leau-pendant-le-trajet-et-la-verse-sur-lui-m%C3%AAme-au-coucher-du-gm1488949598-513956948). Sur le premier, la main remonte près du genou, le coude se replie et le bidon reste d’abord proche de la verticale. Sur le second, le buste s’abaisse puis se redresse pendant la remontée. Les prises de vue servent de références qualitatives. Aucune image externe ni capture de mouvement n'est intégrée au jeu.

Dans le prototype initial, les rotations du bras et de l’avant-bras étaient calculées indépendamment à partir de deux directions. Le coude pouvait rester à sa place alors que le repère du bras s’écartait d’environ 100° de son axe de flexion sur le scénario à 90 tr/min. Cet écart de repères ne correspond pas à une rotation de 100° en une image.

- La position du coude suit désormais un plan de flexion mémorisé par bras. Une commande angulaire amortie limite le débattement, la vitesse et l’accélération autour de la ligne épaule-poignet.
- Le bras et le cubitus utilisent la même charnière. La pronation est calculée séparément à partir de l’orientation du gant. La peau répartit la torsion entre la manche, le coude, l’avant-bras et le poignet.
- Les mouvements de clavicule, la flexion du buste et la position de la prise ont changé. Le buste anticipe la remise dans le porte-bidon. Jolt continue de calculer les contacts du bidon.

Le modèle est une animation articulée avec contraintes. Les coefficients sont des réglages du personnage. Ils ne constituent pas une mesure clinique. Les volumes de collision et les doigts restent simplifiés.

## Contrôles de non-régression

| Critère | Script |
|---|---|
| Axe du coude, rotation de la manche, pronation, vitesse angulaire, genou et épaule à 30, 60 et 120 Hz | verify_joint_axes.gd |
| Écart main-bidon, continuité et retour au porte-bidon de 60 à 110 tr/min | verify_drink.gd et verify_avatar16.gd |
| Couture du maillot, continuité du poignet et maintien de l'appui gauche | verify_contacts.gd |
| Collision volontaire du bidon, vitesse et roulis | verify_jolt.gd |
