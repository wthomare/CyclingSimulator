# CyclingSimulator 0.8.0 · Guide du PC vélo

Cette mise à jour réunit les versions 0.6 à 0.8. Une seule installation suffit. Les segments chronométrés et le palmarès de records personnels restent hors de cette livraison.

## Une seule visite au PC du home trainer

1. Ferme CyclingSimulator, lance **CyclingSimulator-0.8.0-win-x64.exe** et conserve le dossier habituel. Garde le même compte Windows pour retrouver le profil et le jeton protégé. Si une sortie interrompue est proposée, décide d’abord de son sort. Vérifie que tes anciennes sorties figurent dans **Historique**.
2. Dans **Préparation**, vérifie taille, masse, FTP et fréquences cardiaques. Choisis tes deux couleurs sous **Couleurs de nuit**. Commence en **Sortie libre**. Le raccourci normal utilise le rendu Mobile. Le raccourci Ultra du menu Démarrer reste facultatif.
3. Dans **Parcours**, sélectionne **Alpe d’Huez** puis ajoute **Mont Ventoux** sous la carte. La simulation affiche la distance, le D+ et une durée approximative jusqu’au deuxième sommet. Il est inutile de finir ces deux cols pour vérifier la version. F11 ouvre la vue immersive et Échap revient au cockpit.
4. Si tu utilises le Tacx et la ceinture, attends des mesures cohérentes. Le contrôle est facultatif. En cas de disponibilité FTMS, vérifie le suivi de pente, son arrêt et la pause. La pente affichée décrit la route. La valeur acquittée décrit la commande. Garde accès aux boutons d’arrêt. Si les mesures disparaissent, si la résistance te semble anormale ou si l’arrêt reste incertain, interromps l’essai. Une liaison coupée ne permet pas de garantir la réception d’un ordre. Après reprise, vérifie que le contrôle reste désarmé. Avec la vidéo habituelle, signale simplement tout ralentissement perceptible.
5. Termine la sortie. Dans **Historique**, ouvre **Bilan détaillé** et sélectionne la sortie. Si tu roules sans matériel, active **Simulation** dans **Performance**. Pour vérifier le calendrier, ton test antérieur reste utile. Le nouvel import des activités passées se lance séparément avec **Importer depuis Tredict**. Il est facultatif. Un second import doit laisser le nombre de sorties inchangé en l’absence de nouveauté.
6. Rouvre l’application. Vérifie le profil, les couleurs et la sortie enregistrée. En cas de problème, communique le texte exact du message et le mode utilisé. Masque les identifiants, les mesures privées et tout jeton.

Aucun test FTP à réaliser pour valider l’installation.

## 0.6 · Enchaîner les cols

Le réseau conserve 221,85 km distincts et 15 départs. Ajoute les sommets dans l’ordre souhaité. Les liaisons et les descentes intermédiaires sont incluses. **Retirer le dernier** enlève une destination, **Annuler** rend la main. Tu peux modifier la suite en roulant via **Parcours**. Choisir une autre sortie à une intersection ou faire demi-tour annule le guidage.

L’estimation utilise des tranches de 100 m, 70 % de la FTP, la masse du profil et les limites en virage. Sans profil elle suppose 160 W et 75 kg. Elle exclut les pauses, se termine au dernier sommet et ne commande jamais le trainer.

En montée, le panneau de gauche affiche les kilomètres et le dénivelé restants, le profil complet, la puissance moyenne mesurée depuis le pied et les W/kg si la masse est renseignée. Les zéros comptent, les secondes sans puissance sont exclues. La pente moyenne des 500 prochains mètres et la pente ponctuelle à 250 m aident à prévoir l’effort. Le guidage est sauvegardé avec la sortie.

## 0.7 · Tests et analyse

Choisis un test sous **Préparation → Entraînement**, puis **Préparer la séance**. Les deux protocoles sont provisoires. L’ERG physique nécessite une activation explicite. L’ajustement d’intensité est désactivé pendant les tests. La fin de sortie reste disponible.

- **20 minutes**. Échauffement de 9 min 30 à 55 % de FTP, plafonné à 200 W, puis 30 s libres pour relâcher l’ERG. Effort libre de 20 min puis 5 min libres. Estimation à 95 % de la moyenne des 1 200 secondes du bloc sans interruption ni ERG.
- **Rampe**. Échauffement de 5 min au même niveau, puis paliers de 60 s. Incrément égal à la FTP divisée par 12, arrondi vers le bas et borné entre 5 et 20 W. Dernier palier à 350 W au plus. Puis 5 min libres. Termine quand ton effort s’arrête. Après au moins trois paliers continus, estimation à 75 % de la meilleure minute glissante de la rampe. Un arrêt précoce ou la limite du banc peuvent sous-estimer la FTP.

