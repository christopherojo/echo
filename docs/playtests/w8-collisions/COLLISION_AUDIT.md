# Wave 8 Track 5 — Campaign Collision Audit Report

Generated automatically by `Echo.Editor.CollisionAudit.Run` across all 9 gameplay scenes.

## Summary

| Scene | Orphan Hidden | Intentional Rails/Edges/Decks | Missing Props (Playable) | Missing Props (Backdrop) | Oversized Horiz (>1m) | Oversized Vert (>1m) | Under-Coverage (>0.65m) | Degenerate | Spawn Clear |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | :---: |
| Awakening | 0 | 0 | 0 | 1 | 0 | 0 | 0 | 0 | PASS |
| WarFront | 0 | 1 | 0 | 9 | 0 | 1 | 0 | 0 | PASS |
| SaltPans | 0 | 1 | 0 | 0 | 0 | 2 | 1 | 0 | PASS |
| Highmarch | 0 | 1 | 0 | 0 | 0 | 0 | 0 | 0 | PASS |
| BuriedPass | 0 | 1 | 0 | 0 | 0 | 6 | 0 | 0 | PASS |
| Ashforge | 0 | 1 | 0 | 0 | 0 | 2 | 0 | 0 | PASS |
| Fenlight | 0 | 2 | 0 | 0 | 0 | 2 | 2 | 0 | PASS |
| Greenwood | 0 | 3 | 0 | 0 | 0 | 2 | 0 | 0 | PASS |
| TideLock | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | PASS |

## Awakening (`Assets/Echo/Scenes/Awakening.unity`)

- **Spawn:** `(-3.00, 0.05, -2.00)` — CLEAR
- **Orphan Hidden Colliders (BUG):** 0
- **Intentional Hidden Rails / Edges / Decks (Preserved):** 0
- **Missing Solid Obstacle Colliders — Playable / Bordering (BUG):** 0
- **Missing Solid Obstacle Colliders — Distant / Off-Ground:** 1
  - `Tutorial Stretch/War Front Approach/WF_CartWheel [kw=Cart] h=1.82m size=(1.93, 1.82, 1.27) center=(3.63, 0.81, 240.28) groundDist=Infinitym`
- **Oversized / Misaligned Colliders — Horizontal > 1.0 m (BUG):** 0
- **Oversized Colliders — Vertical Top Only > 1.0 m (Review):** 0
- **Under-Covered Prop Colliders — Visual Extends > 0.65 m Past Box (BUG/Review):** 0
- **Meshless Non-Standard Solid Colliders (Info):** 0
- **Degenerate / Null-Mesh Colliders (BUG):** 0

## WarFront (`Assets/Echo/Scenes/WarFront.unity`)

- **Spawn:** `(13.00, 0.05, 225.00)` — CLEAR
- **Orphan Hidden Colliders (BUG):** 0
- **Intentional Hidden Rails / Edges / Decks (Preserved):** 1
  - `Saltcoast Land/SL_Rail (MeshCollider, bounds=c=(34.47, 4.67, 404.43) s=(57.18, 11.34, 66.46))`
- **Missing Solid Obstacle Colliders — Playable / Bordering (BUG):** 0
- **Missing Solid Obstacle Colliders — Distant / Off-Ground:** 9
  - `War Front Pieces/WF_HouseB [kw=House] h=5.16m size=(5.33, 5.16, 4.99) center=(36.60, 2.53, 313.50) groundDist=Infinitym`
  - `War Front Pieces/WF_HouseA [kw=House] h=7.33m size=(6.73, 7.33, 7.21) center=(38.20, 4.06, 319.00) groundDist=Infinitym`
  - `War Front Pieces/WF_HouseB [kw=House] h=5.41m size=(5.32, 5.41, 4.93) center=(36.40, 2.37, 324.50) groundDist=Infinitym`
  - `War Front Pieces/WF_HouseA [kw=House] h=7.70m size=(7.33, 7.70, 7.75) center=(39.20, 4.81, 329.50) groundDist=Infinitym`
  - `War Front Pieces/WF_HouseB [kw=House] h=4.92m size=(5.29, 4.92, 4.99) center=(36.80, 2.78, 334.80) groundDist=Infinitym`
  - `War Front Pieces/WF_HouseA [kw=House] h=7.33m size=(7.19, 7.33, 7.52) center=(42.60, 6.36, 324.00) groundDist=Infinitym`
  - `War Front Pieces/WF_HouseB [kw=House] h=5.41m size=(6.50, 5.41, 6.36) center=(42.80, 4.97, 335.50) groundDist=Infinitym`
  - `War Front Pieces/WF_HouseA [kw=House] h=8.07m size=(8.38, 8.07, 8.48) center=(38.60, 4.68, 341.00) groundDist=Infinitym`
  - `War Front Pieces/WF_HouseB [kw=House] h=4.92m size=(6.00, 4.92, 5.99) center=(42.40, 4.91, 346.50) groundDist=Infinitym`
