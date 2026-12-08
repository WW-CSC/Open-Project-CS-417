# The Hunt — Psalter & Miracle API

Programmer reference for the Psalter, its page content, and Miracle casting MVP. Use the `Psalter` component as the main entry point; the book manages its own leaves, animations, selection, and effect instances.

## 1. Setup

Instantiate `PsalterPrefab` or reference an existing scene instance. The scripts use Unity, the Input System, TextMeshPro, and world-space canvases.

```csharp
[SerializeField] private Psalter psalter;
[SerializeField] private BaseMiracleDefinition shieldMiracle;
```

On the Psalter Inspector, configure:

| Field | Purpose |
| --- | --- |
| `leafPrefab` | `LeafPrefab`, instantiated as needed. |
| `frontCoverLayoutPrefab` | `FrontCoverLayoutPrefab`, containing `PsalterFrontCoverContent`. |
| `testMiracles` | Optional initial Miracle definitions, in reading order. |
| `openAction`, `closeAction`, `nextPageAction`, `previousPageAction`, `castAction` | Optional Input System action references. Use distinct Button bindings. |
| `openAnimDuration`, `closeAnimDuration`, `nextPageAnimDuration`, `previousPageAnimDuration` | Durations in seconds used by the input callbacks. |
| `castOrigin` | Optional effect anchor (a child Transform is recommended); defaults to the Psalter root. Local +Z is the shield's outward direction. |

`Awake()` initializes the book. `Start()` sets the default cover to "Psalterium / Ordo Benedictinus" and adds `testMiracles`. Use the APIs after startup to avoid having custom cover text overwritten. Input subscriptions are managed on enable/disable; shared actions are enabled but not disabled by the Psalter. There is no held-book check yet.

## 2. Psalter — book and inventory

### Navigation

| Public API | Behavior |
| --- | --- |
| `bool isOpen { get; }` | True when the cover is fully open; does not indicate that page turning is finished. |
| `void Open(float duration, Action onAnimComplete)` | Opens the cover. |
| `void Close(float duration, Action onAnimComplete)` | Closes the cover; retains the turned-leaf count. |
| `void NextPage(float duration, Action onAnimComplete)` | Turns one physical leaf to the left. |
| `void PreviousPage(float duration, Action onAnimComplete)` | Turns one physical leaf to the right. |

Navigation is coroutine-based. Pass a non-null callback (`() => {}` if unused). A duration of `0f` applies the final pose immediately. Calls are ignored while another book animation is running, at page boundaries, or when the requested operation is otherwise invalid (e.g. turning a closed book). Ignored calls do not invoke the callback. Disabling the book interrupts animations without invoking their completion callbacks.

```csharp
// Starting with a closed, unturned book containing at least one Miracle:
psalter.Open(0.3f, () => {
    psalter.NextPage(0.3f, () => {
        Debug.Log(psalter.GetCurrentMiracle()?.miracleName);
    });
});
```

### Content and leaf management

| Public API | Behavior |
| --- | --- |
| `void SetFrontCover(string title, string subtitle)` | Replaces the cover layout with the specified text. |
| `void AddMiracle(BaseMiracleDefinition m)` | Appends a paired illustration/text spread in reading order. Rejects null definitions or calls during animations. |
| `void CreateEmptyLeaf()` | Inserts a blank physical leaf at the top of the closed stack. |
| `Leaf GetLeaf(int stack_index)` | Retrieves a physical leaf; throws `ArgumentException` for an invalid index on an initialized book. |
| `void RemoveLeaf(int stack_index)` | Removes a physical leaf and renumbers the remaining pages. Invalid indices are ignored with a warning. |

```csharp
psalter.SetFrontCover("Psalterium", "Ordo Benedictinus");
psalter.AddMiracle(shieldMiracle); // e.g. when a prayer is collected
```

A **leaf** has two **page faces**. A Miracle occupies a spread across two adjacent leaves: the back of the turned leaf (left illustration) and the front of the next leaf (right text). Physical stack indices are zero-based from the bottom of the closed book; index `0` is the last leaf in reading order. Displayed page numbers are one-based and follow reading order. For a book built only through `AddMiracle`, the initial open view has no Miracle; turn once to see the first, then once per subsequent Miracle.

The book automatically updates thickness, pivots, pose and page numbers when leaves change. Only modify leaves while the book is idle; `CreateEmptyLeaf()` and `RemoveLeaf()` do not guard against animations. Removing a leaf may invalidate one or two Miracle spreads. Prefer `AddMiracle` over constructing Miracle pages manually; it creates their pairing. No public leaf count, jump-to-page, remove-by-Miracle, duplicate prevention, or persistence API is provided yet.

## 3. Miracle definition and casting

