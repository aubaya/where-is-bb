# Functional Specification Document – WhereIsBackyardBuilder

| Field      | Value                                          |
|------------|------------------------------------------------|
| Version    | 1.1                                            |
| Status     | Draft                                          |
| Platform   | .NET MAUI 10                                   |
| Repository | [where-is-bb](https://github.com/aubaya/where-is-bb) |

---

## Table of Contents

1. [Introduction](#1-introduction)
2. [System Overview](#2-system-overview)
3. [Functional Requirements](#3-functional-requirements)
   - 3.1 [User Interface](#31-user-interface)
   - 3.2 [Target Point](#32-target-point)
   - 3.3 [Geolocation](#33-geolocation)
   - 3.4 [Compass Arrow](#34-compass-arrow)
   - 3.5 [Proportional Sizing System](#35-proportional-sizing-system)
   - 3.6 [Multilingual Messages](#36-multilingual-messages)
   - 3.7 [Photo Feature](#37-photo-feature)
4. [Algorithm Specifications](#4-algorithm-specifications)
   - 4.1 [Bearing Calculation](#41-bearing-calculation)
   - 4.2 [Distance Calculation](#42-distance-calculation)
5. [Technical Architecture](#5-technical-architecture)
6. [Platform Permissions](#6-platform-permissions)
7. [Non-Functional Requirements](#7-non-functional-requirements)
8. [Expected Behaviors](#8-expected-behaviors)
9. [Constraints & Assumptions](#9-constraints--assumptions)

---

## 1. Introduction

### 1.1 Purpose

This document defines the functional and technical specifications for **WhereIsBackyardBuilder**. It serves as the authoritative reference for development, testing, and maintenance.

### 1.2 Scope

The application covers the following capabilities:

- Real-time GPS positioning
- Magnetic compass heading reading
- Direction and distance computation toward a fixed geographic target
- A single-screen, minimalist UI
- Photo capture with a branded distance overlay

This document does not cover deployment procedures, CI/CD pipelines, or store submission.

### 1.3 Definitions & Acronyms

| Term / Acronym         | Definition                                                                  |
|------------------------|-----------------------------------------------------------------------------|
| GPS                    | Global Positioning System                                                   |
| MAUI                   | .NET Multi-platform App UI                                                  |
| DI                     | Dependency Injection                                                        |
| MVVM                   | Model-View-ViewModel pattern                                                |
| Bearing                | Compass direction from the user to the target, expressed in degrees (0–360°)|
| Heading                | Device orientation relative to magnetic north, in degrees                   |
| `HeadingMagneticNorth` | MAUI compass property: device heading relative to magnetic north            |

---

## 2. System Overview

**WhereIsBackyardBuilder** is a .NET MAUI mobile application (targeting Android, iOS, macOS, and Windows) whose purpose is to show the user the direction and distance to a predefined geographic point (representing "Backyard Builder"), using the device's GPS and compass sensor.


The arrow rotates in real time based on the device's GPS position and compass heading. No map is shown; the interface is intentionally minimal.

---

## 3. Functional Requirements

### 3.1 User Interface

| ID    | Requirement                                                                                                                           |
|-------|---------------------------------------------------------------------------------------------------------------------------------------|
| FR-01 | The application SHALL consist of a single page (`MainPage`).                                                                          |
| FR-02 | The Shell navigation bar SHALL be hidden (`Shell.NavBarIsVisible="False"`).                                                           |
| FR-03 | The page background color SHALL be `#FAFAFA` (near-white).                                                                            |
| FR-04 | All text SHALL use the color `#212121` (very dark grey).                                                                              |
| FR-05 | The application logo (`billy.png`) SHALL be displayed at the center of the page.                                                      |
| FR-06 | A rotating compass arrow SHALL be displayed behind the logo (lower z-index), both overlaid in the same `Grid`.                        |
| FR-07 | The distance label SHALL be anchored at the bottom of the page.                                                                       |
| FR-08 | When distance is less than 1,000 m, it SHALL be displayed as whole meters using format `F0` (e.g., `342 m`).                         |
| FR-09 | When distance is 1,000 m or more, it SHALL be displayed in kilometers with one decimal place using format `F1` (e.g., `1.4 km`).     |

### 3.2 Target Point

| ID    | Requirement                                                                                           |
|-------|-------------------------------------------------------------------------------------------------------|
| FR-10 | The target geographic point SHALL be defined by fixed compile-time constants in the `Constants` class. |
| FR-11 | `TargetLatitude` SHALL be `37.551447` (`double`).                                                     |
| FR-12 | `TargetLongitude` SHALL be `127.047016` (`double`).                                                   |
| FR-13 | No user interface SHALL be provided to modify the target coordinates.                                 |

### 3.3 Geolocation

| ID    | Requirement                                                                                                               |
|-------|---------------------------------------------------------------------------------------------------------------------------|
| FR-14 | The application SHALL request the `Permissions.LocationWhenInUse` permission before accessing GPS.                        |
| FR-15 | If permission is denied, `DistanceText` SHALL be set to `Constants.LocationPermissionDenied`.                             |
| FR-16 | If permission is granted, the application SHALL start a continuous GPS polling loop.                                      |
| FR-17 | Each GPS request SHALL use `GeolocationAccuracy.Best`.                                                                    |
| FR-18 | Each GPS request SHALL have a timeout of **5 seconds**.                                                                   |
| FR-19 | The interval between successive GPS reads SHALL be **3 seconds**.                                                         |
| FR-20 | Before the first GPS fix is received, `DistanceText` SHALL display `Constants.ComputingDistance`.                         |
| FR-21 | On a GPS error, `_locationReady` SHALL be set to `false` and `DistanceText` SHALL display `Constants.LocationUnavailable`.|
| FR-22 | The GPS loop SHALL run on a background thread and update the UI via `MainThread.BeginInvokeOnMainThread`.                 |

### 3.4 Compass Arrow

#### 3.4.1 Visual Composition

The arrow is drawn using MAUI shapes inside a rotating `Grid`:

| ID    | Element     | Shape     | Fill Color                  |
|-------|-------------|-----------|-----------------------------|
| FR-23 | North tip   | `Polygon` | `#E53935` (red)             |
| FR-24 | South tip   | `Polygon` | `#9E9E9E` (grey)            |
| FR-25 | Outer pivot | `Ellipse` | `#546E7A` (dark blue-grey)  |
| FR-26 | Inner pivot | `Ellipse` | `#CFD8DC` (light blue-grey) |

#### 3.4.2 Visibility

| ID    | Requirement                                                                                                                         |
|-------|-------------------------------------------------------------------------------------------------------------------------------------|
| FR-27 | The arrow SHALL be visible only when both `_compassAvailable` and `_locationReady` are `true`.                                      |
| FR-28 | `_compassAvailable` SHALL be set to `false` if the compass sensor fails to start.                                                   |
| FR-29 | `_locationReady` SHALL be set to `true` upon receiving the first valid GPS fix, and `false` on GPS error or when `Stop()` is called. |

Visibility rule: `IsArrowVisible = _compassAvailable && _locationReady`

#### 3.4.3 Rotation

| ID    | Requirement                                                                                        |
|-------|----------------------------------------------------------------------------------------------------|
| FR-30 | The arrow rotation SHALL be computed as: `rotationAngle = (bearing − deviceHeading + 360) % 360`  |
| FR-31 | `deviceHeading` SHALL be sourced from `HeadingMagneticNorth` (magnetic north).                     |
| FR-32 | The rotation SHALL update on every new compass reading.                                            |

### 3.5 Proportional Sizing System

| ID    | Requirement                                                                                                  |
|-------|--------------------------------------------------------------------------------------------------------------|
| FR-33 | All UI element sizes SHALL derive from `Constants.LogoSize` (default: `200`).                                |
| FR-34 | `ArrowSize` SHALL be computed as `LogoSize × ArrowToLogoRatio` (ratio = `1.7`, giving `340` at default).     |
| FR-35 | `PivotOuterSize` SHALL be computed as `ArrowSize × (20.0 / 220.0)` (≈ 30.9 at default).                     |
| FR-36 | `PivotInnerSize` SHALL be computed as `ArrowSize × (9.0 / 220.0)` (≈ 13.9 at default).                      |
| FR-37 | Polygon coordinates SHALL be computed dynamically from `ArrowSize` (n) and `n / 2` (c) as follows:          |

**NorthPoints**: `(c, n×0.068)`, `(n×0.582, c)`, `(c, n×0.418)`, `(n×0.418, c)`  
**SouthPoints**: `(c, n×0.932)`, `(n×0.582, c)`, `(c, n×0.582)`, `(n×0.418, c)`

### 3.6 Multilingual Messages

All status messages SHALL be defined as `static readonly string` constants in the `Constants` class. Each string contains four language lines displayed simultaneously (not localized by device locale).

#### `LocationUnavailable` — order: Korean, Japanese, English, French

| Language | Message                       |
|----------|-------------------------------|
| Korean   | 위치를 사용할 수 없음          |
| Japanese | 位置情報を利用できません       |
| English  | Location unavailable          |
| French   | Localisation indisponible     |

#### `LocationPermissionDenied` — order: Korean, Japanese, English, French

| Language | Message                               |
|----------|---------------------------------------|
| Korean   | 위치 권한이 거부되었습니다             |
| Japanese | 位置情報へのアクセスが拒否されました   |
| English  | Location permission denied            |
| French   | Permission de localisation refusée    |

#### `ComputingDistance` — order: Japanese, Korean, English, French

| Language | Message            |
|----------|--------------------|
| Japanese | 計算中...          |
| Korean   | 계산 중...         |
| English  | Calculating...     |
| French   | Calcul en cours... |

> **Note**: The language order in `ComputingDistance` (Japanese first) intentionally differs from that of the other two constants (Korean first).

### 3.7 Photo Feature

#### 3.7.1 Camera Button

| ID    | Requirement                                                                                                                     |
|-------|---------------------------------------------------------------------------------------------------------------------------------|
| FR-38 | A camera icon button SHALL be displayed in the top-right corner of `MainPage`.                                                  |
| FR-39 | The camera button SHALL only be visible when `_locationReady = true`.                                                           |
| FR-40 | Tapping the camera button SHALL request camera permission if not already granted, then navigate to `PhotoPage`.                 |
| FR-41 | If camera permission is denied, a platform-native alert SHALL be shown and navigation SHALL not proceed.                        |

#### 3.7.2 Camera Capture

| ID    | Requirement                                                                                                                     |
|-------|---------------------------------------------------------------------------------------------------------------------------------|
| FR-42 | `PhotoPage` SHALL display a full-screen live camera preview using the device's rear camera.                                     |
| FR-43 | A shutter button SHALL be provided to capture the photo.                                                                        |
| FR-44 | After capture, `PhotoPage` SHALL transition to a preview screen displaying the captured image full-screen.                      |
| FR-45 | A back/retake button SHALL allow the user to discard the captured image and return to the live preview.                         |

#### 3.7.3 Photo Overlay Composition

The overlay is composited on top of the captured image:

| ID    | Element              | Description                                                                                              |
|-------|----------------------|----------------------------------------------------------------------------------------------------------|
| FR-46 | Gradient overlay     | A linear gradient from transparent (top) to black (bottom), covering the lower portion of the image.    |
| FR-47 | Distance label       | White text, right-aligned, displayed above the logo: format `XX km from` or `XX m from` (per FR-08/09). |
| FR-48 | Brand text logo      | `text-logo-white.png` displayed in the bottom-right corner, below the distance label.                   |
| FR-49 | Save / Share button  | A button SHALL allow the user to save the composed image to the device gallery or open the share sheet.  |

---

## 4. Algorithm Specifications

### 4.1 Bearing Calculation

Implemented in `GeoCalculator.ComputeBearing()` using the **forward azimuth** formula:

```
Δλ = targetLongitude − userLongitude  (in radians)
x  = sin(Δλ) × cos(targetLatitude)
y  = cos(userLatitude) × sin(targetLatitude) − sin(userLatitude) × cos(targetLatitude) × cos(Δλ)
bearing = (toDegrees(atan2(x, y)) + 360) % 360
```

Result is a value in the range **[0°, 360°)**.

### 4.2 Distance Calculation

Implemented in `GeoCalculator.ComputeDistance()` using the **Haversine** formula:

```
R  = 6,371,000 m  (mean Earth radius)
Δφ = targetLatitude − userLatitude    (in radians)
Δλ = targetLongitude − userLongitude  (in radians)
a  = sin²(Δφ/2) + cos(userLatitude) × cos(targetLatitude) × sin²(Δλ/2)
c  = 2 × atan2(√a, √(1−a))
d  = R × c  (in meters)
```

Result is expressed in **meters** and formatted for display per FR-08 and FR-09.

---

## 5. Technical Architecture

### 5.1 Components

| Component           | Description                                                                                                       |
|---------------------|-------------------------------------------------------------------------------------------------------------------|
| `Constants`         | Static class: target coordinates, `LogoSize`, `ArrowToLogoRatio`, and the 3 multilingual strings.                |
| `GeoCalculator`     | Static utility class: `ComputeBearing(userLat, userLon, targetLat, targetLon)` and `ComputeDistance(...)`.        |
| `MainPageViewModel` | ViewModel (`INotifyPropertyChanged`): GPS, compass, calculations, and all UI-bound properties.                    |
| `MainPage`          | Single XAML page; delegates all logic to the ViewModel via data binding.                                          |
| `AppShell`          | MAUI Shell with a single `ShellContent` pointing to `MainPage`.                                                   |
| `PhotoPage`         | Full-screen XAML page: live camera preview, shutter button, and post-capture overlay preview.                     |
| `PhotoPageViewModel`| ViewModel (`INotifyPropertyChanged`): camera lifecycle, overlay composition, save/share logic.                    |
| `MauiProgram`       | MAUI entry point; registers all pages and view models as `AddTransient` in the DI container.                      |

### 5.2 `MainPage` Lifecycle

| Event            | Action                          |
|------------------|---------------------------------|
| `OnAppearing`    | Calls `_viewModel.StartAsync()` |
| `OnDisappearing` | Calls `_viewModel.Stop()`       |

`Stop()` performs the following in order:

1. Cancels the GPS `CancellationTokenSource`
2. Stops the compass sensor and unsubscribes from `ReadingChanged`
3. Resets `_locationReady` to `false`
4. Resets `DistanceText` to `Constants.ComputingDistance`

---

## 6. Platform Permissions

| Platform | Permission                            | Purpose                    |
|----------|---------------------------------------|----------------------------|
| Android  | `ACCESS_FINE_LOCATION`                | Precise GPS positioning    |
| Android  | `ACCESS_COARSE_LOCATION`              | Network-based positioning  |
| Android  | `CAMERA`                              | Camera capture             |
| iOS      | `NSLocationWhenInUseUsageDescription` | Location access prompt     |
| iOS      | `NSCameraUsageDescription`            | Camera access prompt       |

---

## 7. Non-Functional Requirements

| ID     | Requirement                                                                                                  |
|--------|--------------------------------------------------------------------------------------------------------------|
| NFR-01 | All UI updates SHALL be dispatched on the main thread via `MainThread.BeginInvokeOnMainThread`.              |
| NFR-02 | The GPS polling loop SHALL run on a background thread to avoid blocking the UI.                              |
| NFR-03 | The application SHALL gracefully handle GPS errors without crashing.                                         |
| NFR-04 | The application SHALL gracefully handle compass unavailability without crashing.                             |
| NFR-05 | The interface SHALL remain functional (showing distance text) even when the compass is unavailable.          |
| NFR-06 | Photo overlay composition (gradient + logo + distance text) SHALL be performed before displaying the preview. |

---

## 8. Expected Behaviors

| Situation                            | Distance Displayed         | Arrow                                |
|--------------------------------------|----------------------------|--------------------------------------|
| Initialization (no GPS data yet)     | `ComputingDistance`        | Hidden (`_locationReady = false`)    |
| GPS available, compass available     | Distance in m or km        | Visible, pointing toward the target  |
| GPS available, compass unavailable   | Distance in m or km        | Hidden (`_compassAvailable = false`) |
| GPS unavailable, compass available   | `LocationUnavailable`      | Hidden (`_locationReady = false`)    |
| GPS unavailable, compass unavailable | `LocationUnavailable`      | Hidden (both conditions false)       |
| Permission denied                    | `LocationPermissionDenied` | Hidden                               |
| User at the target location          | `0 m`                      | Visible (direction undetermined)     |
| Location ready, camera button tapped | *(navigates to PhotoPage)* | N/A                                  |
| Location not ready                   | *(camera button hidden)*   | N/A                                  |

---

## 9. Constraints & Assumptions

- The application targets **Android, iOS, macOS (Mac Catalyst), and Windows** via .NET MAUI 10.
- The target point is **unique and fixed**; no multi-destination management is planned.
- The interface is **minimalist**: white background, dark text, no map, no multi-page navigation.
- The arrow and logo are **overlaid** using a nested `Grid`.
- All UI updates are performed on the **main thread** via `MainThread.BeginInvokeOnMainThread`.
- The heading used is **`HeadingMagneticNorth`** (magnetic north, not true north).
- Changing `Constants.LogoSize` is sufficient to automatically adjust all dimensions (logo, arrow, pivots, polygon points).
- The photo overlay uses `text-logo-white.png` (white variant) against the black gradient, as shown in the dark mockup.
- The camera button is gated on `_locationReady` to ensure the distance value embedded in the overlay is always valid.