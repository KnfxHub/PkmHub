# Journal des modifications

Basé sur la version 0.15.5 d'un projet MIT de Falcomfr. Son historique est dans le dépôt d'origine.

## [Unreleased]

## [1.1.42] - 2026-12-28

### Modifié

- Event : le bouton actualiser efface aussi les notifications : la pastille rouge disparaît et les notifications quittent l'écran.

## [1.1.41] - 2026-12-28

### Corrigé

- Event : une annonce sans région n'affiche plus de parenthèses vides « () » après son lieu.

## [1.1.40] - 2026-12-28

### Corrigé

- Barre du haut : passer la souris d'un onglet à l'autre ne les fait plus se chevaucher. Le nom d'un onglet s'affiche maintenant tout de suite dans une bulle sous lui, sans élargir l'onglet.

## [1.1.39] - 2026-12-28

### Modifié

- Fenêtre flottante de l'Event : un petit bouton d'actualisation dans sa barre, plus d'angle blanc dans le coin (elle se redimensionne toujours par là), et le pointeur normal pendant qu'on la déplace.

## [1.1.38] - 2026-12-28

### Ajouté

- Event : un bouton ouvre les annonces dans une petite fenêtre flottante, gardée au-dessus du jeu, que tu places et redimensionnes où tu veux. Elle montre les essaims et les alphas quel que soit l'onglet ouvert, et revient au lancement suivant si elle était ouverte.

## [1.1.37] - 2026-12-25

### Modifié

- Barre du haut : survoler un onglet affiche son nom, comme sur l'onglet choisi. Le menu « … » est redessiné : chaque outil avec son icône dans un carré teinté et une courte explication.

### Corrigé

- Appareils : après avoir renommé un compte, Entrée, Échap ou un clic ailleurs termine la modification ; le curseur ne reste plus dans le champ jusqu'au changement d'onglet.

## [1.1.36] - 2026-12-25

### Modifié

- Barre du haut : nouvelles icônes au trait, onglets regroupés dans un même cadre, celui sélectionné en couleur d'accent.

## [1.1.35] - 2026-12-25

### Modifié

- Barre du haut : le nom de la page ouverte s'affiche maintenant dans son onglet, à côté de l'icône, au lieu d'après les onglets.

## [1.1.34] - 2026-12-25

### Modifié

- Barre du haut : les onglets sont des icônes, avec le nom de la page ouverte à côté. À droite, l'ampoule générale et un menu « … » qui contient le test de performance et l'optimisation, sur toutes les pages.

## [1.1.33] - 2026-12-25

### Modifié

- Tablettes : le premier jeu après le lancement de PkmHub réveille de nouveau la tablette trois secondes, pour laisser au jeu le temps de s'afficher.

## [1.1.32] - 2026-12-25

### Modifié

- Tablettes : fermer leurs fenêtres de jeu n'allume plus leurs écrans, même un instant : la tablette reste éveillée écran éteint, et le jeu suivant s'ouvre sans la réveiller. Seul le premier jeu après le lancement de PkmHub réveille la tablette, environ une seconde au lieu de trois.

## [1.1.31] - 2026-12-25

### Corrigé

- Tablettes : à la fermeture de la dernière fenêtre de jeu d'une tablette, son écran reste éteint au lieu de se rallumer, ce qui laissait parfois l'une d'elles noire. Un écran allumé avec l'ampoule avant la fermeture reste allumé.

## [1.1.30] - 2026-12-25

### Corrigé

- Test de performance : une tablette de 2 Go sous Android 11 qui ne fait tourner qu'un jeu n'est plus signalée comme ayant la mémoire saturée.

## [1.1.29] - 2026-12-25

### Corrigé

- Tablettes : une fenêtre de jeu ouverte sur une tablette en veille ne reste plus noire. La tablette est réveillée quelques secondes à l'ouverture de la fenêtre, puis son écran se rééteint. Les écrans ne s'allument plus au lancement de PkmHub.

## [1.1.28] - 2026-12-25

### Corrigé

