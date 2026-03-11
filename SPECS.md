# SPECS — WhereIsBackyardBuilder

## Vue d'ensemble

**WhereIsBackyardBuilder** est une application mobile .NET MAUI dont l'objectif est d'indiquer à l'utilisateur la direction et la distance vers un point géographique prédéfini (représentant « Backyard Builder »), en s'appuyant sur la position GPS de l'appareil et son orientation.

---

## Fonctionnalités

### 1. Interface principale

- L'application comporte une **page unique** (`MainPage`).
- Le **fond d'écran** est blanc (`#FAFAFA`) et le **texte** est en gris très foncé (`#212121`).
- Au **centre** de la page se trouve un **logo** de l'application.
- **Derrière le logo** (sur un calque inférieur, `z-index` plus bas) se trouve une **flèche de boussole** pivotante.
- En **bas de la page** s'affiche la **distance** entre la position actuelle de l'utilisateur et le point cible, exprimée en mètres (< 1 000 m) ou en kilomètres (? 1 000 m), avec une décimale.

### 2. Point cible prédéfini

- Les coordonnées du point cible sont définies sous forme de **constantes** dans le code source (ex. : classe `Constants` ou équivalent).
- Ces constantes comprennent :
  - `TargetLatitude` : latitude du point cible (type `double`).
  - `TargetLongitude` : longitude du point cible (type `double`).
- Aucune interface de configuration n'est exposée à l'utilisateur : le point est fixe à la compilation.

### 3. Géolocalisation

- L'application demande la **permission d'accès à la localisation** au démarrage.
- Si la permission est accordée, la position GPS de l'utilisateur est lue en **temps réel** (mise à jour continue ou à intervalles réguliers).
- Si la permission est refusée ou indisponible, un **message d'erreur** approprié est affiché à la place de la distance.

### 4. Flèche de boussole

- La flèche de boussole indique la **direction vers le point cible** en tenant compte de :
  1. Le **cap géographique** calculé entre la position GPS de l'utilisateur et le point cible (bearing).
  2. L'**orientation de l'appareil** (heading) obtenue via le capteur de boussole de l'appareil.
- L'**angle de rotation** de la flèche est calculé comme suit :

  ```
  rotationAngle = bearing - deviceHeading
  ```

  Où :
  - `bearing` est l'angle (en degrés, 0°–360°) depuis le Nord géographique vers le point cible.
  - `deviceHeading` est l'angle (en degrés, 0°–360°) indiquant vers où pointe le haut de l'appareil par rapport au Nord.

- La flèche pivote **en temps réel** à mesure que l'utilisateur tourne son appareil ou se déplace.
- Si le capteur de boussole est **indisponible** sur l'appareil, la flèche est **entièrement cachée** (`IsVisible = false`) afin de ne pas afficher une indication erronée.
- La **taille de la flèche est proportionnelle au logo** selon le ratio `ArrowToLogoRatio` (1,7 par défaut) :
  ```
  ArrowSize = LogoSize × ArrowToLogoRatio
  ```
  Les coordonnées des formes composant l'aiguille sont recalculées dynamiquement à partir de `ArrowSize`.

### 5. Calcul du cap (bearing)

Le cap géographique entre la position de l'utilisateur et le point cible est calculé selon la formule de **bearing initial** (forward azimuth) :

```
?? = targetLongitude - userLongitude  (en radians)
x  = sin(??) × cos(targetLatitude)
y  = cos(userLatitude) × sin(targetLatitude)
     ? sin(userLatitude) × cos(targetLatitude) × cos(??)
bearing = atan2(x, y)  (converti en degrés, normalisé à [0°, 360°])
```

### 6. Calcul de la distance

La distance est calculée à l'aide de la formule de **Haversine** :

```
R  = 6 371 000  (rayon moyen de la Terre en mètres)
?? = (targetLatitude - userLatitude)  en radians
?? = (targetLongitude - userLongitude) en radians
a  = sin²(??/2) + cos(userLatitude) × cos(targetLatitude) × sin²(??/2)
c  = 2 × atan2(?a, ?(1?a))
d  = R × c  (en mètres)
```

### 7. Messages d'erreur multilingues

Lorsque la localisation est indisponible ou que les permissions sont refusées, le message affiché à la place de la distance est **traduit en quatre langues**, chacune sur sa propre ligne, dans l'ordre suivant :

| Langue   | Message (localisation indisponible)                     | Message (permission refusée)                                      |
|----------|---------------------------------------------------------|-------------------------------------------------------------------|
| Coréen   | ??? ??? ? ????                               | ?? ??? ???????                                        |
| Japonais | ????????????                                | ???????????????????                            |
| Anglais  | Location unavailable                                    | Location permission denied                                        |
| Français | Localisation indisponible                               | Permission de localisation refusée                                |

Ces chaînes sont définies comme constantes dans la classe `Constants` (`LocationUnavailable`, `LocationPermissionDenied`).

---

| Plateforme | Permission                              |
|------------|-----------------------------------------|
| Android    | `ACCESS_FINE_LOCATION`                  |
| iOS        | `NSLocationWhenInUseUsageDescription`   |

---

## Architecture technique

| Composant              | Description                                                                                          |
|------------------------|------------------------------------------------------------------------------------------------------|
| `Constants`            | Classe statique contenant `TargetLatitude`, `TargetLongitude`, `LogoSize`, `ArrowToLogoRatio` et les chaînes d'erreur multilingues. |
| `MainPage`             | Page unique affichant le logo, la flèche et la distance.                                             |
| `MainPageViewModel`    | ViewModel gérant la logique GPS, boussole, calcul de bearing, distance, et les tailles proportionnelles. |
| `GeoCalculator`        | Classe utilitaire exposant les méthodes `ComputeBearing` et `ComputeDistance`.                       |

---

## Comportements attendus

| Situation                                  | Comportement affiché                                   |
|--------------------------------------------|--------------------------------------------------------|
| GPS disponible, boussole disponible        | Flèche orientée correctement, distance mise à jour.    |
| GPS disponible, boussole indisponible      | Distance affichée, flèche cachée.                         |
| GPS indisponible, boussole disponible      | Message d'erreur de localisation, flèche en position neutre (0°). |
| GPS indisponible, boussole indisponible    | Message d'erreur de localisation, flèche cachée.          |
| Permissions refusées                       | Message demandant d'activer les permissions.           |
| Utilisateur au niveau du point cible       | Distance affichée comme « 0 m ».                       |

---

## Contraintes & hypothèses

- L'application cible **Android et iOS** via .NET MAUI.
- Le point cible est **unique et fixe** ; aucune gestion multi-destinations n'est prévue.
- L'interface est **minimaliste** : fond blanc, texte sombre, pas de carte, pas de navigation multi-pages.
- La flèche et le logo sont **superposés** via un `Grid` (calques).
- La **taille de la flèche est pilotée par `Constants.LogoSize`** : modifier cette seule valeur ajuste automatiquement la flèche, le logo et les pivots.
- Les mises à jour du GPS et de la boussole se font sur le **thread principal** (via `MainThread.BeginInvokeOnMainThread` si nécessaire).
