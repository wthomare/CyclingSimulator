# Biomécanique du cycliste

## Essai à vélo

Choisir le home trainer simulé, régler 220 W et partir sur les Salines. En vue extérieure, tourner la caméra côté droit et appuyer sur **B**. Le cycliste conserve la main gauche au cintre. La main droite dégage le bidon, l’amène aux lèvres puis l’incline autour de l’embout. Le cycliste le repose avant de reprendre le cintre.

En montée, une demande faite pendant un changement de prise attend le retour des deux mains aux cocottes. Le passage en danseuse attend lui aussi le retour des deux mains. Une demande en attente est annulée en cas d’arrêt, de forte inclinaison ou de passage en danseuse. Une prise déjà commencée va jusqu’au rangement du bidon. Le geste automatique reste disponible après huit minutes dans les conditions prévues. Aucun changement de commande du Tacx, de puissance enregistrée ni de format de stockage.

## Architecture et décisions

La version 1.6 sépare les calculs du mouvement et leur application au squelette. Les longueurs et pivots correspondent au modèle livré, en mètres, dans le repère du vélo. Le cadre et le corps partagent la phase de pédalage.

| Élément | Rôle |
|---|---|
| Core/Biomechanics/LimbSolver | Calcule les articulations intermédiaires à longueur constante. La clavicule pivote au sternum quand la cible approche de la limite du bras. Si une cible est hors de portée, la chaîne s’arrête à sa longueur maximale. |
| Core/Biomechanics/PedalLoad | Estime le couple moyen par la puissance et la vitesse angulaire. Le démarrage et la roue libre sont amortis. La charge rapportée à la masse et à la manivelle de 172,5 mm module les contractions et les déplacements du bassin. |
| Core/Biomechanics/RiderSupport | Coordonne les changements de prise, le transfert d’appui et les phases du geste de boisson. |
| Game/rider/biomechanics/RiderBiomechanics | Conserve l’état du cycliste entre deux images. Intègre le mouvement par pas de 1/120 s au maximum et borne les rattrapages après blocage à 100 ms. |
| RiderKinematics, RiderLimbs et DrinkMotion | Calculent le tronc, les jambes, le bidon puis les bras. La position du genou infléchit la direction de flexion du coude. Le modèle garde le plan de flexion précédent pour limiter les retournements. |
| PelotonRider et RiderBottle | Appliquent les poses au squelette, aux formes des gants, aux matériaux et au bidon. |

Le modèle est cinématique. Le partage de charge entre membres, l’effort musculaire et la fatigue sont des estimations pour l’animation. La masse du profil influence la charge, les longueurs des segments restent celles du personnage. Le contrôle de proximité du genou traite des segments et des points. Des intersections locales entre les surfaces du gant, de la peau, du cadre et du bidon restent possibles.

## Matrice de contrôle

| Exigence | Test et seuil |
|---|---|
| Longueurs, contacts, transitions, couple | BiomechanicsTests, dont les cas de cible hors de portée, de flexion singulière et de demande de bidon pendant un transfert à 30, 60 et 120 Hz. |
| Appuis sur les pédales et le cintre | verify_rider.gd contrôle les cales à 2 mm, les prises à 1 mm et les articulations du tronc à 1 mm. |
| Mains, lèvres, portrait | verify_avatar16.gd contrôle la localisation des déformations, la prise du bidon et le contact de l’embout. |
| Proximité du genou | verify_drink.gd balaie six cadences de 60 à 110 tr/min. Distances minimales du centre du genou aux axes de l’avant-bras et du bidon respectivement de 100 et 85 mm. |
| Couture manche et torse | verify_contacts.gd rejoue 900 images avec transfert, demande de bidon, montée et descente. Toutes les trois images, il recalcule les positions de 104 sommets partagés à partir des cibles de déformation, des poids et des poses. Écart maximal admis de 1 mm avant ombrage. |
| Revue visuelle | Le mode --body-test du script tools/art/rider/motion.gd exporte 1 200 images de profil et de trois quarts à 60 Hz. Les entrées de pente et de cadence sont simulées. |

Pour produire la version Windows autonome, lancer `tools/build.ps1 -Portable`. Les contrôles Godot de la biomécanique font partie du build de distribution. Exécuter ensuite `tools/test-portable.ps1` pour vérifier la reprise et la séance hors ligne depuis le ZIP. La fluidité en 1080p avec une vidéo sur le second écran doit être confirmée sur le PC i5-12400F et Arc A380.
