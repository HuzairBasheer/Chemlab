# Chemistry Lab 3D — Team Role Handbook

This handbook divides the work among five people and gives each person a concrete workflow, deliverables, review checks, and viva preparation. It is written for the current Unity project, not as a claim that every model is a laboratory-grade simulator.

## Project in one minute

Chemistry Lab 3D is a desktop educational chemistry simulation built with Unity `6000.5.3f1` and C#. The user interacts with a first-person lab, selects an experiment, loads or stages reagents, and sees the model's reaction, measurements, instruments, graphs, or result cards.

The runtime is organized around three responsibilities:

1. `DesktopLabGame` coordinates vessel state, chemistry calls, room objects, and game systems.
2. `LabInteractions` routes player input and physical interactions to the appropriate action.
3. `DesktopLabHud` displays experiments, prompts, instrument readings, graphs, results, and menus.

Chemistry data and calculations live mainly in C# under `Runtime/Chemistry`. Experiment instructions are loaded from `Resources/Chemistry/experiment_guides.json` through `ExperimentGuides` and Unity's `JsonUtility`. There is no conventional SQL database or network backend. Persistent preferences use `PlayerPrefs`; other project data is compiled C# or shipped as Unity resources.

The intended reaction flow is curated reactions first, reviewed redox rules next, and bounded dynamic rules after that. `ReactionConditionEngine` checks conditions such as temperature, pH, concentration, and catalyst. A vessel lifecycle prevents a committed reaction from silently running again after collection.

The 13 experiment guides cover: acid-base indicator titration; 10Dq spectroscopy; strong- and weak-acid conductometric titrations; conductivity cell constant; potentiometry; battery acid strength; Bakelite synthesis; Beer–Lambert calibration; UV-visible spectra; IR identification; ZnO precipitation/calcination; and dichrometry. Each is an educational model with stated assumptions, not a replacement for supervised laboratory work.

## How the five roles fit together

| Member | Primary ownership | Hands off |
|---|---|---|
| 1. Unity gameplay lead (you) | Runtime integration, interactions, experiment state, menus/HUD wiring, validation and build | Stable interfaces and a playable integration branch |
| 2. Visuals and asset integrator | Props, materials, textures, scene dressing, scale, lighting, collision and asset provenance | Tested prefabs/assets and a visual integration note |
| 3. Chemistry research coordinator | Reliable chemistry sources and experiment fact sheets | Cited, unit-checked reference sheets |
| 4. Reaction and measurement verifier | Independent calculation checks, expected outputs, edge cases and experiment QA | A verification matrix with pass/fail evidence |
| 5. Chemistry data curator | Convert approved chemistry facts into the project's existing records and guide JSON | Small data changes, validation evidence, and a change log |

Roles 3–5 are distinct: the researcher establishes what the experiment should mean; the verifier independently checks the equations and model outputs; the data curator translates approved facts into the repository's existing data structures without changing their meaning.

## Shared rules for the whole team

- Use one canonical project checkout and agree on who owns each file before editing. Do not have two people independently change the same runtime file.
- Keep each change narrow. Tell the integration lead which files changed, what the change does, and how it was checked.
- Preserve stable chemical IDs, reaction IDs, formula notation, units, and JSON property names. Names shown to the player may be translated; identifiers used by code are not display text.
- Distinguish a measured/reference fact from a simulation assumption. Put units on every number and state the temperature, concentration basis, volume, and standard conditions where relevant.
- Do not use a visual effect as proof of chemical correctness. Check the underlying amount, equation, condition, and output independently.
- Never claim that the simulation proves a real-world procedure is safe. Do not conduct hazardous chemistry to gather data. Use vetted educational references, textbooks, standards, and published sources.
- Record limitations honestly. If a model is approximate, deterministic, or not validated against measured experimental data, say so in the report and viva.
- Before handing off, include: purpose, files changed, source/calculation, test steps, expected result, actual result, and known limitation.

## Role 1 — Unity gameplay and systems lead

### Mission

Turn the agreed experiment design into a stable, understandable, playable Unity experience. Own the integration seam between player action, chemistry model, instrument presentation, room objects, and build validation.

### Responsibilities