Dans **Performance**, choisis une sortie terminée pour voir sa proposition éventuelle. La confiance dépend de la continuité des mesures et du respect du protocole. Les valeurs sont indicatives. Seul **Appliquer la FTP** change le profil local, hors sortie. Cette action désélectionne la séance préparée pour éviter de conserver ses anciennes cibles. Elle ne modifie ni les activités enregistrées ni la FTP de Tredict.

**Progression**. Sur les 30 derniers jours, vue toutes sorties, le calcul cherche deux jours distincts de sorties libres Bluetooth sans ERG avec puissance complète. Il faut dépasser 110 % de FTP sur 5 min et atteindre 103 % de FTP après correction à 95 % du meilleur bloc de 20 min. La proposition prudente retient 95 % du deuxième meilleur résultat journalier de 20 min. Elle reste indicative, sans niveau de confiance clinique. Les simulations et les imports sont exclus des suggestions.

**Lecture du tableau**. Les périodes suivent la date locale de début de sortie, du lundi à aujourd’hui, du début du mois ou de l’année à aujourd’hui, ou les 30, 90 et 365 derniers jours inclus. Le mode historique complet est aussi disponible. Les kilomètres locaux sont ceux du circuit. La couverture des totaux est indiquée. Chaque durée de la courbe, de 1 s à 2 h, doit être couverte par une seule série continue. Les pauses détectées, secondes sautées et puissances absentes coupent les fenêtres. La NP utilise la racine quatrième de la moyenne des puissances quatrièmes des moyennes glissantes de 30 s. Sans fenêtre complète ou en présence de puissance manquante, elle reste vide. IF vaut NP / FTP de départ et TSS vaut 100 × heures actives × IF². Sans FTP historique connue, IF et TSS restent vides. Les sept zones de puissance utilisent la FTP actuelle, les cinq zones cardiaques la réserve entre repos et maximum du profil actuel.

**Import volontaire**. Le droit activityRead est nécessaire. Le calendrier peut fonctionner seul. L’application consulte les pages activityList et les détails activity de l’[API officielle Tredict](https://www.tredict.com/blog/oauth_docs/). Elle conserve localement les résumés vélo et, lorsque disponibles, puissance et FC à 1 Hz de durée cohérente hors pauses et corrections. Les autres résumés peuvent contribuer au volume sans courbe. Certaines mesures dépendent du consentement côté Tredict. Une réponse de plus de 4 Mio est ignorée. Les identifiants déjà importés ou synchronisés sont dédupliqués. Les modifications distantes ultérieures ne remplacent pas une copie existante. Les fichiers d’import restent séparés de la file d’envoi.

## 0.8 · Nuit et personnalisation

Six palettes de maillot et six de vélo donnent 36 associations. Les roues, leur traînée et le reflet sur la route suivent le vélo. Les bordures gardent les indications de pente ou de zone. La mini-carte reste à droite en immersion. Le niveau Performance allège le décor. Les arches, viaducs à haubans, galeries et sculptures lumineuses sont disponibles en Élevé et Ultra.

Le cycliste se redresse sur une montée soutenue à cadence modérée, s’incline dans les virages et se tasse dans les descentes rapides. La physique et la posture aéro partagent le même coefficient, jusqu’à 14 % de réduction du CdA. Ce réglage est provisoire. La commande du trainer reste indépendante du rendu.

## Décisions techniques du 13 décembre 2026

- Conservation du schéma SQLite v3. Les champs facultatifs dans les points de reprise conservent les anciens parcours et la FTP initiale lorsqu’elle est connue. Les points de reprise 0.5.1 dépourvus de liste de cols sont relus avec une liste vide, sans modifier la destination en cours. Pas de purge. Les imports sont écrits par renommage atomique dans le dossier imports du profil local CyclingSimulator. Le jeton reste protégé par Windows et ne figure pas dans ces fichiers.
- Analyse sur une connexion SQLite en lecture seule, hors du rendu et du pilotage. Sommes glissantes en mémoire bornée par activité. Les données simulées ont leur propre filtre.
- FTMS reste conditionnel. Une cadence récente ne suffit plus si la puissance est périmée. Les bornes du matériel, le plafond logiciel de 350 W et la limite de pente de ±2 % restent en place. L’arrêt non confirmé bloque une nouvelle activation.
- Les éléments lumineux utilisent des groupes de maillages instanciés, un éclairage mobile autour du vélo et des shaders. Aucun nouveau service à installer.

Les validations sur le PC de développement et les critères restant à vérifier sur la cible sont détaillés dans le README du dépôt.
