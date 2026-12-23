# Physique de la version 1.6

Dans **Vélo et aspiration**, choisir son équipement avant de lancer une sortie. Pour essayer l’aspiration, cocher **Meneur lumineux** et choisir une allure proche de sa vitesse habituelle. Le meneur démarre trois mètres devant. Sur Les Salines, viser deux à quatre mètres d’écart, puis le doubler et observer la disparition de l’aide. Le HUD indique la réduction de traînée, qui ne se traduit pas directement par le même pourcentage de watts économisés.

## Réglages du modèle

Les valeurs ci-dessous sont des hypothèses de simulation. Le kit est verrouillé au démarrage et conservé dans le point de reprise. Les anciennes sorties retrouvent le montage Route sans meneur.

| Kit | Masse ajoutée au cycliste | Multiplicateur du CdA | Inertie de rotation équivalente | Crr asphalte / rugueux / pavés / gravier |
|---|---:|---:|---:|---|
| Route | 8,5 kg | 1 | 1,2 kg | 0,0035 / 0,0058 / 0,012 / 0,016 |
| Montagne | 7,7 kg | 1,012 | 1 kg | idem |
| Aéro | 9,4 kg | 0,949 | 1,35 kg | idem |
| Gravel | 10,5 kg | 1,06 | 1,6 kg | 0,0044 / 0,0048 / 0,008 / 0,009 |

- Les revêtements sont attachés à des positions fixes du monde, dans les deux sens. Essayer Les Vallons entre 850 et 1 050 m pour les pavés et entre 1 500 et 2 200 m pour le gravier. Ces revêtements sont fictifs, y compris les portions rugueuses des cols.
- Le rayon local détermine la vitesse de passage. La limite d’accélération latérale de 3,5 m/s² et le freinage anticipé de 3 m/s² diminuent sur sol irrégulier. Les pneus larges conservent plus d’adhérence. Les profils de freinage sont précalculés dans les deux sens. Les branches et les demi-tours au sommet imposent aussi un ralentissement.
- La densité de l’air vaut 1,225 × (1 − 0,0000225577 × altitude en mètres)^4,25588. L’altitude inclut la référence géographique de chaque route, sans modifier le cumul de dénivelé. Aucune pénalité physiologique n’est appliquée.
- La posture aéro diminue le CdA jusqu’à 14 % selon la pente et la vitesse. La danseuse l’augmente de 18 % à partir de 5 % et 2,7 W/kg, entre 35 et 85 tr/min exclu pour la borne haute. Les estimations d’itinéraire utilisent le kit sélectionné, une cadence indicative de 80 tr/min et une sortie sans aspiration.
- Le meneur vise 5 à 60 km/h, suit la bifurcation choisie, ralentit en virage et attend le cycliste s’il le distance. Il se replace au demi-tour. La réduction de traînée culmine à 32 % pour 2,5 m entre centres et une vitesse du meneur d’au moins 6 m/s. Elle décroît jusqu’à zéro à 12 m ou pendant le dépassement. Aucun moteur ne pousse le vélo du joueur. Les chronos de secteur sont désactivés pendant les sorties avec meneur.
- Les effets modifient la vitesse virtuelle. La puissance mesurée, la cible ERG et la formule de commande de pente restent indépendantes du rendu et des coefficients aérodynamiques.

## Validation

Les tests de RidePhysicsTests couvrent le sillage, le dépassement, l’arrêt, le passage de fourche et de sommet, les deux sens de circulation, les pneus, l’altitude et la posture. Le test PacedRideKeepsKitOnRecoveryWithoutOverwritingSoloTimes couvre l’enregistrement SQLite en sortie virtuelle, la reprise, le verrouillage du kit, le demi-tour et l’exclusion des records. La vérification visuelle et le comportement avec le Tacx restent à confirmer sur le poste du vélo.
