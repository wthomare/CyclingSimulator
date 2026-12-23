# Les terrasses de Néopolis

## Parcourir le quartier

En mode virtuel, choisis le Grand anneau et la qualité Ultra. Dans les réglages du ciel et de la météo, sélectionne Nuit et Pluie/neige. Au départ, regarde à gauche les jardins derrière la cascade. Le métro rouge traverse le canal au-dessus de la chaussée. Reviens à l’aube pour mieux distinguer les branches et les reliefs des façades.

## Direction artistique

Les feuillages cuivrés et les bureaux éclairés apportent des tons chauds au milieu du verre bleu. Des passerelles, des montants et des ailettes donnent une échelle aux tours. Le décalage des vitrages selon la perspective simule la profondeur des pièces. La pluie renforce les traînées sur la chaussée et les parois du viaduc.

Le canal utilise un seul plan animé. Les traînées colorées à sa surface sont simulées. La chaussée conserve son propre rendu des reflets. Les arbres et les plantes partagent leurs maillages par groupes de proximité. Des voiles animés dessinent la brume au fil de l’eau. Les volumes locaux éclairés et les faisceaux complètent cette couche en Ultra avec Forward+.

## Contrôles de rendu

Avec le projet Godot .NET compilé, les scripts de tools/routes utilisent CYCLING_ART_OUTPUT pour les captures. Utiliser un profil de test isolé. neopolis.gd avec --extended mesure 900 images, contrôle les effets du canal et le passage en Éco. terraces.gd produit six angles à trois heures de la journée. Avec --film, il enregistre les images horodatées d’une sortie virtuelle à 300 W. La capture vidéo ajoute un coût de lecture GPU et d’écriture disque. Mesurer la fluidité séparément.

Sur ce PC équipé d’une RTX 4060 Ti, la traversée de contrôle en Ultra sous Godot 4.7.2 Forward+ à 1920 × 1080 (échelle 1) a donné 60,1 images/s sur 900 images. Le temps médian est de 16,67 ms et le 95e centile de 16,68 ms. Cette mesure concerne le départ de Néopolis et ne prédit pas les performances sur une RTX 3060.
