> Prototype interne de la 1.6. Les identifiants et empreintes ci-dessous concernent cet essai. Voir le [bilan de publication](VALIDATION_1_6.md).

# Validation 1.6.1 · Biomécanique

Archive Windows x64 de 251 433 389 octets, SHA-256 `2E6305670541B3A580598E4ADFE0A23412AD89DD413FEE7513FB27CA14BF26B0`. La [matrice des exigences et les décisions du modèle](BIOMECANIQUE.md) accompagnent aussi le ZIP.

| Contrôle | Résultat sur le poste de développement |
|---|---|
| Compilation .NET | 0 erreur, 0 avertissement, 75 tests Core et 99 tests Infrastructure réussis. Huit cas couvrent le nouveau module. |
| Squelette et vélo | Les cinq scripts Godot du build ont réussi. Vérification des bras, des cales, de la tête, du tronc et des appuis. Écart maximal aux articulations du tronc inférieur à 0,19 mm dans les séquences à 30, 60 et 120 Hz. |
| Surface animée | 104 sommets de couture correspondants, écart nul sur les images échantillonnées avant application du shader. La demande pendant un transfert a été différée et exécutée. |
| Bidon | 63 images de contact à moins de 1 mm des lèvres. Minimum observé sur les six cadences de 123,97 mm entre le centre du genou et l’axe de l’avant-bras, 120,36 mm entre le genou et l’axe du bidon. |
| Rendu | RIDE16 OK en 1080p sous Vulkan Mobile sur RTX 4060 Ti. Revue des prises et de la danseuse dans une séquence de 1 200 images. Le débit de la vidéo exportée ne mesure pas celui du jeu. |
| Distribution | 720 entrées ZIP contrôlées. Vérification du contenu du jeu et de sa bibliothèque .NET par comparaison avec le dossier autonome. Démarrage, reprise et fin de sortie puis entraînement hors ligne validés après extraction. Intégrité SQLite confirmée dans le profil temporaire. |

Le plantage de finalisation de la [1.6.0](ESSAIS_SILLAGE.md) n’a pas été reproduit dans cet essai. Sa résolution n’est pas démontrée. La validation sur Arc A380 avec second écran et les essais sur Tacx physique restent à réaliser. Le modèle cinématique utilise les dimensions du personnage livré et des estimations de charge pour son animation.
