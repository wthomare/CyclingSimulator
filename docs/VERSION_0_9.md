# CyclingSimulator 0.9.0 · Du calendrier au bilan

Tu peux tout vérifier en une sortie sur le PC du home trainer. Le jeu reste utilisable sans compte. L’envoi automatique vers Strava est désactivé à l’installation.

## Avant de rouler

1. Ferme CyclingSimulator. Lance `CyclingSimulator-0.9.0-win-x64.exe` sur la version installée, avec le même compte Windows. Garde tes données dans `%LOCALAPPDATA%\CyclingSimulator`. Au premier lancement depuis la 0.8, une sauvegarde `activities-before-v4-….sqlite3` précède la migration. Vérifie ton profil, ta FTP et l’historique.
2. Ouvre **Synchro**. Si ton jeton Tredict est déjà enregistré, conserve-le. Sinon, ouvre **Calendrier et jeton**, puis enregistre ton jeton personnel dans le champ masqué. La lecture des séances et l’envoi des activités nécessitent des droits distincts. Aucune modification de la FTP Tredict.
3. Pour Strava, ouvre **Créer mon application** ou [les réglages API Strava](https://www.strava.com/settings/api) avec ton compte personnel. Si tu dois créer une application, utilise `localhost` comme domaine de retour. Saisis le **Client ID** et le **Client Secret** de ta propre application uniquement dans **Synchro** sur ton PC. Clique sur **Autoriser** et valide l’envoi des activités dans le navigateur sur le même PC. Vérifie le message « Compte autorisé » dans le jeu.
4. Avant le premier envoi, vérifie la visibilité par défaut de tes activités et les éventuels transferts entre services. Choisis une seule voie par destination pour éviter un doublon avec une autre application. Laisse l’envoi automatique désactivé pour ce premier essai.

Ne m’envoie aucun secret, jeton ou capture des identifiants. Windows protège les accès enregistrés pour l’utilisateur courant. Le retour [OAuth Strava](https://developers.strava.com/docs/authentication/) écoute uniquement sur 127.0.0.1 pendant trois minutes au maximum. Le jeu demande `activity:write`. **Déconnecter ce PC** efface l’accès Strava local et désactive l’automatisme. Pour révoquer l’autorisation côté Strava, utilise les réglages de ton compte. Les sorties et demandes déjà enregistrées restent sur le PC. Celles en attente peuvent reprendre si tu reconnectes le même compte.

## Un seul essai, du programme au compte rendu

1. Utilise une séance cycliste structurée déjà prévue aujourd’hui. Pour tester la préparation depuis [ChatGPT avec Tredict](https://www.tredict.com/faq/connect-chatgpt-with-tredict/), tu peux aussi demander « Propose une séance vélo structurée pour aujourd’hui, montre-moi les intervalles et attends ma confirmation avant de l’ajouter à Tredict. » Vérifie le résultat dans le calendrier. ChatGPT reste extérieur au jeu et ne pilote jamais le Tacx.
2. Dans **Cockpit**, clique sur **Aujourd’hui**. Le jeu propose la première séance cycliste du jour que le calendrier indique comme non réalisée, selon l’heure locale du PC. Si tu viens de modifier le programme ou si plusieurs séances sont prévues, utilise **Préparation → Calendrier Tredict → Charger 3 semaines**, puis choisis la séance et clique sur **Préparer la séance**. Une séance déjà téléchargée reste accessible hors ligne. Vérifie le nom, les intervalles et les watts avant de démarrer.
3. Dans **Préparation**, sélectionne le Tacx et la ceinture. Vérifie les mesures. Clique sur **Démarrer** pour rouler. Préparer une séance ne déclenche aucune commande de résistance. L’ERG reste facultatif. Vérifie la pause et termine avec **Terminer**.
4. Dans **Historique**, sélectionne la sortie. Compare les durées ou distances, les watts planifiés et ajustés, la puissance mesurée, la cadence et le temps dans la cible. Renseigne ton ressenti de 1 à 10 et clique sur **Enregistrer le ressenti** avant l’envoi. Zéro retire la note avant la mise en file.
5. Ouvre **Choisir les destinations**. Vérifie la date de la sortie et choisis **Envoyer à Tredict** et/ou **Envoyer à Strava** si tu souhaites réellement publier. Le fichier FIT contient les mesures disponibles, dont la fréquence cardiaque, la distance et l’altitude virtuelles. Aucune position GPS n’est inventée. Le ressenti est transmis à Tredict dans les notes selon [le contrat d’envoi Tredict](https://www.tredict.com/blog/oauth_docs/). Il ne remplit pas automatiquement un champ RPE dédié.
6. Laisse le jeu ouvert hors séance. Attends **Synchronisée** pour chaque destination choisie. Ouvre **Voir sur Strava** et vérifie que la sortie apparaît une seule fois. Sur Tredict, vérifie l’activité, les notes et son rapprochement avec la séance prévue. L’association dépend du service. Dans ChatGPT avec le connecteur Tredict, demande « Compare le vélo réalisé aujourd’hui au programme, explique les écarts et indique ce que tu n’as pas pu vérifier. » Seules les données accessibles au connecteur sont disponibles.
7. Si tu le souhaites, active ensuite **Envoi automatique des prochaines sorties Bluetooth**. Les sorties simulées, l’historique importé et les sorties terminées avant activation sont exclus de l’automatisme. L’option concerne uniquement Strava. Tredict reste sur demande, y compris pour les sorties simulées.

## Lire le bilan

La puissance ajustée est la moyenne des cibles appliquées à chaque seconde enregistrée de l’étape. La moyenne mesurée exclut les mesures absentes. Une étape terminée avec cible est réussie si au moins 80 % des secondes actives se situent à ±10 % de la cible de chaque seconde. Une seconde sans puissance ne valide pas la cible. Une pause ne compte pas. Une étape libre ou interrompue ne reçoit pas de score. Une ancienne sortie sans détail par seconde conserve son bilan global.

## Si un envoi ne se termine pas

- **Locale** indique que la sortie est enregistrée sur ce PC. **En attente** permet la reprise après une coupure, hors pédalage, une fois le jeu ouvert et le compte connecté. Chaque destination a son propre état.
- **Autorisation requise** demande de vérifier le jeton Tredict ou de déconnecter et réautoriser le même compte Strava. Relance ensuite uniquement la destination concernée.
- **Réponse à vérifier** signifie que la publication est incertaine. Cherche d’abord la sortie en ligne par date et durée. Si elle existe, ne la renvoie pas. Sinon, confirme son absence pour Strava et relance l’envoi. Le jeu ne lit pas la liste privée de tes activités Strava.
- **Envoi refusé** ou **Fichier refusé** conserve la sortie locale. Vérifie les droits et le service avant de réessayer. Une fois que [Strava accepte le fichier](https://developers.strava.com/docs/reference/#api-Uploads-createUpload), le jeu suit son traitement par identifiant. Le fichier indique du cyclisme en intérieur. La catégorie finale reste celle attribuée par Strava.

En cas d’erreur, relève seulement la destination, le statut affiché et l’étape concernée. Ne partage ni le dossier de données ni l’adresse de retour du navigateur.
