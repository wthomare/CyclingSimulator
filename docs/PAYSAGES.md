# Le cycliste et les paysages

En immersion, choisir Ultra pour les reflets des structures sur chaussée humide avec Forward+. Les Salines et le Lagon ouvrent la vue sur l’eau et les éoliennes. Les Vallons mêlent terrasses plantées et cascades. Les Géants et le Galibier privilégient le relief enneigé.

## Choix de réalisation

Les 20 itinéraires partagent 28 tronçons. Les sommets alternent des crêtes inclinées, des falaises à corniches et des dômes érodés. La pente et le bruit de surface modulent la neige. Des bosquets de conifères et des torrents interrompent les galeries au bord des vallées.

Le décor procédural réutilise les façades, plantes, cascades et matériaux de Néopolis. Chaque région fait varier palette, silhouettes et densité. Les ouvrages existants restent en place. Les emplacements sont déterministes et tiennent compte de la proximité des autres routes. Les objets voisins sont regroupés par maillage et chargés autour du vélo, y compris au-delà des embranchements. Le mode Éco désactive cette couche supplémentaire.

Le regard change légèrement de point de fixation et les clignements sont irréguliers. La prise du bidon déclenche une déglutition. Une impulsion amortie fait réagir les tissus aux irrégularités du revêtement. Ces déformations visuelles ne pilotent ni les forces du vélo ni le home trainer.

## Critères et contrôles

| Domaine | Contrôle du dépôt | Critère |
| --- | --- | --- |
| Visage et vibrations | tools/routes/secondary.gd à 185 W pendant 16,5 s | Au moins deux clignements, une déglutition pendant la prise du bidon, impulsion détectée, paramètres finis |
| Couverture | tools/routes/survey.gd en développement | Relief et détails présents sur chacun des 28 tronçons à un point échantillonné, décor masqué en Éco |
| Départs | tools/routes/regions.gd | Comparer les 14 vues à cadrage identique avec la version précédente |
| Météo et coût graphique | tools/routes/neopolis.gd et cristal.gd | Contrôler les reflets et mesurer les temps de rendu sur le PC de test |

Les scripts de capture requièrent un profil isolé avec le marqueur isolated-ui-test et l’option --ride-smoke. L’option --film de secondary.gd enregistre des images horodatées pour la vidéo.

## Résultats locaux

Sur RTX 4060 Ti, Godot 4.7.2 .NET et Forward+ en 1920 × 1080, le 95e percentile du temps par image est de 16,675 ms sur 900 images à Néopolis et de 16,683 ms sur 600 images au Galibier. Ces deux extraits atteignent environ 60 images/s. Le test du cycliste a détecté quatre clignements et une déglutition. Les contrôles de présence sont passés pour les 28 tronçons et le contrôle Éco a réussi. Les 187 tests .NET ont réussi.

## À valider en roulant

Sur i5-12400F et 32 Go, vérifier le 1080p avec une vidéo sur le second écran, sur la carte de déploiement (Arc A380 ou RTX 3060). Viser 60 images/s. Alterner pluie et temps sec, traverser les embranchements dans les deux sens et vérifier les transitions du plan d’eau, les virages serrés et la stabilité des appuis pendant la prise du bidon. Les captures ponctuelles ne couvrent pas chaque mètre du tracé.
