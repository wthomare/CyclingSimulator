# Néopolis sous la pluie

Dans **Sortie libre**, sélectionner **Grand anneau** puis **Ultra** avec le moteur Forward+ par défaut. Activer l’immersion avec F11. La première rame passe au-dessus de l’Estuaire. Attendre son retour pour comparer le mouvement des fenêtres et leur reflet sur l’asphalte. Poursuivre vers **Lagune** à la bifurcation.

Les gouttes sont simulées dans un volume autour de la caméra. Le pneu arrière projette des gouttelettes selon la vitesse. Les viaducs atténuent la pluie et les tunnels l’arrêtent localement. Ces effets sont visuels et ne changent ni l’adhérence ni les commandes du home trainer.

## Choix de rendu

- Ultra avec Forward+ ajoute une caméra réfléchie sur le plan local de la chaussée. À 1920 × 1080, elle calcule une vue de 640 × 360 filtrée par la rugosité. Elle ne dessine que le quartier et ses transports. Le cycliste et les portiques historiques en sont exclus. Le reflet reste approximatif sur les changements de pente.
- Les autres profils conservent les reflets stylisés. Le niveau Élevé conserve 1 600 gouttes au lieu de 3 600. Performance retire le quartier et les précipitations. Le mode Auto adapte son niveau à la charge.
- Quatre rames et douze navettes aériennes utilisent les mêmes modules instanciés. Les vitrines et les façades ont des détails supplémentaires et les tours simulent la profondeur des bureaux par décalage de texture.
- Pour recréer la carte d’éclairage des galeries marchandes, exécuter `python tools/art/neopolis/bake_arcade.py` dans l’environnement de création 2.0 avec NumPy. Le calcul additionne les contributions de 22 sources et des fenêtres, avec une atténuation aux joints. Le PNG linéaire de 1 024 × 256 est livré avec le jeu. Seules ces façades bénéficient de ce précalcul.

## Matrice de contrôle

| Essai | Critère |
|---|---|
| tools/routes/neopolis.gd | Quatre lignes, déplacement de la rame et des navettes, reflets en Ultra Forward+, pluie, projections en roulant et arrêt des effets en Performance |
| tools/routes/film_city.gd | Trajet virtuel de 1 km, pluie coupée à l’intérieur de la galerie, huit séquences en caméra arrière et au guidon |
| tools/test-portable.ps1 | Démarrage, reprise après interruption, séance virtuelle |
| Test cible | Mesurer le P95 après chauffe sur RTX 3060 12 Go en 1080p avec vidéo sur le deuxième écran |

Les deux scénarios de rendu utilisent le profil temporaire isolé décrit dans NEOPOLIS.md. Les captures JPEG sont destinées au contrôle visuel. Ne pas enregistrer de vidéo pendant la mesure de performance.
