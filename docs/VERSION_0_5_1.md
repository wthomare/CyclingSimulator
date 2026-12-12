# CyclingSimulator 0.5.1 · Cycliste de nuit

## Un seul essai sur le PC du vélo

1. Ferme l’application et lance **CyclingSimulator-0.5.1-win-x64.exe** dans le dossier habituel, par-dessus la 0.5.0. Garde ton historique et tes réglages.
2. Choisis le home trainer simulé et démarre une sortie. En **Vue arrière**, maintiens le bouton gauche sur la route et glisse horizontalement pour passer de dos à trois quarts. La molette rapproche la caméra. Un double-clic la recentre.
3. Regarde un tour complet de pédalier. Le bassin doit rester sur la selle, les mains sur les cocottes et les pieds sur les pédales. Les épaules accompagnent le pédalage puis s’immobilisent en pause.
4. Passe en **Vue guidon** pour vérifier les bras et les gants. En revenant à la vue arrière, le cycliste entier doit réapparaître. Tu peux conserver ta vidéo sur le second écran. Aucun pilotage du Tacx à activer pour cet essai.

## Modèle et tenue

![Cycliste en trois quarts arrière](apercus/cycliste-0.5.1.jpg)

[Vue de trois quarts avant](apercus/pedalage-0.5.1.jpg) · [Dos en 0.5.0](apercus/dos-0.5.0.jpg) · [Dos en 0.5.1](apercus/dos-0.5.1.jpg)

### Décisions du 12 décembre 2026

Le corps part du maillage anatomique MakeHuman hm08 adapté à la position assise. Le générateur calcule les volumes et les normales sur une surface commune avant de séparer les éléments que la vue guidon doit masquer. Le col, les cheveux courts, les doigts, les plis à la taille et les poches ont du relief. Le shader habille cette surface dans ses coordonnées de repos pour que les motifs suivent les épaules et les jambes. Les filets cyan restent visibles la nuit.

Une articulation supplémentaire incline le haut du corps d’environ 1,26° de chaque côté pendant un tour. Ce choix artistique reste ajustable. Les poignets et le bassin restent fixes. La phase du pédalier anime le modèle, sans changement du contrôle Bluetooth, des parcours, du stockage ou de Tredict. Les outils de génération restent réservés au développement.

### Exigences et vérifications

| Exigence | Contrôle | Résultat sur le poste de développement |
|---|---|---|
| Continuité des vêtements et du pédalage | Six cadrages dans Godot et plusieurs angles du pédalier | Contrôle visuel en séance simulée, comparaison du dos au même cadrage |
| Appuis et cycle | 97 phases avec seuil de 2 mm, vérification des poids du squelette, des poignets et des épaules | 1,699 mm au maximum sur 194 contacts, contrôles réussis |
| Fluidité en immersion | Les Salines, 1 920 × 1 080, Vulkan Mobile, Élevé, RTX 4060 Ti | 1 081 images en 18 s, 95e centile de 16,69 ms entre images |
| Compatibilité | Chargement, immersion, cartes, pause et reprise en simulation | Vulkan Mobile, Forward+ et OpenGL Compatibility |
| Cible N100 et Arc A380 avec vidéo | Essai ci-dessus | À confirmer sur le PC du vélo |

Le modèle garde un rendu stylisé sous les éclairages de la route. Les vêtements suivent le squelette avec des plis précalculés. La version couvre le pédalage assis. Aucun essai avec un home trainer physique pour cette mise à jour.