`BaseMiracleDefinition` is a ScriptableObject describing a Miracle, not its runtime state. Create an asset through **Assets > Create > TheHunt > Miracle**.

| Public field | Purpose |
| --- | --- |
| `id`, `miracleName` | Identifier and display name (no uniqueness enforcement). |
| `rubric`, `psalmNumber`, `verseNumber` | Page heading and prayer instructions. |
| `vulgate`, `translation` | Latin prayer and translation. |
| `graphic` | Sprite for the left page. |
| `gesture` | Required `MiracleGesture` for gesture-based casting. |
| `effect` | `BaseMiracleEffect` component on the root of an active effect prefab. |

Assign the prefab from the Project window directly to `effect`, not its `.cs` script or a scene object. If assignment fails, check that the prefab has a concrete effect component and no missing scripts. Preserve `.meta` files when moving assets.

`MiracleGesture` values: `SignOfTheCross`, `RaiseBook`, `Orans`, `Circle`, `DownwardStrike`, `Genuflection`. The enum describes a gesture; it does not recognize one.

### Casting API (on `Psalter`)

| Public API | Behavior |
| --- | --- |
| `BaseMiracleDefinition? GetCurrentMiracle()` | Returns the definition of the currently visible, paired Miracle spread, or `null` if the book is disabled, closed, animating or has no valid spread. |
| `bool TryCastCurrentMiracle()` | Attempts to cast the current Miracle without checking gestures (MVP/debug input). |
| `bool TryCastCurrentMiracle(MiracleGesture gesture)` | Attempts to cast only if the supplied gesture matches the visible definition. |

```csharp
// Button or debug input:
if (!psalter.TryCastCurrentMiracle()) {
    Debug.Log("Cannot cast from the current spread.");
}

// In a future gesture recognizer, after recognizing a complete gesture:
psalter.TryCastCurrentMiracle(MiracleGesture.SignOfTheCross);
```

For gestures that take time, remember the selected definition at gesture start and check it is still visible when the gesture finishes. Cancel recognition on page changes or closure.

A valid spread is necessary but not sufficient to cast: the effect must be assigned and enabled on an active prefab, and the anchor must be active. On success the Psalter instantiates the effect under the anchor, sets its local position/rotation to zero/identity, replaces the prior effect and calls `Cast()`. Only one effect is managed at a time per book. Failed validation leaves the previous effect alone. Closing or turning pages does not end an existing effect; disabling the Psalter does. `true` means the cast was dispatched; the effect's `void Cast()` does not report its own gameplay success.

## 4. Effect API and extension

`BaseMiracleEffect : MonoBehaviour` defines `public abstract void Cast()`. Each cast creates a new instance, so keep duration, charges and other mutable state on the instance rather than the definition asset. Effects can destroy their own GameObject when finished.

To implement another Miracle, create a concrete subclass, attach it to the root of a prefab, assign that prefab to a Miracle definition's `effect`, then add the definition to the book.

```csharp
using UnityEngine;

public class ExampleMiracleEffect : BaseMiracleEffect {
    public override void Cast() {
        Debug.Log("Miracle cast!");
        // Add gameplay or visual effects here.
        Destroy(gameObject, 2f);
    }
}
```

Save the example as `ExampleMiracleEffect.cs` if using it. Put initialization needed for casting in `Cast()` or `Awake()`, not exclusively in `Start()` (casting occurs immediately after instantiation).

### Shield — `ShieldMiracleEffect`

- `Cast()` creates a placeholder gold plate/red cross and initializes durability. The effect follows the cast anchor; repeated `Cast()` calls on the same instance do nothing.
- `int HitsRemaining { get; }` exposes remaining durability.
- `bool TryBlockHit()` consumes one hit if the Shield is active and has durability. Returns `true` for every accepted hit, including the last; at zero it disables and destroys itself.
- Inspector settings: `offset`, `size`, `shieldColor`, `crossColor`, `maxHits` (default 3). Dimensions and offset are local units and inherit anchor scale.

**Combat integration:** the placeholder geometry has no working colliders. Combat code must determine whether the incoming hit actually meets the shield before calling `TryBlockHit()`. The Psalter has no public active-effect getter. With a cast anchor under the book, the current shield can be located in its active children:

```csharp
// Run only in a combat branch where shield interception has been established.
ShieldMiracleEffect shield =
    psalter.GetComponentInChildren<ShieldMiracleEffect>();
if (shield && shield.TryBlockHit()) {
    return; // Hit blocked; do not apply player damage.
}
// Continue with normal damage handling.
```

If using an external cast anchor, query that anchor instead. Do not cache a shield across casts; it may have been destroyed/replaced. Use **Test Block Hit (Play Mode)** on the live Shield component to simulate a hit.

### Lamp — `LampMiracleEffect`