- Tablettes : une fenêtre ne reste plus noire au lancement parce que sa tablette est verrouillée. PkmHub réveille chaque tablette en veille quelques secondes, retire l'écran de verrouillage par glissement, puis rééteint son écran.

## [1.1.27] - 2026-12-25

### Modifié

- Tablettes : leurs écrans restent éteints au lancement de PkmHub, au lieu de s'allumer puis de s'éteindre au bout d'une minute. L'ampoule les allume quand tu veux.

## [1.1.26] - 2026-12-24

### Modifié

- Mises à jour : PkmHub cherche une nouvelle version quelques secondes après le lancement, puis toutes les heures, au lieu d'attendre une minute puis six heures.

## [1.1.25] - 2026-12-23

### Ajouté

- Réglages d'image : « Décoder la vidéo sur le processeur », pour une fenêtre qui devient parfois toute verte.

## [1.1.24] - 2026-12-23

### Ajouté

- Réglages : un bouton « Rechercher des mises à jour », pour chercher une nouvelle version tout de suite au lieu d'attendre.

### Corrigé

- Mises à jour : la nouvelle version en attente et l'ancienne mise de côté sont désormais des fichiers cachés, au lieu d'un second PkmHub à l'icône blanche à côté du vrai.

## [1.1.23] - 2026-12-23

### Ajouté

- Journal : les avertissements et erreurs de scrcpy (vidéo, décodage, liaison) sont désormais écrits dans le journal, pour trouver la cause d'une image qui devient verte.

## [1.1.22] - 2026-12-23

### Modifié

- Guide Terrakium mis à jour d'après les builds du 19/12/2026 de « Lucid Clay » : Hydrocanon pour le Clamiral de P3 au T3, Encore pour Jirachi au T3, Repos pour le Kaorine de P4 au T5, et mention d'Explosion.
- Réglages : « Lancer PokeMMO » et le cadenas de PokeMMO PC sont retirés ; ils sont sur la carte PokeMMO PC de la page Appareils.
- Appareils : un cadenas sur la ligne de chaque tablette, le même que dans la barre de titre de sa fenêtre.

## [1.1.21] - 2026-12-17

### Ajouté

- Appareils : une carte PokeMMO PC en haut de la liste, avec son état, son cadenas et un bouton pour le lancer ou le fermer.

### Modifié

- Appareils : cartes des tablettes plus compactes ; le bouton « Tout lancer » du bas est retiré, chaque tablette et PokeMMO PC se lancent depuis leur carte.

## [1.1.20] - 2026-12-17

### Corrigé

- Une tablette agrandie par-dessus PokeMMO PC, remise en petit, revient à sa place au lieu d'aller sur le bord gauche.

## [1.1.19] - 2026-12-17

### Ajouté

- Fenêtres des tablettes : un cadenas dans la barre de titre, à côté de l'icône USB ou Wi-Fi ; ouvert, la fenêtre se déplace à la souris, refermé, elle revient à sa place.
- Agrandir une fenêtre de tablette (bouton carré) la met à la place et à la taille de PokeMMO PC, par-dessus ; l'agrandir de nouveau la remet où elle était. Sans PokeMMO PC ouvert, elle s'agrandit comme d'habitude.

## [1.1.18] - 2026-12-17

### Modifié

- Réglages : le cadre « Placement PokeMMO PC » est retiré (PokeMMO se place à la souris) ; son cadenas revient à côté de « Lancer PokeMMO ».

## [1.1.17] - 2026-12-17

### Modifié

- Event : quand un essaim ou un alpha disparaît (fini, ou retiré par le site), sa notification non lue disparaît aussi, de l'écran comme du compteur.
- En-tête : « by Knifx » à côté de PkmHub, à la place de « pour Android ».

## [1.1.16] - 2026-12-17

### Modifié

