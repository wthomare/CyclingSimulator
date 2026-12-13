# CyclingSimulator 1.5.0 · Nuque et cheveux

## Sur le PC du vélo

Ouvre le dossier **CyclingSimulator-1.5.0-NUQUE**. Le film **01-Nuque-60fps.mp4** montre la flexion du cou de trois quarts arrière pendant quatre secondes, puis le profil. Compare **02-Avant.jpg** et **03-Apres.jpg** au même angle. Le visage reste celui du modèle de base.

Ferme le jeu puis lance **CyclingSimulator-1.5.0-win-x64.exe** dans ton répertoire habituel. Le numéro 1.5.0 reste inchangé. Le dossier **CORPS** contient l’installateur précédent.

Pour vérifier le résultat, démarre une sortie virtuelle en vue arrière. Fais pivoter la caméra avec le bouton gauche, zoome avec la molette et observe la jonction sous le casque lorsque le cycliste baisse la tête. Un double-clic recentre la caméra. Vérifie que le dégradé reste continu, y compris en prise basse. Le Tacx peut rester déconnecté.

## Décisions et contrôles du 13 décembre 2026

Le profil de la nuque suit une courbe continue jusqu’à la base du crâne. Le générateur ajoute le relief des cheveux après avoir ajusté la peau au squelette. L’épaisseur diminue vers la racine du cou et sous la fixation du casque. Un masque transparent dessine les pointes des mèches. Le modèle passe de 133 230 à 133 512 triangles en conservant 27 surfaces. Les mains et le solveur de posture sont inchangés.

| Contrôle | Résultat |
| --- | --- |
| Relief au centre de la nuque dans le modèle importé | 0,68 mm au bord et 6,50 mm au maximum |
| Profil médian, pente absolue inférieure à 0,85 | 0,43 au maximum |
| Rendu 1080p sur RTX 4060 Ti | Gros plans et essais de sortie réussis en Mobile, Compatibilité et Forward+ |
| Régression | 159 tests .NET, contrôles Godot des prises, des pédales et des articulations réussis |
| Installation sur la révision CORPS en profil isolé | Activité interrompue récupérée et terminée. Réinstallation et désinstallation réussies, 146 journaux témoins conservés par empreinte |
| Vidéo sans capteur | 480 images à 60 images/s, décodage intégral avec FFmpeg |

Le relief mesuré concerne le modèle en pose de référence. Les vues rapprochées et le film servent au contrôle en mouvement. La qualité perçue sur l’Arc A380 reste à vérifier.

Empreinte SHA-256 de l’installateur `B9D34BF0D89C9E14137D24FA90B07848ECEE541AD2DE3E84B00AB69FD134C173`.
