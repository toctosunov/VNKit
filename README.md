# VNKit

A small Unity toolkit for branching visual novels: a node-graph story editor, a video-editor-style
timeline for background/music clips, and a runtime player — with story variables, conditional
branching, save/load, and multiple characters on screen at once.

## Requirements

- Unity 2021.3+ (uses `UIElements`/`GraphView` and `TwoPaneSplitView`)
- [TextMeshPro](https://docs.unity3d.com/Manual/com.unity.textmeshpro.html) (Package Manager)
- [DOTween](http://dotween.demigiant.com/) (Asset Store, free)

> **About the assembly definitions.** `VNKit.Runtime.asmdef` references two assemblies named
> `DOTween` and `DOTween.Modules`. Most DOTween installs compile straight into `Assembly-CSharp`
> and don't ship asmdefs of their own — if that's your case, Unity will report missing assembly
> references. Open **Tools > Demigiant > DOTween Utility Panel > Create ASMDEF** in DOTween's own
> menu to generate both (DOTween's core assembly plus its UI/physics/audio "modules" assembly,
> which is where `Image.DOFade`, `RectTransform.DOAnchorPos`/`DOPunchScale`/`DOShakeAnchorPos` and
> `CanvasGroup.DOFade` — all used throughout VNKit's runtime — actually live), or remove both
> entries from `VNKit/Runtime/VNKit.Runtime.asmdef` and let the scripts compile into the default
> assembly instead.
>
> The new Input System package (`com.unity.inputsystem`) needs no asmdef change: `VNPlayerSetup`
> looks up `InputSystemUIInputModule` by reflection when `ENABLE_INPUT_SYSTEM` is defined, instead
> of referencing `Unity.InputSystem` directly, so `VNKit.Editor.asmdef` compiles the same whether
> or not that package is installed.

## Installing

Drop the `VNKit` folder anywhere under your project's `Assets`.

## Quick start

1. **Create a story:** `Tools > Visual Novel > Story Editor` → **New Story**.
2. **Build the graph:** right-click the graph canvas → **Add Frame**. Select a frame to edit its
   background, characters, text and sound in the inspector on the right.
3. **Link frames:** drag a thread out of a frame's **Next** port and drop it on another frame (or
   on empty space to create one). Drag a *second* thread out of the same port to turn the frame
   into a branch with two choices.
4. **Add background/music:** use the timeline at the bottom of the window — it lays frames out in
   story order; right-click a track to add a clip, drag it to move or resize.
5. **Build the player:** `Tools > Visual Novel > Create Player In Scene`, then drag your story
   asset onto the created `VNPlayer`'s `Story` field (or set it from code before `Start()`).
6. Press Play.

## Concepts

### Frames

A frame (`VNNodeData`) is one beat of the story: a background + any number of characters (or a
single full-screen image), a line of dialogue with an optional speaker name and a typewriter
speed, an optional sound effect, and where to go next.

Every frame has a **kind**, picked from the `Kind` dropdown in its inspector:

- **Story** — an ordinary frame, everything above applies.
- **Start** — the story's entry point. Every new story asset gets exactly one of these
  automatically (there's nothing to configure in an empty graph otherwise). It has no content of
  its own: it jumps straight to its **Next** port's target — which renders immediately, same as any
  other frame — and plays its own **entrance fade** (duration/delay/ease, no exotic slide/scale/
  punch types — just a plain fade, since this covers the whole screen) on top of it, so the fade
  reveals the first frame instead of uncovering a black gap. No player click is needed. Only one
  Start frame is expected per story, and nothing should link *into* one; the **Validation** panel
  flags a missing/duplicated Start frame and any link that targets one.
- **End** — a terminal frame: it has no outgoing link at all. It plays its own **exit fade**, then
  either loads a Unity scene (if **Scene To Load** parses to a non-negative build index) or just
  stays on the now-opaque black screen and ends the story (`VNPlayer.onStoryEnd` fires). Leave
  **Scene To Load** empty for "just go black". A story can have as many End frames as it has
  endings.

Start and End are wired into the graph exactly like a choice: right-click the canvas → **Add Start
Frame** / **Add End Frame** (or use the frame's `Kind` dropdown to convert one), then drag a thread
from the Start frame's **Next** port to wherever the story should actually begin. Only their fade
settings (and End's scene field) are edited in the inspector — same as a choice's own text is.

### Characters

A frame can show up to three characters at once, one per slot (**Left / Center / Right**). Each
character cue has its own sprite and enter animation. A slot a frame doesn't mention is hidden, so
each frame declares the full visible cast.

### Choices, conditions and effects

A frame with choices waits for the player to pick one. Each choice can:

- have **conditions** ("shown if") — a list of `variable OP value` checks; the choice is hidden
  unless *all* of them pass;
- have **effects** ("on pick") — variable changes applied the moment the choice is taken.

A frame also has **on-enter effects**, applied the instant it's shown (handy for incrementing a
counter, flipping a flag the player met a character, etc).

### Conditional branches

A frame with **no choices** can instead carry a list of conditional branches: the first one whose
conditions all pass is where the story goes; if none match, it falls back to the **Next** link.
This is how you write "if the player picked X earlier, skip ahead" without turning every fork into
a player-facing choice.

Branches are wired the same way choices are: right-click a frame → **Add Conditional Branch** (or
drag a thread out of its **+ branch** port once it has one) to add a row, then drag a thread from
its **"If N"** port to the frame it should jump to. The condition itself (which variable, compare
op and value) has no graph equivalent and is edited in the inspector, same as a choice's text.

### Story variables

Declare variables once per story (**Story Variables** foldout in the inspector): a name, a type
(`Bool` / `Int` / `Float` / `String`) and a default value. At runtime they live in
`VNPlayer.Variables` (a `VNVariables` instance), which conditions read and effects write. You can
also read/write them directly from gameplay code:

```csharp
player.Variables.SetBool("met_hero", true);
int trust = player.Variables.GetInt("trust");
```

### Timeline clips

Background and music clips span a range of frames, measured in **story order** (a depth-first walk
from the start frame — the same order the player advances through at runtime) rather than wall
time, so they stay correct as you reorder or branch the story.

### Save / load

```csharp
// save
VNSaveSystem.Save(player, slot: 0);

// load (story is whatever VNStory asset the save was made from)
VNSaveSystem.Load(player, story, slot: 0);
```

Saves are plain JSON under `Application.persistentDataPath/VNSaves/`, holding the current frame id
and a snapshot of every story variable — not a reference to the story asset itself, so you supply
that the same way you would any other scene reference.

Add a `VNSaveLoadController` to the same GameObject as `VNPlayer` to wire save/load up to UI
buttons instead of calling `VNSaveSystem` from code: it exposes `SaveSlot(int)` / `LoadSlot(int)` /
`DeleteSlot(int)` / `HasSave(int)` / `GetSlotInfo(int)` (slot metadata for a slot-list UI, without
that UI needing to know about `VNSaveData`) plus `onSaved`/`onLoaded`/`onLoadFailed`/`onDeleted`
events — a `Button.onClick` can bind straight to e.g. `SaveSlot(0)` from the Inspector, no extra
script needed per button. It doesn't build a save-screen UI itself, just the controller behind one.

### Backlog, auto-play, skip

- **Backlog** — a read-only log of every line shown this playthrough. The generated UI's **LOG**
  button opens a scrollable panel; `player.Backlog` (an `IReadOnlyList<VNBacklogEntry>`) gives you
  the same data for a custom UI. It's not a rewind — clicking a past line doesn't resume play from
  there, it's just something to re-read.
- **Auto-play** — toggle with the **AUTO** button, or `player.SetAutoPlay(true)` /
  `player.autoPlay`. Once a frame's text finishes typing, it waits `player.autoPlayDelay` seconds
  (default 1.2) and advances on its own — but it never picks a choice for you; the moment one
  appears, auto-play stops dead and waits for a click like normal.
- **Skip** — toggle with the **SKIP** button, or `player.SetSkip(true)` / `player.skipEnabled`.
  Instantly advances through frames **already seen this session**, and turns itself off the moment
  it reaches a frame that hasn't been shown yet (so it can never consume unread content for you) or
  a choice. Most useful right after loading a save or backing up to try a different branch.

Both only touch frames; neither of them is persisted — reloading the scene, or the game, resets
what's "seen" and clears the backlog (see Known limitations).

## Editor validation

The story editor's inspector shows a **Validation** panel: dangling choice/branch/next links,
frames the start frame can never reach, and a missing or duplicated Start frame. Click **Select
frame** on an issue to jump straight to it in the graph.

## Architecture

```
VNKit/
├── Runtime/
│   ├── VNStory.cs                  story data: frames, choices, branches, variables, clips
│   ├── VNVariables.cs               runtime variable store
│   ├── VNSaveData.cs / VNSaveSystem.cs   JSON save slots
│   ├── VNPlayer.cs                  orchestrator: flow, advance/choose, save/load entry points
│   ├── VNVisualLayerController.cs   background / character slots / single-image animation
│   ├── VNTextPresenter.cs           speaker/body text, style, typewriter
│   ├── VNChoicePresenter.cs         pooled choice buttons
│   ├── VNAudioController.cs         music crossfade, sfx
│   ├── VNCurtainController.cs       full-screen fade for Start/End frames
│   ├── VNBacklogEntry.cs / VNBacklogPresenter.cs   dialogue backlog (pooled rows)
│   ├── VNAutoSkipButtons.cs         wires/tints the generated AUTO/SKIP buttons
│   └── VNSaveLoadController.cs / VNSaveSlotInfo.cs   save/load screen's button-facing API
└── Editor/
    ├── VNStoryEditorWindow.cs       main window: graph + inspector + timeline
    ├── VNGraphView.cs / VNNodeView.cs / VNPort.cs   the node graph
    ├── VNTimelinePanel.cs           clip timeline
    ├── VNGraphValidator.cs          dangling-link / unreachable-frame checks
    ├── VNStoryInspector.cs          custom inspector for the VNStory asset
    └── VNPlayerSetup.cs             builds the in-scene player UI
```

`VNPlayer` only orchestrates the flow; the actual work (animating layers, typing text, styling
choice buttons, crossfading music) lives in the four presenter/controller classes above, so each
piece can be tested or swapped independently of the others.

`VNStory` caches its id→frame index and story-order traversal instead of rebuilding them on every
`GetNode`/`GetOrderedNodes` call (which happens once per frame shown, and once per timeline
repaint). The cache is invalidated automatically on inspector edits (`OnValidate`) and explicitly
by the graph/editor code after programmatic edits (adding/removing a frame, relinking a thread,
undo/redo).

## Known limitations

- No localization: all story text lives directly on the `VNStory` asset.
- The backlog and the skip feature's "seen" set are session-only: neither is part of
  `VNSaveData`/`VNSaveSystem`, so they don't survive a domain reload or an app restart — right
  after loading a save in a fresh session, everything reads as unseen until shown again.
- A story created before this version's Start/End frames won't have a Start frame; the runtime
  falls back to the first frame in the list (same as before), but it's worth adding a proper Start
  frame via the graph's right-click menu so the entrance fade and the Validation panel both work.
  `VNPlayer` resets its curtain at the top of `Play()`/`ApplyState()` either way, so a story without
  a Start frame can never get stuck on a curtain an earlier playthrough's End frame left opaque.
- The Validation panel flags any link that targets a Start frame (nothing should link into one),
  but it can't stop you from creating one in the first place — fix flagged links before shipping.
- No automated tests, CI, or `package.json` (so VNKit isn't installable as a UPM package yet) —
  drop the `VNKit` folder under `Assets` as described above instead.

## License

MIT — see [LICENSE](LICENSE).
