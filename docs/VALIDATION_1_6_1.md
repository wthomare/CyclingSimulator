# Validation locale de la 1.6.1

La version regroupant les quatre départs de Néopolis compte 204 tests .NET, dont 94 pour le moteur et 110 pour l’infrastructure. Les contrôles graphiques sur RTX 4060 Ti ont porté sur la sélection du parcours, le déclenchement du chrono en sortie virtuelle, les ouvrages de la Canopée et les huit stations de tramway et d’ascenseur. Les scripts sont décrits dans les guides [Canopée](CANOPEE.md) et [Vie urbaine](VIE_URBAINE.md).

## Mesures intermédiaires du 24 décembre 2026

Les résultats ci-dessous précèdent l’ajout des circuits urbains. Ils documentent la passe de stabilité sur le réseau de 28 tronçons.

Le [guide et les commandes de reproduction](VERSION_1_6_1.md) accompagnent la version portable. La référence des comparaisons est la copie locale 1.6 après la première passe d’audit.

### Mesures

| Essai | Référence | 1.6.1 |
| --- | ---: | ---: |
| 28 changements de tronçon, mise à jour CPU médiane des instances | 1,74 ms | 1,58 ms |
| Même série, 95e centile | 8,11 ms | 2,69 ms |
| Même série, maximum | 10,87 ms | 5,48 ms |
| 4 h virtuelles, allocations cumulées sur le fil de test | 157 091 752 octets | 113 287 200 octets |
| Même sortie, 95e centile du tick avec écriture | 0,576 ms | 0,515 ms |
| Même sortie, maximum | 7,039 ms | 7,084 ms |
| 30 sorties de 3 600 mesures, médiane de sept lectures | 93,37 ms sans cache sur la 1.6.1 | 0,62 ms avec cache chaud |

Les essais de paysage chronomètrent le traitement CPU de Landscapes.Follow sur 28 positions distinctes avec le même nombre de rochers et de détails métalliques relevés. Ils ne mesurent pas la durée complète de l’image. La portée du cache de performance est limitée à la session et au profil. Les mesures d’allocations ne donnent pas la RAM résidente.

### Contrôles fonctionnels

- **195 tests .NET** réussis, dont 88 Core et 107 Infrastructure. La séquence couvre notamment les réponses Bluetooth retardées et non confirmées, l’ordre des commandes, les valeurs SQL nulles, les changements de profil, les reprises et les transferts interrompus.
- **4 h accélérées** avec vrai stockage SQLite, 14 400 mesures, 143 031,70 m identiques avant et après, trois réouvertures puis contrôle du bilan. Le scénario utilise le simulateur analytique sans affichage. Un autre scénario a récupéré 3 600 mesures après 20 arrêts brutaux.
- **5 000 scénarios FTMS en mémoire**, 1 393 635 cycles, 885 965 écritures de consigne et 5 000 tentatives d’arrêt.
- **Graphismes sur RTX 4060 Ti**, Ultra Forward+ en 1920 × 1080. Les contrôles de Néopolis sur 900 images donnent 60,13 images/s et 16,68 ms au 95e centile. Le panneau F3 ne recouvre plus les choix de direction.
- **120 secondes en temps réel**, puissance virtuelle alternée, diagnostic actif, construction Windows en parallèle. Moyennes par tranche de 30 secondes entre 59,97 et 60,02 images/s. Le 95e centile passe de 16,69 à 29,90 ms sur la dernière tranche. Les images longues restent à investiguer. Pic du cycle de séance à 210 ms pour 200 ms attendues et de l’écriture SQLite à 8,78 ms. La période de lancement avant chronométrage explique les 122 mesures enregistrées. Intégrité SQLite et références vérifiées, sortie terminée, 1 056,50 m, un résultat de secteur.
- **Distribution portable** contrôlée par extraction sur profil temporaire. Démarrage, reprise après interruption et fin d’entraînement réussis. L’import à froid de Godot 4.7.2 a rencontré deux accès mémoire invalides pendant la sauvegarde des polices. Une nouvelle exécution a fini l’import, puis la construction complète a réussi. Le défaut d’import intermittent reste ouvert.

Restent à vérifier sur la cible la liaison physique, la séance de quatre heures en temps réel avec second écran et la mise à niveau par installateur. Aucun envoi vers les services sportifs pendant les tests.
