# Spec: Dialogue backlog, Auto-play, Skip

Status: **implementing** (spec written first, code follows in a separate commit).

## Why

VNKit already has the backbone of a visual novel (branching graph, variables/conditions,
save/load, multi-character scenes, audio, Start/End transitions). What it's missing is the set of
quality-of-life features players expect from *any* finished VN, regardless of story content:

- a way to re-read lines they scrolled past too fast (**backlog**),
- a way to let the story play itself when they just want to watch (**auto-play**),
- a way to blow through text they've already read, e.g. after loading a save or re-converging
  from a different branch, without re-reading it line by line (**skip**).

This spec covers those three. It does not cover voice-over, localization, a title screen, a
settings menu, or persisting any of this to save data — those are separate, later work.

## New runtime types

### `VNBacklogEntry` (`VNKit/Runtime/VNBacklogEntry.cs`)

A plain data record of one past line, nothing more:

```csharp
public struct VNBacklogEntry
{
    public string nodeId;
    public string speaker;   // may be empty
    public string text;
}
```

### `VNBacklogPresenter` (`VNKit/Runtime/VNBacklogPresenter.cs`)

Same pooled-row pattern as `VNChoicePresenter`: owns a `RectTransform` content container (meant to
sit inside a `ScrollRect`) and a row template (a `TMP_Text`), instantiates rows lazily and reuses
them, never destroys them. `Show(IReadOnlyList<VNBacklogEntry>)` repopulates the pool (newest entry
last, so a `ScrollRect` showing the bottom reads naturally) and `Clear()` hides every pooled row
without destroying it. No animation — this is a static list to read, not a flourish.

## `VNPlayer` additions

### Backlog

- `[Header("Backlog")] public RectTransform backlogContainer;` — the `ScrollRect`'s `Content`.
  Optional: if unassigned, the backlog is still recorded internally (so `Backlog` as an API still
  works) but nothing is rendered.
- `public TMP_Text backlogEntryTemplate;` — the row template (one `TMP_Text` per past line,
  formatted as `"Speaker: text"` or just `"text"` when there's no speaker).
- `public GameObject backlogPanel;` — the whole panel (background + scroll view), toggled on/off.
  Optional.
- `public int maxBacklogEntries = 200;` — oldest entries are dropped past this cap.
- `public IReadOnlyList<VNBacklogEntry> Backlog { get; }` — read-only public access, e.g. for a
  custom backlog UI that doesn't use the built-in presenter.
- `public void ToggleBacklog()` — flips `backlogPanel.activeSelf` and, when turning it on, pushes
  the current list into `VNBacklogPresenter`.

Recording: every time `Show()` displays a **Story**-kind frame with non-empty speaker and/or text,
an entry is appended (`nodeId`, `speaker`, `text`) — captured once, synchronously, the instant the
frame is shown, independent of the typewriter and of skip/auto-play, so the backlog always has the
*full* line even if the player skipped past the typewriter or the whole frame. Start/End frames
never produce entries (they have no dialogue content). The backlog is cleared at the top of
`Play()` (a fresh playthrough starts with an empty log) — not in `ApplyState()`, since resuming a
save conceptually continues a playthrough rather than starting one (see Limitations: the backlog
still won't contain anything from *before* the save, since it isn't persisted).

### Auto-play

- `[Header("Auto / Skip")] public bool autoPlay;` — current on/off state. A public field rather
  than a method-only toggle so it can be bound directly to a `Toggle`/`Button` the same way
  `playOnStart` already is.
- `public float autoPlayDelay = 1.2f;` — extra pause, in seconds, after the typewriter finishes
  before auto-advancing. (Not scaled by text length — the typewriter itself already took
  proportionally longer for longer text; this is just the "time to actually read it" pause after.)
- `public void SetAutoPlay(bool on)` — convenience setter for UI wiring (so a single `Button`'s
  `onClick` can call it without a bool parameter needing a separate inspector hookup).

Behavior, checked once per frame in `Update()`: if `autoPlay` is on, `current` is a Story-kind
frame, the typewriter isn't running, and there are **no eligible choices waiting** (neither
currently shown nor about to be, i.e. `waitingForChoices` is false and
`currentEligibleChoices` is empty), start (or continue) a countdown from `autoPlayDelay`; once it
elapses, advance exactly the way a manual `Advance()` click would (reuses the same
`ResolveNext`/`GoTo` path). The countdown resets whenever a new frame is shown. **Auto-play never
auto-picks a choice** — the instant eligible choices exist, the countdown stops dead and control
sits with the player, same as it would without auto-play on at all.

### Skip