- **Oversized / Misaligned Colliders — Horizontal > 1.0 m (BUG):** 0
- **Oversized Colliders — Vertical Top Only > 1.0 m (Review):** 1
  - `Guard-lord Court/Court Barrier (BoxCollider): topProtrusion=2.95m col=c=(24.50, 8.00, 423.40) s=(5.20, 3.40, 0.40) vis=c=(24.50, 6.64, 423.40) s=(5.00, 0.22, 0.12)`
- **Under-Covered Prop Colliders — Visual Extends > 0.65 m Past Box (BUG/Review):** 0
- **Meshless Non-Standard Solid Colliders (Info):** 0
- **Degenerate / Null-Mesh Colliders (BUG):** 0

## SaltPans (`Assets/Echo/Scenes/SaltPans.unity`)

- **Spawn:** `(-0.40, 6.05, 0.00)` — CLEAR
- **Orphan Hidden Colliders (BUG):** 0
- **Intentional Hidden Rails / Edges / Decks (Preserved):** 1
  - `Salt Pans Land/SP_Rail (MeshCollider, bounds=c=(-0.31, 4.00, 61.30) s=(92.87, 14.00, 133.30))`
- **Missing Solid Obstacle Colliders — Playable / Bordering (BUG):** 0
- **Missing Solid Obstacle Colliders — Distant / Off-Ground:** 0
- **Oversized / Misaligned Colliders — Horizontal > 1.0 m (BUG):** 0
- **Oversized Colliders — Vertical Top Only > 1.0 m (Review):** 2
  - `Mirror Ray Pool/Way Back (BoxCollider): topProtrusion=2.95m col=c=(6.00, 1.60, 94.00) s=(8.60, 3.40, 0.40) vis=c=(6.00, 0.24, 94.00) s=(8.40, 0.22, 0.12)`
  - `Mirror Ray Pool/Way On (BoxCollider): topProtrusion=2.95m col=c=(-9.40, 1.80, 116.80) s=(3.76, 3.40, 4.66) vis=c=(-9.40, 0.44, 116.80) s=(3.42, 0.22, 4.33)`
- **Under-Covered Prop Colliders — Visual Extends > 0.65 m Past Box (BUG/Review):** 1
  - `Salt Pans Parts/Store Lever (BoxCollider): underXZ=0.72m (x=0.00, z=0.72) col=c=(36.80, 5.90, 69.80) s=(1.40, 2.60, 1.30) vis=c=(36.80, 6.43, 69.23) s=(0.60, 1.48, 1.59)`
- **Meshless Non-Standard Solid Colliders (Info):** 0
- **Degenerate / Null-Mesh Colliders (BUG):** 0

## Highmarch (`Assets/Echo/Scenes/Highmarch.unity`)

- **Spawn:** `(-0.60, 0.05, 0.40)` — CLEAR
- **Orphan Hidden Colliders (BUG):** 0
- **Intentional Hidden Rails / Edges / Decks (Preserved):** 1
  - `Highmarch Land/HM_Rail (MeshCollider, bounds=c=(10.10, 11.47, 62.65) s=(88.72, 40.74, 180.21))`
- **Missing Solid Obstacle Colliders — Playable / Bordering (BUG):** 0
- **Missing Solid Obstacle Colliders — Distant / Off-Ground:** 0
- **Oversized / Misaligned Colliders — Horizontal > 1.0 m (BUG):** 0
- **Oversized Colliders — Vertical Top Only > 1.0 m (Review):** 0
- **Under-Covered Prop Colliders — Visual Extends > 0.65 m Past Box (BUG/Review):** 0
- **Meshless Non-Standard Solid Colliders (Info):** 0
- **Degenerate / Null-Mesh Colliders (BUG):** 0

## BuriedPass (`Assets/Echo/Scenes/BuriedPass.unity`)

- **Spawn:** `(-4.20, 0.05, 2.00)` — CLEAR
- **Orphan Hidden Colliders (BUG):** 0
- **Intentional Hidden Rails / Edges / Decks (Preserved):** 1
  - `Buried Pass Land/BP_Rail (MeshCollider, bounds=c=(19.80, 8.60, 81.80) s=(54.52, 23.19, 174.52))`
