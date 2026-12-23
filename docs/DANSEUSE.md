# Danseuse et Néopolis

## Danseuse

La consigne de roulis suit la phase du pédalier à chaque sous-pas du solveur. Une avance de phase dépendante de la cadence compense une partie du retard mécanique. La composante due aux virages est séparée du balancement cyclique. Le bassin et la colonne compensent une partie du roulis mesuré. Les ressorts de posture amortissent la montée et le retour en selle. Ces réglages visuels ne modifient pas les commandes du home trainer ni le calcul de vitesse.

L’animation de montée demande plus de 3 % et au moins 2,7 W/kg. La cadence doit dépasser 30 tr/min et rester sous 73 tr/min à l’entrée, avec une vitesse minimale de 7 km/h. Un cycliste déjà debout peut monter jusqu’à 77 tr/min avant de se rasseoir. Le sprint utilise la même plage de cadence pour la posture. Le pilote reste assis lors d’un sprint rapide au capteur.

En simulation, un changement de développement visuel progressif amène le pédalage vers 64 tr/min lors d’une montée soutenue ou d’une attaque à partir de 4,15 W/kg. Le retour vers la consigne est étalé sur 1,9 seconde. Les enregistrements conservent les valeurs source. Le modèle de résistance et de vitesse reste indépendant des décisions de posture visuelle.

Le cuissard est remodelé au-dessus de la selle. Deux contrôleurs de déformation, enfants du bassin, suivent le fémur et la contraction du côté correspondant. Les poids préservent la ligne centrale en contact avec la selle.

Le test tools/art/rider/verify_sway.gd évalue un passage en danseuse à 64 tr/min et à 30, 60 et 120 Hz. Les seuils de régression retenus pour ce modèle sont une excursion latérale de la tête inférieure à 11 cm, une vitesse latérale inférieure à 0,53 m/s et une transition complète dans les deux sens. Ce sont des objectifs d’animation. Le script tools/routes/sway.gd filme un sprint virtuel et enregistre trace.csv avec le roulis et les positions de la tête et du bassin dans le repère de la route.

## Entrée de Néopolis

Sélectionner Grand anneau, Nuit et Pluie dans Préparation, puis Ultra pour les reflets. L’entrée du quartier comporte une ligne de métro en courbe, un jardin en terrasse, deux cascades et une tour à couronne lumineuse. Le même arc guide les wagons et le tablier du viaduc. Les matériaux différencient les bureaux, le verre et les éclairages des façades.

Avec un profil de test isolé, tools/routes/neopolis.gd contrôle la tour, le métro, les cascades, les projections des pneus et les reflets. Examiner la lisibilité de la chaussée avant et après le premier viaduc, en vue arrière puis au guidon. Refaire le contrôle de fluidité sur le PC de déploiement.