- `public bool skipEnabled;` — current on/off state, same binding pattern as `autoPlay`.
- `public void SetSkip(bool on)` — convenience setter, same reasoning as `SetAutoPlay`.

Behavior, also checked once per frame in `Update()`, and mutually exclusive in effect with
auto-play's countdown (if skip is on, it takes over and auto-play's timer is simply not ticked —
there's no reason to wait out a delay when skip would plow through anyway): while `skipEnabled`
is on, a Story-kind frame has no eligible choices, and its `id` is already in the **seen set**
(see below), the typewriter is completed instantly and the frame is advanced *immediately*
(no delay) via the same `ResolveNext`/`GoTo` path, every `Update()` tick, until one of:

- the next frame's id is **not** in the seen set yet → skip **turns itself off** (sets
  `skipEnabled = false`) and the frame renders normally, so nothing unread is ever silently
  consumed; or
- eligible choices appear → skip stops advancing and waits for a manual pick, same guarantee as
  auto-play; or
- an End frame is reached → `ShowEnd()` takes over as normal; skip doesn't fight it.

**Seen set:** `VNPlayer` keeps a `HashSet<string> seenNodeIds` of every Story-kind frame id that
has ever been shown this session. A frame is added to it the instant `Show()` displays it (same
moment a backlog entry is recorded), regardless of whether skip is on. This set is **not** cleared
by `Restart()`/re-`Play()`-ing the *same* `VNStory` (so skip remains useful right after a restart,
or after loading a save on the same story and backing up to try a different choice) — it's only
reset when `Play()` is called with a **different** `VNStory` reference than the one currently
assigned.

## UI (`VNPlayerSetup.Create()`)

Three small buttons added to the existing in-scene player, consistent with the project's existing
raw-uGUI style (plain `Image` + `TMP_Text` + `Button`, no third-party UI toolkit):

- A **LOG** button (top-left) → `player.ToggleBacklog()`.
- An **AUTO** toggle button (top-right area) → `player.SetAutoPlay(!player.autoPlay)` and reflects
  current state via its own color (on/off tint), not a separate `Toggle` component — matches the
  project's existing preference for minimal component surface.
- A **SKIP** toggle button, same pattern, next to AUTO.
- A backlog panel: a dark semi-transparent background `Image` covering most of the screen,
  containing a `ScrollRect` (`Viewport` + `Content` with a `VerticalLayoutGroup` +
  `ContentSizeFitter`, same construction style already used for the choices container) and the row
  template, all parented under the panel so toggling the panel's `GameObject` shows/hides
  everything at once. Starts inactive. Placed above the curtain in sibling order (it's a UI
  overlay, not part of the "scene" the curtain fades) but below nothing else that needs clicks —
  its background `Image` *does* set `raycastTarget = true` so it blocks clicks to the scene while
  open, same as any modal panel.

All of the above are optional serialized fields, same convention as `curtain`: an unwired
`VNPlayer` keeps working exactly as it did before this feature (backlog recording happens
internally either way since it's cheap bookkeeping, but nothing renders; auto-play/skip fields
simply default to off).

## README updates

- Remove backlog/auto-skip from "Known limitations" (they're no longer missing).
- Add a short "Backlog, auto-play, skip" subsection to `## Concepts` describing the three features
  and the public API above (for anyone driving `VNPlayer` from their own UI instead of the
  generated one).
- Add a new known limitation: seen-set and backlog are session-only — they are not part of
  `VNSaveData`/`VNSaveSystem`, so they don't survive a domain reload or an app restart. (Flagged
  explicitly rather than silently, since it limits skip's usefulness right after loading a save
  in a fresh session — everything will read as "unseen" until shown again.)

## Non-goals for this round

- Persisting backlog/seen-set in save files.
- Rewind: clicking a backlog entry to jump back and actually resume play from there. This backlog
  is read-only history, not a time machine — doing it properly means snapshotting variable state
  per-line, which is a bigger, separate feature.
- A dedicated settings menu for `autoPlayDelay`/typewriter speed/volume — out of scope here; the
  fields exist on `VNPlayer` and are inspector/code-tunable, but no in-game settings UI is built.

## Changes during implementation

- The spec said the AUTO/SKIP buttons reflect state "via its own color... not a separate `Toggle`
  component" but didn't nail down how the tint gets refreshed at runtime. Shipped as a small new
  `VNAutoSkipButtons` MonoBehaviour (`VNKit/Runtime/VNAutoSkipButtons.cs`): wires both buttons'
  `onClick` to `SetAutoPlay`/`SetSkip` and tints them every frame from `player.autoPlay`/
  `player.skipEnabled`. Added by `VNPlayerSetup` alongside `VNPlayer` on the generated root object.
  Everything else matches the spec as written.
