# Hublot

Des modules visuels pour Windows, au plus près du **Fluent Design** de Windows 11 — un genre de
« PowerToys visuel » : léger, fluide, et chaque module s'active ou se désactive dans ses **paramètres**.

| Module | Ce qu'il affiche |
|---|---|
| **Appareils sans fil** | Nom, état et batterie des appareils Bluetooth, des récepteurs USB Logitech et des manettes (Xbox, ou sur dongle 2,4 GHz), à chaque connexion / déconnexion ; alertes de batterie. |
| **Lecture en cours** | Pochette, titre, artiste et application à chaque nouveau morceau, avec précédent, lecture / pause et suivant. |
| **Périphériques USB** | Nom et état de chaque périphérique USB branché / débranché ; pour les clés, disques et cartes mémoire, espace utilisé et restant avec une jauge. |
| **Écrans** | Nom réel, connectique (HDMI, DisplayPort, VGA, USB-C…) et résolution d'un écran branché ou débranché. |
| **Alimentation** | Nom du PC et charge de la batterie quand le PC portable est branché sur secteur ou débranché (en charge, autonomie restante). |
| **Caféine** | Empêche la mise en veille : indéfiniment, pendant une durée choisie, ou jusqu'à la mise en veille, la veille prolongée ou l'extinction programmée du PC. Une tasse dans la zone de notification. Désactivé par défaut. |
| **Transferts de fichiers** | Les copies de l'Explorateur dans une carte déplaçable : source, destination, progression, vitesse et graphique, temps restant, pause, annulation, conflits de noms. Désactivé par défaut. |

## Installation

Double-cliquez sur **`Hublot-Setup.exe`** puis sur *Installer* : installation pour votre compte, sans
droits administrateur. Relancer le même fichier met à jour Hublot ; une installation de WinTooth
(nom précédent) est remplacée et ses réglages repris. Désinstallation : *Paramètres Windows ›
Applications › Applications installées › Hublot* ; une case permet de **conserver ses paramètres** (cochée
par défaut) pour une prochaine installation.