1. **Own runtime flow.** Understand how `LabInteractions` selects an action and calls `DesktopLabGame`, how the game coordinates state, and how the HUD displays that state. Avoid putting every responsibility into one large MonoBehaviour method.
2. **Keep calculations separate from Unity presentation.** Where practical, put formulae and session state in plain C# models. Keep `UnityEngine`, scene objects, animation, sound, and UI concerns at the gameplay/presentation boundary.
3. **Define experiment state transitions.** For every experiment, state how it starts, what inputs it accepts, what readings it records, what marks completion, and how reset/collect behaves. Ensure a reset clears session state, visuals, graph state, and stale input together.
4. **Integrate station controls.** A control should have a discoverable prompt, a working keyboard/mouse path, and a visible result. If a UI needs the cursor, explicitly manage cursor lock and restoration.
5. **Keep the HUD readable.** Check representative 16:9, 16:10, and ultrawide layouts; long labels, graphs, and panels must not cover the experiment controls or clip beyond the display.
6. **Maintain chemistry contracts.** Do not silently bypass curated reactions, condition checks, staged sample rules, or StudentMode decisions. If an experiment intentionally uses a custom model instead of the generic reaction engine, document that boundary.
7. **Integrate and validate.** Run the editor validation entry point `DesktopLabBuild.ValidateOnly` when available, then test the changed path in Play mode and in the actual target build. Record the Unity version and build target.

### Suggested workflow

1. Get the approved experiment brief and acceptance cases from Roles 3 and 4.
2. Identify the current model, input, station, and HUD extension points before editing.
3. Write down the state sequence, for example: `idle → sample loaded → conditions met → result committed → collected/cleared`.
4. Implement the smallest integration change and name the public entry points clearly.
5. Test success, blocked conditions, repeated input, reset, and switching to another experiment.
6. Ask Role 4 to check the displayed value against an independent calculation; ask Role 2 to review readability and sightlines.
7. Merge only after reviewing the changed-file list and preserving other members' work.

### Deliverables and completion checklist

- A concise implementation note naming the model and the input/HUD routes.
- A short reproducible test script and actual result for each changed path.
- No missing `.meta` file for newly added Unity assets or scripts where Unity requires one.
- No console exception in the tested path; no stale panel, cursor lock, graph point, or vessel state after reset.
- A build validation record that distinguishes compile/validation success from actual Play-mode testing.

### Viva preparation

**Q: Why separate a chemistry model from the MonoBehaviour?**  
**A:** It makes the calculation testable without loading a scene, reduces coupling to Unity objects, and gives the HUD and gameplay code one result to present. The scene layer still owns input, visuals, and timing.

**Q: What is the role of `DesktopLabGame`?**  
**A:** It is the composition/co-ordination point for gameplay state: selected samples, vessels, experiment sessions, and calls between chemistry and presentation systems. It should coordinate rather than contain every chemistry equation or every UI layout detail.

**Q: How do you prove an experiment is implemented?**  
**A:** Show the selected experiment, the input sequence, the model's recorded state, the resulting reading or product, the reset path, and an independent expected-value check. A visible animation alone is insufficient.

**Q: Does a successful `ValidateOnly` mean the release build has been fully tested?**  
**A:** No. It establishes that the editor validation checks passed. The actual target build still needs to launch and the key user flows must be tested there.

## Role 2 — Visuals, scenes, props, and asset integration

### Mission

Make the lab legible and credible at player scale. Supply visual assets and scene improvements that make an experiment easier to understand without hiding controls, implying unsupported chemistry, or destabilizing the project.

### Responsibilities

1. **Clarify before sourcing.** For each requested prop, ask what interaction or teaching point it supports, its approximate dimensions, its viewing direction, and whether it must animate or collide.
2. **Prefer fit over decoration.** A burette should communicate its reading and fluid level; electrodes should visibly enter the correct solutions; a graph should face the player. Avoid props that obstruct the station or make the control target unclear.
3. **Use the project's visual language.** Match existing scale, material palette, lighting, label style, and interaction prompt placement. Procedural primitives are appropriate for simple lab props; imported models are appropriate when geometry materially improves the result.
4. **Check assets before integration.** Confirm source/license and permitted use; check polygon count, texture dimensions, material/shader compatibility, pivots, scale, normals, transparency, and collider size. Keep provenance with the asset source.
5. **Keep imports contained.** Put runtime-ready assets in the established project asset area, retain source/provenance separately as instructed by the project, and preserve Unity `.meta` files. Avoid unrequested packages.
6. **Test in the actual scene.** Check the object from the player's eye height and approach direction. Verify that it does not block another station, shelf, door, or sightline. Check readability from typical gameplay distance.
7. **Communicate integration needs.** Tell Role 1 the prefab name, intended anchor/scale, collider and interaction requirements, materials, and any scripts or animation dependencies.

