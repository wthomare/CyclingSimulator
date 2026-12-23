> Prototype interne de la 1.6. Les identifiants et empreintes ci-dessous concernent cet essai. Voir le [bilan de publication](VALIDATION_1_6.md).

# Validation 1.7.0 · Jolt et prise du bidon

Archive Windows x64 de 253 200 852 octets, SHA-256 `3A116C7B818B2BC7B6A201E0CF27C51FA4049A9C82D8EC17717D62E4C1E0BFFF`.

## Décisions du 22 décembre 2026

Le changement de moteur physique justifie le numéro 1.7.0. Le jeu reste sous Godot 4.7.2 .NET. JoltPhysicsSharp est limité au projet Game afin de conserver le calcul de forces et les tests métier indépendants de Godot. Le moteur de sortie et le cycliste possèdent chacun un monde natif pour dissocier leurs horloges. Les prévisions hors jeu conservent l'intégrateur analytique. Le [guide](JOLT.md) décrit les limites et les paramètres choisis pour le modèle.

## Matrice de contrôle

| Besoin | Contrôle | Résultat |
|---|---|---|
| Intégrer accélération et freinage | verify_jolt.gd, 160 N sur 80 kg pendant 1 s puis −90 N sur 90 kg pendant 0,1 s | 1,900001 m/s pour 1,9 attendu |
| Roulis et obstacle | Consigne de 0,2 rad et cible du bidon au-dessus du cadre | 0,199989 rad et centre bloqué à 0,716 m |
| Garder la prise | verify_drink.gd, 60, 75, 85, 90, 100 et 110 tr/min à 60 images/s | Écart angulaire relatif ≤ 0,04°, angle entre les axes avant-bras et poignet-paume ≤ 40,52°, pas du coude < 18,7 mm |
| Éviter le genou | Distance du centre du genou aux axes des segments | Avant-bras > 107 mm, bidon > 120 mm. Ces distances incluent les rayons des volumes. |
| Boire et reprendre le guidon | verify_avatar16.gd, verify_contacts.gd, verify_rider.gd et verify-bike.gd | 63 images à moins de 1 mm des lèvres. Appui gauche stable, demande différée exécutée et retour du bidon validé. |
| Préserver le jeu | tools/build.ps1 -Portable et tools/test-portable.ps1 | 75 tests Core et 99 Infrastructure réussis. Sortie interrompue, reprise, fin et entraînement réussis sur archive extraite avec profil séparé. |
| Vérifier le rendu | tools/routes/ride16.gd et motion.gd --body-test | RIDE16 OK sous Vulkan sur RTX 4060 Ti. Vidéo hors temps réel de 1 200 images en 1080p, trois angles. |

## À vérifier sur la cible

Sur i5-12400F, 32 Go DDR5 et Arc A380, lancer une vidéo sur le second écran, rouler en 1080p et contrôler les temps d'image pendant plusieurs prises à droite, notamment avant une courbe et en reprise de pédalage. Essayer aussi le geste avec le portrait personnalisé. Les volumes sont simplifiés et la position des lèvres utilise le repère du visage du modèle. La vidéo encodée à 60 images/s ne mesure pas les performances sur cette machine. Le Tacx et la ceinture BLE restent à valider sur matériel réel.
