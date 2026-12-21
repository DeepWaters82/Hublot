# CLAUDE.md — Hublot

« PowerToys visuel » pour Windows : modules activables, Fluent Design, animations fluides.
Successeur de WinTooth / Bluetooth Popup (dossier `../BluetoothPopup/`, figé). Documentation
utilisateur : [`LISEZMOI.md`](LISEZMOI.md). Règle n° 1 : **le service doit rester le plus léger possible**.

| Projet | Exe | Techno | Rôle |
|---|---|---|---|
| `src/Hublot` | `Hublot.exe` | C# .NET 10, **Win32 pur**, trimmé | service résident : icône, popup, modules |
| `src/Hublot.Core` | `HublotCore.exe` | WPF .NET 10, thème Fluent | hub (modules, réglages) **et** installateur |

**« Core » n'apparaît que dans le nom du processus / de l'exe** (`HublotCore.exe`, projet `Hublot.Core`).
L'interface dit « Hublot » ou « Paramètres » : titre de fenêtre, menu de l'icône, pied du survol,
raccourci du menu Démarrer (`Hublot.lnk` ; l'ancien `Hublot Core.lnk` est supprimé à l'installation),
métadonnées de l'exe. L'instance déjà ouverte est retrouvée par processus, pas par titre.

Livrable : `dist\Hublot-Setup.exe` (= Hublot Core avec le service embarqué), recopié par `build.ps1`
dans `C:\Projets Claude\MAJ Projet Hublot\` avec `version.txt`. Distribution publique : GitHub Releases
(voir « Publication GitHub et mises à jour ») ; paquet Microsoft Store : `build-store.ps1`.

## Compiler

```powershell
.\build.ps1                                 # -> dist\Hublot-Setup.exe + dépôt dans MAJ Projet Hublot
dotnet build src\Hublot ; dotnet build src\Hublot.Core
Hublot.exe --snapshot <dossier>             # PNG des cartes de chaque module (clair / sombre)
Hublot.exe --snapshot <dossier> 1.15        # idem à une autre échelle (1.15 = 100 % DPI, taille Grande)
Hublot.exe --icons <fichier.png>            # planche du logo ; --write-ico src\Hublot\app.ico
Hublot.exe --log [--demo | --demo-list]     # journal %LocalAppData%\Hublot\log.txt
```

## Architecture du service

```
src/Hublot/
  Program.cs, App.cs   point d'entrée ; App = hôte (IHost) : icône, raccourci, popup, plein écran, modules
  Common/              Settings, DeviceStore, MediaStore (partagés avec Hublot Core), Log, Memory, Autostart
  Shell/               moteur partagé, sans connaissance des modules :
                       Popup (1..N cartes, placement, entrée/sortie), CardContent / HoverRow / HoverCard,
                       PopupSurface → LayeredSurface | BackdropSurface, Canvas (DIB + GDI+), Theme,
                       Easing, Glyphs, TrayIcon, TrayIconRenderer (logo), NativeWindow, MessageCard
  Modules/
    Module.cs          contrat Module + IHost
    Bluetooth/         BluetoothModule (règles), DeviceCard / DeviceRow, sources (PnP, Logitech HID++, Xbox)
    NowPlaying/        NowPlayingModule (sessions média), MediaCard / MediaRow, CoverLoader, MediaApps
    Usb/               UsbModule (périphériques + volumes), UsbCard / UsbRow, Volumes (API Win32)
    Power/             PowerModule (secteur / batterie), PowerCard, PowerState
    Screens/           DisplayModule (écrans branchés / débranchés), DisplayCard
    Caffeine/          CaffeineModule (anti-veille, extinction programmée), CaffeineTray, CaffeineCard
    Transfers/         TransfersModule (copies de l'Explorateur), TransferReader (UI Automation), TransferCard
  Interop/             P/Invoke (LibraryImport)
```

- **Un seul processus, un seul thread UI** (boucle `GetMessage`). Tous les modules sont intégrés ;
  `App.SyncModules` démarre / arrête selon `Settings.Module*` (un module arrêté ne coûte rien).
  Pas de processus par module, pas de DLL chargées à chaud : ce serait contraire à la légèreté
  (un runtime par processus, pas de trimming possible).
- **Contrat de carte** (`Shell/CardContent.cs`) : `Key` (remplacement sur place), `Width`/`Height`
  (DIP), `Begin`/`ContinueFrom` (animations internes), `Draw(CardContext)`, `IsAnimating`,
  `HitTest`/`Click` (parties cliquables ; `Click` renvoie « fermer ? »). Le Shell fait le reste.
- **Hôte** (`IHost`) : `Notify` (règle plein écran puis affichage ; remplace la carte d'événement
  visible si même taille), `Update` (même clé, sans rejouer), `Post` (vers le thread UI),
  `OpenCore`, `OpenUri`. Les règles propres à un module (sourdine, démarrage, doublons…) restent
  dans le module.
- Survol de l'icône : `HoverCard` réunit les `HoverRow` de tous les modules + pied « Hublot Core ».
  Parties : index de ligne × 100 + partie de la ligne.
  Ouverture `HoverDelayMs` (450 ms) après `NIN_POPUPOPEN`, annulée par `NIN_POPUPCLOSE` (passages de
  souris). Appareils déconnectés : option `HoverShowDisconnected` (désactivée par défaut).
- Hublot Core : taille d'ouverture bornée à la zone de travail de l'écran sous la souris
  (`Native.WorkAreaAtCursor`) ; sous 860 DIP de large, menu réduit aux icônes (`UpdateCompactLayout`).
- Carte média : lecture / pause dessinés en vectoriel (`MediaCard.DrawPlayPause`, triangle centré
  optiquement) — le glyphe Segoe « Play » n'est pas centré dans son cadratin. Pas d'animation de pochette.
- Cartes d'appareils (Bluetooth, USB, alimentation) : **aucune animation interne** (demande utilisateur) —
  ni rebond de tuile, ni jauge qui se remplit, ni pourcentage qui défile ; seule l'entrée / sortie de la carte.
- Messages de Hublot Core → service : `Hublot.SettingsChanged`, `Hublot.Preview`
  (wParam 0 = carte d'appareil, 1 = liste, 2 = lecture en cours, 3 = USB, 4 = alimentation, 5 = écrans, 7 = Caféine,
  8 = transferts), fenêtre `Hublot.Host`.

## Module « Lecture en cours »

- API : `GlobalSystemMediaTransportControlsSessionManager` (sessions déclarées à Windows) ;
  événements `SessionsChanged`, `MediaPropertiesChanged`, `PlaybackInfoChanged`. Une session par
  AppUserModelId ; l'exclusion se fait par AUMID (pas par onglet de navigateur).
- **Plateformes musicales uniquement** (`MediaMusicOnly`, `MediaApps.NotMusicReason`, liste depuis 3.3.0) :
  écarte le type déclaré Vidéo / Image, les applications vidéo connues (nom ou AUMID, mot entier : « Plex »
  ≠ « Perplexity »), les onglets de navigateur sans `AlbumTitle`, et toute autre application qui n'est pas
  dans `MediaApps.MusicPlatforms` (Spotify, Deezer, Apple Music, iTunes, Amazon Music, YouTube Music,
  TIDAL, Qobuz, SoundCloud, Pandora, Napster ; WhatsApp, Teams, VLC, Lecteur multimédia → « Tout afficher »). Chromium déclare **tout** comme `Music` (vérifié) ; YouTube n'a pas
  d'album, YouTube Music si. Un onglet sans album ne « consomme » pas le titre (l'album peut arriver
  après). S'applique aux popups et aux listes (survol, raccourci). Exception par application :
  `MediaAlwaysShownApps` (« Tout afficher » dans Hublot Core, ex. radio web dans Chrome).
- Anti-spam : regroupement 900 ms par session, popup seulement pour un nouveau couple artiste + titre
  **en lecture** ; état présent au lancement = référence (pas de popup) ; options reprise et pause ; option
  « application au premier plan » (`MediaApps.IsForeground` : processus de la fenêtre active).
- Pochette : `BitmapDecoder` → 192 px carré recadré (BGRA prémultiplié) → `Canvas.DrawImage`.
- Teams est exclu par défaut (il déclare appels et réunions comme médias).
- **Chromium (Brave, Chrome, Edge) recrée sa session** (même AUMID) en cours de route, p. ex. après
  une pause : `Sync` se rebranche à chaque `SessionsChanged` sur les objets session à jour, et chaque
  ouverture de la liste / du survol resynchronise. Rester sur l'ancien objet = plus aucun événement.
- Nom et icône de la source : `shell:AppsFolder\<AUMID>` (`Interop/ShellItems.cs`, COM par vtable) ;
  couvre les applications web installées (« Brave._crx_… » → « YouTube Music »). L'icône est
  affichée en haut à droite de la carte, à la place du nom.
- Test sans son : session `Windows.Media.Playback.MediaPlayer` silencieuse depuis PowerShell
  (WAV muet + `MediaPlaybackItem.ApplyDisplayProperties`).

## Module « Périphériques USB »

- Deux DeviceWatcher : interfaces `GUID_DEVINTERFACE_USB_DEVICE` {A5DCBF10-…} (une par périphérique
  physique, pas par fonction) et `GUID_DEVINTERFACE_VOLUME` {53F5630D-…}. Volume ↔ périphérique par
  **ContainerId** (pas d'appariement à l'heure). Lettres : `GetVolumeNameForVolumeMountPoint(interface + "\")`
  puis `GetVolumePathNamesForVolumeName` (réessais : le volume apparaît avant d'être monté).
- Nom : `DEVPKEY_Device_BusReportedDeviceDesc` ; type : classes USB des identifiants compatibles,
  du périphérique et, s'il est composite (« DevClass_00 »), de toutes les fonctions du conteneur.
  Motif `(?<![A-Za-z])Class_XX` : « SubClass_01 » et « DevClass_00 » ne sont pas des classes.
  Classe 09 = concentrateur → ignoré.
- Périphériques présents au lancement : aucune requête (sobriété mémoire, ~0,3 Mo pour le module).
- Déconnexion différée de 2 s (annulée si le périphérique revient). Veille : même option que le Bluetooth.
- **Non testé avec une vraie clé** au moment de l'écriture (aucune n'était branchée) : vérifier avec `--log`.

## Lecteur, progression, premier plan (module « Lecture en cours »)

- **Un seul lecteur** (3.6.0) : second `Popup` créé à la demande par `App` (`PinnedPopup()`),
  `PopupMode.Pinned`, `PositionOverride` = `MediaPinnedPosition`, `MonitorOverride` = `MediaPinnedMonitor(Device)`.
  - **Temporaire** (`IHost.ShowPlayer`, règles de `Notify` : lancement, plein écran) : `Popup.ShowPinned(card,
    temporary: true)` → fermeture automatique comme une carte d'événement (`RestartDismiss`, survol). C'est la
    « popup musicale » : plus de carte musicale dans le popup principal (sauf liste, survol, et l'aperçu quand
    le permanent est affiché).
  - **Permanent** (`IHost.Pin` / `IsPinned` = `_pinnedWanted`) : `MediaPinned` **et** raccourci actif
    (`NowPlayingModule.Permanent`). `MediaPinned` n'a plus d'option dans Hublot Core : le raccourci
    (`TogglePinned`) le bascule et le service l'enregistre (`SetPermanent` → `Settings.Save`). Un temporaire
    affiché devient permanent sur place. Fermé par clic (`Hidden` avec `_pinnedWanted` non nul) → plus demandé
    jusqu'au prochain titre / reprise. Le module choisit la session (qui joue, de préférence la dernière
    lancée) ; tant qu'il est demandé, `ShowPlayer` ne fait rien (c'est lui qui change).
  - Emplacement unique, changé **seulement à la souris** (plus de listes dans Hublot Core). Même emplacement
    que les popups : `ReservedDip` les empile au-dessus. Hublot Core relit `MediaPinned*` sur le disque avant
    chaque enregistrement (`SettingsViewModel.SyncServiceOwned`) : réglages écrits par le service.
  - Migration (`Settings.MigratePlayer`, `MediaPlayerVersion` 0 → 1) : sans mini-lecteur, l'emplacement du
    lecteur = celui des popups (là où s'affichaient les popups musicaux) ; mini-lecteur sans raccourci →
    raccourci réactivé.
- **Plein écran** : `TrayIcon.WatchFullscreen` déclare une barre d'application (ABM_NEW, sans position)
  pour recevoir `ABN_FULLSCREENAPP` — aucun sondage ; seulement quand une carte épinglée existe. La carte
  sort en fondu (`App.FadePinned` → `Popup.Dismiss`, ~220 ms) ; `_pinnedFading` distingue cette sortie
  d'une fermeture par clic (la carte reste demandée et revient à la sortie du plein écran).
- **Notifications Windows (toasts)** : affichées par le shell dans une couche au-dessus de toutes les
  fenêtres « toujours visibles » — une popup Hublot ne peut pas passer devant. Elles ne sont pas
  énumérables par `EnumWindows` (test du 13/10/2026) ; les détecter demanderait l'accès aux notifications
  (`UserNotificationListener`, réservé aux applications empaquetées). Conseil : mini-lecteur ailleurs
  qu'en bas à droite si les notifications le recouvrent.
- **Progression** : `GetTimelineProperties` (position, durée, horodatage) → `MediaTimeline`, position
  extrapolée en lecture ; `TimelinePropertiesChanged` lu seulement avec l'option. Redessin 1 fois / s
  (`_tick`) tant qu'une carte affichée joue avec une progression, sinon aucun minuteur.
- **Progression cliquable** (`MediaSeekable`) : parties 1000 à 2000 de `MediaCard` = position en
  millièmes (le survol change de partie à chaque déplacement → redessin, pastille + temps visé).
  `TryChangePlaybackPositionAsync((Start + position).Ticks)` ; la carte saute tout de suite à la position
  visée (certaines applications ne republient pas leur position). Vérifié avec une session `MediaPlayer`.
- **Couleurs de la pochette** (`MediaCoverColors`, activé par défaut, 3.2.0) : `CoverColors.Seed` = teinte
  dominante (tranches de 10°, pixels pondérés par saturation² × valeur ; < 5 % de pixels colorés → 0, thème
  normal), calculée paresseusement (`Cover.Seed`). `CoverColors.For(seed, dark)` → teinte de fond HSL
  (L 0,24 / 0,86, alpha 0,6, posée sur le matériau en retrait du contour) + accentuation (L 0,74 / 0,38) qui
  remplace `Theme.Accent` pour la carte (bouton, progression) ; piste de la progression = accentuation à 32 % (3.2.1). Fondu avec la pochette (`CoverMs`).
  Planche : `--snapshot` → `couleurs-pochette.png`.
- **Icône de la source cliquable** (`MediaOpenAppOnClick`, désactivé, 3.4.0) : partie 4 de `MediaCard`
  (zone de 32 DIP autour de l'icône, survol = `SubtleFill`), la carte reste affichée.
  `MediaApps.Activate` : fenêtres de premier niveau dans l'ordre Z (`FindWindowExW`), visibles, sans
  propriétaire, non masquées par DWM (`DWMWA_CLOAKED`), qui appartiennent à l'application (`Owns` : même
  AUMID déclaré, sinon même processus ; jamais entre application web `_crx_` et navigateur) → restaurée si
  réduite + `SetForegroundWindow` (permis : Hublot vient de recevoir le clic). Sinon, si l'AUMID est dans
  `shell:AppsFolder` et que ce n'est pas un navigateur : `explorer.exe shell:AppsFolder\<AUMID>`.
  Premier plan déjà à l'application (second clic ; la popup ne prend jamais le focus) → `SW_MINIMIZE`.
- **Mini-lecteur déplaçable** (3.5.0) : `PopupSurface` capture la souris entre `WM_LBUTTONDOWN` et
  `WM_LBUTTONUP` (`Press` / `Release` ; `Cancel` si la capture est perdue ; bouton droit = `Click`). `Popup`
  (`Draggable`, carte épinglée seulement) : au-delà de 6 DIP la carte suit la souris (`_dragX/_dragY` ajoutés
  au décalage de rendu, curseur lu par `GetCursorPos`) ; en deçà, c'est un clic. Lâchée : centre de la carte →
  écran (`MonitorAt`) et emplacement (tiers de la zone de travail en largeur, moitié en hauteur) →
  `Dropped` → `App.OnPinnedDropped` enregistre `MediaPinnedPosition` + écran (principal, sinon `Specific` =
  `DisplayInfo` de même origine) dans settings.ini, puis `Popup.Settle` : nouvelle `Placement` (`Prepare`,
  échelle de l'écran visé) et calage animé de 300 ms (decelerate) depuis le point de lâcher. Vaut pour le
  lecteur temporaire comme permanent (même `Popup`).
- **Clic = masqué jusqu'au raccourci** (`MediaPinnedClickUntilHotkey`, désactivé, 3.4.0, exige le
  raccourci) : `App`, événement `Hidden` du mini-lecteur fermé par un clic (`_pinnedWanted` non nul ;
  `Pin(null)` l'a déjà vidé) → `NowPlayingModule.HideUntilHotkey` (`SetPermanent(false)`, comme le raccourci). Changement d'option → `Restyle` du mini-lecteur.
- **Raccourci du mini-lecteur** : second `RegisterHotKey` (`TrayIcon.PinnedHotkey`) →
  `NowPlayingModule.TogglePinned` : bascule le lecteur permanent, retenu dans `MediaPinned`.
- **Bouton lecture / pause** : morphing (`MediaCard.DrawPlayPause(shape 0→1)`, 260 ms) — chaque moitié du
  triangle devient une barre ; l'animation se poursuit d'une carte à la suivante (`ContinueFrom`).
  Au clic, l'état visé est maintenu côté module (`Tracker.PendingPlaying`, 3 s au plus) jusqu'à
  confirmation : sans ça, un événement encore porteur de l'ancien état faisait revenir le bouton en
  arrière puis rebasculer. La progression est figée / relancée à la position affichée au moment du clic.
  Planche : `Hublot.exe --snapshot` → `lecture-pause.png`.
- **Changement de titre sans fermeture** : la carte a une hauteur fixe dès que l'option progression est
  active (`progressRow`, même sans durée connue) — sinon, la progression absente le temps du changement
  de titre changeait la taille et recréait la carte. Le mini-lecteur ne part que 3 s après qu'il n'y a plus
  rien à montrer (`_unpin`) : un navigateur recrée sa session entre deux titres. Après suivant / précédent
  depuis une carte, regroupement des événements ramené à 350 ms pendant 4 s (`SkipUntil`).
- **Transitions de `MediaCard`** (poursuivies d'une instance à l'autre par `ContinueFrom`) : texte (l'ancien
  monte et s'efface, le nouveau arrive par le bas, 420 ms), pochette (fondu enchaîné, 340 ms,
  `Canvas.DrawImage(opacity)` par matrice de couleur), appui sur un bouton (−12 % puis retour + éclat
  d'accentuation, 320 ms). Pellicules : `--snapshot` → `transition-titre.png`, `lecture-pause.png`.
- **Pochettes** : le navigateur envoie parfois un logo (site, navigateur) le temps que la vraie pochette
  arrive → `CoverLoader` écarte les images de moins de 72 px et celles à fond transparent (> 4 % de
  pixels transparents ; une pochette est opaque). Vignettes réelles : 120 × 120 (YouTube Music), 150 × 83
  (YouTube). Nouveau titre sans sa pochette : l'ancienne reste affichée jusqu'à 2,5 s (`CoverFor`), puis
  fondu direct vers la nouvelle — jamais de tuile ou de logo intermédiaire.
- **Alignement de `MediaCard`** : marge de 16 DIP à droite pour l'icône de l'application, la durée et le
  pictogramme « suivant » (on aligne l'encre, pas la zone cliquable : boutons 34 / 38 / 34 DIP, la zone de
  « suivant » déborde de 10 DIP dans la marge). Mesuré au pixel sur `--snapshot`.
- **Premier plan** (`MediaApps.IsForeground`) : onglet de navigateur → jamais ; sinon AUMID de la fenêtre
  au premier plan (`ShellItems.WindowAppId`, PKEY_AppUserModel_ID — « Brave._crx_… » pour une
  application web, « Chrome.UserData.Profile1 » pour Chrome) ; sinon processus (pas pour `_crx_`).
- Surfaces : `BringToTop` (HWND_TOPMOST) à chaque affichage — une fenêtre masquée garde sa place dans
  l'ordre Z. `CardContent.ShowOverFullscreen` : USB et Alimentation passent outre la règle plein écran
  si leur option est active (désactivées par défaut depuis 3.3.0 : aucun popup en plein écran).

## Module « Alimentation »

- `PowerSettingRegisterNotification` (powrprof) avec `DEVICE_NOTIFY_CALLBACK` : rappel sans fenêtre
  (`[UnmanagedCallersOnly]`, thread du système → `Host.Post`). Paramètres `GUID_ACDC_POWER_SOURCE`
  (carte) et `GUID_BATTERY_PERCENTAGE_REMAINING` (mise à jour de la carte affichée). Windows envoie
  l'état courant dès l'abonnement : c'est la référence. Relecture `GetSystemPowerStatus` 800 ms
  après le dernier changement (anti-rebond). Pas de batterie (`BatteryFlag & 128`) → aucun abonnement.
- Seuils (`OnPercentChanged`) : niveau de charge atteint en **montant sur secteur**, batterie faible en
  **descendant sur batterie** ; alerte au franchissement (pas de répétition). Motif = `PowerReason`,
  conservé par une mise à jour de la carte affichée (`ContinueFrom` sans rejouer).
- Nom : `GetComputerNameExW(ComputerNameDnsHostname)` (casse conservée). Interop : `Interop/Power.cs`
  (classe `PowerApi` : `Power` entrerait en conflit avec l'espace de noms du module).
- Testé : abonnement et rappel (état secteur reçu). **Non testé avec un vrai portable** (poste fixe).

## Module « Écrans » et choix de l'écran

- `Common/Displays.cs` (partagé avec Hublot Core) : `QueryDisplayConfig` + `DisplayConfigGetDeviceInfo`
  (nom EDID, connectique `outputTechnology`, chemin du moniteur, nom GDI), lecture par décalages
  (`Marshal.Read*`, structures documentées : chemin 72 o, mode 64 o, nom de cible 420 o). Vérifié sur
  3 écrans (DisplayPort, DVI).
- Choix de l'écran : `Settings.Monitor = Specific` + `MonitorDevice` (= `DisplayInfo.Path`, stable) ;
  lecteur : `MediaPinnedMonitor` / `MediaPinnedMonitorDevice` (`Popup.MonitorOverride`, choisi à la souris). Placement :
  `MonitorFromPoint(centre de l'écran)`. Numéros = ceux de Windows (DISPLAYn) ; *Identifier* =
  `ScreenIdentifier` (fenêtres WPF positionnées en pixels physiques).
- `DisplayModule` : `WM_DISPLAYCHANGE` (fenêtre hôte de premier niveau → `Module.OnDisplayChanged`),
  comparaison des écrans actifs 2,5 s après le dernier message ; plusieurs changements à la fois
  (station d'accueil à 2 écrans, écran intégré éteint couvercle fermé) → `IHost.Notify(cartes)`, cartes
  empilées comme la liste. Aperçu = une carte par écran réellement connecté. Silence : écrans éteints
  (`GUID_CONSOLE_DISPLAY_STATE`, rappel sans fenêtre) + 20 s après rallumage, veille du PC + 30 s.
  **Non testé avec un vrai branchement** (on ne débranche pas les écrans du poste de dev).
- Menu de l'icône : *Écrans connectés* seulement si `Displays.Active().Count > 1` (lu à l'ouverture du menu) ;
  cartes des écrans et événements groupés : `ShowList(longer: false)` = durée normale (la liste
  d'appareils garde 3 s de plus).
- Applications média vues (`media-apps.tsv`) : oubliées après 30 jours sans lecture (`MediaStore.LoadApps`).
  Les essais de développement (session `MediaPlayer` silencieuse, `seektest`, `toasttest`) y laissent une
  entrée : la retirer du fichier service arrêté.
- Silence global au lancement : `App.Notify` ignore tout pendant 60 s (Hublot lancé < 10 min après le
  démarrage de Windows) ou 10 s.
- Claviers / souris (`QuietInputSleep`) : déconnexion → `_asleep[clé]`, pas de popup ; reconnexion dans
  les 30 min → pas de popup.
- Hublot Core : barre de sélection du menu = une seule `NavPill` sur un `Canvas` superposé, animée par
  `CompositionTarget.Rendering` (extrémité de tête puis de queue, 350 ms), comme NavigationView.

## Module « Prise audio » (3.7.0, mis de côté en 3.7.2)

**Désactivé** : retiré de `App._modules`, tuile, entrée de navigation et page masquées dans Hublot Core
(code, réglages et chaînes conservés). Test du 19/10/2026 sur un PC fixe Realtek (ALC623, prise combinée en
façade, prises arrière réaffectables) : brancher ou débrancher redémarre tout l'audio (sortie et micro Realtek
absents puis actifs, sorties HDMI NVIDIA qui clignotent pendant 1 à 4 s) ; sans rien à l'arrière, débrancher le
casque retire la sortie et le micro jusqu'au prochain branchement. La relecture des prises (IKsJackDescription,
`CoreAudio.Jacks`) a vu le débranchement en façade et le branchement / débranchement à l'arrière, mais pas le
rebranchement en façade (relecture faite alors que les points de terminaison étaient encore absents ?). Pour
reprendre : `Hublot.exe --audio-watch FICHIER SECONDES` fait tourner le module hors service (`Modules/WatchHost`)
et journalise relectures et popups ; `--audio FICHIER` liste points de terminaison et prises.


- `Interop/CoreAudio.cs` : MMDevice API par la table de méthodes ; objet `IMMNotificationClient` fait main
  (vtable de pointeurs `[UnmanagedCallersOnly]`, jamais libéré). `Subscribe` sur un thread du pool
  (`CoInitializeEx` multithread), `States()` = référence initiale, `Describe(id)` = description
  (PKEY_Device_DeviceDesc), adaptateur (PKEY_DeviceInterface_FriendlyName), sens (`IMMEndpoint`), chemin PnP
  de l'adaptateur (`{b3f8fa53-0004-438e-9003-51a46e139bfc},2` : « {1}.HDAUDIO… »).
- `JackModule` : seule la transition débranché (4) ↔ actif (1) d'un point de terminaison connu compte ; bus
  BTH / USB ignorés (un casque Bluetooth déconnecté est « débranché ») ; regroupement 700 ms (casque à micro =
  sortie + entrée → une carte, sortie de préférence) ; veille : 15 s de silence au réveil. `JackCard` (tuile
  casque ou micro). Réglages `ModuleAudio`, `AudioNotifyPlugged`, `AudioNotifyUnplugged` ; page `Audio`
  (aperçu 6). Diagnostic : `Hublot.exe --audio FICHIER` (états, sens, noms, bus). Limite : un point de
  terminaison « haut-parleurs / casque » unique ne change jamais d'état sur certains PC.

## Corrections 3.7.0 (appareils, dongles, paramètres)

- **Veille** : `QuietInputSleep` = claviers seulement ; `QuietMouseSleep` (désactivé) pour les souris. Avant,
  une souris éteinte / rallumée (Pebble) était prise pour une souris en veille : ni déconnexion ni reconnexion
  (30 min). Seule la première connexion après un nouvel appairage passait (type pas encore résolu).
- **Doublons** : un appareil Bluetooth appairé de nouveau change de conteneur, donc de clé.
  `DeviceRegistry.Supersede` (nouvelle clé `bt:` inconnue, entrée de même nom plus appairée) reprend
  l'ancienne entrée ; `PruneStale` au lancement (après `SeedRegistry`) ; la sourdine suit (`TransferMute`).
- **Dongles** : `UsbKind.Receiver` (VID 046D + PID de `LogitechSource.IsReceiver`, ou nom « receiver »,
  « dongle », « unifying »…). Récepteur Logitech avec la source active : carte USB différée de 3,5 s et
  abandonnée si une `DeviceCard` liée par dongle est affichée (la carte de l'appareil, avec nom et batterie).
- **Clic droit sur une carte** : `SurfaceInput.Click` (bouton droit) → `Popup.ContextMenuRequested` →
  `App.OnCardMenu` : *Paramètres de ce popup…* (`CardContent.SettingsPage`) et *Fermer* ; menu par
  `TrayIcon.ShowContextMenu`, fermeture automatique suspendue pendant le menu.
- **Désinstallation** : `UninstallDialog` (case « Conserver mes paramètres », cochée) → `Installer.Uninstall(keepSettings)`.
- **Hublot Core** : tuiles des modules et logo en `AccentFillColorDefaultBrush` / `TextOnAccentFillColorPrimaryBrush`
  (suivent l'accentuation et le thème), logo aussi en icône de fenêtre. Barre de titre : avec « couleur
  d'accentuation sur les barres de titre » (DWM `ColorPrevalence`), le thème Fluent de WPF fixe sa couleur à
  l'ouverture et ne la change plus ; `Native.ApplyCaptionColor` (DWMWA_CAPTION_COLOR / TEXT_COLOR = DWM
  `AccentColor`, texte noir ou blanc selon la luminance, sinon couleurs par défaut) au chargement et à chaque
  `WM_SETTINGCHANGE` / `WM_DWMCOLORIZATIONCOLORCHANGED`.
- **Icône de la zone de notification** : `TrayIconRenderer.TrayColors` = AccentPalette (Light1 → Accent sur barre
  des tâches sombre, Accent → Dark1 sur barre claire), traits blancs ou sombres selon la luminance ; redessinée
  à chaque `ImmersiveColorSet`. Exécutables et logos du Store : bleu Windows (`Draw(size)`).
- **Défauts** de « Lecture en cours » : tout activé sauf « aussi à la mise en pause » ; raccourci du lecteur
  permanent Ctrl + 0 du pavé numérique (0x60) en 3.7.0, puis Ctrl + Alt + P en 3.8.0 (Ctrl + 0, pavé ou non, est le
  zoom 100 % des navigateurs, et beaucoup de portables n'ont pas de pavé numérique).
- **Défauts 3.8.0** (revue UX) : USB stockages uniquement ; « niveau de charge atteint » (Alimentation) désactivé.
- **Manettes** (3.8.0) : `XboxSource` ne filtre plus `IsWireless` (une manette sur dongle 2,4 GHz se déclare filaire :
  GameSir VID 3537 « Contrôleur XBOX 360 pour Windows ») ; liaison `DeviceLink.Usb` (« · USB », pas de « batterie non
  communiquée ») ; avec beaucoup de dongles la manette existe dès le branchement du dongle. `Hublot.exe --gamepads FICHIER`.
  3.8.1 : batterie lue seulement pour une manette sans fil (une filaire renvoie un rapport « pleine ») et ignorée si
  `BatteryStatus.NotPresent`. Le module USB reconnaît les manettes (`UsbKind.Gamepad` : classes FF/5D Xbox 360,
  FF/47 Xbox One, ou fonction HID « HID_DEVICE_SYSTEM_GAME » / UP:0001_U:0004-0005, enfants lus aussi pour un
  périphérique HID) et n'affiche rien si la source Manettes est active (`GamepadsShownElsewhere`) : deux cartes à
  70 ms d'écart (« Controller (Generic) » et « Contrôleur XBOX 360 pour Windows ») se remplaçaient au hasard.
- **3.8.4** : journal sans titre ni artiste (ce qu'on regarde dans le navigateur, recherches YouTube…) ; lignes de
  diagnostic des manettes (VID:PID, doublons ignorés) et « Popup : nom » à chaque affichage. Doublon de manette sur
  dongle signalé seulement avec « stockages uniquement » coché.
- **3.8.5** : le doublon venait du dongle GameSir 3537:1040, qui change de mode à chaque branchement (« Périphérique
  d’entrée USB » qui disparaît, puis « XBOX 360 For Windows » avec un clavier ; l’inverse au débranchement) : deux ou
  trois cartes USB s’ajoutaient à la carte de la manette, et la vérification « carte affichée » échouait (une carte
  USB l’avait déjà remplacée). `Modules/RecentGamepad` : la source Manettes note chaque connexion / déconnexion
  (fabricant, instant) ; le module USB ignore un périphérique non stockage du même fabricant dans les 5 s, ou de
  n’importe quel fabricant dans les 2,5 s (à l’annonce différée et au débranchement).
- **3.8.3** : journal sans identifiant matériel (`CardContent.LogName` = nom de l'appareil, plus d'adresse
  Bluetooth ni de chemin PnP) ; module USB : carte d'un périphérique autre qu'un stockage différée de 1,5 s et
  abandonnée si une `DeviceCard` non Bluetooth (manette, souris sur dongle) s'affiche, au branchement comme au
  débranchement ; `XboxSource` ignore une seconde manette du même modèle (VID/PID) dans les 2 s (dongles qui
  l'exposent en XInput et en HID) ; `app.ico` avec marge de 7 % (24 à 64 px) et rivets seulement pour un disque
  de 34 px et plus. Charge en Bluetooth : Windows ne publie que le niveau (pas d'état de charge) ; seule piste,
  HID++ des appareils Logitech par leur service GATT {00010000-0000-1000-8000-011F2000046D}.
- **Journal** (3.8.0) : option `DiagnosticLog` (À propos) → `Log.Configure` au lancement et à chaque rechargement ;
  `--log` → `Log.Force` (prime sur l'option) ; 1 Mo au plus (`log.old.txt`).
- **Page GitHub** : `HublotCore.exe --screenshot PAGE FICHIER en` (fenêtre hors écran, réglages par défaut,
  applications d'exemple, rien n'est enregistré : `SettingsViewModel.Demo`) → `now-playing-settings.png` ;
  `Hublot.exe --snapshot DOSSIER 1.5 en` → `sombre-12.png` = `audio-jack.png` (et `album-colors.png`, planche
  de contrôle Windows / pochette). Section « Album art colors » du README : captures réelles du lecteur
  fournies par l'utilisateur (`album-colors-1.png` à `-6.png`).

## Module « Caféine » (3.9.0)

- `Modules/Caffeine/` : `CaffeineModule` (modes `Off` / `Indefinite` / `Timed` / `Shutdown`), `CaffeineTray`
  (fenêtre à part, classe `Hublot.Caffeine`, icône id 1 — **seconde icône** dans la zone de notification),
  `CaffeineCard` (états `Status` / `Warning` / `ShuttingDown`), `CaffeineIcon` (tasse sur grille de 16).
- Éveil : `SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED [| ES_DISPLAY_REQUIRED])` sur le thread
  UI (l'état est lié au thread) ; `ES_CONTINUOUS` seul pour rendre la main. Aucun réglage d'alimentation modifié.
- **Aucun sondage** : un seul minuteur reprogrammé sur le prochain instant utile (fin, passages à 2/3 et 1/3 =
  changement de niveau de la tasse, avertissement `CaffeineWarningMinutes`) ; ticks de 1 s seulement pendant le
  survol (+ 4 s après). Survol : `IHost.ShowHover(card, rect)` / `EndHover` (même popup que le survol de Hublot).
- Extinction : `shutdown.exe /s /t 60 /d p:0:0 /c "…"` à l'échéance, popup cliquable → `shutdown.exe /a`.
  Clic sur l'avertissement : +30 min (durée) ou annulation (extinction).
- Couleurs : accentuation (`TrayIconRenderer.TrayColors`), extinction orange (`CaffeineIcon.ShutdownColor`) ;
  redessin à `ImmersiveColorSet`, recréation à `TaskbarCreated`.
- **3.9.1** : tasse qui occupe tout le carré (la fumée tient dans la bande du haut ; elle paraissait minuscule) ;
  animation `CaffeineTray.AnimateFill(from)` : remplissage 1,1 s puis deux bouffées de fumée (2,4 s, dès 70 % du
  remplissage), images de 40 ms, puis plus de minuteur ; prolongation (+30 min) = remplissage depuis le niveau affiché.
  Survol de la tasse : 800 ms avant la carte (450 pour l'icône de Hublot). Tasse de la carte : 28 DIP dans l'anneau.
- **3.9.2** : forme de mug (bord fermé, parois droites, fond arrondi, anse ronde, plus de soucoupe) sur toute la
  hauteur ; trait entier (`round(taille / 11)` : 1 px à 16, 2 px à 20-24) et parois / bord calés sur la grille.
  Planche `--snapshot` : tasses rendues à leur vraie taille puis agrandies ×2 pixel par pixel.
- **3.9.3** : tasse centrée — marge de gauche (paroi calée) reportée à droite pour l'anse, marge du haut (bord calé)
  reportée en bas pour le fond : marges égales à 16, 20, 24, 32 px (mesurées sur la planche). Tasse de la carte
  centrée dans l'anneau (plus de décalage de 1 DIP).
- **3.9.4** : centrage **optique** — le corps de la tasse est centré (paroi droite en miroir de la gauche), l'anse
  dépasse dans la marge de droite ; centrer le cadre anse comprise faisait paraître la tasse décalée à gauche
  (capture de l'utilisateur). Tasse de la carte : 32 DIP.
- **3.9.5** : mode **Mettre en veille dans** (`CaffeineMode.Sleep`, violet `CaffeineIcon.SleepColor`) : PC gardé éveillé
  jusqu'à l'échéance (comme les autres modes à échéance, `HasEnd`), avertissement annulable, puis carte
  `GoingToSleep` avec compte à rebours de `DurationSeconds` (5–30 s, pour rester visible jusqu'au bout ; clic ou
  tout changement de mode = annuler), puis `SleepPower.Sleep` (`SetSuspendState(0,0,0)` après activation de
  SeShutdownPrivilege ; `Interop/SleepPower.cs` — **ne pas confondre** avec `Interop/Power.cs` = `PowerApi` du module
  Alimentation). Menu : sous-menu + « Autre durée… » (`--caffeine sleep`, wParam 3), raccourci id 5 (Ctrl+Alt+Maj+V,
  désactivé). **Non testé en vrai** (la mise en veille n'a pas été déclenchée).
  Fumée plus marquée : la tasse s'abaisse (78 %, fond fixe) le temps de la fumée, deux volutes ondulées montent du
  bord jusqu'en haut du carré ; 3,4 s dans la zone de notification (2,4 avant), 2,6 s dans la carte (1,6 avant).
  Planche `--snapshot` : `cafeine-fumee.png` (image par image).
- **3.9.6** : mode **Mettre en veille prolongée dans** (`CaffeineMode.Hibernate`, bleu nuit `CaffeineIcon.HibernateColor`),
  même déroulement que la veille (carte `GoingToSleep`, textes choisis selon `Mode`, `_sleepMode`), puis
  `SleepPower.Hibernate` (`SetSuspendState(1,0,0)`) ; refusée → veille simple. Sous-menu grisé (« Veille prolongée
  désactivée sur ce PC ») si `IsPwrHibernateAllowed` est faux ; raccourci id 6 (Ctrl+Alt+Maj+H) → popup dans ce cas.
  Menu ids 80 / 90, `--caffeine hibernate`, wParam 4. **Non testé en vrai.**
  Tasse de la zone de notification plus épaisse (`Draw(…, tray: true)`) : trait `max(2, round(taille / 8))` = 2 px à
  16-20, 3 à 24, 4 à 32 ; corps plus étroit (paroi à 3,75 / 16 au lieu de 3,3) pour garder le trou de l'anse ; contour
  désactivé à 80 % (60 % dans la carte). La carte garde le trait fin.
  Caféine et Transferts **désactivés par défaut** (ne change rien pour un settings.ini existant : Hublot Core écrit toutes les clés).
- Raccourcis : `RegisterHotKey` ids 1–6 sur la fenêtre Caféine, `(mods << 16) | vk`, désactivés par défaut
  (Ctrl + Alt + Maj + K / T / E / X / V / H).
- « Autre durée… » : le service lance `HublotCore.exe --caffeine timed|shutdown|sleep|hibernate` (`CaffeineDurationDialog`) qui
  répond par le message `Hublot.Caffeine` (wParam 1 = durée, 2 = extinction, 3 = mise en veille, 4 = veille prolongée ; lParam = minutes) à la classe
  `Hublot.Caffeine` (`Native.PostCaffeine`).
- `CaffeineKeepDisplay` est aussi écrit par le service (menu) : recopié par `SyncServiceOwned`.
- `Stop()` détruit la fenêtre (`DestroyHandle`), sinon une réactivation laisserait une seconde fenêtre.
- Aperçu : `Hublot.Preview` wParam 7 ; planche `--snapshot` → `cafeine.png`. Journal : chaque changement de mode,
  résultat de `SetThreadExecutionState`, extinction / annulation.
- **Non testé en vrai** au moment de l'écriture : menu, survol, raccourcis, extinction (seuls le rendu des cartes,
  de la tasse et la page des paramètres ont été vérifiés sur capture).

## Module « Transferts de fichiers » (3.9.0)

- Windows ne publie **aucune API** de progression des copies : on lit la fenêtre `OperationStatusWindow` (Explorateur,
  ou toute application qui copie par le shell — `Shell.Application.CopyHere` l'héberge dans son propre processus)
  par **UI Automation** (`Interop/UiAutomation.cs`, COM par la table de méthodes, indices vérifiés dans
  UIAutomationClient.h ; client créé à la première fenêtre, `UIAutomationCore.dll` chargée seulement alors).
- Détection : `SetWinEventHook(EVENT_OBJECT_SHOW)` hors processus (rappel `[UnmanagedCallersOnly]` reçu par la boucle de
  messages), filtre `OBJID_WINDOW` + classe ; fenêtres déjà ouvertes reprises au démarrage (`FindWindowExW`).
- `TransferReader` : thread à lui (MTA ; un appel UIA vers une fenêtre figée peut bloquer), dort sans fenêtre, puis
  1 lecture / s (2,5 s si tout est en pause ou en attente), publie chaque lecture (`Host.Post`). Arbre brut parcouru
  (≈ 20 éléments par vignette `OperationTileDialog`), éléments repérés par **AutomationId** (indépendants de la langue) :
  `eltStartText`, `eltFirstLocation`, `eltSecondLocation`, `eltSummary` (« 20% terminé » / « En pause - 46% terminé » :
  pause = un état avant le nombre), `eltRateChart_New` (nom = « Progression de l'opération : 49% ; vitesse : 36,0 Mo par seconde »,
  actualisé à **chaque pour cent** franchi : c'est la « Vitesse » affichée par Windows), `eltItemName`, `eltTimeRemaining`, `eltItemsRemaining` (« 9 (29,8 Go) »), `eltPauseButton`,
  `eltCancelButton` ; fenêtre : `eltDisplayModeBtn`. Conflit de noms : plus de résumé, `eltConflictInterruptDescription`
  + boutons `IdTileKeepSource` / `IdTileKeepDest` / `IdTileDecideForEach` (libellés de Windows repris tels quels).
  Mode « Moins de détails » : nom, temps et éléments absents → option `TransferExpandDetails` (clic sur
  `eltDisplayModeBtn`, **une fois par fenêtre**). Relevés du 24/11/2026 sur Windows 11 26300 en français.
- Clics (pause, annuler, choix) : file de commandes exécutée par le thread de lecture, relecture 350 ms après ; la pause
  est affichée tout de suite (`PauseTarget`, 2,5 s au plus).
- Vitesse (3.9.2) : **celle de Windows**, lue dans le nom du graphique (`TransferTile.ParseChart` → pour cent +
  octets/s, affichée telle quelle « 36,0 Mo/s ») ; un point par pour cent → graphique (`History`, 101 cases), comme
  celui de Windows. Repli si le graphique est illisible : octets restants qui diminuent sur 5 s (arrondis à 0,1 Go par
  Windows, d'où des vitesses fausses : 24 Mo/s mesurés pour 35 réels en 3.9.1), sinon pour cent par seconde.
- Fin : vignette disparue à 90 % ou plus (ni annulée, ni en attente) → « Terminé » 3 s ; sinon retirée.
- Carte : `IHost.ShowTransfers(card | null)`, popup à part dans `App` (`_transfers`, `Draggable`, `PopupMode.Pinned`),
  emplacement `TransferPosition` / `TransferMonitor(Device)` (défaut en haut à droite) enregistré par le service au
  lâcher (`OnTransfersDropped`, `MonitorChoice` partagé avec le lecteur), recopié par `SyncServiceOwned`. Empilement
  au même emplacement : lecteur, puis transferts, puis popups (`UpdateReserve`). Plein écran : `UserIsBusy` à chaque
  lecture. Clic droit › Fermer → `ClosedByUser` : masquée jusqu'à une nouvelle opération ; une mise à jour pendant la
  sortie ne la fait pas revenir. Pas de silence au lancement.
- Raccourci (3.9.1) : `TransferHotkey` (Ctrl + Alt + T par défaut, `(mods << 16) | vk`), id 3 sur la fenêtre de
  `TrayIcon` (`TransfersHotkey`) → `ToggleFromHotkey` : carte affichée → masquée (comme Fermer), masquée → réaffichée
  (`_closed` vidé) ; aucun transfert → popup « Aucun transfert en cours ».
- Seuil de taille (3.9.6) : `TransferMinSizeEnabled` (activé) + `TransferMinSizeGb` (10, 1 à 10 000, saisie libre dans
  Hublot Core). `Track.TotalBytes` = max des estimations octets restants ÷ (1 − pour cent) ; `Qualified` verrouillé à
  vrai une fois le seuil atteint. Taille inconnue : on attend ; option « détails » désactivée : pas de filtre. Le raccourci
  qualifie toutes les opérations présentes (les petites s'affichent aussi).
- `TransferCard` : 360 DIP, 176 par opération (3.9.1 ; 400 × 200 en 3.9.0, jugée trop grande), 3 au plus ; accent en cours, `Caution` en pause / conflit, `Success`
  terminé ; pourcentage animé entre deux lectures (450 ms). Parties : section × 100 + 0 (fenêtre de Windows au premier
  plan), 1 pause, 2 annuler, 3+ choix.
- Diagnostic : `Hublot.exe --transfers FICHIER` (fenêtres ouvertes telles que lues, aucun clic). Planche :
  `--snapshot` → `transferts.png`. Aperçu : `Hublot.Preview` wParam 8.
- Vérifié : lecture d'une copie réelle (en cours, en pause, conflit), pause / reprise / annulation / « Ignorer » par
  UIA depuis un script, rendu de la carte. **Non testé en vrai** : la carte dans le service (affichage, glissement,
  clics), une erreur autre qu'un conflit (accès refusé…), un Windows en anglais.

## Langues (français / anglais)

- **Tous les textes** sont dans `src/Hublot/Common/Strings.cs` (partagé avec Hublot Core) : clé → (français,
  anglais). Code : `L.T("Cle")`, `L.F("Cle", valeurs…)` (`{0}`, `{1}`), `L.Percent`, `L.Size`, `L.Culture`.
  XAML : `Text="{local:Tr Cle}"` (`Hublot.Core/Tr.cs`). Clé absente → affichée telle quelle.
- Langue : réglage `Language` (Auto = langue d'affichage de Windows via `GetUserDefaultUILanguage`, le
  service étant en `InvariantGlobalization`) ; `Settings.Load` applique `L.Apply`. Le service bascule à la
  relecture des paramètres ; Hublot Core se rouvre (`App.Restart`, verrou d'instance libéré d'abord) ; la
  langue est appliquée avant `App.xaml` (constructeur statique d'`App`).
- Les clés des fenêtres ont été générées depuis le texte français (« LancerAuDemarrageDeWindows ») ; elles
  ne changent plus quand on retouche le texte.
- `Hublot.exe --snapshot <dossier> <échelle> en` : cartes en anglais.

## Paquet Microsoft Store (MSIX)

- `.\build-store.ps1` → `dist\Hublot-<version>.msix` (non signé : Partner Center signe). Contenu dans
  `obj\store\layout` : Hublot.exe (trimmé), HublotCore.exe **sans installateur embarqué**, Assets\ (générés
  par `Hublot.exe --store-assets`), AppxManifest.xml (modèle `store\AppxManifest.template.xml`, identité
  `store\identity.ini` = identité Partner Center : DeepWaterStudio.Hublot, éditeur CN=B8ABA198-59B1-43C9-8EAF-D0544874023D,
  « DeepWaterStudio » ; version = celle des exe + « .0 »). Fiche du Store : `store\listing.md` ; confidentialité : `PRIVACY.md`.
- Assemblage : `makeappx.exe` du SDK Windows ou du paquet NuGet `Microsoft.Windows.SDK.BuildTools`.
- Une seule application, « Hublot » = Hublot.exe (le service), avec la tâche de démarrage `HublotStartup` (activée
  par défaut). Le Store refuse `AppListEntry="none"` (dérogation « HeadlessAppBypass » réservée) : d'où l'ancien
  schéma à deux applications rejeté le 21/10/2026. Lancé depuis le menu Démarrer (`AppInstance.GetActivatedEventArgs`,
  `ActivationKind.Launch`), le service ouvre aussi HublotCore.exe (`Program.OpenSettings`) ; par la tâche de
  démarrage ou par les paramètres, non. `runFullTrust` seulement. Lancer `build.ps1` avant `build-store.ps1` :
  build.ps1 vide dist\.
- Comportements en paquet (`Common/AppPackage.cs`, `GetCurrentPackageFamilyName`) : démarrage avec Windows
  par `StartupTask` (pas de raccourci) ; ouvrir les paramètres lance le service s'il ne tourne pas ;
  « Ouvrir le dossier des paramètres » → `%LocalAppData%\Packages\<famille>\LocalCache\Local\Hublot`
  (écritures dans %LocalAppData% redirigées par MSIX).
- Essai local sans signature : mode développeur + `Add-AppxPackage -Register obj\store\layout\AppxManifest.xml`.
- Ne pas installer la version Store et la version classique en même temps (deux services, deux icônes).
- Testé le 14/10/2026 (paquet enregistré en mode développeur, identité d'essai) : lancement depuis le menu
  Démarrer → paramètres + service lancés depuis le paquet ; données dans LocalCache\Local\Hublot ; tâche
  de démarrage activée (State = 2). Pas encore passé au Windows App Certification Kit ni soumis.

## Publication GitHub et mises à jour

- Dépôt public, licence MIT (`LICENSE`), présentation `README.md` (anglais, captures dans `docs/screenshots`,
  générées par `--snapshot … 1.5 en`), `LISEZMOI.md` (français).
- Version : `<Version>` identique dans les deux .csproj, puis étiquette `vX.Y.Z` poussée →
  `.github/workflows/release.yml` (vérifie étiquette = version, `build.ps1 -Updates ''`, joint
  `Hublot-Setup.exe` à la Release).
- Mises à jour (version classique seulement) : `Hublot.Core/UpdateChecker.cs`, constante `Repository`
  (« OWNER/Hublot » tant que le dépôt n'existe pas = aucune vérification). API
  `api.github.com/repos/<dépôt>/releases/latest`, pièce jointe `Hublot-Setup.exe`, téléchargée dans %TEMP% puis
  lancée (l'installateur fait la mise à jour ; pas de marque « Internet » sur le fichier, donc pas de SmartScreen).
- Le service reste sans réseau : 2 min après le lancement puis chaque jour, il lance
  `HublotCore.exe --check-update` (sans fenêtre) ; une nouvelle version est notée dans `update.txt` (une seule
  alerte par version) et signalée par `Hublot.UpdateAvailable` (wParam = version) → popup cliquable → page
  À propos, qui relance la recherche et propose « Installer la mise à jour ». Option `CheckUpdates`.

## Pièges (hérités et nouveaux)

- Pas d'historique des appareils (retiré en 2.8.0 : ni page, ni fichier). `history.tsv` d'anciennes
  versions peut rester dans le dossier de données, il n'est plus lu ni écrit.
- Valeurs par défaut (`Settings.cs`) : ne valent que pour les clés absentes de `settings.ini` ; Hublot Core
  réécrit toutes les clés à chaque modification. `ModulePower` = présence d'une batterie (PC fixe : désactivé).
- `App.ReloadSettings` ne repose la carte épinglée que si son emplacement ou son apparence change
  (`PinnedLayoutChanged`) ; le module ne la fait réapparaître que lorsque l'option passe à « activé ».

- Hublot Core : le style explicite `ToggleSwitch` remplace le style Fluent implicite ; le libellé doit
  avoir un `Foreground` explicite (sinon noir en mode sombre). Options d'un module : `ModuleOptions`
  (IsEnabled lié au module), bandeau `ModuleOffNotice`, cartes d'accueil `ModuleDim` (Tag = module).
- USB « retiré en toute sécurité » : nœud encore présent avec le problème 47 (CM_PROB_HELD_FOR_EJECT,
  `Interop/PnP.cs`), testé 2 s après la disparition de l'interface. **Non testé avec une vraie clé.**

- **Bitdefender** : ne jamais écrire la clé `HKCU\…\Run` depuis le service (mis en quarantaine) ;
  démarrage automatique par raccourci du dossier Démarrage (Hublot Core / installateur).
- Matériaux Acrylique / Mica sur une fenêtre jamais active : `WM_NCACTIVATE(TRUE)` forcé.
- Glyphes batterie : Battery10 = U+E83F (U+E85A est BatteryCharging0).
- Les fichiers de `Common/` sont compilés dans les deux projets : aucune dépendance au reste du service.
- Scripts `.ps1` en UTF-8 **avec BOM**.
- Logo (`TrayIconRenderer`, `HublotLogo` dans App.xaml de Hublot Core, `app.ico`) : hublot à huit rivets,
  cerclage, la mer (vague) dans la moitié basse de la vitre et un reflet (3.7.1, choisi parmi des concepts ;
  avant : une croisée) ; sous 24 px, ni rivets ni reflet. **Sans** le logo Windows (marque de Microsoft).
  Les trois doivent rester identiques (grille de 24 : vitre 7,6, cerclage 1,4, rivets à 9,95, mer à +1,6).
  `app.ico` : `Hublot.exe --write-ico src\Hublot\app.ico` ; planche : `Hublot.exe --icons FICHIER.png`. Le nom
  « Hublot » est une marque d'horloger : à revoir avant toute diffusion publique.
- Icônes Segoe dans les tuiles : `Canvas.DrawIcon` (centrage sur le dessin du glyphe, pas sur son cadratin).
- Texte (3.9.2) : **DirectWrite** (`Interop/DirectText.cs`) — cible D2D « DC » logicielle liée au DIB du canevas
  (`BindDC` sur la seule zone du texte, transformation GDI+ reprise), niveaux de gris, rendu naturel symétrique,
  gamma 1,8, contraste 1 ; familles GDI « … Semibold » → famille + graisse 600 ; formats en cache (64) par thread.
  GDI+ (`AntiAliasGridFit`) paraissait pixellisé, surtout sur l'acrylique (ClearType impossible sur fond
  translucide). Glyphes d'icônes (`Font.Icons`) toujours en GDI+ ; repli GDI+ si D2D échoue ; `HUBLOT_GDI_TEXT=1`
  force l'ancien rendu (comparaisons). `MeasureText` passe aussi par DirectWrite (`IDWriteTextLayout::GetMetrics`).
- Logitech et manettes Xbox : toujours **non testés sur matériel**.
