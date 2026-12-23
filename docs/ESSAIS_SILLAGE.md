> Prototype interne de la 1.6. Les identifiants et empreintes ci-dessous concernent cet essai. Voir le [bilan de publication](VALIDATION_1_6.md).

# Validation 1.6.0 · 22 décembre 2026

Archive Windows x64 de 251 415 193 octets. SHA-256 `6493B0379443CE29EB6F029416FA1712057DED8A492287E40E775EE411A82318`.

| Exigence ou décision | Résultat et critère vérifié |
|---|---|
| Compilation et régression | SDK .NET 10.0.404, aucune erreur ni avertissement. 67 tests Core et 99 tests Infrastructure réussis. |
| Distance progressive et ombres | Test Godot en 1080p sur RTX 4060 Ti, Vulkan Mobile. Trois plans lointains vérifiés à 1 700, 2 550 et 3 400 m. Projecteur dynamique coupé en Performance, actif en Élevé et Ultra. |
| Route et textures | Deux cartes à mipmaps et quatre shaders contrôlés sur Mobile, Forward+ et Compatibility. Vérifications détaillées dans [Décors](DECORS_16.md). |
| Modèle physique | [Coefficients de simulation](PHYSIQUE_16.md), tests de virage, altitude, posture, adhérence, montage, sillage et demi-tour. Le choix du meneur facultatif répond au besoin d’aspiration en solo. Les secteurs assistés sont exclus du classement. |
| Cycliste | Les quatre contrôles Godot de l’avatar et du vélo passent. Les douze formes de gant incluent huit déformations supplémentaires. Vérification des doigts, de la prise, des lèvres, des cales, de la posture, du regard, du visage et de la fatigue. Voir [Avatar](AVATAR_16.md). |
| Expérience en sortie | RIDE16 OK. [Préparation](apercus/preparation-1.6.0.jpg), [immersion](apercus/immersion-1.6.0.jpg), [visage](apercus/visage-1.6.0.jpg). L’ouverture et la fermeture du portrait, le mouvement du bidon et le déverrouillage du matériel en fin de séance sont contrôlés. |
| Distribution | Archive portable exportée par tools/build.ps1 -Portable. CRC valides sur 719 entrées. tools/test-portable.ps1 a décompressé le jeu dans un nouveau dossier, validé le démarrage, la reprise et la fin de sortie puis un entraînement hors ligne. Contrôle SQLite réussi dans le profil temporaire. |
| Cible | À vérifier sur i5-12400F, DDR5 32 Go et Arc A380, en 1080p avec une vidéo sur le deuxième écran. Mesurer les temps d’image et la mémoire sur sortie longue. Vérifier séparément les commandes réelles du Tacx et la ceinture. |

Le contrôle des doigts vérifie désormais les sommets des deux surfaces du maillage RoadArms. Pour le bidon, six essais à 60, 75, 85, 90, 100 et 110 tr/min donnent un minimum de 116 mm entre le centre du genou droit et l’axe de l’avant-bras. Les contrôles de proximité utilisent les segments articulaires et ne garantissent pas l’absence de toute intersection. Une capture de profil de 480 images a été vérifiée sur le geste complet.

Un premier arrêt automatique sans fenêtre avec --quit-after a provoqué une exception 0xc0000005 dans la finalisation d’un objet Godot par .NET. La sortie a été récupérée et terminée dans ce même profil. Le test complet depuis une autre extraction puis quatre répétitions du démarrage et de la fermeture se sont terminés normalement. Les deux bases contrôlées sont intègres. Le défaut de fermeture reste à surveiller.

La distribution testée est le ZIP autonome. L’installateur Inno Setup 1.6 et la mise à niveau par cet installateur restent non testés. Aucun envoi vers les services sportifs n’a été réalisé.