### Suggested workflow

1. Make a one-page visual brief or annotated sketch before producing several assets.
2. Prototype one representative object and get approval on scale, orientation, material, and readability.
3. Integrate into a separate test scene or a clearly bounded station prefab first.
4. Validate texture/material imports and collider boundaries; remove unused components and duplicate materials.
5. Review from the normal player camera and take before/after screenshots.
6. Hand over a list of asset names, sources/licenses, import settings, and scene placement instructions.

### Deliverables and completion checklist

- A compact prefab/asset set with stable names and preserved `.meta` files.
- Source/license/provenance note for every external asset.
- Correct player-scale dimensions, pivots, normals, colliders, and material settings.
- Screenshots from player view showing the intended reading/interaction and clear sightlines.
- No unnecessary packages, missing materials, pink shaders, invisible colliders, or broken references.

### Viva preparation

**Q: How do assets and scripts combine into a usable station?**  
**A:** The mesh and materials communicate what the object is; its transform places it in the room; colliders let the player aim or interact; the interaction component routes input to the gameplay system; the system updates model state; the HUD and visuals show the result.

**Q: Why are pivots, scale, and colliders important?**  
**A:** A wrong pivot makes placement and rotation unreliable, incorrect scale breaks human reference, and a collider that does not match the visible object makes aiming and interaction feel broken.

**Q: How do you handle a third-party model?**  
**A:** Check license and provenance first, then optimize/import it, use compatible materials, add or simplify colliders, test its scale in the scene, and keep the source separate from the runtime-ready asset.

**Q: Why not add more decoration?**  
**A:** Decoration is useful only if it supports comprehension or atmosphere. Clear station recognition, walkable paths, and readable instruments matter more than object count.

## Role 3 — Chemistry research and experiment fact sheets

### Mission

Establish what each experiment is meant to teach and provide reliable reference facts. This role researches the experiment; it does not write the Unity implementation or certify code output.

### Responsibilities

1. **Use traceable sources.** Prefer standard textbooks, educational laboratory manuals, official standards, peer-reviewed papers, or reputable university resources. Capture title, author/organization, edition or publication date, URL/page, and access date.
2. **Separate the underlying chemistry from the simulator version.** Record the accepted reaction/equation and explain which steps are simplified or omitted in this product.
3. **Write a fact sheet for each experiment.** Include aim, principle, balanced equation, species and phases, expected qualitative observation, calculation, units, temperature, concentration, volume, endpoint or measurement method, and source citations.
4. **Resolve ambiguities.** State whether a concentration is molarity or normality, whether a volume is analyte or total mixture volume, which reagent is titrant, what “endpoint” means, and whether a reagent is a catalyst or consumed reactant.
5. **Identify assumptions.** Examples: ideal dilution, additive volumes, fixed path length, 25 °C reference values, complete dissociation, simplified activity effects, approximate endpoint threshold, or model-only visual colours.
6. **Do not invent precision.** Match significant figures to the source and use sensible ranges. Flag uncertain measurements for the verifier instead of making up a value.
7. **Do not conduct hazardous real experiments for this project.** Research published procedures and safety context; communicate that actual wet-lab work requires institutional supervision and controls.

### Experiment fact-sheet template

```text
Experiment ID / title:
Learning aim:
Principle and balanced equation:
Analyte / titrant / catalyst / indicator:
Reference conditions (T, volume, concentration, path length):
Expected observation and how it is measured:
Calculation with units and one worked example:
Simulation simplifications and assumptions:
Sources (author, title, edition/date, page or URL):
Questions for the independent verifier:
```

### Deliverables and completion checklist