Depuis les sources : `.\build.ps1` (SDK .NET 10) → `dist\Hublot-Setup.exe`, copié aussi dans
`C:\Projets Claude\MAJ Projet Hublot\` avec `version.txt`.

## Utilisation

L'icône de Hublot (un hublot à rivets, la mer derrière la vitre, aux couleurs d'accentuation de Windows) vit dans la zone de notification :

- **survol** (un court instant, un simple passage de souris n'ouvre rien) : une carte au-dessus de
  l'icône réunit la lecture en cours (avec lecture / pause et suivant) et les appareils connectés avec
  leur batterie (option : aussi les trois derniers déconnectés) ; elle reste ouverte tant que la
  souris est dessus ;
- **clic** ou **Ctrl + Alt + B** (modifiable) : une carte par élément, empilées en coin ou côte à côte au centre ;
- **clic droit** : *Appareils et lecture en cours*, *Écrans connectés* (s'il y a plus d'un écran), *Paramètres…*, *Quitter*.

Un **clic droit sur une popup** propose *Paramètres de ce popup…* (la page du module dans les
paramètres) et *Fermer*.

## Lecture en cours : ce qu'il faut savoir

- Les médias pris en charge sont ceux **déclarés à Windows** (les mêmes que les touches multimédias du
  clavier) : Spotify, navigateurs (YouTube, YouTube Music, Deezer…), Lecteur multimédia, VLC…
  Une application qui joue du son sans se déclarer (certains jeux, Discord) n'apparaît pas.
- Un popup par **nouveau titre en lecture**, une fois les informations stables (pas de doublon, pas de
  popup pour les aperçus au survol des miniatures YouTube). Pas de popup pour une pause, ni (option)
  quand l'application qui joue est au premier plan.
- **Plateformes musicales uniquement** (activé par défaut) : seules les grandes plateformes déclenchent
  le lecteur — Spotify, Deezer, Apple Music, iTunes, Amazon Music, YouTube Music, TIDAL,
  Qobuz, SoundCloud, Pandora, Napster — en application ou dans le navigateur. Windows ne donne pas
  l'adresse du site joué dans un navigateur ; Hublot y retient les onglets **avec album** : YouTube Music,
  Spotify, Deezer ou Apple Music indiquent l'album, YouTube ou Netflix non. Les vidéos, les autres
  applications (WhatsApp, Teams, VLC, Lecteur multimédia…) et les radios web sont donc écartées.
- Chaque application a un mode dans les paramètres : *Par défaut* (suit « Plateformes musicales
  uniquement »), *Tout afficher* (radio web dans Chrome, VLC… — mais aussi ses vidéos) ou *Masquer*.
  Windows identifie le navigateur, pas l'onglet : le choix vaut pour tous les sites de ce navigateur.
  Microsoft Teams (appels, réunions) est masqué par défaut.
- **Un seul lecteur** : il s'affiche le temps d'une notification à chaque titre (options : aussi à la
  reprise, aussi à la mise en pause), toujours au même emplacement. On le **déplace à la souris** : il suit
  le pointeur, y compris vers un autre écran, puis se cale sur l'emplacement le plus proche (coins, haut ou
  bas au centre) ; l'emplacement et l'écran sont retenus. C'est le seul moyen de le placer.
- **Lecteur permanent** : le **raccourci clavier** (Ctrl + Alt + P par défaut) garde le lecteur affiché en
  permanence, ou le masque ; Hublot s'en souvient, même après un redémarrage. Il est effacé en fondu pendant
  un plein écran ; un clic dessus le ferme jusqu'au titre suivant, ou le masque comme le raccourci (option
  « Le clic masque jusqu'au raccourci »). Sans raccourci actif, pas de lecteur permanent.
- **Progression du titre** (temps écoulé, barre, durée — si l'application la communique).
- **Progression cliquable** (avec la progression) : un clic sur la barre avance ou recule dans le titre,
  si l'application l'accepte ; au survol, la barre s'épaissit et indique le temps visé.
- **Icône de la source cliquable** (activé par défaut) : un clic sur l'icône de l'application, en haut à droite de
  la carte, ouvre l'application (sa fenêtre passe au premier plan ; pour un navigateur, sa dernière fenêtre) ;
  un second clic, l'application étant au premier plan, la réduit.
- **Couleurs de la pochette** (activé par défaut) : la carte prend une teinte tirée de la pochette, et le
  bouton lecture / pause et la progression sa couleur dominante, à la manière de Material You. Une pochette
  en noir et blanc garde les couleurs de Windows.
- Les notifications de Windows (Teams, Messages, Outlook…) s'affichent toujours **au-dessus** des
  popups de Hublot : Windows les place dans une couche réservée au système. Elles apparaissent en bas à
  droite, et recouvrent le lecteur s'il s'y trouve, le temps de leur affichage. Pour éviter ce
  chevauchement, faites glisser le lecteur dans un autre coin.
- « Pas de popup si l'application est au premier plan » ne concerne jamais un onglet de navigateur
  (Windows ne dit pas quel onglet joue) : la popup s'affiche devant Chrome, sauf en plein écran.

## Périphériques USB : ce qu'il faut savoir

- Le nom affiché est celui que le périphérique annonce (« HD Pro Webcam C920 »), ou pour un stockage
- « Retirer le périphérique en toute sécurité » : pas de popup (option, activée), Windows affiche déjà
  la sienne. Par défaut, aucune popup en plein écran ; USB et Alimentation peuvent passer par-dessus (option).
  celui du volume, comme dans l'Explorateur : « KINGSTON (E:) ».
- L'espace s'affiche dès que Windows a monté le volume (une à deux secondes après le branchement) ;
  la jauge passe à l'orange au-delà de 90 % d'occupation, au rouge au-delà de 97 %.
- Les concentrateurs (hubs), les périphériques déjà branchés au lancement et les ré-énumérations
  éclair (moins de 2 s) ne déclenchent pas de popup. Option « uniquement les stockages ».

## Alimentation : ce qu'il faut savoir

- Uniquement sur un PC portable (avec batterie) ; sur un PC fixe, le module ne fait rien.
- Le nom affiché est celui de *Paramètres › Système › Informations système* (nom de l'appareil).
- Options : popup quand la charge atteint un niveau sur secteur (80 % par défaut, activé) et quand
  elle descend sous un seuil sur batterie (20 % par défaut, désactivé). Une alerte par franchissement.
- Un débranchement de moins d'une seconde (câble mal enfoncé) ne déclenche rien. L'autonomie
  restante s'affiche quand Windows l'a déjà estimée (souvent pas dans les premières secondes).

## Caféine : ce qu'il faut savoir

- Une **tasse** dans la zone de notification, aux couleurs d'accentuation de Windows, à côté de l'icône
  de Hublot. **Clic** : active / désactive (actif indéfiniment). À l'activation, la tasse se remplit puis
  deux volutes de fumée s'en échappent (la tasse s'abaisse un instant pour leur laisser la place).
- **Clic droit** : *Actif indéfiniment*, *Maintenir actif pendant* (15 min à 8 h, ou *Autre durée…*),
  *Mettre en veille dans*, *Mettre en veille prolongée dans* et *Éteindre le PC dans* (15 min à 4 h, ou *Autre durée…*), *Désactiver le mode Caféine*, *Garder l'écran
  allumé*, *Paramètres de Caféine…*.
- **Durée** : la tasse se vide au fil du temps (pleine, à moitié, vide), puis Caféine se désactive et Windows
  reprend sa mise en veille habituelle. **Extinction programmée** : la tasse est orange ; à l'échéance,
  Windows s'éteint après un dernier délai d'une minute (popup cliquable pour annuler). **Mise en veille
  programmée** : la tasse est violette ; à l'échéance, une popup compte les dernières secondes (clic : annuler)
  puis le PC se met en veille. **Veille prolongée programmée** : la tasse est bleu nuit, même déroulement, puis le
  PC se met en veille prolongée. Grisé dans le menu si la veille prolongée est désactivée dans Windows
  (`powercfg /h on` pour l'activer, en administrateur) ; si Windows la refuse quand même, le PC se met en veille.
- **Survol** de la tasse : temps restant, avec un anneau qui se vide.
- **Popup d'avertissement** quelques minutes avant la fin (5 par défaut, réglable) : un clic prolonge de
  30 min, ou annule la mise en veille ou l'extinction.
- **Garder l'écran allumé** (activé par défaut) : sinon, l'écran peut s'éteindre, le PC ne se met pas en veille.
- **Raccourcis clavier** (désactivés par défaut) pour chaque mode : Ctrl + Alt + Maj + K (indéfiniment),
  T (durée par défaut, 1 h), V (mise en veille), H (veille prolongée), E (extinction), X (désactiver).
- Caféine ne modifie aucun réglage d'alimentation de Windows : quitter Hublot rend la main à Windows.

## Transferts de fichiers : ce qu'il faut savoir

- Quand Windows affiche sa fenêtre de copie (copie, déplacement, suppression dans l'Explorateur), une **carte**
  la reprend : opération, source → destination, pourcentage, **vitesse et son graphique**, fichier en cours,
  temps et éléments restants. Plusieurs transferts : une section chacun (trois au plus). Les chiffres sont ceux
  de Windows, vitesse comprise.
- **Glisser** la carte la déplace (coins, haut ou bas au centre, autre écran) ; Hublot retient l'emplacement
  (en haut à droite par défaut).
- **Boutons** pause / reprise et annuler (désactivables). **Clic** sur la carte : la fenêtre de Windows au
  premier plan. **Clic droit › Fermer** : masquée jusqu'au prochain transfert, ou jusqu'au **raccourci
  Ctrl + Alt + T**, qui la réaffiche (ou la masque ; modifiable dans les paramètres).
- **Conflit de noms** : la carte passe en ambre et propose les choix de Windows (*Remplacer*, *Ignorer*, *Me
  laisser décider*). En pause : ambre aussi ; terminé : vert, quelques secondes.
- La fenêtre de Windows reste affichée : Hublot la lit (UI Automation) sans la remplacer. En mode *Moins de
  détails*, Hublot l'agrandit une fois pour lire le nom, le temps et les éléments restants (option).
- **Seulement les gros transferts** (activé par défaut) : la carte n'apparaît que pour une opération d'au moins
  10 Go (seuil réglable). La taille est celle annoncée par Windows ; tant qu'il la calcule, la carte attend. Le
  raccourci Ctrl + Alt + T affiche quand même les petites opérations.
- Aucune lecture sans transfert : Hublot est prévenu par Windows quand la fenêtre de copie s'affiche.

## Écrans, démarrage, claviers en veille

- **Écran des popups** (Apparence) : écran principal, écran de la souris, ou un écran précis. Le lecteur,
  lui, se place sur un autre écran en l'y faisant glisser. Le bouton *Identifier* affiche le numéro de chaque
  écran. Un écran choisi puis débranché : retour à l'écran principal.
- **Module Écrans** : popup au branchement / débranchement d'un écran. Jamais au lancement de Windows ou
  de Hublot, ni quand un écran se rallume (veille des écrans, sortie de veille du PC).
- **Aucun popup au lancement** : quel que soit le module, rien ne s'affiche pendant la minute qui suit le
  démarrage de Windows (10 s si Hublot est lancé à la main).
- **Claviers en veille** (MX Keys…) : ils se déconnectent après quelques minutes sans être touchés et se
  reconnectent au premier appui. Ces déconnexions et reconnexions (dans les 30 min) n'affichent rien ;
  option dans *Notifications d'appareils*. **Souris** : option séparée, désactivée par défaut — une souris
  éteinte puis rallumée (Pebble…) ne se distingue pas d'une souris qui se réveille.
- **Appareil appairé de nouveau** (supprimé puis remis dans Windows) : il reprend son entrée (type,
  sourdine) au lieu d'apparaître en double ; les doublons déjà présents disparaissent au lancement.
- **Dongles Logitech** : au branchement du récepteur, c'est la carte de l'appareil relié (nom, batterie)
  qui s'affiche ; celle du récepteur (« récepteur sans fil ») seulement si aucun appareil ne s'annonce.

## Paramètres

Les mises à jour conservent tous les réglages : ils sont rangés dans `%LocalAppData%\Hublot\`, hors du
dossier d'installation, et l'installateur n'y touche pas (la désinstallation les supprime, sauf si l'on
choisit de les conserver).

### Changer de PC

1. Sur l'ancien PC : *Paramètres › À propos › Ouvrir le dossier des paramètres*, puis copier
   **`settings.ini`** (clé USB, OneDrive…). Ce fichier contient tous les réglages : apparence,
   emplacements, options de chaque module, raccourcis, applications exclues ou « Tout afficher ».
2. Sur le nouveau PC : installer Hublot, puis le quitter (clic droit sur l'icône › *Quitter*).
3. Ouvrir le même dossier (ou taper `%LocalAppData%\Hublot` dans l'Explorateur), y coller `settings.ini`
   en remplaçant l'existant, puis relancer Hublot depuis le menu Démarrer.

Les autres fichiers du dossier ne sont pas à copier : `devices.tsv` (appareils vus, dont la sourdine
dépend d'identifiants propres à chaque PC) et `media-apps.tsv` se reconstituent tout seuls.

Quand un module est désactivé, ses réglages sont grisés et inactifs, avec un bandeau qui le rappelle.

*Accueil* (modules), *Général* (démarrage, durée, clic, raccourci, survol, plein écran), *Apparence*
(emplacement, Acrylique / Mica / Uni, thème, taille, animation ; par défaut : en bas au centre,
Acrylique teinté à 50 %), puis une page par module.
Mises à jour : Hublot vérifie chaque jour s'une nouvelle version est publiée sur GitHub et la propose
(*Paramètres › À propos*). Chaque réglage s'applique immédiatement. Langue : celle de Windows (français ou anglais), ou forcée dans
*Général › Langue*. Fichiers : `%LocalAppData%\Hublot\`. La fenêtre s'ouvre à la
taille de l'écran (portables) et, étroite, réduit son menu aux icônes.

## Consommation

Mesurée au repos sur Windows 11, les deux modules actifs : ~3 Mo de mémoire dans le Gestionnaire des
tâches, 0 % de CPU. Tout est événementiel ; un module désactivé ne démarre pas.

## Diagnostic

Option *Journal de diagnostic* (Paramètres › À propos), ou `Hublot.exe --log` : journal dans
`%LocalAppData%\Hublot\log.txt` (1 Mo au plus, l'ancien devient `log.old.txt`). Autres diagnostics :
`Hublot.exe --gamepads fichier.txt` (manettes vues par Windows), `--audio fichier.txt` (sorties et entrées audio).
