# Néopolis · Circuits urbains

Dans **Parcours**, **Carte du monde** affiche la porte de Néopolis en rose, au sud de l’anneau central. **Voir le parcours** revient au profil du trajet choisi. En roulant, la carte mondiale suit le vélo.

Depuis le **Grand anneau**, choisis **5 · Néopolis** au premier carrefour, 130 m après le départ. Une avenue de 600 m rejoint la place centrale. Les départs directs de la rubrique **Néopolis** commencent sur la place et excluent cette approche.

| Départ | Distance | D+ | Repères |
| --- | ---: | ---: | --- |
| 21 · Verrières | 2,97 km | 13 m | Passage sous les halles, deux tunnels |
| 22 · Haubans | 3,07 km | 17 m | Montée sur le pont à deux pylônes, quais |
| 23 · Double huit | 6,04 km | 30 m | Alternance des deux boucles |
| 24 · [Canopée](CANOPEE.md) | 4,49 km | 150 m | Jardins suspendus et belvédère |

Au retour sur la place, le troisième choix ramène vers l’Estuaire. Le guidage vers un col emprunte automatiquement cette liaison. Les ouvrages sont visibles avec les décors activés. Sur les Verrières et les Haubans, les secteurs chronométrés vont de 200 à 1 200 m dans le sens du départ. Sur la Canopée, la montée chronométrée va de 80 à 1 830 m.

## Vérification

Les anciens identifiants de voies et indices de bifurcations restent inchangés. Les tests UrbanTests vérifient les distances, le raccordement, le retour vers chaque col et la séparation des tracés. ResumeUrbanLapWithChosenExit vérifie la reprise en base. Le script tools/routes/urban.gd utilise un profil de test isolé et capture les deux sens de circulation, les vues de carte et la traversée de la ville.
