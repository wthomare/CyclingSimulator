# CyclingSimulator 1.4.0 · Premier essai

Cette version réunit la physique prévue pour la 1.1, le travail graphique de la 1.2 et les analyses de la 1.4. Tu peux l’installer directement. La révision Horizons propose 20 départs et conserve les quatre grands cols.

## Horizons · toujours en 1.4.0

Si tu as déjà installé la 1.4.0, ferme le jeu et lance le nouvel installateur dans le même dossier, sans désinstaller. Sur la clé, choisis **CyclingSimulator-1.4.0-HORIZONS**. Le numéro affiché reste identique.

**Pour reconnaître la révision**, ouvre **Parcours**. Le groupe Horizons apparaît en tête. Le réseau atteint 372,71 km en comptant chaque route une fois. Les quatre boucles extérieures partent des carrefours des vallées. Tu peux aussi les rejoindre depuis une autre route.

| Départ | Distance | D+ | Profil |
| --- | ---: | ---: | --- |
| Le Lagon | 36,48 km | 110 m | Montée douce, puis près de 25 km de plat |
| Les Douze | 38,87 km | 500 m | Douze bosses rapprochées |
| Les Géants | 39,60 km | 1 233 m | Deux longues ascensions |
| Les Falaises | 35,92 km | 799 m | Quatre côtes et une descente finale |
| La Grande Traversée | 172,27 km | 2 861 m | Les quatre boucles par les piémonts |

**Pour essayer la carte**, choisis La Grande Traversée. Elle commence sur Le Lagon. Laisse la direction par défaut aux jonctions pour suivre le circuit. Tu peux t’arrêter après quelques minutes. Pour voir plus vite les changements de prise, choisis Les Vallons.

**Pourquoi ±2 % et 350 W ?** Ces plafonds logiciels provisoires limitent les ordres physiques. Le jeu applique la difficulté au relief puis limite le résultat à ±2 %. À 25 % de difficulté, les montées de 8 % et de 12 % demandent donc toutes deux 2 %. En ERG, le plafond est le plus petit de 350 W et du maximum FTMS, arrondi vers le bas au pas du trainer. Le diagnostic précédent annonçait 0 à 800 W par pas de 1 W. La plage est relue à la connexion. Les essais de pente de 0 à +0,20 % n’ont pas validé la réponse mécanique à des charges supérieures. Les seuils restent inchangés. L’écran signale la limite quand le trainer confirme une consigne au plafond.

**Pour voir les nouvelles prises**, roule sur Les Vallons, en mode virtuel ou Bluetooth. Observe les gants en vue guidon. Au-delà de +2 % en montée assise ou de −2 % en descente, une main doit bouger puis l’autre. Attends environ deux secondes sur une pente stable. Les mains reviennent sur les cocottes aux environs du plat, en danseuse ou à l’arrêt. La guidoline microperforée va des bouchons aux bagues de finition sur le dessus du cintre. Aucun réglage à activer. Ces gestes suivent le relief même si le suivi de pente du Tacx est coupé.

**Pour choisir ton écran**, ouvre **Affichage**, sélectionne le moniteur et le mode puis valide avec **Appliquer**. Le jeu mémorise ces choix sur ce PC. En mode **Fenêtré**, F11 masque les panneaux sans agrandir la fenêtre. **Plein écran** conserve le plein écran en revenant au cockpit. Le troisième mode réserve le plein écran à l’immersion. Le raccourci **Affichage** sous la mini-carte ramène au menu. La sortie continue si tu n’as pas fait pause.

**Pour ressentir les côtes**, suis les étapes 2 et 3 ci-dessous. En lecture seule, seule la vitesse simulée suit la pente. La valeur en haut indique le relief. Celle de **Pente confirmée** correspond à la dernière consigne acceptée par le Tacx. Avec la difficulté initiale de 25 %, +2,2 % donne environ +0,55 % après la montée progressive, ce qui peut rester discret. Tu peux modifier la difficulté dans **Préparation → Matériel** avant d’activer le suivi. L’ERG et le suivi de pente sont exclusifs. Après une pause ou une coupure, réactive le suivi manuellement une fois les mesures revenues.

