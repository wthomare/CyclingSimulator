# Version 0.3.0 • Entraînement et circuit

## Correctif du pilotage Bluetooth en 0.3.4

La 0.3.3 pouvait afficher « Caractéristiques FTMS indisponibles » au clic sur **Suivre la pente du circuit**. La découverte des commandes avait réussi lors de la connexion. Le clic ouvrait de nouveau le périphérique et demandait une seconde liste complète des caractéristiques du service. L’échec de cette demande précédait toute commande de frein. Le statut précis renvoyé par Windows sur le PC du vélo reste inconnu.

La 0.3.4 utilise les caractéristiques de la connexion qui reçoit les mesures. Elle relit les capacités et les limites sans cache à chaque activation, puis s’abonne aux réponses et aux alertes de la machine. Une déconnexion invalide les commandes de cette liaison. L’application attend la fin de la tentative d’arrêt avant de libérer le service. Le pilote de pente et le mode ERG gardent un seul canal de commande. Les erreurs indiquent maintenant l’opération et le statut Bluetooth lorsque Windows le fournit.

### Essai sur le PC du vélo

1. Installer la 0.3.4 directement par-dessus la 0.3.3, fermer les autres applications qui pilotent le Tacx et choisir **Sortie libre** avec le Tacx connecté.
2. Démarrer, pédaler régulièrement au-dessus de 50 tr/min et cliquer sur **Suivre la pente du circuit**. La première consigne vaut 0 %. Sur la montée, le pourcentage acquitté doit augmenter progressivement, au maximum de 0,10 point par seconde et jusqu’à 2 %. La pente affichée sous la route indique le relief virtuel intégral.
3. Cliquer sur **Arrêter la pente** et vérifier le retour à « Pente arrêtée ». En cas d’arrêt non confirmé, cesser de pédaler et vérifier le frein sur place. Si une erreur survient, relever la ligne complète à droite des boutons et le moment où elle apparaît.

### Vérifications du 12 décembre 2026

| Critère | Résultat |
|---|---|
| Découverte FTMS | Un essai local des deux versions de l’adaptateur avec des objets Windows simulés a forcé le refus de la deuxième découverte. La 0.3.3 a reproduit le message de la photo, avec deux ouvertures et aucune commande. La 0.3.4 a effectué une ouverture et une découverte pour trois activations successives, avec arrêt entre les modes. |
| Sécurité | La simulation a refusé la prise de contrôle après une modification des capacités. Les tests couvrent aussi la cadence nulle, la perte de liaison, l’attente de l’arrêt, le maintien des mesures après erreur et la réactivation manuelle. |
| Matériel | La validation de la pente en sortie libre sur le Tacx Flux 2 du PC vélo reste à faire. |

## Visage du cycliste en 0.3.3

En vue arrière, maintenir le bouton gauche sur la route et glisser jusqu’à voir le cycliste de trois quarts face. Tourner la molette vers l’avant pour rapprocher la caméra du visage, puis continuer à glisser pour passer au profil. Un double-clic sur la route rétablit le cadrage initial et sa distance. Ces gestes fonctionnent aussi en simulation.

