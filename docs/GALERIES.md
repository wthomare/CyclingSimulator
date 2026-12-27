# Néopolis · Galeries et quais

## Parcours

Choisir **Néopolis · Verrières**. Les deux façades des Halles portent une horloge décorative. Entre les mètres 360 et 512, les vitrines sont en retrait derrière une galerie plantée. La lumière des lanternes varie doucement. Le premier marché extérieur commence au kilomètre 1.

Sur **Néopolis · Haubans**, les façades des ateliers alternent avec des vues dégagées sur le paysage. Des roues dentées, des caisses et des contreventements visibles depuis la route distinguent les quais des commerces des Verrières. Les ateliers commencent après le deuxième tunnel.

## Rendu et contrôle

Le décor réutilise les lots de géométrie de NightStructures. Les petits objets disparaissent à distance selon leur taille. Les limites sont de 225 m pour les commerces, 162 m pour les lanternes et 118 m pour les plantations. Les anciennes routes et le profil d’effort restent inchangés.

Le script `tools/routes/arcades.gd` requiert un profil de test isolé. Il photographie dix vues, vérifie les lots, la désactivation en Éco et l’espace libre sur les sections échantillonnées. Sur le PC cible, vérifier également la fluidité en longeant les vitrines et la lisibilité des panneaux depuis le guidon dans les deux sens.
