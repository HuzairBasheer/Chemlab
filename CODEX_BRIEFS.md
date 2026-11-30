# Codex briefs, in the order to run them

Run ONE part at a time. After each part: let Unity recompile, clear the Console (no red errors), press Play and test, then
`git add .` and `git commit -m "<part name>"`, then Push origin in GitHub Desktop. Keep your Codex quota: don't ask for
re-reads or "improvements" between parts.

Before Part K, drop these two files in place first (they are already written and checked):
- `Assets/ChemistryLab/Runtime/Chemistry/ConductometricModel.cs`
- `Assets/ChemistryLab/Resources/Chemistry/experiment_guides.json` (needed by Part I)

---

## PART J: student-mode quick load (about 5 min)

```
Same rules as before: no README or docs, no whole-file reads, don't launch Unity, small targeted edits, never rewrite or re-encode whole files.
Report tersely once at the end: (1) files changed, (2) what you could not verify, (3) anything surprising, then answers (a) and (b) below.

PART J (StudentMode quick load). User decision: when StudentMode is on, the tray step is optional.
- rg "HasStagedSample|StagedSample|DispatchContextAction" and read only those functions plus VesselInteractable.Prompt (LabInteractions.cs ~117-160).
- With a chemical selected and the player aiming at a vessel, F (and E) loads the selected chemical and its selected mass directly into that vessel through
  the SAME load path used for staged samples (same reaction evaluation and effects).
- Prompt in that state: "F · Load <formula> into vessel" via LabLocalization.Text. Remove the "Place X on the tray before loading" block in StudentMode only.
- The tray flow keeps working. With StudentMode off, nothing changes. A second chemical must mix with the existing contents through the existing reaction path.
- Add one line to AGENTS.md under "Non-Negotiable Product Contracts": StudentMode allows direct loading (user decision).
- Heating: find the +25/-25 °C step constants for PgUp/PgDn and the HEAT buttons. In StudentMode use 5 °C per press and 25 °C with Shift held.
  Don't change the temperature model.
Report only (don't implement):
(a) Does the reaction engine model endothermic reactions (cooling) or only exothermic temperature rise? Does temperature change the rate through
    ReactionConditions? (rg "endotherm|Endotherm|DeltaH|Enthalpy|TemperatureChange" in Runtime/Chemistry; read only matching lines.)
(b) Could test tubes cheaply become vessels? Name the class or station that would be needed.
Stop after this.
```

Test: select a chemical with 1-9, aim at the flask, press F; select a second chemical, press F; the reaction should happen.

---

## PART I: experiment menu and guide dialog

Needs `experiment_guides.json` in `Assets/ChemistryLab/Resources/Chemistry/` first.

```
Same rules as before: no README or docs, no whole-file reads, don't launch Unity, small targeted edits, never rewrite or re-encode whole files.
Report tersely once at the end: (1) files changed, (2) what you could not verify, (3) anything surprising.

PART I (experiment menu + guide dialog).
Data: Assets/ChemistryLab/Resources/Chemistry/experiment_guides.json (13 entries; do NOT hardcode experiment text in C#).
1. New file Runtime/UI/ExperimentGuides.cs: [Serializable] classes ExperimentGuide {id, number, title, mode, aim, theory, apparatus (string[]),
   chemicals (string[]), procedure (string[]), observation, calculation} and ExperimentGuideSet {experiments (ExperimentGuide[])}, a static loader using
   Resources.Load<TextAsset>("Chemistry/experiment_guides") + JsonUtility, and a static `Selected` (the chosen ExperimentGuide, default null).
   Fail soft (log once, empty list) if the file is missing.
2. HUD (DesktopLabHud.cs; rg for how the pause/settings panels are built and copy that pattern, with no restructuring):
   - New "Experiments" panel. Left: scrollable list of all entries, "<number>. <title>" plus a small badge "SIMULATED" or "GUIDED" from `mode`.
   - Right: scrollable guide for the highlighted entry: Aim, Theory, Apparatus, Chemicals, numbered Procedure, Observation, Calculation.
   - Buttons: "Select" (sets ExperimentGuides.Selected, closes the panel, pinned panel then shows title + aim) and "Close".
   - Open with Tab or Q (in StudentMode replace the old mission board with this) and with a new "EXPERIMENTS" button on the start dialog next to START.
     Esc closes. Unlock the cursor while it is open, using the same mechanism as the pause menu. Mouse and keyboard (Up/Down, Enter) must work.
   - Pinned mission panel: show the selected experiment's title and aim; when nothing is selected, show "Press Tab to choose an experiment".
     Keep the titration status messages.
   - Anchored layout, readable at 16:9, 16:10 and ultrawide; long text wraps; no overlap with the key-hint bar.
3. Selecting "titration-demo" (mode simulated) needs no other change: N still starts the indicator titration. For guided entries, the pinned panel adds
   "Guided only: read the procedure (Tab)".
Stop after this.
```

