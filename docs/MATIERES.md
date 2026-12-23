# Peau, textile et façades

## Vérifier le résultat

En mode virtuel, choisir le Grand anneau. Observer les bras en vue guidon, les jambes de profil et le maillot de dos. Alterner jour sec et nuit pluvieuse. Les mouvements doivent garder les détails fixés à la peau. Les petites irrégularités s’atténuent à distance. Le visage reste modifiable dans l’éditeur.

À Néopolis, regarder les lignes horizontales des tours et les sous-faces des belvédères. Les étages techniques et les grandes bandes vitrées doivent rester lisibles quand les fenêtres deviennent trop petites.

## Choix de réalisation

La texture de données dermis.png est créée hors ligne par tools/art/rider/bake_dermis.gd avec une graine fixe. Ses trois canaux représentent les variations pigmentaires, les nuances de rouge et le relief. Une tuile de 1024 × 1024 couvre 128 mm. Les niveaux de détail sont générés à l’import. La projection utilise les coordonnées du corps au repos et le repère du crâne. Le portrait d’origine est conservé. Les reflets évoluent avec l’effort et la pluie. La diffusion sous la peau est activée sous Forward+. Les coutures, les mailles et les bords du dossard sont calculés dans le matériau du vêtement.

Les vitrages associent les petites fenêtres à des groupes d’étages, des montants et des stores. Leurs reflets sont simulés dans le matériau. Le canal conserve sa propre caméra miroir. Les modèles du cycliste, la physique de pédalage et les commandes du home trainer sont inchangés.

## Contrôles

Le script tools/routes/finish.gd vérifie la texture, ses niveaux de détail et son affectation au visage, aux bras et aux jambes. Il génère onze cadrages dans deux ambiances. Avec --film, il enregistre cinq plans en sortie virtuelle à 265 W. Utiliser les variables de capture et le profil isolé décrits dans le [guide des terrasses](TERRASSES.md).

La traversée de contrôle de 900 images sous Godot 4.7.2 Forward+ sur RTX 4060 Ti, en Ultra à 1920 × 1080, a donné 60,1 images/s en moyenne. La médiane est de 15,72 ms et le 95e centile de 29,96 ms. Les temps d’image restent irréguliers. Répéter le contrôle sur le PC de déploiement avec une vidéo sur le second écran.