**Pour contrôler le rendu**, choisis la mini-carte large (1,3 km) ou panoramique (2,6 km). En vue guidon, les mains et les avant-bras doivent rester visibles sans apparition des manches. Repasse en vue arrière pour vérifier que le cycliste est entier et regarde la nouvelle couronne de fourche de profil.

## Détails du vélo

En sortie virtuelle, regarde le vélo de profil. La roue arrière est rapprochée du tube de selle, les haubans arrivent 55 mm plus bas et les retours du cintre sont raccourcis de 25 mm. Vérifie le passage des talons au pédalage, puis la jonction continue entre la potence et les deux ailes du cintre en vue guidon. Sur le PC du vélo, vérifie aussi la fluidité en 1080p avec une vidéo sur le second écran.

Le cintre route a une courbe plus ronde et mesure 396 mm d’axe à axe aux extrémités. Regarde les mains de profil, puis en vue guidon. Sur le plat, les paumes reposent sur les cocottes. En montée assise, elles se rapprochent de la potence, sur la guidoline. En danseuse, elles reviennent sur les cocottes. En descente, même en roue libre, elles passent dans les creux du cintre. Le freinage des doigts n’est pas animé.

Le cadre et la fourche ont été affinés. Les deux manivelles mesurent 172,5 mm d’axe à axe. La selle courte présente un canal central et des rails carbone. Passe en vue guidon pour vérifier les appuis des gants sur les cocottes. Les leviers et les palettes sont des détails visuels.

Pour regarder le vélo, une sortie virtuelle suffit. En vue arrière, fais glisser la souris vers le côté transmission et rapproche la caméra avec la molette. Repère la chape ajourée, les deux galets et les maillons. En roue libre, une fois les pédales stabilisées, la chaîne et la cassette doivent s’arrêter tandis que la roue continue de tourner. Un double-clic recentre la caméra.

Le braquet visible reste fixé à 50 × 20. Il ne représente pas le rapport engagé sur ton vélo et n’agit ni sur la résistance ni sur la vitesse calculée.

## Une seule sortie sur le PC du vélo

1. Ferme le jeu, lance `CyclingSimulator-1.4.0-win-x64.exe` et garde le dossier actuel. L’installeur Windows x64 est non signé. Vérifie ton profil et ton historique. La base SQLite reste en version 4. Aucun nouveau jeton nécessaire.
2. Dans **Préparation → Matériel**, sélectionne le Tacx et la ceinture. Vérifie que les mesures arrivent. Laisse la difficulté à **25 %** pour commencer. Avec ce réglage, une côte à 4 % demande 1 % au trainer, une côte à 6 % demande 1,5 % et une côte à 8 % demande 2 %. La vitesse virtuelle et le dénivelé utilisent toujours le relief complet.
3. Choisis **Les Vallons** en sortie libre. Démarre et pédale régulièrement. Quand la puissance est reçue et la cadence comprise entre 50 et 250 tr/min, clique sur **Suivre la pente · 25 %** dans le cockpit ou en immersion. Attends **Pente confirmée**. La pente du parcours et la consigne acquittée peuvent différer. Le plafond reste à ±2 %. La difficulté est verrouillée pendant le pilotage et reprend sa valeur initiale au prochain lancement.
4. Utilise **F11**, puis alterne vue arrière et vue guidon. Observe l’éclairage, les appuis et la fluidité dans les virages avec ta vidéo habituelle. Garde **Auto · 60** ou choisis **Performance** en cas de saccades. Une courte roue libre permet de voir les manivelles se placer à l’horizontale. Les protections de cadence peuvent alors interrompre le pilotage.
5. Si tu veux aussi tester l’ERG, reviens au cockpit et arrête le suivi de pente. Attends la confirmation, choisis une puissance habituelle confortable, puis active l’ERG en pédalant. Vérifie la pause et la reprise après avoir arrêté le pilotage. Le pilotage doit rester désarmé après la pause. Aucun besoin de provoquer une panne ni une chute de cadence.
6. Termine, enregistre ton ressenti, puis ouvre **Performance**. La vue globale donne la tendance. Choisis la sortie dans la liste pour voir sa régularité. Le tiret indique un historique ou des mesures insuffisantes. La synchronisation reste facultative.