- One cited fact sheet per assigned experiment.
- Equations balanced for atoms and charge where ionic equations are used.
- Every numeric value has a unit and conditions.
- Molarity, normality, mass concentration, volume, absorbance, conductance, potential, wavelength, and wavenumber are not conflated.
- The fact sheet distinguishes reference chemistry from project-specific approximations.

### Viva preparation

**Q: What is the difference between an endpoint and an equivalence point?**  
**A:** The equivalence point is the stoichiometric point where reacting amounts match the equation. The endpoint is the experimentally detected signal used to estimate it, such as an indicator colour change or a conductance-graph intersection. They may differ slightly.

**Q: Why cite temperature and concentration with a constant?**  
**A:** Many chemical and instrumental values depend on conditions. A number without units and conditions cannot be independently checked or compared fairly.

**Q: What if published sources disagree?**  
**A:** Record both sources and their conditions, prefer the most authoritative and applicable reference, explain the chosen value, and let the verifier test the sensitivity of the simulated result.

**Q: Is the simulator a substitute for a real laboratory protocol?**  
**A:** No. It demonstrates selected concepts with a simplified model and does not provide real equipment, measurement uncertainty, full kinetics, or operational safety instruction.

## Role 4 — Reaction, calculation, and output verification

### Mission

Independently determine what the simulation should output for representative inputs, then check the implementation against those expectations. This role is the project's calculation and test-evidence owner.

### Responsibilities

1. **Verify the chemistry independently.** Recalculate molar masses, moles, limiting reagent, stoichiometric ratios, theoretical yield, titration equivalence, expected pH/conductance/potential/absorbance, and unit conversions without copying the runtime result.
2. **Read the model's contract.** Identify whether a case is resolved by curated data, redox rules, dynamic rules, a condition profile, or a dedicated virtual instrument. Test the relevant path rather than assuming every experiment uses the same engine.
3. **Build a test matrix.** Include normal success, reagent missing, wrong order where relevant, below/above temperature window, catalyst absent/present, concentration boundary, repeated measurement, reset, and instrument switching.
4. **Check units and dimensions.** For example, mass in g divided by molar mass in g/mol gives mol; molarity is mol/L; titration volumes must use consistent units; absorbance is dimensionless; wavelength is nm; IR wavenumber is cm⁻¹; EMF is V; conductivity and conductance are not interchangeable.
5. **Check output behavior as well as arithmetic.** Confirm the result card is stable, graph points remain recorded, collection does not replay the reaction, and reset clears the correct state.
6. **Define tolerances before testing.** State the expected value, acceptable error, and reason for the tolerance. Do not loosen a tolerance after seeing a mismatch without documenting why.
7. **Report defects with a reproducible case.** Include experiment ID, exact input masses/volumes/concentrations, station, temperature, key sequence, expected output, actual output, and screenshot/log if available.

### Verification matrix template

| Case | Starting state / input | Expected status or value | Tolerance | Actual | Pass? |
|---|---|---|---|---|---|
| Baseline | Known quantities and reference conditions | Reaction/measurement and expected output | Declared before run |  |  |
| Missing reagent | Omit one required species | Waiting/no-match/blocked as designed | Exact state |  |  |
| Condition below limit | Set temperature or concentration below requirement | Blocked with explanatory condition | Exact state |  |  |
| Condition met | Supply catalyst and required conditions | Reaction or result commits once | Numeric tolerance |  |  |
| Repeat/reset | Repeat input, collect, clear, restart | No duplicate product or stale session | Exact lifecycle |  |  |

### Core checks by experiment family

- **Acid-base and redox titration:** equivalence relation, analyte/titrant identity, endpoint or colour rule, burette range, true-vs-estimated result, and percent error.
- **Conductometry:** expected curve shape before/after equivalence, volume correction, recorded point count, graph scaling, fit/intersection, and whether the analysis uses enough points on both sides.
- **Potentiometry:** correct anode/cathode orientation, Nernst quotient/sign, reference potential, concentration changes, graph axes, and unit of EMF.
- **Spectrophotometry:** Beer–Lambert proportionality within the stated range, wavelength lock/scan behavior, absorbance range, calibration fit, unknown calculation, and axes.
- **IR:** correct wavenumber-wavelength conversion and a distinction between functional-group region and fingerprint pattern.
- **Precipitation/calcination:** mole ratio, limiting reagent, precipitate state, temperature threshold, mass conversion, and reset/collection behavior.

