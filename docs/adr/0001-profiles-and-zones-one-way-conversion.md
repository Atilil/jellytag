# Profiles and zones, with a one-way conversion from 3.x

Version 4.0.0 replaces the 3.x settings (one panel set per poster and thumb,
each panel with its own position and layout) with profiles assigned to
libraries, whose image types hold zones of panels. A saved 3.x configuration is
converted once, when the plugin loads it, and the old fields are no longer
written: the plugin keeps one settings model instead of reading two, at the cost
of no downgrade path.

## Consequences

- Going back to 3.x means installing 3.3.2 and importing the backup written
  during the conversion (`config-3.x-backup.json` in the plugin data folder).
- Settings of disabled 3.x panels are not converted, and gaps and margins are
  re-expressed in the new units, so badges can move slightly.
- The 3.x audio "Highest" (best badge of the default track) becomes "Default
  track only", since 4.0 "Highest" takes the best of all tracks. A fresh
  installation or a reset starts on the 4.0 "Highest".
- Every later change to saved names needs its own versioned conversion step.