En cas de résistance inattendue ou d’arrêt incertain, cesse de pédaler et vérifie le trainer. Une liaison coupée ne permet pas de confirmer la réception de l’ordre d’arrêt. Si le contrôle est indisponible, laisse-le désactivé. Les mesures et le mode virtuel restent utilisables.

## Décisions et critères d’acceptation

| Chantier | Décision technique et résultat attendu | Vérification |
| --- | --- | --- |
| Horizons · carte | Nouvelle ressource indépendante, conservation des indices des 15 départs et des anciennes sorties de carrefour. | Vérifier les quatre distances dans les deux sens, le retour au Lagon après un tour de la Traversée et le choix d’un col en roulant. |
| Horizons · rendu | Fourche plus droite, haubans galbés, casque à diffuseur, index articulés. Les rubans lumineux partent de la jante. Les deux éclairages des roues et les aurores se coupent en mode Performance. | Les 36 vues de contrôle incluent les trois prises et le départ du sillage. Vérifier les mouvements sur le PC du vélo. |
| Horizons · essai | Godot 4.7.2, RTX 4060 Ti, Mobile Auto à 1920 × 1080. | Départ de la Traversée en virtuel, 1 081 images en 18 s, 95e centile de 16,683 ms. Reste à confirmer sur N100 et Arc A380 avec la vidéo. |
| 1.4.0 · guidoline et prises | Habillage des ailes du cintre, huit articulations pour les bras et les mains. Entrée à ±2 % après 0,65 s, retour vers le plat à ±1 %. Aucun changement dans le pilotage. | Vérifier les deux côtés du ruban, les trois positions des paumes, le passage par les cocottes au sommet, la pause et la danseuse. Examiner le mouvement en vue guidon sur la cible. |
| 1.4.0 · affichage | Choix du moniteur, fenêtre, qualité, halos et portée de la carte dans graphics.cfg. Repli sur le moniteur principal si l’indice enregistré est absent. | Deux écrans sur le poste de développement. Plein écran sur le second, relance, retour sur le principal, immersion fenêtrée. Vérifier la vidéo simultanée sur la cible. |
| 1.4.0 · guidon | Le masque dépend de la position sur le bras au repos, indépendamment de la cadence. La nouvelle fourche suit un arc continu. | Vérifier le masquage en mouvement et la restitution du corps en vue arrière. Dégagements avant et arrière échantillonnés de 6,08 et 7,82 mm. |
| 1.4.0 · pente | Le même bouton passe du cockpit à l’immersion. Les confirmations proviennent du pilote FTMS. | Test simulé avec et sans capacité, à 49 puis 77 tr/min, attente de confirmation et pause. Valider le ressenti sur le Tacx. |
| 1.4.0 · vélo | Les pieds suivent un cercle de rayon 172,5 mm. Les manettes, la selle et les tubes restent dans le maillage statique du vélo. | Mesure des deux axes dans le maillage, trajectoires des pédales, écart cale–pédale inférieur à 2 mm, largeur du tube supérieur, encombrement des manettes, canal et ancrages de la selle. |
| 1.4.0 · prise route | Courbure compacte, extrémités resserrées de 19 mm par côté. Gants ajustés au maillage des commandes avant import. | Contrôler trois sections par côté du cintre et quatre zones d’appui par main. Vérifier la stabilité des appuis sur 97 poses et les deux vues en roulant. |
| 1.4.0 · ensemble aéro | Potence et cintre d’un seul tenant. Bases de 445 mm, centre avant de 579 mm, axe du pédalier 72 mm sous les moyeux. La géométrie visuelle conserve les appuis du cycliste. | Vérifier les cotes, le passage des pneus, les deux contacts au sol, l’alignement de la cassette et le dégagement des talons. |
| 1.4.0 · transmission | Deux groupes de maillons réutilisent des positions précalculées. La rotation des pignons et des galets suit le pédalier. Les roues suivent la distance. | Continuité des 116 maillons sur 64 positions, passage par un tour complet, sens des galets, immobilité de la cassette en roue libre et masquage en vue guidon. |
| 1.1 · déplacement | Intégration au point milieu à 30 Hz, inertie équivalente des roues de 1,2 kg ajoutée uniquement à l’accélération, force motrice bornée au départ à 0,45 fois le poids. Interpolation du carré des vitesses de virage entre stations. | Roue libre ralentie sur le plat, accélération en descente, départ borné, quatre sommets suivis d’une descente, sortie virtuelle de trois heures. |
| 1.1 · pilotage | Difficulté de 0 à 100 % appliquée avant le plafond. 0 % laisse le suivi désactivé. Le bouton d’arrêt libère le contrôle. Seul le pilote FTMS émet des commandes. | À puissance identique, la distance reste inchangée. Un second clic en cours de pilotage ne change pas le facteur. Les mesures périmées et la pause désarment le contrôle. |
| 1.1 · ERG | Sous 60 tr/min, baisse progressive depuis le dernier acquittement. Retour progressif à la cible à partir de 65 tr/min. Sous 50 tr/min, arrêt du pilotage. | Plafond de 350 W et limites matérielles conservés. Pas maximal de 5 W ou 0,10 point de pente par cycle d’au moins une seconde. Pas de réarmement automatique après arrêt. |
| 1.2 · immersion | Interpolation cubique entre positions enregistrées, contrepoids du torse, épaules synchronisées aux appuis, pédales horizontales en roue libre au-delà de 2 m/s, coutures et relief du tissu. Faisceau projeté sur route et plateformes dans les matériaux existants. | Distance monotone et extrémités exactes. Deux caméras, écart cale–pédale inférieur à 2 mm. Aucune commande issue du rendu. |
| 1.4 · analyse | Calcul hors rendu à la lecture des données locales. Simulations séparées. Lecture seule de la FTP, du ressenti et des consignes déjà enregistrées. | Comparaisons sans chevauchement, données manquantes signalées, vérification SQLite et ouverture du détail de sortie. |