La tête utilise une adaptation du maillage anatomique hm08 de MakeHuman. Le nez, les lèvres, les paupières, les oreilles et le raccord au cou disposent de leur propre relief. Chaque œil porte un iris noisette. La peau adapte la texture Bronze de Margaret Toigo avec des variations locales aux tempes et à la mâchoire. La visière laisse apparaître les yeux et les sourcils. [Portrait en séance](apercus/visage-0.3.3.jpg) · [Vidéo du modèle](apercus/visage-0.3.3.mp4) · [Licence des ressources MakeHuman](https://github.com/makehumancommunity/makehuman/blob/a8bc2d54ff0ac92e78ff71431b1023eda42bf482/LICENSE.md) · [Texture Bronze](https://static.makehumancommunity.org/assets/assetpacks/skins02.html)

Les contrôles de rendu ont couvert le visage de face, de trois quarts et de profil, sous un portique et en dehors. Les captures avec les lunettes temporairement masquées ont permis de vérifier les paupières et l’oreille. Le mode normal conserve la visière translucide. Les deux moteurs Mobile/Vulkan et Compatibility/OpenGL ont affiché le modèle sur la RTX 4060 Ti du poste de développement.

En séance simulée à 1080p avec Mobile/Vulkan, la médiane mesurée sur 600 intervalles entre images était de 16,67 ms et le 95e centile de 16,69 ms sur la RTX 4060 Ti. L’essai incluait l’affichage du cockpit et de la télémétrie. La fluidité de cette révision sur l’Arc A380 reste à apprécier en sortie.

## Cycliste, vélo et lumière en 0.3.2

Sur le PC du vélo, installer **CyclingSimulator-0.3.2-win-x64.exe** par-dessus la version précédente et ouvrir le raccourci Bureau. Dans **Préparation**, choisir **Home trainer simulé**, puis **Démarrer**. Le cycliste et son vélo apparaissent dès le départ. On peut aussi rouler avec son profil et ses capteurs habituels.

Dans **Cockpit**, garder le bouton gauche de la souris enfoncé sur la route et glisser horizontalement pour examiner la tenue, les pédales ou l’autre côté du vélo. Double-cliquer sur la route pour retrouver le cadrage arrière. **Vue guidon** place les mains sur les cocottes. **Vue arrière** ramène à la vue extérieure. Les premiers portiques arrivent dès les premiers mètres. [Passage filmé dans Godot](apercus/passage-0.3.2.mp4) · [Cycliste vu de côté](apercus/cycliste-0.3.2.jpg) · [Cockpit en séance](apercus/sortie-0.3.2.jpg)

Les modèles et leurs textures sont originaux. Le cadre et la fourche utilisent des profils aéro, les jantes des bandes lumineuses interrompues, et le cintre des cartes de relief pour le tissage du carbone et la guidoline. Le maillot porte un dossard, le casque est ventilé et les verres ont un revêtement irisé. Les pieds et les manivelles partagent un angle de pédalage. La distance parcourue entraîne les roues en roue libre.

Le circuit garde sa géométrie. Le cadrage arrière ouvre un angle sur la transmission et le vélo roule à côté du marquage central. Une lumière chaude projette l’ombre dans la direction opposée au soleil. Une lumière froide suit progressivement le passage sous chaque portique. Les reflets du ciel dessinent les courbures du cadre et de la visière. Une seule lumière locale projette des ombres. Les modèles et le cycle de pédalage sont préparés hors ligne et livrés avec l’application.

Les références visuelles ont servi à étudier les aplats du paysage et le contraste entre les surfaces sombres et les filets lumineux. Les maillages, dessins de tenue et textures ont été créés dans le dépôt. [Climb Portal, présentation officielle](https://news.zwift.com/en-WW/227365-riding-through-zwift-s-new-climb-portals-takes-cyclists-to-a-uniquely-vibrant-new-environment-that-mimics-real-world-climbs/) · [TRON: Legacy, Digital Domain](https://digitaldomain.com/work/tron-legacy/)

### Critères vérifiés pour le rendu 0.3.2

| Vérification | Résultat observé |
|---|---|
| Pieds et pédales | Les cales suivent les pédales sur 97 positions par pied. Écart maximal de 1,699 mm pour un seuil de 2 mm. |
| Roue libre | À phase de pédalage constante, les deux roues avancent avec la distance et les pédales gardent leur position. |
| Présentation en mouvement | Capture en 1920 × 1080, passage sous les portiques, caméra extérieure orientable, retour à l’angle arrière et mains visibles en vue guidon. |
| Fluidité | Sortie simulée, Godot Mobile/Vulkan, i5-14600KF et RTX 4060 Ti, affichage limité à 60 images/s. Sur 600 intervalles entre images, médiane de 16,67 ms et 95e centile de 16,68 ms. La scène affichait 144 appels de dessin à la fin de l’échantillon. La performance de cette révision sur l’Arc A380 reste à confirmer en utilisation normale. |

## Interface 0.3.1

**Cockpit** rassemble le circuit, les watts, la cadence, le cardio et le profil altimétrique. Le point sur le profil indique la position dans le tour. **Vue guidon** et **Vue arrière** changent la perspective. Pendant une séance, la cible, le temps restant et l’intervalle suivant sont à droite. Les boutons de pause et de fin sont accessibles au bas des trois écrans.

Dans **Préparation**, choisir la source, connecter les capteurs, modifier le profil ou préparer une séance Tredict. **Démarrer** ouvre le cockpit. **Terminer** ouvre **Historique**, avec le bilan des cinq dernières sorties, le ressenti et la synchronisation.

Le circuit conserve son tracé de 691 m. Les nouveaux portiques sont placés à l’avance et le cycliste anime ses jambes à la cadence reçue. Le ciel et les matériaux sont calculés localement. Les polices Barlow et Barlow Condensed sont incluses sous licence OFL. La mise à niveau depuis la 0.3.0 utilise le même schéma SQLite.

### Vérifications de l’interface

Sur le poste de développement, les 67 tests xUnit passent. Une sortie simulée en 1920 × 1080 a permis de vérifier les écrans de préparation, de pilotage et d’historique, les deux caméras, le réglage de l’intensité, la pause et la fin. Sur 600 images en séance avec la RTX 4060 Ti, la médiane des intervalles entre images était de 16,67 ms et le 95e centile de 16,68 ms. La fluidité de cette révision sur l’Arc A380 et la lisibilité à la distance réelle du guidon restent à apprécier sur le PC du vélo. [Capture en séance](apercus/cockpit-0.3.1.png) · [Capture de préparation](apercus/preparation-0.3.1.png)

Le test de l’installateur a repris et terminé en 0.3.1 une activité ouverte dans la 0.3.0 installée, parcouru les nouvelles commandes et vérifié la mise en file hors ligne. Les 53 fichiers témoins ont conservé leur empreinte après désinstallation. La copie de l’installateur sur la clé a été vérifiée par SHA-256, `AAD0CE4489F74DFE85538C74147252F45C92D5AC6EF9ADEC3D8C0555208F40DC`.

## Sur le PC du vélo

1. Installer la mise à jour par-dessus la 0.2.1, puis ouvrir le raccourci Bureau. Dans **Profil cycliste**, enregistrer la FTP et la masse. Le schéma SQLite 3 sauvegarde la base de la 0.2.1 avant la migration.
2. Pour un essai hors ligne, choisir **Home trainer simulé**, puis **Séance locale · 3 × 10 min** et **Préparer la séance**. Les trois efforts durent chacun dix minutes à 85 % de la FTP, avec deux minutes de récupération entre les efforts. Le graphique et la liste affichent le déroulé avant le départ.
3. Pour une séance personnelle, ouvrir **Calendrier Tredict**, saisir sur ce PC un jeton personnel avec accès au calendrier (`activityRead`), puis cliquer sur **Enregistrer le jeton**. Choisir la date de départ, **Charger 3 semaines**, sélectionner une séance et cliquer sur **Préparer la séance**. Une séance préparée porte la mention **hors ligne** et reste disponible après redémarrage. Le jeton est chiffré par Windows pour cet utilisateur.
4. Choisir le Tacx et la ceinture ou le simulateur. Cliquer sur **Démarrer**. Le circuit présente une boucle d’environ 691 m, avec un relief de −3,6 % à +3,6 %. Le bouton de caméra alterne vue guidon et vue arrière. Les km/h du circuit et les km/h du capteur ont des sources différentes.
5. Pour laisser le Tacx suivre les intervalles en watts, pédaler régulièrement et cliquer sur **Activer la puissance ERG**. Les boutons **−1 %** et **+1 %** ajustent la cible de la séance entre 75 et 125 %. L’affichage donne le temps ou la distance restante et l’étape suivante. **Arrêter l’ERG** permet de continuer la séance avec la main sur l’effort. Après une coupure, cliquer sur **Reprendre**, puis réactiver l’ERG si souhaité. Quand le dernier intervalle est terminé, on peut continuer en sortie libre ou terminer.
6. Pour tester la pente du Tacx, préparer **Sortie libre**, démarrer puis cliquer sur **Suivre la pente du circuit**. Cette commande apparaît si le trainer annonce les capacités requises. La pente physique est bornée à ±2 % et évolue de 0,10 point par seconde. La pente virtuelle du circuit reste entière en ERG et en sortie libre. **Arrêter la pente**, **Pause** et **Terminer** demandent l’arrêt. En cas d’arrêt non confirmé, cesser de pédaler et vérifier le frein sur place.
7. Après **Terminer**, sélectionner la sortie au bas de l’écran, choisir un ressenti de 1 à 10 et cliquer sur **Enregistrer le ressenti** ou directement **Synchroniser cette sortie**. L’envoi utilise le droit d’upload du jeton. L’application conserve le FIT en local et réessaie pendant qu’elle est ouverte si Internet revient. **Synchronisée** signifie que Tredict a retourné un identifiant. En cas de refus d’autorisation, corriger le jeton, puis cliquer à nouveau sur la synchronisation.

## Décisions et critères

| Fonction | Critère |
|---|---|
| Séance | La FTP est figée à la préparation. Les répétitions par nombre se développent en étapes temporelles ou de distance. Les cibles prises en charge comprennent plages de watts, % FTP, cadence et cible libre. Une zone numérotée sans bornes, une durée ouverte ou un type inconnu sont signalés avant le départ. |
| Progression | La base enregistre ensemble la mesure, la position et la progression. La pause suspend l’intervalle. La réouverture retrouve l’activité en pause. Le bilan compte les intervalles à cible de puissance avec au moins 80 % des secondes dans la plage ±10 %. |
| Envoi | Le bouton met un FIT immuable dans une file SQLite durable. Une réponse ambiguë de transport relance le même fichier avec temporisation. Une réponse `FILE_EXISTS` avec identifiant confirme la réception. Le ressenti est stocké localement et joint aux notes du fichier envoyé. Le contrat d’écriture consulté documente les notes. [API officielle Tredict](https://www.tredict.com/blog/oauth_docs/) |
| Circuit | Maillage original précalculé, boucle continue et deux caméras. La simulation intègre à pas de 1/30 s à chaque seconde enregistrée. Le rendu interpole la position. La gravité, le roulement et la traînée agissent en roue libre. La masse par défaut est 75 kg avant saisie du profil. |
| Commande physique | ERG et pente partagent le même canal FTMS et le même surveillant. Le premier ordre de pente est neutre. Le frein ne se réarme jamais à la reconnexion. La version propose la pente sur les trainers qui exposent à la fois le contrôle ERG compatible et la simulation FTMS. |

Sur le vélo, vérifier la réaction du frein pendant un changement d’étape, l’arrêt de la pente, les deux caméras et l’arrivée d’une seule activité dans le calendrier après une synchronisation hors ligne. Ces essais physiques et la fluidité sur le N100 sont à valider sur la cible.

## Vérifications du 6 décembre 2026

Compilation Windows et export Godot réussis, avec 67 tests xUnit réussis. Le 3 × 10 min simulé a été interrompu pendant le deuxième effort, rouvert à la même seconde et terminé. Le décodage du FIT retrouve 2 340 mesures, quatre événements de minuterie et une session. Les tests de transport couvrent les refus d’autorisation, le quota, une indisponibilité, un délai ambigu, le doublon reconnu par Tredict et les réponses inattendues.

Sur le poste de développement, une séance FIT en cache s’est ouverte sans jeton ni réseau requis et a affiché 160 W pour une plage de 75–85 % d’une FTP de 200 W. La saisie d’un jeton synthétique dans l’interface a produit un fichier chiffré par Windows. Les deux caméras ont été affichées en 1920 × 1080. Aucun envoi vers un compte Tredict réel ni pilotage du frein physique n’a été exécuté pour cette validation.

L’essai de l’installateur final a migré la sortie ouverte d’une 0.2.1 installée, vérifié la sauvegarde, repris et terminé la sortie, lancé un entraînement depuis l’écran installé et mis son FIT en file hors ligne. Après réinstallation et désinstallation, les 50 fichiers témoins avaient la même empreinte. L’installateur et la copie sur clé ont pour SHA-256 `17E7304F7CE4DC5EE906EE693B8327CA95F4BDAF58BA2666FEBA602598B3EA6C`.