Test: Tab opens the list; clicking entries shows their guide; Select updates the pinned panel; the start dialog has an EXPERIMENTS button.

---

## PART K: conductometric titration (experiments 2 and 3)

Needs Part I done and `ConductometricModel.cs` in place. This is the biggest part; if your quota is low, skip it and keep
experiments 2 and 3 as guided.

```
Same rules as before: no README or docs, no whole-file reads, don't launch Unity, small targeted edits, never rewrite or re-encode whole files.
Report tersely once at the end: (1) files changed, (2) what you could not verify, (3) anything surprising.

PART K (conductometric titration). Runtime/Chemistry/ConductometricModel.cs is ALREADY WRITTEN (pure C#: ConductometricModel and ConductometricSession).
Do not rewrite it. If its namespace differs from TitrationSession.cs, change only the namespace line to match.
1. Call ConductometricModel.SelfCheck() next to the existing TitrationSession.SelfCheck() call in Editor/BuildPipeline/DesktopLabBuild.cs.
2. Start: when the player presses N at a vessel and ExperimentGuides.Selected.id is "exp-02-conduct-strong" or "exp-03-conduct-weak", start a
   ConductometricSession instead of the indicator titration (any other selection keeps the current behaviour). Model: weakAcid = (id == exp-03),
   acidMolarity = random in [0.05, 0.15] (3 decimals), acidVolumeMl = 20, waterVolumeMl = 80, baseMolarity = 0.100, cellConstantPerCm = 1.0.
   Load the acid into the vessel like the titration start does (HCl or CH3COOH; rg the chemical registry for acetic acid and its molar mass).
   If acetic acid is missing from the registry, STOP and report; don't invent chemicals.
3. Dispense: T works as now (tap 0.1 mL, hold 0.5 mL/s) and also calls session.Dispense(ml) with the same volume. The existing indicator and endpoint
   logic must stay OFF in this mode (no pink tint, no endpoint result card). Report if the two paths are tangled.
4. Panel (HUD style, only while a ConductometricSession is active): Burette (ReadingMl), Conductance (MeterReadingMilliSiemens, mS), pH (DisplayedPh,
   from the model, and say "pH (model)"), recorded points count. Hint line: "Enter: record reading · G: graph · C: clear".
5. Enter records a reading (session.RecordReading()); show a short toast like "Recorded 12.00 mL · 1.52 mS".
6. G toggles a graph panel: x axis burette mL, y axis corrected conductance (RecordedCorrectedMilliSiemens). Draw points as small squares and connect
   consecutive points with thin line segments, using uGUI Images built in code (no new packages, no textures). Add axis labels and a few tick values.
   With at least ConductometricSession.MinimumPointsForAnalysis points, show a button "Analyse"; it calls TryAnalyse and shows a vertical line at the
   equivalence volume and a result card: "Equivalence: x.xx mL · Acid: x.xxx M · error y.y%", plus the true molarity. Otherwise show "Record at least 8 points".
7. C clears the vessel and ends the session (same as the titration).
8. Add a short "Conductometric model assumptions" section (about 6 lines) to the relevant docs/chemistry Markdown (rg for where assumptions are listed):
   limiting molar ionic conductivities at 25 C, no Kohlrausch or activity corrections, additive volumes, Kw = 1e-14, one monoprotic acid vs NaOH.
Stop after this.
```

Test:
1. Press Tab, select "Conductometric Titration: Strong Acid vs Strong Base", aim at a vessel, press N.
2. Tap T for 1 mL, press Enter; repeat to about 35 mL (at least 8 points).
3. Press G: the graph should be V-shaped with its minimum near the equivalence volume (the volume where the acid is exactly neutralised).
4. Analyse: the result card should show an error under about 2%. For the weak acid (experiment 3) the curve bends instead of forming a V, and the error is about 1%.
