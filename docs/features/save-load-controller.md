# Spec: VNSaveLoadController

Status: **implementing** (spec written first, code follows in a separate commit).

## Why

`VNSaveSystem`/`VNSaveData` (already in the project) can read and write save slots, but nothing
calls them except hand-written game code — there's no component a UI button can be wired to. This
adds that thin layer: a `MonoBehaviour` whose public methods are exactly what a save/load screen's
buttons need, so wiring up "Save" / "Load" / "Delete" buttons for a given slot is an Inspector
`onClick` hookup (Unity lets a persistent listener bind a method's `int` argument per-button),
not more code.

This is **not** the save/load screen itself (no slot list UI, no thumbnails) — just the controller
behind one. The screen is separate, later work.

## New type: `VNSaveLoadController` (`VNKit/Runtime/VNSaveLoadController.cs`)

`[RequireComponent(typeof(VNPlayer))]`, added to the same GameObject as `VNPlayer`.

Fields:
- `public VNStory story;` — which story `LoadSlot()` loads into. Optional: if left unassigned,
  falls back to the `VNPlayer`'s own currently-assigned `story` at call time (so in the common case
  of one story per scene, nothing needs setting here at all).
- `public VNSaveSlotEvent onSaved;` / `onLoaded;` / `onLoadFailed;` / `onDeleted;` — each a
  `UnityEvent<int>` (custom serializable subclass `VNSaveSlotEvent`, same reason `UnityEvent<T>`
  always needs one: Unity can't serialize the open generic directly), passing the slot number, for
  wiring UI feedback (toasts, re-enabling buttons, refreshing a slot list) without polling.

Methods (the "needed methods" this controller exists for):
- `void SaveSlot(int slot)` — `VNSaveSystem.Save(player, slot)`, then raises `onSaved`.
- `void LoadSlot(int slot)` — `VNSaveSystem.Load(player, EffectiveStory, slot)`; raises `onLoaded`
  on success, `onLoadFailed` otherwise (slot empty/corrupt, or no story available to load into).
- `void DeleteSlot(int slot)` — `VNSaveSystem.DeleteSave(slot)`, then raises `onDeleted`.
- `bool HasSave(int slot)` — passthrough to `VNSaveSystem.HasSave`, for a button to check before
  enabling itself.
- `VNSaveSlotInfo GetSlotInfo(int slot)` — reads a slot's metadata (via
  `VNSaveSystem.TryReadMeta`) into a small struct a slot-list UI can bind to directly, without that
  UI needing to know about `VNSaveData`/JSON at all: `{ int slot; bool hasSave; DateTime savedAt;
  string nodeId; }` (`hasSave = false` and the rest default when the slot is empty).

No new UI is built in this round (no `VNPlayerSetup` changes) — this is the controller a save/load
screen will be wired to once that screen exists.

## Non-goals for this round

- The save-slot screen itself (list of slots, thumbnails, confirm-overwrite/confirm-delete
  dialogs).
- Auto-save / quicksave slots as a distinct concept (nothing stops using slot `0` for that from
  outside code already).
- Cloud saves / multiple save profiles.

## Changes during implementation

Shipped exactly as specified: `VNSaveLoadController.cs` + a small `VNSaveSlotInfo.cs` struct file
(split out rather than nested, so other code/UI can reference the struct without pulling in the
controller). `VNSaveSlotEvent` (the serializable `UnityEvent<int>` subclass) lives in the same file
as the controller since nothing else needs it independently. README's Concepts > Save / load
section documents the controller's API. No UI was built, per the spec's non-goals.
