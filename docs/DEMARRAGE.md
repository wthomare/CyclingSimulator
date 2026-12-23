# Cycliste HD et démarrage

## Mise en mouvement

En simulation, la cadence demandée est plafonnée par le déplacement des roues avec un développement de départ de 2,40 m par tour de manivelle. À 7,2 km/h cela donne 50 tr/min. Une consigne de 85 tr/min devient accessible à 12,24 km/h. Cette approximation visuelle d’un petit braquet laisse ensuite la cadence suivre la consigne. Elle ne modélise ni le dérailleur ni les rapports de transmission.

Le pédalier suit la vitesse dérivée de la distance interpolée entre deux mesures. La montée en régime est filtrée et limitée, l’angle est intégré en continu. La pause immobilise le pédalier. Le tableau de bord virtuel affiche la cadence animée. Les données enregistrées gardent la cadence fournie par le simulateur. En Bluetooth, la cadence mesurée pilote l’animation indépendamment de la vitesse virtuelle. La physique longitudinale et les commandes du home trainer restent inchangées.

## Modèle HD

Le corps et le visage bénéficient d’une subdivision supplémentaire. Les reliefs des épaules, des bras, du dos, des genoux et des mollets sont sculptés avant le calcul des poids du squelette. Les gants, les sourcils, les iris et la visière gagnent en définition. Le fichier peloton.glb comporte 331 604 triangles et 27 surfaces. Voir tools/art/rider/README.md pour la génération.

## Épaules

Le bras entraîne une rotation supplémentaire de l’omoplate par rapport au thorax. Le coefficient de 22 % et la limite de 0,18 radian sont des réglages d’animation provisoires. La torsion de l’avant-bras est exclue de ce calcul. Le deltoïde de chaque côté possède un contrôleur de déformation, enfant de l’omoplate. Il partage le centre de rotation de la tête humérale. Les poids du maillage sont définis par la distance à ce centre et à l’axe du bras.

Le test verify_contacts.gd compare les deux centres articulaires sur 900 images, y compris la prise du bidon et le passage en danseuse. Seuils de contrôle de 0,1 mm pour les pivots et 1 mm pour les raccords du vêtement. Examiner également les vues scapula, deltoid et clavicle de lookbook.gd pour vérifier le contour du trapèze et la transition sous l’aisselle.

## Bras

Le relief du coude, la séparation entre les groupes musculaires et le profil des tendons sont sculptés sur la surface continue du bras. Les variations de volume utilisent la tension calculée par BodyDynamics. Les articulations et les appuis du travail sur les épaules sont conservés.

Examiner les vues elbow, triceps et radius du script lookbook.gd. Contrôler le profil sous la manche et le rétrécissement vers le gant. Utiliser --shoulder pour observer le bras en flexion pendant la prise du bidon. Le contrôle automatique verify_contacts.gd mesure aussi l’étirement du maillage des deux coudes avant application du shader.

## Vérification

Lancer les tests Core puis tools/routes/launch.gd dans un profil de test isolé. Le script filme un départ virtuel à 300 W et relève les angles réels de la roue et du pédalier dans motion.csv. Dérouler les angles et comparer les variations par demi-seconde. Vérifier l’immobilité avant le départ, la progression sans saut et le retour à la cadence de consigne. Sur le départ de référence, la cadence atteint environ 28 tr/min à 4,4 km/h, 53 à 7,9 km/h et 85 à 13,1 km/h. Le temps de montée dépend du parcours et de la puissance.

Contrôler aussi les raccords du modèle en mouvement avec verify_contacts.gd. La validation sur home trainer Bluetooth physique et sur RTX 3060 reste à faire.