Les seuils de changement de prise et les paramètres d’inertie, de démarrage, de cadence, de difficulté et les seuils statistiques sont des choix provisoires. Les contrôles automatisés ne certifient pas le comportement du matériel physique.

## Lire le bilan

- **Charge et fatigue**. Somme des TSS sur sept jours, aujourd’hui inclus, et écart à la moyenne hebdomadaire des 28 jours précédents. La référence exige au moins une sortie par semaine et des TSS complets. Une sortie importée sans FTP historique peut rendre le total indisponible. Le ressenti moyen utilise uniquement les notes saisies. Ces indicateurs décrivent le travail enregistré et le ressenti. Ils ne mesurent pas la fatigue physiologique.
- **Progression**. Variation en pourcentage des meilleures puissances moyennes continues sur 1, 5 et 20 minutes entre deux périodes successives de 28 jours. La référence doit être positive. Ces fenêtres fixes utilisent les dates locales et restent indépendantes du filtre de période.
- **Régularité**. Écart type de la puissance divisé par sa moyenne, en pourcentage, zéros inclus. Au moins 30 secondes complètes et une moyenne positive sont requises. La précision ERG rapporte les secondes à ±10 % de la consigne positive enregistrée au nombre de secondes avec cette consigne. Les secondes sans puissance restent hors cible. En Bluetooth, la consigne est celle acquittée. Le bilan par intervalle conserve sa comparaison à la prescription ajustée.
- **Rendement**. Rapport des sommes de puissance et de fréquence cardiaque sur au moins 30 secondes où les deux mesures existent. Après les cinq premières minutes, recherche du premier bloc continu de vingt minutes, par pas d’une minute. Variation de puissance limitée à 10 % et moyennes des deux moitiés à 5 % près. Une pause détectée ou un trou interrompt la fenêtre. La dérive vaut 100 × (1 − rapport watts/bpm de la seconde moitié divisé par celui de la première). Une valeur positive traduit une baisse du rapport. Aucun ajustement de FTP ou de résistance n’en découle.
