# CyclingSimulator 1.5.0 · Chrono

## Premier essai en cinq minutes

1. Ferme le jeu puis lance **CyclingSimulator-1.5.0-win-x64.exe** dans ton dossier habituel. Garde la version précédente sur la clé. Tes activités restent dans ton profil Windows. La mise à niveau depuis 1.4 crée une copie SQLite avant d’ajouter les chronos.
2. Dans **Préparation**, choisis le trainer virtuel et une sortie libre. Dans **Parcours**, sélectionne **Les Salines**. Règle la puissance virtuelle à 220 W, démarre et appuie sur **F11** pour passer en immersion.
3. Le premier portique est à 200 m. Franchis le damier puis continue jusqu’à 1,20 km. Ton temps, ta puissance moyenne et la distance restante s’affichent à gauche. Termine la sortie après la ligne. Le bilan indique « Référence ».
4. Repars au même endroit à 300 W. Le chevron doré matérialise la position de ta référence lorsque celle-ci est devant toi et dans ton champ de vision. Un écart négatif signifie que tu es en avance. Le bilan indique « Record » si ton temps est meilleur.
5. Dans **Historique**, retrouve le détail de chaque sortie puis **Mes chronos** en bas de page. La date est celle du départ de la sortie record. « Dernier » affiche le temps du passage le plus récent. La distance du circuit tient compte du relief. La distance capteur utilise la vitesse communiquée par le trainer.

## Regarder le cycliste

Pour la dernière retouche de la nuque, ouvre **CyclingSimulator-1.5.0-NUQUE** sur la clé. Le film **01-Nuque-60fps.mp4** montre le dégradé sous le casque puis le profil en mouvement. Ferme le jeu et lance l’installateur du même dossier à l’emplacement habituel. Le numéro 1.5.0 est inchangé.

Le casque possède une coque courte, des prises d’air creusées et un diffuseur à l’arrière. En vue extérieure, observe le mouvement des épaules quand les mains changent de prise. La nuque pivote avec le regard vers la sortie du virage. En montée, la position en danseuse dépend de la pente, de la puissance relative et de la cadence. Ces gestes sont calculés à partir des données de la sortie. Le jeu ne mesure pas ta posture.

Dans le dossier **CyclingSimulator-1.5.0-CORPS** sur la clé, ouvre **01-Cycliste-60fps.mp4**. Les six premières secondes montrent la nuque et le regard de profil. Vers 10 s, le cycliste se lève et reprend les cocottes. À partir de 16 s, il passe en prise basse. Observe les jambes à 20 s et le souffle dans le dos à partir de 24 s, une fois les pédales immobiles. La démonstration utilise des commandes virtuelles prédéfinies et ne nécessite aucune connexion.

Le dossier **CyclingSimulator-1.5.0-CHRONO** conserve le premier film et les gros plans des appuis des mains.

## Jouer à son rythme

- **20 secteurs** dans le sens du tracé initial. Huit sprints de 400 m sur les routes centrales, huit kilomètres chronométrés sur les boucles des vallées et d’Horizons, quatre ascensions du pied au sommet. Le demi-tour automatique du sommet clôt l’ascension. La descente reste libre.
- Une pause, un demi-tour manuel, une interruption de l’enregistrement ou une seconde sans puissance pendant le secteur invalident le chrono en cours. Les mesures de la sortie restent enregistrées. Il faut repasser par le départ du secteur pour retenter sa chance. Les séances structurées restent consacrées aux intervalles.
- Les références commencent avec cette version. Tes anciennes activités restent consultables. Bluetooth et simulation ont chacun leurs records, regroupés sur ce PC. Aucun classement en ligne. Un changement de poids, de matériel ou de réglage peut affecter la comparaison.
- La première et la dernière seconde sont fractionnées au franchissement de la ligne. Les temps de passage sont interpolés entre repères espacés de 25, 50 ou 100 m. Le dixième affiché reste une estimation à partir d’un enregistrement par seconde.
- **Parcours** permet d’enchaîner les cols. Ajoute les objectifs dans l’ordre puis choisis une puissance pour estimer le temps jusqu’au dernier sommet. Auto utilise 70 % de la FTP, ou 160 W en l’absence de profil. Le calcul inclut les descentes intermédiaires, les virages, les relances, la masse et la taille. Il suppose un effort constant sans fatigue ni pause. Le sélecteur de prévision ne commande aucun appareil.
- Le cockpit affiche la puissance instantanée et la moyenne sur trois secondes, avec les W/kg si le poids est renseigné. En immersion, « WATTS 3 S » apparaît après trois secondes consécutives. Les zéros comptent. La courbe et l’enregistrement conservent les valeurs brutes.
- **F3** dans le cockpit ou en immersion affiche les images par seconde, le 95ᵉ percentile des intervalles entre images sur 120 images au maximum et l’échelle de rendu 3D. Appuie à nouveau pour fermer. Les rubans et les anneaux de l’éclipse sont visibles avec les détails activés. Essaie **Auto · 60** puis **Performance** en cas de ralentissements.

## Sur le PC du vélo

Ferme les autres applications qui pilotent le Tacx. Sélectionne le Tacx et la ceinture dans **Préparation**, vérifie les mesures puis démarre une sortie libre. Le jeu reste en lecture seule jusqu’à l’activation explicite du contrôle.

1. Vérifie que le cardio et la puissance sont plausibles, puis que le chrono fonctionne indépendamment du contrôle. Tes chronos virtuels restent séparés.
2. Si le Tacx annonce la fonction et que les mesures sont fraîches, **Suivre la pente** active la résistance liée au relief. La pente du circuit reste entière pour le calcul de la vitesse. Avec la difficulté à 25 %, une route à 4 % demande 1 % au trainer. La valeur confirmée est le dernier acquittement reçu. La flèche indique la cible pendant la rampe.
3. Les limites logicielles restent à ±2 % et 350 W, avec respect de la plage de puissance de l’appareil. Les pas de progression restent limités à 0,10 point de pente ou 5 W par cycle espacé d’au moins une seconde. L’acquittement ne mesure pas la force effectivement ressentie.
4. **Arrêter la pente**, **Arrêter l’ERG** ou **Pause** demandent l’arrêt. À la reprise, vérifie les mesures avant toute nouvelle activation. Un arrêt ne peut pas être garanti en cas de perte de liaison. Si l’arrêt reste non confirmé, cesse de pédaler et vérifie le trainer.
5. Après la sortie, vérifie le bilan et la présence de tes activités antérieures. Pour les intégrations, conserve tes réglages habituels. Aucun jeton n’est requis pour ces essais.

La base est dans `%LOCALAPPDATA%\CyclingSimulator`. Conserve la sauvegarde `activities-before-v5-*.sqlite3`. La version 1.4 ne sait pas lire la nouvelle base. Évite de remplacer manuellement une base active ou de supprimer les fichiers du profil.
