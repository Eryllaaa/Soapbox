# Ajouter une pièce au Builder — Guide pas à pas

Ce guide explique **comment fonctionne le builder** et **comment ajouter une nouvelle pièce**
(déco, structure, siège, roue, châssis…). Tout est *data-driven* : une pièce = un **prefab**
+ un **PartData** (ScriptableObject) ajouté au **catalogue**. Aucun code à écrire pour une
pièce normale.

---

## 0. Comment ça marche (vue d'ensemble)

```
PartCatalog (SO)  ─► PartBrowserUI / ChassisMenuUI   (listent les pièces)
      │
      ▼
   PartData (SO)  ──► décrit une pièce : id, nom, coût, poids, taille, catégorie, PREFAB
      │
      ▼
   Prefab  ──► PartInstance (identité) + PartAttachments (cache des sockets)
             + AttachmentPoint(s) (les points d'accroche)
             + collider(s) + PaintProxy (peinture) + PartJuice (effet d'apparition)
```

- **PartCategory** (SO) : la famille d'une pièce (Chassis, Wheel, Seat, Structure, Decoration,
  Engine, Prop). Chaque catégorie a un **Role** (None/Chassis/Wheel/Seat) utilisé par la
  validation et les stats. Ce sont des **assets**, pas un enum → on peut en ajouter sans coder.
- **PlacementController** gère le fantôme, le snapping et la pose.
- **VehicleAssembler** transforme le build en véhicule conduisible au **Test** (Rigidbody,
  roues, `VehicleController`).

**Layers utilisés** (Project Settings ▸ Tags and Layers) :
- `Ground` (6) : la plateforme de build.
- `Parts` (7) : tous les maillages/colliders de pièces (sélection, placement, physique).
- `Paint` (8) : les **PaintProxy** (colliders de peinture uniquement).

**Dossiers :**
- Prefabs de pièces : `Assets/02_Prefabs/0_Parts/`
- PartData : `Assets/05_ScriptableObjects/Parts/`
- Catégories : `Assets/05_ScriptableObjects/`
- Catalogue : `Assets/05_ScriptableObjects/PartCatalog.asset`
- Matériaux : `Assets/03_Assets/Materials/`

---

## 1. Règles d'or (à respecter pour CHAQUE pièce)

1. **La racine du prefab est à l'échelle (1,1,1).** Le solveur de snapping suppose une échelle
   unitaire sur la racine. Le maillage visuel est un **enfant** que tu peux redimensionner.
2. **Pas de Rigidbody sur les pièces.** L'assembleur en ajoute un seul, sur la racine du
   véhicule, au moment du Test.
3. **Tout est sur le layer `Parts`** (racine + enfants), sauf les **PaintProxy** (layer `Paint`).
4. Les **sockets** sont de simples GameObjects enfants avec un composant **AttachmentPoint**.

---

## 2. Ajouter une pièce simple (ex. une décoration)

### 2.1 Créer le PartData
1. `Assets/05_ScriptableObjects/Parts/` ▸ clic droit ▸ **Create ▸ Soapbox ▸ Builder ▸ Part Data**.
2. Renseigne :
   - **Id** : identifiant unique et stable (ex. `deco_star`) — sert aux sauvegardes, ne le change plus après coup.
   - **Display Name** : nom affiché (ex. `Star`).
   - **Category** : glisse la catégorie voulue (ex. `4_Decoration`).
   - **Cost** / **Weight (kg)** / **Size** (dimensions approx. en mètres).
   - **Prefab** : on le remplira après (§2.2).
   - **Thumbnail** (optionnel) : un sprite pour le bouton.

### 2.2 Construire le prefab
1. Dans la scène, crée un **GameObject vide** `P_Star` (échelle **1,1,1**). Ce sera la **racine**.
2. Enfant **visuel** : ajoute ton maillage (ex. un Cube/mesh) en enfant, nommé `Mesh`, et
   redimensionne **cet enfant** (jamais la racine). Il garde son collider (BoxCollider/MeshCollider).