### Deliverables and completion checklist

- A filled verification matrix with reproducible inputs and outputs.
- At least one independently worked numeric example for each assigned model.
- A defect list sorted by severity: blocks startup/build, prevents completion, produces wrong result, presentation-only, or wording-only.
- Evidence of the exact checks performed; do not write “tested” if only code inspection was done.

### Viva preparation

**Q: How do you know a reported concentration is plausible?**  
**A:** Recompute it from the stoichiometric relation and volumes, compare it with the known input, calculate relative error, and check that units and endpoint volume are consistent.

**Q: Why test a missing-catalyst case?**  
**A:** It verifies the model checks required conditions instead of reacting solely because two species are present. It also tests that the status explains what is missing.

**Q: What does percent error tell you?**  
**A:** It measures the magnitude of the difference between estimated and reference values relative to the reference: absolute difference divided by the reference, multiplied by 100%. It does not by itself explain the source of error.

**Q: Does matching one expected number prove the full model is correct?**  
**A:** No. It is one verification case. We need boundary, negative, repeat/reset, and representative input cases, and we must state the model's assumptions.

## Role 5 — Chemistry catalogue and structured data curator

### Mission

Turn approved chemistry facts into consistent project records and experiment-guide data. This is the best fit for the fifth role: it combines chemical nomenclature, data quality, localization discipline, and basic software validation.

### Responsibilities

1. **Use the existing schema.** Chemical definitions are primarily curated in C# registry sources such as `ChemistryData.cs`, `ExtendedChemistryData.cs`, and `HighSchoolElements.cs`. Experiment guides are in `Resources/Chemistry/experiment_guides.json`. Do not create a second chemical database or invent a new JSON format without approval from Role 1.
2. **Maintain the identifier/formula/display distinction.** IDs such as `zinc-sulfate` are stable machine keys; formulae such as `ZnSO₄` are chemical notation; translated names, appearance, handling, and use are display fields. Never translate an ID or alter a formula to make a sentence read naturally.
3. **Enter only sourced facts.** Use Role 3's cited fact sheet. Keep phase, molar mass, density, state, appearance, solubility, reactivity, hazards, handling, and use internally consistent.
4. **Keep data aligned with reaction references.** Check that reaction IDs refer to known species, formulas match the intended product, coefficients and molar masses are plausible, and catalyst IDs match the condition profile.
5. **Respect JSON requirements.** The guide file has an object wrapper with an `experiments` array and named properties such as `id`, `number`, `title`, `mode`, `aim`, `theory`, `apparatus`, `chemicals`, `stock`, `procedure`, `observation`, and `calculation`. Keep JSON valid, use the existing property names and types, and edit string values rather than reformatting the whole file.
6. **Preserve localization rules.** Translate UI/display text through the approved localization path. Do not translate formulas, equations, IDs, enum values, or strings used in comparisons, switch cases, or dictionary keys. If an internal key must be shown, add a display mapping instead of renaming the key.
7. **Check catalogue coverage.** Search for duplicate IDs and formulas, invalid or missing molar masses, references to missing chemicals, unsupported experiment stock formulae, and missing Unity `.meta` companions for new assets.
8. **Keep edits reviewable.** Submit small changes with a list of records changed, sources used, validation results, and any unresolved uncertainty.

### Data-entry workflow

1. Receive a reviewed fact sheet from Role 3 and a required output/test expectation from Role 4.
2. Search the registry and guide data for an existing record before adding anything.
3. Confirm whether the value belongs in a chemical definition, reaction definition, condition profile, experiment guide, or a display map.
4. Add/update only the relevant fields. Preserve IDs and serialization shape.
5. Run a JSON parser on edited JSON; search for duplicate/missing references; run the editor validation with Role 1 when available.
6. Ask Role 4 to check one representative use of the record in the target experiment.
7. Record source and unresolved caveats in the data change note.

### Deliverables and completion checklist

- A small record/change table: stable ID, field changed, previous/new value, unit, source.
- Valid JSON where applicable, no changed property names, and no accidental file-wide formatting or encoding changes.
- No translated identifiers, chemical formulae, equations, or comparison keys.
- Cross-reference check against experiments and reaction conditions.
- Clear statement of what is sourced and what remains a model assumption.

