# CyclingSimulator 1.0.0 · La nuit des cols

## À faire sur le PC du home trainer

1. Ferme CyclingSimulator, lance `CyclingSimulator-1.0.0-win-x64.exe` et garde le dossier actuel. Le programme Windows x64 est non signé. Il conserve le profil, la base de sorties et les accès locaux. Aucune migration SQLite depuis la 0.9.0. Vérifie ton profil et une ancienne sortie.
2. Ouvre le raccourci normal. En haut de la route, choisis **Auto · 60** si un ancien réglage est encore sélectionné. Les réglages graphiques existants sont prioritaires. Le raccourci **CyclingSimulator Ultra** du menu Démarrer lance Forward+ pour le brouillard volumétrique et les reflets supplémentaires.
3. Pour une visite rapide, sélectionne **Les Balcons** dans Parcours. Le premier tunnel commence environ 170 m après le départ de cette boucle. Dans Préparation, choisis les couleurs du maillot et du vélo. Démarre en simulation ou reconnecte ton Tacx et ta ceinture pour ta sortie habituelle.
4. Appuie sur **F11** pour passer en immersion. Choisis **Vue guidon** ou **Vue arrière**. En vue arrière, fais glisser la souris pour tourner, utilise la molette pour zoomer et double-clique pour recentrer. **Échap** revient au cockpit. La caméra ne change jamais de vue toute seule.
5. Sur une montée, observe le profil complet et le repère à 250 m dans le profil du prochain kilomètre. La couleur des bords de route suit la pente ou la cible ERG effective. Le franchissement des kilomètres, des intervalles et des sommets affiche une indication temporaire. Le passage au sommet conserve la descente automatique.
6. Pendant une sortie normale avec ta vidéo sur le deuxième écran, vérifie la lisibilité des données, la fluidité dans le tunnel et la disponibilité de Pause, de l’arrêt du pilotage si activé et de Terminer. Une fois la sortie enregistrée, ouvre Historique. Les contrôles et les autorisations de synchronisation restent ceux de la 0.9.0. Aucun nouveau jeton nécessaire.

Si l’image saccade, sélectionne Performance. Si tu fais un retour, indique simplement le parcours, la vue et le réglage de qualité utilisés.

## Plan de travail et direction artistique

| Étape | Intention | Critère de sortie |
| --- | --- | --- |
| 1 · P1 et P2 | Situer chaque route dans un paysage nocturne avec des plans successifs, du relief et des reflets | Vérifier les quatre cols, le plat, les vallons et les galeries, à l’arrêt et en mouvement |
| 2 · P3 et P4 | Donner du poids aux appuis, rendre visibles le souffle, les virages et la prise de vitesse | Mesurer l’écart cale–pédale en danseuse, vérifier la roue libre, le zoom et la pause |
| 3 · P5 et P6 | Lire les données à distance et conserver la fluidité | Contrôler les deux vues, les transitions, la sécurité des boutons et la stabilité de la qualité automatique |
| 4 · Livraison | Préserver le profil, les sorties et les réglages existants | Compiler, tester sur données isolées, essayer l’installation sur la 0.9 et vérifier les empreintes |

### Trois études visuelles originales

- **Estuaire métropolitain**. Horizon bleu pétrole, tours vitrées, fenêtres ambrées et tabliers suspendus. Les verticales de la ville donnent l’échelle. Le regard suit les lignes de fuite de la voie.
- **Cirque de glace**. La montagne domine le Tourmalet et l’Alpe. Les cascades froides et les crêtes découpées répondent aux roues lumineuses. Le Galibier reçoit une voûte orbitale indigo.
- **Observatoire solaire**. Sur le Ventoux, l’or et le cuivre éclairent la coupole et ses anneaux. Le contraste de température distingue cette ascension de ses voisines.

Les trois directions coexistent dans le même graphe routier. La couleur de pente ou de zone d’entraînement reste indépendante du décor. Les reliefs et les silhouettes sont stylisés. Les tracés, mesures et commandes du home trainer ne dépendent d’aucun effet graphique.

## Choix techniques et critères de validation

| Priorité | Décision pour la 1.0.0 | Contrôle |
| --- | --- | --- |
| P1 | Halos, ombre mobile de proximité, projection des nervures sur la chaussée et brume atmosphérique. Le volume de brume, l’occlusion ambiante et les reflets à l’écran sont réservés au mode Ultra de Forward+. | Rendu des galeries dans les deux vues, changement de qualité en séance |
| P2 | Silhouettes de ville dessinées dans le ciel, viaducs et cascades en 3D instanciés au chargement. Anneaux propres aux sommets et onde lumineuse au franchissement. | Contrôle des palettes et du passage de la montée à la descente sur une sauvegarde virtuelle |
| P3 | Flexion des jambes calculée depuis les pédales, déplacement latéral des genoux, respiration visuelle et balancement des épaules. Vernis carbone, trame textile et motifs de roue animés. | Vérifier les deux cales pendant 97 phases de tour, assis, à mi-hauteur et en danseuse |
| P4 | Élargissement progressif du champ de vision, inclinaison limitée à environ 3,6° pour la caméra, particules en accélération et en descente, traînées liées au déplacement. | Vérifier la réaction en descente et la disparition des traînées et particules en pause |
| P5 | Puissance, cadence et cœur séparés des données de parcours. Actions conservées dans le coin inférieur, profil en dégradé et bandeau de franchissement. | Vérifier les commandes en plein écran et la disparition du bandeau, y compris après un demi-tour au sommet |
| P6 | Le réglage Auto du moteur Mobile vise 60 images/s. Le dessin des textes reste à la résolution de l’interface. Les seuils de la 1.0 sont provisoires. | Tester charge persistante, pics isolés, remontée progressive et rendu 1080p |

Le mode Auto démarre à 100 % de résolution 3D. Sur une fenêtre de trois secondes, si plus de 18 % des images dépassent 19 ms, il descend à 90 % puis à 80 % si la pression persiste. Au niveau le plus économique, il réduit la distance des décors, les ombres et l’anticrénelage. Quinze secondes stables permettent de remonter d’un cran. Un changement de qualité ne modifie ni les données reçues, ni le temps enregistré, ni les consignes du Tacx.

Le mode Performance manuel masque les grands décors pour préserver la fluidité. Les silhouettes de ville restent visibles. Le rendu Ultra demande davantage de ressources. Les performances sur le N100 et l’Arc A380 avec la vidéo restent à confirmer sur le poste cible.