`Cast()` adds a point light that follows the anchor and destroys the effect after its duration. Inspector settings: `color`, `range` (5 world units), `intensity` (3), `duration` (8 seconds, scaled game time). Repeated calls on the same instance do nothing. No additional public methods; hidden-writing reveal and enemy reactions are not connected yet. Use lit materials and enable additional lights in the render pipeline if needed.

## 5. Leaf and page content APIs

These are lower-level APIs for programmers working on book layouts or page content. Use `Psalter` for normal inventory operations.

### `Leaf : MonoBehaviour`

| Public API | Behavior |
| --- | --- |
| `bool HasMiracleLayouts()` | Checks both assigned layout prefabs have the expected components. |
| `BasePsalterLeafContent? GetFrontContent()` | Returns current front content, or null. |
| `BasePsalterLeafContent? GetBackContent()` | Returns current back content, or null. |
| `PsalterLeafMiracleInfo? SetFrontMiracleInfo(BaseMiracleDefinition m)` | Replaces the front layout with the Miracle text. |
| `PsalterLeafMiracleGraphic? SetBackMiracleGraphic(Sprite graphic)` | Replaces the back layout with the illustration. |

Setters instantiate layouts on the correct canvas and destroy the old layout. They return null on invalid layout/setup. Manually replacing a page invalidates an existing Miracle pairing; `AddMiracle` handles pairing and numbering automatically.

### Page layout components

| Class | Public API |
| --- | --- |
| `BasePsalterContent` | Abstract common base; no additional methods. |
| `BasePsalterLeafContent` | `int GetPageNumber()`, `void SetPageNumber(int n)`; updates the displayed number. |
| `PsalterFrontCoverContent` | `string GetTitle()`, `string GetSubtitle()`, `void SetTitle(string)`, `void SetSubtitle(string)`. |
| `PsalterLeafMiracleGraphic` | `Sprite GetGraphic()`, `void SetGraphic(Sprite s)`; preserves aspect ratio, hides image when null. |
| `PsalterLeafMiracleInfo` | Read-only `Miracle` and `PairedGraphic` properties; `void SetMiracle(BaseMiracleDefinition m)`, `void SetPairedGraphic(PsalterLeafMiracleGraphic graphic)`. Also `GetTitle()`, `GetSubtitle()`, `GetMainText()`, `GetFooterText()` (all return string), and corresponding `SetTitle(string)`, `SetSubtitle(string)`, `SetMainText(string)`, `SetFooterText(string)`. |

The info and graphic components inherit page-number methods. `SetMiracle` fills the text fields, formats the psalm number and clears the previous pairing; pair again if manually building a spread. Text/graphic setters change the displayed content, not the ScriptableObject.

```csharp
// Inspect an existing leaf and customize its illustration (if present).
Leaf leaf = psalter.GetLeaf(0); // requires at least one leaf
if (leaf.GetBackContent() is PsalterLeafMiracleGraphic page) {
    Debug.Log(page.GetPageNumber());
    page.SetGraphic(shieldMiracle.graphic);
}
```

## 6. Prefab structure

The runtime looks up named children, so preserve these names and nesting (`Psalter.PsalterComponent` contains the book's lookup constants).

```text
PsalterPrefab (Psalter)
├── Spine
├── BackCover
├── FrontCoverPivot
│   └── FrontCover
│       └── Canvas
├── LeafSpawnRef
└── LeafPivotN (runtime generated)
    └── LeafPrefab (Leaf)
        └── LeafContentRoot
            ├── FrontCanvas
            └── BackCanvas
```

The Psalter is authored closed, with +X toward the leaves and the binding along local Z. `LeafPrefab` must have the info and graphic layout prefab references assigned. `FrontCoverLayoutPrefab`, `LeafInfoLayoutPrefab`, and `LeafGraphicLayoutPrefab` contain their corresponding content components and serialized TMP/Image references. These layouts are instantiated at runtime. Do not manually rearrange runtime leaf pivots.

## 7. Current limitations / quick testing

Use the Psalter's **Cast Current Miracle (Play Mode)** context menu or assign `castAction` (e.g. keyboard C). Open, turn to a Miracle, and cast. Verify that casting while closed/turning fails, successful recasts replace effects, the Shield disappears after three accepted hits, and the Lamp expires. These are expected behaviors, not a report of executed Unity tests.

Not implemented: actual XR gesture recognition, held-book gating, automatic shield interception, Fides/cooldowns, Fervor, gold depletion, upgrades, enemy flags, or hidden-writing reveal. No cast-completed event is exposed; integrations can use the casting method's return value when they initiate a cast. Button casts currently bypass gesture validation and resource spending.

Reference version: original Psalter/page scripts and `MiracleCastingMVP.zip` replacements, effects, and assets. Later local changes are not reflected here.
