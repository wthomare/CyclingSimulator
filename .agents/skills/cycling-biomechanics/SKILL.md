---
name: cycling-biomechanics
description: Diagnostiquer et corriger la biomécanique du cycliste Godot de CyclingSimulator, les raccords du corps, les prises au cintre, le pédalage, les collisions et la manipulation du bidon.
---

# Biomécanique du cycliste

## Reproduire le défaut

Fixer la caméra dans le repère du vélo. Comparer plusieurs phases consécutives du pédalage, puis la danseuse, la descente et la transition entre prises. Distinguer une discontinuité de pose, une déformation du maillage et un mouvement de caméra. Examiner le profil droit et un trois-quarts avant. Utiliser une scène isolée sans capteurs.

## Remonter de la surface au squelette

- Vérifier les coordonnées locales de RoadArms et RoadUpper, les poids, le squelette lié et les transformations de repos. Les repères osseux peuvent rester parfaitement alignés alors que la géométrie se détache.
- Dans GloveMotion, conserver les sommets, normales et tangentes de repos hors zone en mode normalisé. En mode relatif, y conserver des déplacements nuls. Tester chaque cible sur chaque surface et sur la main opposée.
- Dans RiderBiomechanics et RiderLimbs, vérifier la continuité clavicule, humérus, coude, poignet et la direction du pli du coude. Sur une cible hors de portée, revoir le tronc ou le trajet de la main. Mesurer aussi la vitesse entre images.
- Pour chaque accessoire, chercher d’abord les doubles dans le générateur du GLB et la scène dynamique. Contrôler l’approche, la fermeture des doigts, le dégagement du support, la montée, le contact et le retour. Vérifier genou, cadre, cintre et visage pendant le geste complet. Une distance entre axes est une approximation.

## Vérifier

Lire [les responsabilités du modèle](../../../docs/BIOMECANIQUE.md). Compiler, importer puis exécuter avec Godot .NET les scripts de [contrôle de l’avatar](../../../docs/AVATAR_16.md) dans tools/art/rider. Lire les journaux et les codes de sortie. Contrôler aussi les 104 points de couture avec verify_contacts.gd. Le mode --body-test de motion.gd permet de revoir les enchaînements sur 20 secondes. Changer les phases relatives du pédalage et du geste. Utiliser motion.gd avec --drink après le séparateur -- pour 480 images à 60 Hz. Définir CYCLING_ART_OUTPUT et CYCLINGSIMULATOR_DATA_DIR sur un dossier de test neuf contenant isolated-ui-test. Comparer les images avec les mesures, en particulier lors des changements d’appui. Signaler les limites des contrôles.