- **Missing Solid Obstacle Colliders — Playable / Bordering (BUG):** 0
- **Missing Solid Obstacle Colliders — Distant / Off-Ground:** 0
- **Oversized / Misaligned Colliders — Horizontal > 1.0 m (BUG):** 0
- **Oversized Colliders — Vertical Top Only > 1.0 m (Review):** 6
  - `Gale Road/Snow Block (BoxCollider): topProtrusion=1.43m col=c=(20.10, 13.43, 97.49) s=(6.90, 4.20, 11.32) vis=c=(19.90, 12.43, 97.38) s=(7.37, 3.33, 11.39)`
  - `Clockhorn Court/Court Stones/Low Wall (BoxCollider): topProtrusion=1.23m col=c=(21.00, 15.10, 133.40) s=(5.47, 3.20, 2.00) vis=c=(20.99, 14.42, 133.36) s=(5.79, 2.11, 3.17)`
  - `Clockhorn Court/Court Stones/Low Wall (BoxCollider): topProtrusion=1.23m col=c=(39.60, 15.10, 132.20) s=(5.46, 3.20, 2.18) vis=c=(39.61, 14.42, 132.15) s=(5.82, 2.11, 3.34)`
  - `Clockhorn Court/Court Stones/Low Wall (BoxCollider): topProtrusion=1.23m col=c=(30.60, 15.10, 146.00) s=(5.44, 3.20, 1.18) vis=c=(30.59, 14.42, 145.95) s=(5.58, 2.11, 2.36)`
  - `Clockhorn Court/Way Back (BoxCollider): topProtrusion=2.95m col=c=(30.00, 15.00, 121.70) s=(6.20, 3.40, 0.40) vis=c=(30.00, 13.64, 121.70) s=(6.00, 0.22, 0.12)`
  - `Clockhorn Court/Way On/Court Side (BoxCollider): topProtrusion=2.95m col=c=(15.80, 15.00, 147.00) s=(3.93, 3.40, 5.75) vis=c=(15.80, 13.64, 147.00) s=(3.59, 0.22, 5.43)`
- **Under-Covered Prop Colliders — Visual Extends > 0.65 m Past Box (BUG/Review):** 0
- **Meshless Non-Standard Solid Colliders (Info):** 0
- **Degenerate / Null-Mesh Colliders (BUG):** 0

## Ashforge (`Assets/Echo/Scenes/Ashforge.unity`)

- **Spawn:** `(-1.00, 0.05, 0.00)` — CLEAR
- **Orphan Hidden Colliders (BUG):** 0
- **Intentional Hidden Rails / Edges / Decks (Preserved):** 1
  - `Ashforge Land/AF_Rail (MeshCollider, bounds=c=(6.46, 11.58, 69.60) s=(126.43, 32.42, 153.72))`
- **Missing Solid Obstacle Colliders — Playable / Bordering (BUG):** 0
- **Missing Solid Obstacle Colliders — Distant / Off-Ground:** 0
- **Oversized / Misaligned Colliders — Horizontal > 1.0 m (BUG):** 0
- **Oversized Colliders — Vertical Top Only > 1.0 m (Review):** 2
  - `Kiln Court/Way Back (BoxCollider): topProtrusion=2.95m col=c=(-39.50, 23.50, 97.70) s=(6.20, 3.40, 0.40) vis=c=(-39.50, 22.14, 97.70) s=(6.00, 0.22, 0.12)`
  - `Kiln Court/Way On (BoxCollider): topProtrusion=2.95m col=c=(-42.00, 23.50, 130.30) s=(6.60, 3.40, 1.20) vis=c=(-42.00, 22.14, 130.30) s=(6.37, 0.22, 0.90)`
- **Under-Covered Prop Colliders — Visual Extends > 0.65 m Past Box (BUG/Review):** 0
- **Meshless Non-Standard Solid Colliders (Info):** 0
- **Degenerate / Null-Mesh Colliders (BUG):** 0

## Fenlight (`Assets/Echo/Scenes/Fenlight.unity`)

- **Spawn:** `(0.00, 1.05, 0.00)` — CLEAR
- **Orphan Hidden Colliders (BUG):** 0
- **Intentional Hidden Rails / Edges / Decks (Preserved):** 2
  - `Fenlight Land/FL_Deck (MeshCollider, bounds=c=(1.55, 1.00, 52.42) s=(75.11, 0.00, 104.96))`
  - `Fenlight Land/FL_Rail (MeshCollider, bounds=c=(-3.25, 2.13, 97.40) s=(84.62, 8.53, 209.32))`