- Réglages : PokeMMO PC a son propre cadre de placement (cadenas et pas, déplacer, taille ; la position gardée s'affiche au survol du cadenas), à part des tablettes ; les outils des tablettes sont centrés.
- Capture : l'onglet garde la taille des autres tant qu'aucun Pokémon n'est choisi, s'agrandit quand les taux des Poké Balls s'affichent et se réduit à la remise à zéro.

## [1.1.14] - 2026-12-17

### Ajouté

- Appareils : un crayon à côté de chaque tablette permet de lui donner le nom de ton choix.

### Modifié

- Réglages : « Au lancement de PkmHub » et PokeMMO PC sont réunis dans un seul cadre .
- Placement fenêtre : deux colonnes, PokeMMO PC à gauche (cadenas, flèches de déplacement et de taille, pas à part) et les tablettes à droite comme avant ; l'onglet Réglages s'élargit pour les afficher.

## [1.1.13] - 2026-12-17

### Ajouté

- Réglages : « Au lancement de PkmHub » permet de cocher chaque tablette connectée et PokeMMO PC ; rien de coché, aucune fenêtre ne s'ouvre.

### Modifié

- PokeMMO PC : le cadenas seul garde la position (fermé, PokeMMO reste à sa place ; ouvert, il est libre) ; « Garder cette position », « Libérer » et « Caler à gauche des tablettes » sont retirés.

### Corrigé

- Le cadenas de PokeMMO PC paraissait ouvert au démarrage alors qu'il était fermé.

## [1.1.12] - 2026-12-12

### Modifié

- Ouvrir l'écran d'une tablette éteinte ne rallume plus son écran, comme quand un jeu se lance ; il reste éteint à la fermeture.

## [1.1.11] - 2026-12-12

### Ajouté

- Capture : une petite flèche à côté du choix du Pokémon remet tous les champs à zéro.

## [1.1.10] - 2026-12-12

### Corrigé

- Tablettes à l'écran éteint : le jeu est gardé éveillé, comme les applis ouvertes en passant. Une tablette sur batterie pouvait s'assoupir, et chaque clic arrivait en retard.

## [1.1.9] - 2026-12-11

### Modifié

- Tablettes : le clavier à l'écran d'Android ne s'affiche plus, ni dans les jeux ni sur l'écran de la tablette. Le clavier du PC est présenté comme un clavier branché et c'est lui qui écrit. L'option « Clavier physique simulé » disparaît : c'est désormais toujours le cas.

## [1.1.8] - 2026-11-29

### Modifié

- Un seul PokeMMO par tablette. PokeMMO n'autorise qu'un jeu par appareil et peut bannir pour falsification du client : le « + » ne propose plus de cloner le jeu sur un nouveau compte, un PokeMMO trouvé dans un deuxième profil n'est plus affiché (avec un message), et un deuxième PokeMMO n'est jamais lancé sur une tablette qui joue déjà.

### Ajouté

- Onglet « Capture » : choisis un Pokémon, ses PV, son statut, son niveau, le tour et le lieu du combat, et toutes les Balls de PokeMMO sont classées par chance de capture, avec le nombre de lancers pour 90 %.

## [1.1.7] - 2026-11-29

### Modifié

- L'appli s'appelle maintenant PkmHub : nom, icône, exécutable (PkmHub.exe), dossier de données (%LOCALAPPDATA%\PkmHub), projets et espaces de noms (`PkmHub.slnx`, `src/PkmHub.*`).
- Le dossier %LOCALAPPDATA%\KnfxHub est déplacé une fois sous le nouveau nom au premier lancement : réglages, appareils, profils et images suivent.
- Les versions déjà installées se mettent à jour comme avant : chaque version est aussi publiée sous l'ancien nom KnfxHub.exe.
- Le dépôt est maintenant github.com/KnfxHub/PkmHub. L'ancienne adresse redirige toujours.
- Les raccourcis « Knfx-Hub » du bureau et du menu Démarrer sont remplacés par des raccourcis « PkmHub », avec la nouvelle icône.

## [1.1.3] - 2026-11-29

### Corrigé

- Event : un seul alpha à la fois, comme dans le jeu. Une nouvelle annonce d'alpha remplace la précédente, qui était une erreur corrigée par le site. Une annonce retirée par le site disparaît aussi de l'onglet.

## [1.1.2] - 2026-11-28

### Corrigé

- Chaque onglet, dont les Réglages, s'ouvre en haut de sa page au lieu de garder la position de l'onglet précédent.

## [1.1.1] - 2026-11-28

### Modifié

- Baies : un clic sur le titre « Arrosage » ou « Prête » passe la colonne du temps restant à l'heure, et inversement. Le choix est gardé.
- Baies : « Prête dans : » sur deux lignes, comme « Arrosage dans : ».

## [1.1.0] - 2026-11-28

### Ajouté

- Baies : un lien vers PokeMMO Hub, d'où viennent les durées et les récoltes. Les sources sont aussi citées dans le README.
- Mises à jour automatiques depuis GitHub, avec une case dans les réglages pour les activer ou non. Décochée, l'appli dit seulement qu'une version existe.
- Baies : une colonne Arrosage avec un minuteur. En bleu, le temps avant de pouvoir arroser ; en orange, le temps qu'il reste pour arroser ; en rouge, en retard.
- Notifications : un clic droit les ferme comme lues, sans ouvrir l'onglet. Pour l'Event, le badge rouge baisse d'une annonce.
- Réglages, Event : trois cases Essaims, Alphas et Phénos. Une case décochée retire ses annonces de l'onglet Event et coupe ses notifications et son son.
- Réglages : un curseur de volume à côté de « Son activé », de 0 à 100 %, pour les sons de l'Event et des baies. Les baies sonnent aussi avec le son choisi pour l'Event, et non plus toujours avec Astérisque.
- Event : une notification en bas à droite de l'écran pour chaque nouvel essaim, alpha ou phéno, comme pour les baies ; un clic ouvre l'onglet Event. Le journal note aussi chaque lieu pas encore traduit (« Lieu à traduire »).
- Onglet Appareils : un compteur de session à côté de « Tout lancer », depuis l'ouverture de la première tablette. Il part de 0 min, continue tant qu'une fenêtre est ouverte et repart à zéro deux minutes après la dernière fermée. Après 1 minute de session, les écrans des tablettes s'éteignent l'un après l'autre, comme avec l'ampoule « Tous », une fois par session.

### Modifié

- Event : les essaims et les alphas viennent maintenant de pokemmotools.org. Plus de bot ni de clé Discord à régler : l'onglet marche tout seul, pour tous les joueurs. Les phénos sont retirés, et l'ancienne clé du bot est effacée des réglages.
- Le dépôt est maintenant github.com/KnfxHub/Knfx-Hub : mises à jour automatiques et bouton « Signaler un problème » actifs.
- Baies : les colonnes Arrosage et Prête affichent l'heure (arroser à partir de, prête à). Le compte à rebours qui défile passe dans l'infobulle.
- Les fenêtres des tablettes n'affichent plus le temps de jeu dans leur titre. La durée de chaque appareil reste sur sa ligne dans l'onglet Appareils.
- Event : les phénos sont en français (Tourbillons, Herbe mouvante, Poussières, Ombre · lieu · région), avec seulement le Pokémon possible, sa position, les CS et l'alerte « Suicidaire ». Grotte Cyclopéenne corrigée et quinze lieux d'Unys ajoutés. Un phéno s'efface 15 min après son ping, avec le temps restant affiché.
- Les projets, espaces de noms et fichiers s'appellent KnfxHub (`KnfxHub.slnx`, `src/KnfxHub.*`).

### Corrigé

- Session : le compteur avance et les écrans s'éteignent après 1 min même si l'appli est sur un autre onglet ou cachée.
- Baies : les gouttes se vident au rythme du jeu. Les 5 gouttes d'un arrosage durent jusqu'au prochain arrosage (12 ou 15 h), au lieu de plus de 17 h. Comme dans le jeu, 2 gouttes à la plantation et 5 juste après un arrosage.
- Fenêtre de problème : le bouton « Signaler un problème » est masqué tant que l'adresse du dépôt GitHub n'est pas réglée ; il ouvrait une page introuvable. Copier le rapport et ouvrir les journaux restent possibles.
- Event : une annonce postée deux fois (une ligne courte puis une carte) ne compte plus double sur la pastille et ne sonne qu'une fois, même quand la carte arrive à la lecture suivante.
- Event : quand Discord demande de ralentir, Knfx-Hub attend le délai indiqué avant de relire les salons.
- Event : enregistrer les réglages pendant une lecture ne peut plus faire planter l'appli ni ramener les annonces des anciens salons.

### Supprimé

- La prise en charge de l'iPhone et de l'iPad : leurs fenêtres, l'image HD et son pilote USB, le réglage `IosApp`, et le téléchargement de Python, uv et libusb qu'elle demandait. Knfx-Hub ne fonctionne plus qu'avec Android.
- Le service de mise à jour n'est plus chargé au démarrage sur PC, ni sa fenêtre des nouveautés.
- Les derniers restes du jeu du projet d'origine : textes, alerte batterie de ses applis compagnons, script d'icône, exemples des tests.

## [1.0.0] - 2026-11-25

Première version officielle de Knfx-Hub.

### Ajouté

- Barre du haut : Appareils, Guides, Baies et Event toujours visibles, un clic pour passer de l'un à l'autre. Dans un guide, un bouton « Tous les guides » fixe les remplace.
- Guides : la liste en tuiles, 3 par ligne, avec le lieu et le temps avant le rematch.
- Guides : six raids 6☆ traduits en français, tour par tour, avec les équipes P1 à P4, la cible de chaque attaque, les PV du boss et les points d'attention : Heatran, Cresselia, Meloetta, Cobaltium, Terrakium et Viridium.
- Raids : le boss au milieu, un allié de chaque côté, leurs fiches au survol ; un menu pour choisir l'Ad quand il change d'un combat à l'autre (Heatran, Terrakium, Viridium). L'Ad et les P choisis s'oublient après Vaincu, au retour ou à la fermeture.
- Raids : case « Vaincu » et temps avant le rematch en haut à droite ; la fenêtre ne s'agrandit que pour un raid.
- Gym Rerun 6 Pillars : ajouts du guide officiel, et passage automatique à l'arène suivante, centrée, quand une arène est cochée.
- Event : les essaims, alphas et phénos postés par Alphapedia sur ton serveur Discord, lus par ton bot toutes les 30 s ou à la demande, traduits en français : Pokémon, lieu, région, depuis quand, temps restant, ratio mâle/femelle et groupe d'œuf. Une annonce disparaît d'elle-même une fois finie.
- Event : un son à chaque nouvelle annonce, au choix parmi les sons de Windows ou un fichier à toi, et une pastille avec le nombre sur l'icône de Knfx-Hub dans la barre des tâches.
- Event : la clé du bot chiffrée pour ton compte Windows et jamais réaffichée.
- Tout lancer : un menu pour cocher les tablettes et PokeMMO PC à ouvrir, lancés un par un, puis remis à leur place.
- Bouton pour remettre la fenêtre à sa taille d'origine, sur la page Appareils.
- PokeMMO PC : mis à sa place dès que sa fenêtre apparaît, même sans tablette ouverte.
- Cadenas de place : une fenêtre de tablette verrouillée, et PokeMMO PC sous cadenas, ne se déplacent plus à la souris.
- Réglages : la clé du bot, les salons et le son de l'onglet Event se règlent avec le reste des réglages de l'appli.

### Modifié

- Chaque onglet descend jusqu'en bas de la fenêtre, avec la même marge que sur les côtés ; la barre du bas ne reste que sur Appareils.
- Baies : tableau centré, info-bulle d'arrosage sur les gouttes.
- La molette fait défiler la page partout ; un guide s'ouvre toujours en haut.
- Textes d'explication retirés ou passés en info-bulle.
- Journaux et sauvegarde des réglages nommés « knfxhub ».

### Supprimé

- Les mises à jour automatiques et l'écran des nouveautés : une nouvelle version arrive sous forme de zip.

## [0.1.0] - 2026-11-23

### Ajouté

- Onglet Fenêtres : le curseur de taille laisse la place à un cadenas de taille à côté de la liste des fenêtres : allumé, la fenêtre garde sa taille et ne peut plus qu'être déplacée.
- Un choix « Colonne / Fenêtre » au-dessus des flèches : déplacer toutes les fenêtres ouvertes, ou seulement celle choisie dans la liste.
- Une liste « Pas » (de 2 à 16 pixels) règle de combien chaque clic sur les flèches de déplacement bouge les fenêtres.
- Onglet Fenêtres : les boutons colonne sont à droite de la grille, avec en dessous des flèches qui déplacent toutes les fenêtres ouvertes ensemble, par petits pas.
- Onglet Fenêtres : « Colonne à gauche / à droite » aligne les fenêtres ouvertes contre un bord, avec un léger espace, chacune à sa taille.
- Onglet Fenêtres : « Redimensionner librement les fenêtres » sépare largeur et hauteur ; des bandes noires peuvent apparaître jusqu'à ce que la fenêtre soit relancée.
- Onglet Fenêtres : choisissez une fenêtre ouverte au-dessus de la grille de placement, puis cliquez une case pour placer cette fenêtre seule à cet endroit.
- Tant qu'une appli est ouverte sur un appareil, KnfxHub garde son Wi-Fi en mode faible latence : le jeu ne prend plus de retard écran éteint.
- Un bouton écran sur la ligne de chaque appareil affiche le vrai écran de l'appareil dans une fenêtre.
- KnfxHub met lui-même chaque appli ouverte à l'abri de l'économie d'énergie d'Android : l'alerte batterie ne demande plus de réglage à la main sur la plupart des tablettes.
- Un bouton marche/arrêt sur la ligne de chaque appareil éteint l'appareil lui-même, après confirmation.
- La fenêtre se redimensionne depuis n'importe quel bord ou coin, et le logo de son en-tête est plus grand.
- L'ampoule de l'écran est rangée avec les boutons de l'appareil.
- L'icône de chaque appli s'affiche sur sa ligne pour bien plus d'applis : d'autres noms d'icône, les dossiers « drawable » et les images WebP sont maintenant lus.
- Une ampoule (allumée ou éteinte) pour l'écran est toujours sur la ligne d'un appareil, même sans fenêtre ouverte : la tablette se met alors en veille ou se réveille.
- Des flèches haut et bas sur la ligne de chaque appareil le déplacent dans la liste, avec tous ses comptes.
- N'importe quelle application Android peut être affichée : cochez-la dans la liste « + » d'un téléphone, sur n'importe quel profil.
- Application principale facultative (réglage `PackageName`), retrouvée seule sur tous les profils.

### Modifié

- L'ampoule lit le vrai écran de la tablette : verrouillée par son bouton ou par un double tap, elle s'affiche éteinte et la rallume ; rallumée à la main, elle propose de l'éteindre.
- L'ampoule garde l'écran allumé grâce au réglage « rester activé » d'Android : il ne se rééteint plus sur l'écran de verrouillage au bout de dix secondes. Le réglage est remis comme avant en éteignant avec l'ampoule et en quittant.
- Après un allumage par l'ampoule, KnfxHub ne garde plus l'écran allumé une minute à coups de réveil, ce qui annulait un appui sur le bouton de la tablette. L'option d'extinction automatique précise qu'on peut la décocher pour n'utiliser que l'ampoule.
- En quittant, chaque tablette dont KnfxHub avait éteint l'écran est vraiment rallumée : l'une d'elles pouvait rester noire.
- Renommé KnfxHub : nom, dossier de données (%LOCALAPPDATA%\KnfxHub) et exécutable (KnfxHub.exe).

### Supprimé

- Tout ce qui était propre au jeu du projet d'origine : ses guides, ses outils web et ses applis compagnons.
- Les liens vers le Discord, le site et le canal de mise à jour d'origine.
