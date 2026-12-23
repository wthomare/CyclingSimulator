# Jolt et prise du bidon

En sortie virtuelle, pédale assis sur une portion droite puis appuie sur **B**. Le cycliste ramène ses mains aux cocottes, charge le bras gauche, saisit le bidon à droite, le porte aux lèvres et le replace. La prise attend que les mains soient disponibles. La demande exige une vitesse supérieure à 0,5 m/s, une inclinaison modérée et une position assise.

## Simulation

Le jeu utilise [Jolt Physics](https://github.com/jrouwe/JoltPhysics) via [JoltPhysicsSharp](https://github.com/amerkoleci/JoltPhysicsSharp) 2.30.0. Chaque horloge dispose de son propre monde.

- Le moteur de sortie intègre la force tangentielle à 30 pas par seconde simulée. La pente, le roulement, la puissance, les roues et la traînée alimentent ce calcul. Le tracé, la limite de vitesse en virage et les calculs prévisionnels restent spécifiques au simulateur.
- Le roulis suit la cible du virage et du pédalage sous l'effet d'un couple amorti. Le cycliste et son bidon avancent par pas d'au plus 1/120 s dans le repère du vélo.
- Le bidon de 630 g suit une cible par force limitée. Le tube supérieur, la partie centrale du cintre et le genou droit ont des volumes de collision simplifiés. Le modèle compense le poids dans la prise. Le porte-bidon et le contact avec la bouche guident les extrémités du geste.
- La main suit la pose obtenue. La déformation du gant est spécifique au cylindre de 70 mm. Le coude suit une trajectoire guidée et le squelette reste animé par cinématique inverse. Les doigts et les tissus ne sont pas simulés individuellement.

La commande du home trainer et le format des activités sont inchangés.