3. Mets **toute la hiérarchie sur le layer `Parts`**.
4. Sur la **racine**, ajoute :
   - **PartInstance** → glisse le PartData de §2.1 dans son champ **Data**.
   - **PartAttachments** (juste l'ajouter, il détecte les sockets tout seul).
   - **PartJuice** → glisse `Assets/02_Prefabs/FX/FX_SpawnPuff.prefab` dans **Spawn Fx** (effet d'apparition).
5. **Sockets** (points d'accroche) — voir §5 pour la convention exacte. Pour une déco qui se
   pose *sur* le dessus du châssis/structure :
   - Crée un enfant vide `Socket_Base`, place-le au **bas** de la pièce.
   - Oriente-le **forward vers le bas** : rotation **Euler (90, 0, 0)**.
   - Ajoute **AttachmentPoint**, et dans **Compatible Categories** mets `Chassis`, `Structure`,
     `Decoration` (les surfaces sur lesquelles elle peut se coller).
6. **PaintProxy** (pour pouvoir peindre la pièce) : sous le `Mesh`, crée un enfant `PaintProxy`,
   mets-le sur le layer **`Paint`**, ajoute un **MeshCollider** dont **Mesh = le même maillage**
   que le visuel. (C'est ce collider qui donne les coordonnées UV sous le pinceau. Il est
   désactivé automatiquement au Test.)
7. **Sauve en prefab** dans `Assets/02_Prefabs/0_Parts/P_Star.prefab`, puis supprime l'objet de la scène.

### 2.3 Relier + cataloguer
1. Retourne sur le **PartData** et glisse le prefab `P_Star` dans son champ **Prefab**.
2. Ouvre `Assets/05_ScriptableObjects/PartCatalog.asset` et **ajoute le PartData** à la liste `Parts`.

✅ La pièce apparaît **automatiquement** dans le browser (et sous son onglet de catégorie).

---

## 3. Ajouter une nouvelle CATÉGORIE (optionnel)

1. `Create ▸ Soapbox ▸ Builder ▸ Part Category`.
2. Renseigne **Id** unique, **Display Name**, **Role** (garde `None` sauf si c'est un
   chassis/roue/siège structurel).
3. (Optionnel) ajoute un **onglet de tri** : dans la scène, duplique un `Tab_*` de
   `Canvas/BrowserPanel/CategoryTabs`, change son texte, et dans son **CategoryTabButton**
   mets la nouvelle catégorie.

---

## 4. Ajouter une ROUE (cas spécial)

Une roue embarque une sous-hiérarchie de conduite **pré-câblée**. Le plus simple est de
**dupliquer `P_Wheel.prefab`** puis d'ajuster. Structure attendue :

```
P_Wheel (racine, échelle 1)   ← PartInstance, PartAttachments, WheelRoleProvider, PartJuice
├── Socket_Chassis            ← AttachmentPoint (Compatible = Chassis), à l'origine, forward -X
├── SuspensionAnchor          ← Suspension  +  SphereCollider (r≈0.15, sonde anti-sol)
└── WheelPivot                ← Wheel        (forward = avant du véhicule, right = axe/essieu)
    └── TireVisual            ← (assigné à Wheel._tireVisual)
        └── TireMesh          ← cylindre, rotation Euler(0,0,90), PAS de collider
```

Réglages importants (calqués sur `Assets/02_Prefabs/Vehicle/Test Vehicle.prefab`) :
- **Wheel** : `_tireVisual` = TireVisual ; `_groundCheckDistance` = **0.5** (crucial, sinon la
  roue ne touche jamais le sol → pas de grip ni de direction) ; `_groundMask` = Everything ;
  `_frictionStrength` = 20 ; `_brakingPower` = 2000.
- **Suspension** : `_wheelTransform` = WheelPivot ; `_restDistance` = 0.6 ; `_springStrength` = 150 ;
  `_springDamp` = 10 ; `_groundMask` = Everything.
- **WheelRoleProvider** : `_wheel` = le composant Wheel ; coche **IsSteering** / **IsBrake**.
  (Au Test, seules les roues **avant** dirigent, décidé par la position Z — géré par l'assembleur.)
- **Wheel** et **Suspension** sont **désactivés** dans le prefab (l'assembleur les active au Test).
- **Aucun collider sur le pneu** : la physique est en raycast (suspension). Le seul collider est
  la SphereCollider sur le SuspensionAnchor. (Un PaintProxy reste possible sur le TireMesh pour peindre.)

Puis crée son **PartData** (catégorie `Wheel`) et ajoute-le au catalogue.

---

## 5. Convention d'orientation des sockets (le « enum » d'accroche)

Un **AttachmentPoint** = un point d'accroche. Le **forward (flèche bleue)** pointe vers
**l'extérieur**, dans la direction d'où vient la pièce qui se connecte.

Repères pratiques (le véhicule regarde vers +Z, droite = +X, haut = +Y) :

| Direction voulue du forward | Rotation (Euler) |
|---|---|
| **+Y** (vers le haut, ex. dessus du châssis) | `(-90, 0, 0)` |
| **-Y** (vers le bas, ex. base d'une pièce posée dessus) | `(90, 0, 0)` |
| **+X** (côté droit) | `(0, 90, 0)` |
| **-X** (côté gauche) | `(0, -90, 0)` |

**Compatible Categories** = quelles catégories ce socket accepte. **Liste vide = accepte tout.**
C'est ça ta granularité « précise » : un socket latéral = `[Wheel]`, un socket de dessus =
`[Structure, Decoration, …]`, etc.

⚠️ **Règle de matage symétrique** : un snap ne se produit que si **les DEUX sockets s'acceptent
mutuellement** — le socket cible accepte la catégorie entrante **ET** le socket entrant accepte
la catégorie de la cible. Si une pièce refuse de s'accrocher, vérifie ce couple des deux côtés.

À la pose, le socket entrant se pose sur le socket cible, tourné de 180° pour que les deux
forwards s'opposent (face à face).

---

## 6. Ajouter une variante de CHÂSSIS

Comme §2/§4 mais avec **Category = Chassis** (Role `Chassis`). Le plus simple : **dupliquer
`P_Chassis.prefab`**, changer l'échelle du `Mesh` et repositionner les 4 sockets de roues
(`Socket_Wheel_*`, à `y≈0.6`) + le `Socket_Seat` + les `Socket_Top_*`.

> Astuce : le contenu du châssis est **relevé de +0.7** par rapport à la racine, pour qu'il
> flotte au-dessus de la plateforme pendant le build (racine au sol, corps visible en l'air).

Toute pièce de catégorie **Chassis** ajoutée au catalogue apparaît **automatiquement** dans
l'**écran de sélection du châssis** au lancement.

---

## 7. Rappels sur le flux de jeu (pour comprendre)

- **Placement** : le curseur raycaste le layer `Ground`. Le fantôme s'aimante au socket libre
  compatible le plus proche (dans `snapRadius` ≈ 2.5 m), vert = valide / rouge = collision.
  `Q`/`E` tournent, clic gauche pose, clic droit/Échap annule. Le **premier châssis** se pose
  librement (aucun socket encore) ; tout le reste **doit** s'accrocher.
- **Peinture** : bouton **Brush** → mode peinture (placement/sélection suspendus). Clic-glisser
  sur une pièce = dessin (chaque pièce a sa texture). Le PaintProxy fournit les UV.
- **Test** : l'assembleur valide (≥1 châssis, ≥4 roues, ≥1 siège, rien de flottant), désactive
  les colliders `Paint`, ajoute un **Rigidbody** (masse = poids total, centre de masse abaissé),
  active roues/suspensions, récupère les roues avant pour la direction, et appelle
  `VehicleController.Initialize`. Le sol réapparaît et tu conduis.

---

## 8. Checklist express (pièce normale)

- [ ] PartData créé (Id unique, catégorie, poids, coût, taille).
- [ ] Prefab : racine **échelle 1**, layer `Parts`.
- [ ] Racine : **PartInstance** (Data assigné) + **PartAttachments** + **PartJuice** (FX assigné).
- [ ] Maillage visuel en **enfant** (redimensionné), avec collider.
- [ ] **Socket(s)** : AttachmentPoint + forward correct + Compatible Categories.
- [ ] **PaintProxy** (layer `Paint`, MeshCollider = maillage) pour la peinture.
- [ ] PartData ▸ **Prefab** assigné, et PartData **ajouté au PartCatalog**.

C'est tout — la pièce est jouable, peignable, triable et « juicy » automatiquement.
