# (FUTURE) FEATURES

## SESSION ENGINE

- Session lifecycle: intro, stroke/edge loop, ending, orgasm decision, end.
- Timed sessions of 15-45 min, with modifiers for long/short sessions, extra time carried over to next session, and a 2 h cap.
- Mood score (0-100) that drives script selection and vocab tier.
- Weighted random script picker with gating by setting, time elapsed, mood and flags.
- Recovery states: left early, same-day return, lost connection, break/cooldown, first-run consent gate.
- Safeword (F5) that stops the session and offers to end it or pause.
- Beat bar with BPM-driven stroke tempo, and states for stroke, edge, edge-hold, orgasm decide, cum, ruin and deny.
- Interrupt scripts (stackable, return to a home script): kneel, fours, plug, collar, gag, clamp, balls-bound, CBT variants, anal, vibe, ona, punishment, request, illegal edge/cum/breath.

## CONTENT SYSTEM

- Text scripts (Scripts/Base|Extend/*.txt) in a mini-DSL.
    - Blocks "{ }" with requirement tokens: "ISFLAG:", "ISFLAGT:", "ISSETTING:", "V>n:var", "D>n:flag", "TAG:", "IMGTAG:", "START:/END:", "EXTENDS:"
    - Commands: "ASK:", "[button]", "GOTO:", "(label)", "CHANCE:", "SETVAR", "ADDVAR", "TRIBUTE", "TASK", "EDGE:n", "SPEED:", "HYPNOSIS*", "SNAP", "TEXTFIELD", etc.
- Vocab system: "@word" substitution with tiers (normal, mood high/low, setting-gated, pronoun-aware).
- Tag-teasing: dialogue triggered by the tags on the currently displayed media.
- Hypnosis mode: spiral overlay, subliminal text, strobe (opt-in), droning, mantra TTS.
- ASMR audio: panned, looping stereo layers.
- Censorship modes: blur, text overlays, word wall.
- Single-session media lock and removal, and image/video deletion as stakes.

## PROGRESSION AND STATE

- ~60 settings (toggle, numeric, text) in a canonical registry with legacy flag aliases.
- Queued "ask" system, where unanswered settings are asked in-session once their prerequisites are met (media discovery by tag counts).
- Structured states: cuck stage, pet play, chastity, anal, LOB, censorship, breath play, outside-session rules, no-video.
- Currency system ("favor") with a task shop (buy, store, accept, complete) and tasks: add tags, write lines, watch, censor.
- Counters: denied, sessions, edges, strokes, time on edge.

## MEDIA

- Multi-source library with per-folder include/exclude rules, images/videos/GIFs.
- Identity tracking via fingerprint (head/tail SHA-256 + size), so files survive moves/renames.
- Tagger: about 70 built-in tags in categories, custom and mod tags, radio-group exclusivity, tag groups on hotkeys 1-5.
- Browser with search, sort, thumbnails, explorer grid, multi-select, tag filters (match-first, include, exact, exclude).
- Bulk tagging (merge, remove, keep-only, clear), bulk move preserving tags, legacy tags.txt import with fingerprint matching.
- Multi-pane session layouts (portrait/landscape mixes, single, video, GIF).

## DEVICES AND AUDIO

- Buttplug/Intiface client with device role assignment (plug, vibrator, stroker), patterns (linear, exponential, pulse), BPM-synced intensity.
- TTS: SAPI, with optional local XTTS voice-clone server and a disk cache.
- Click and beat sounds, with volume buses for master, video, UI, ASMR and TTS.

## PLATFORM

- Mod system: manifest, settings, tags, contexts (derived conditions), hooks (additive, exclusive, replace, fallback), outcomes, line roots, priority ordering.
- Dev session tools, trace logging, diagnostics zip, EverEdge import, user-data export/import.
- "LOB" background companion app, which registers a startup entry.