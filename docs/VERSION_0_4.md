# CyclingSimulator 0.4.0 • Parcours et ascensions

## Un seul essai sur le PC du vélo

1. Fermer CyclingSimulator et les autres applications qui pilotent le Tacx. Depuis la clé, lancer **CyclingSimulator-0.4.0-win-x64.exe** directement sur la version installée. Une sortie interrompue en 0.3.x se termine sur son anneau d’origine.
2. Ouvrir **Parcours**, sélectionner **Grand anneau** et démarrer une sortie libre. Le premier carrefour se trouve à 130 m. Cliquer sur **2 · Corniche** ou appuyer sur **2**. La trace verte de la mini-carte et le profil du prochain kilomètre doivent changer. Vérifier le passage sur Corniche.
3. En pédalant régulièrement au-dessus de 50 tr/min, activer **Suivre la pente du circuit**. Vérifier la première consigne à 0 % puis sa progression en montée. Le pourcentage acquitté par le Tacx reste limité à ±2 % et évolue au maximum de 0,10 point par seconde. La pente affichée sous la route représente le relief complet.
4. Cliquer sur **Arrêter la pente** et attendre « Pente arrêtée ». En cas d’arrêt non confirmé, cesser de pédaler et vérifier le frein sur place. Si une erreur survient, relever la ligne complète à droite des boutons et le moment où elle apparaît.
5. Utiliser **Demi-tour** ou **U** sur la Corniche. La pente change de signe, la distance reste cumulée et la descente permet la roue libre. Au retour au carrefour choisir **3 · Alpe d’Huez** pour rejoindre le pied par la liaison. Terminer à volonté et vérifier la présence d’une seule sortie dans l’historique.

Pour démarrer au pied de la montée dès le départ, choisir directement le col dans **Parcours**. Le choix reste indépendant de la séance préparée. Les mêmes carrefours fonctionnent pendant une séance ERG.

## Parcours inclus

| Boucle | Distance par tour | D+ | Particularité |
|---|---:|---:|---|
| Grand anneau | 9,52 km | 41 m | Quatre rives |
| Corniche | 9,31 km | 71 m | Première montée régulière |
| Ressacs | 9,27 km | 66 m | Trois bosses |
| Ligne de crête | 9,27 km | 73 m | Variante du sud |
| Double vague | 9,10 km | 113 m | Corniche et Dunes |
| Haute tension | 8,62 km | 170 m | Quatre variantes intérieures |

Les 130 m d’approche précèdent le premier tour et comptent dans la distance de l’activité. Les six boucles combinent les huit tronçons d’un même réseau. À 250 m d’un carrefour, le bouton vert indique le choix automatique. Les touches **1 à 4** ou la souris permettent de le modifier jusqu’au passage. Une sélection vaut pour le carrefour annoncé. Les jonctions suivantes suivent les préférences du parcours dans le sens de circulation. En revenant d’un col, quatre branches permettent de rejoindre les boucles. Le demi-tour remet la vitesse virtuelle à zéro et conserve l’activité, le temps, le D+ et l’entraînement.

| Ascension | Variante | Départ et arrivée IGN | Distance en montée | D+ |
|---|---|---:|---:|---:|
| Alpe d’Huez | Bourg-d’Oisans, D211 | 716 à 1 852 m | 13,80 km | 1 135 m |
| Mont Ventoux | Bédoin, D974 | 305 à 1 898 m | 21,65 km | 1 593 m |
| Tourmalet | Luz-Saint-Sauveur, D918 | 710 à 2 115 m | 18,97 km | 1 405 m |
| Galibier | Col du Lautaret, D902 | 2 057 à 2 641 m | 8,66 km | 584 m |

Les distances concernent la montée jusqu’au point routier retenu. La descente s’enclenche au sommet sur le même tracé en sens inverse. L’altitude locale du col est indiquée dans le cockpit. Les liaisons et le réseau central sont fictifs. L’altitude virtuelle enregistrée dans le FIT est relative au réseau pour ne créer aucun saut d’altitude entre les massifs. Aucune coordonnée GPS fictive n’est envoyée.

## Provenance et fabrication

Données © IGN, [BD TOPO®](https://www.data.gouv.fr/datasets/bd-topo-r), extraction du 12 décembre 2026 sous Licence Ouverte 2.0. Les tracés suivent le réseau routier et peuvent différer des lignes de départ et d’arrivée d’une course. Il s’agit d’une adaptation à la simulation.

- Le script facultatif `tools/routes/extract.py` sélectionne les tronçons via le [service WFS](https://cartes.gouv.fr/aide/fr/guides-utilisateur/utiliser-les-services-de-la-geoplateforme/diffusion/wfs/) puis cherche un chemin continu sur chaque départementale. Les quatre CSV figent les points longitude, latitude et altitude. Les première et dernière lignes précisent les bornes.
- `tools/routes/bake.py` utilise ces CSV hors ligne. Projection locale, lissage horizontal sur 5,2 m et vertical sur 45 m, conservation des altitudes extrêmes aux deux bouts, correction de la longueur horizontale et échantillonnage tous les 2 m au plus sur la route 3D. Les lacets sont orientés dans le monde virtuel par rotation. Les portiques et les bords sont placés sur les stations préparées.
- Le pack embarqué **atlas-v1** est vérifié par signature de format et empreinte SHA-256 avant lecture. Les indices du pack sont fixes. Les routes et la progression sont disponibles sans réseau ni Python. La distribution séparée de packs et les segments chronométrés restent hors de cette version.

## Décisions et contrôles

| Priorité | Contrat | Contrôle |
|---|---|---|
| P1 | Six boucles, quatre montées, libre et ERG | Calcul des six parcours sur cent tours, continuité de toutes les sorties dans les deux sens |
| P2 | Choix local modifiable et défaut affiché | Test du choix tardif, expiration au nœud, changement de route en séance et conservation de l’identifiant |
| P3 | Sommet, roue libre et demi-tour | Montées complètes simulées, retour à 0 W sur 30 s puis jusqu’au réseau en pédalant, maintien des compteurs |
| P4 | Position orientée, trace prévue, pente à 250 m et profil à 1 km | Contrôle graphique des écrans de sélection, de bifurcation et de montée |
| P6 | Profils issus des tronçons IGN | Tolérance de 1 m sur le D+ et la distance par rapport aux références figées du pack. Ce seuil détecte une régression logicielle, la précision géographique dépend des données et du lissage. |

SQLite reste en version 3. Le point de reprise JSON inclut le parcours, la branche, l’abscisse, le sens et le prochain choix. Une ancienne position sans branche garde le circuit de la 0.3.x. Aucun écrasement du profil, des sorties précédentes ou de la file d’envoi.

La simulation utilise 30 sous-pas par seconde mesurée. La traînée diminue progressivement en descente rapide. Un freinage virtuel anticipé dépend de la courbure. La vitesse d’approche des jonctions est limitée dans la simulation. Les paramètres de confort restent provisoires. Aucun freinage de trajectoire ne commande le Tacx. Le pilote de pente conserve la liaison FTMS unique et les garde-fous de la 0.3.4. Le retour des mesures ne réarme pas le pilotage.

Le test de pente sur le Tacx réel et la fluidité sur le PC du vélo restent à confirmer. Les essais de développement utilisent des données isolées.
