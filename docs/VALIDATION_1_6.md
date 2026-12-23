# Validation de CyclingSimulator 1.6.0

| Exigence | Contrôle | Critère |
| --- | --- | --- |
| Logique de sortie et stockage | tools/build.ps1 -Portable | Compilation et tests Core et Infrastructure réussis |
| Squelette, bidon, mains et vélo | Scripts Godot exécutés pendant la construction | Tous les contrôles d’appui et d’articulation réussissent |
| Rendu des régions | tools/routes/survey.gd | Trois profils de relief sur les 28 vues, conifères sur les cols contrôlés, décors supplémentaires désactivés en Éco |
| Continuité des sorties | tools/test-portable.ps1 | Démarrage, reprise et fin de séance sur un profil temporaire |
| Fluidité | tools/routes/cristal.gd --benchmark | Environ 60 images/s sur la séquence de référence |

Le contrôle visuel des 28 positions et le test Éco sont passés. La séquence de 600 images sur le Galibier atteint 60 images/s en 1080p sur RTX 4060 Ti, avec un 95e centile de 16,68 ms. Voir [les paysages](PAYSAGES.md) pour le protocole et les limites.

Les fichiers ESSAIS du dépôt conservent les observations faites sur les prototypes intermédiaires. Leurs empreintes ne correspondent pas au ZIP de publication.

## Essais complémentaires sur le poste du vélo

Vérifier le rendu avec une vidéo sur le second écran, les traversées des cols dans les deux sens et les changements météo. Tester le home trainer et la ceinture sur le matériel cible. Contrôler la conservation des données après une mise à niveau depuis la 1.5 et surveiller la fermeture du jeu. L’installateur Inno Setup requiert une validation distincte.