### Viva preparation

**Q: Why use both C# records and JSON?**  
**A:** The project uses C# for the curated runtime chemistry catalogue and model logic, while experiment-guide content is loaded as a Unity resource from JSON. This gives the guide text a data format without replacing the authoritative runtime chemistry definitions.

**Q: Why not put every chemical in a new JSON file?**  
**A:** The current runtime registry and validation expect the established C# records. A second source of truth would create mismatch risk unless a deliberate migration and loader are designed.

**Q: Why must IDs and formulas remain unchanged during translation?**  
**A:** IDs are machine references and formulae are universal notation. Translating either can break lookups or make the chemistry ambiguous. Only human-facing descriptive text should be localized.

**Q: What does valid JSON prove?**  
**A:** Only that the file parses. It does not prove that IDs resolve, values are chemically accurate, text is understandable, or the experiment works. Those need separate reference, coverage, and runtime checks.

## Team handoff and review workflow

Use this order for a new or revised experiment:

1. **Role 3 writes the chemistry brief** with sources, units, equation, conditions, expected values, and assumptions.
2. **Role 4 independently checks the numbers** and produces baseline, boundary, and missing-reagent cases.
3. **Role 5 maps approved facts into existing data** and validates IDs, units, formulae, and JSON shape.
4. **Role 1 implements the model/integration** and connects the controls, instrument, result, reset, and validation path.
5. **Role 2 prepares the physical presentation** from the accepted interaction brief, then integrates the tested prefab/asset.
6. **Role 4 performs end-to-end verification** and reports expected versus actual values.
7. **Role 1 performs final build validation** and records which checks ran, on what Unity version/platform, and whether the target build itself was launched.

If a value changes during implementation, the owner must tell the researcher and verifier. If an experiment's interface changes, the integrator must update the guide and handoff. A rejected result is a finding to investigate, not a reason to silently adjust the reference value.

### Definition of done for one experiment

- A learner can identify the station and controls without needing undocumented instructions.
- The relevant reagents or instrument samples can be selected and loaded as designed.
- The starting state and reset behavior are known and repeatable.
- Success and at least one blocked/invalid state produce understandable feedback.
- Readings, graphs, units, and result cards agree with the approved model and verifier's independent calculation within declared tolerances.
- Visual objects and HUD labels do not obscure each other at the supported aspect ratios.
- Validation/build evidence states exactly what was checked and what was not.
- Assumptions and omissions are disclosed; no real-lab safety claim is inferred from the simulation.

## Whole-team viva questions

**What is the project architecture?**  
Unity hosts the scene and MonoBehaviours. `DesktopLabGame` coordinates state, `LabInteractions` routes player input, `DesktopLabHud` presents state, and chemistry models/records provide reactions and measurements. Experiment guides load from a Resources JSON asset. There is no SQL server or network backend.

**How are chemical reactions resolved?**  
The project tries its curated reaction catalogue first, then reviewed redox logic, and then bounded dynamic rules. The condition engine evaluates environment requirements. The simulator returns a structured outcome for the gameplay and HUD to present.

**How do you validate the simulation?**  
Use model self-checks and editor validation, then compare representative runtime cases with independent calculations. Also test missing reagents, condition boundaries, graph/endpoint behavior, repeated inputs, and reset. Report the actual evidence rather than claiming more than was run.

**What are the main model limitations?**  
This is a teaching-oriented approximation. It does not model every mechanism, activity coefficient, non-ideal solution effect, detailed reaction kinetics, uncertainty, or the full behavior of a real instrument. Each experiment should state the simplifications relevant to its output.

**How do the visuals relate to the chemistry?**  
Visual changes are explanatory feedback driven by model state. They are not independent measurements and should not be presented as proof of a chemical identity or safety condition.

**What would you improve next?**  
Choose based on evidence: validate more model outputs against reference data, make controls clearer, expand automated edge-case coverage, improve accessibility/readability, or replace an approximation with a better-documented model. Avoid adding features before verifying current ones.

## Final rehearsal advice

Each member should be able to explain their own contribution, one key design decision, one test they personally performed, one limitation they identified, and one handoff they received or made. The team should be able to follow one experiment from cited chemistry fact, through structured data and model, into player input, visual feedback, independent verification, and final build validation.