- **Missing Solid Obstacle Colliders — Playable / Bordering (BUG):** 0
- **Missing Solid Obstacle Colliders — Distant / Off-Ground:** 0
- **Oversized / Misaligned Colliders — Horizontal > 1.0 m (BUG):** 0
- **Oversized Colliders — Vertical Top Only > 1.0 m (Review):** 2
  - `Drowned Court/Way Back (BoxCollider): topProtrusion=2.95m col=c=(2.00, 1.50, 150.70) s=(7.20, 3.40, 0.40) vis=c=(2.00, 0.14, 150.70) s=(7.00, 0.22, 0.12)`
  - `Drowned Court/Way On (BoxCollider): topProtrusion=2.95m col=c=(2.00, 1.50, 185.40) s=(7.20, 3.40, 0.40) vis=c=(2.00, 0.14, 185.40) s=(7.00, 0.22, 0.12)`
- **Under-Covered Prop Colliders — Visual Extends > 0.65 m Past Box (BUG/Review):** 2
  - `Town/Dry Reeds (BoxCollider): underXZ=1.47m (x=1.47, z=0.97) col=c=(-27.20, 3.00, 41.60) s=(3.55, 4.00, 6.86) vis=c=(-27.49, 2.51, 41.45) s=(5.90, 3.01, 8.49)`
  - `Town/Dry Reeds (BoxCollider): underXZ=1.47m (x=1.04, z=1.47) col=c=(-30.40, 3.00, 26.80) s=(6.56, 4.00, 4.37) vis=c=(-30.51, 2.51, 27.11) s=(8.41, 3.01, 6.69)`
- **Meshless Non-Standard Solid Colliders (Info):** 0
- **Degenerate / Null-Mesh Colliders (BUG):** 0

## Greenwood (`Assets/Echo/Scenes/Greenwood.unity`)

- **Spawn:** `(-16.00, 6.45, -21.00)` — CLEAR
- **Orphan Hidden Colliders (BUG):** 0
- **Intentional Hidden Rails / Edges / Decks (Preserved):** 3
  - `Land/GU_Edge (MeshCollider, bounds=c=(21.46, 11.53, 146.70) s=(94.14, 18.52, 165.40))`
  - `Land/GU_Deck (MeshCollider, bounds=c=(2.88, 9.99, 136.50) s=(41.25, 7.11, 29.50))`
  - `Land/GD_Edge (MeshCollider, bounds=c=(1.11, 4.97, 18.36) s=(39.82, 12.85, 91.29))`
- **Missing Solid Obstacle Colliders — Playable / Bordering (BUG):** 0
- **Missing Solid Obstacle Colliders — Distant / Off-Ground:** 0
- **Oversized / Misaligned Colliders — Horizontal > 1.0 m (BUG):** 0
- **Oversized Colliders — Vertical Top Only > 1.0 m (Review):** 2
  - `Root Hall Court/Way Back (BoxCollider): topProtrusion=2.95m col=c=(26.50, 16.46, 190.30) s=(0.40, 3.40, 4.60) vis=c=(26.50, 15.10, 190.30) s=(0.12, 0.22, 4.40)`
  - `Root Hall Court/Way On (BoxCollider): topProtrusion=2.95m col=c=(6.00, 16.46, 206.40) s=(5.13, 3.40, 4.13) vis=c=(6.00, 15.10, 206.40) s=(4.80, 0.22, 3.79)`
- **Under-Covered Prop Colliders — Visual Extends > 0.65 m Past Box (BUG/Review):** 0
- **Meshless Non-Standard Solid Colliders (Info):** 1
  - `Hall Road/Ringed Cedar/Girth (BoxCollider, bounds=c=(44.25, 17.50, 190.30) s=(3.30, 7.00, 3.50))`
- **Degenerate / Null-Mesh Colliders (BUG):** 0

## TideLock (`Assets/Echo/Scenes/TideLock.unity`)

- **Spawn:** `(12.00, 0.05, 341.50)` — CLEAR
- **Orphan Hidden Colliders (BUG):** 0
- **Intentional Hidden Rails / Edges / Decks (Preserved):** 0
- **Missing Solid Obstacle Colliders — Playable / Bordering (BUG):** 0
- **Missing Solid Obstacle Colliders — Distant / Off-Ground:** 0
- **Oversized / Misaligned Colliders — Horizontal > 1.0 m (BUG):** 0
- **Oversized Colliders — Vertical Top Only > 1.0 m (Review):** 0
- **Under-Covered Prop Colliders — Visual Extends > 0.65 m Past Box (BUG/Review):** 0
- **Meshless Non-Standard Solid Colliders (Info):** 0
- **Degenerate / Null-Mesh Colliders (BUG):** 0

