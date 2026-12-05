# Presenter Guide — Slides 7 and 8

Use these as speaking notes, not as a script to read word for word. Point to the slide as you explain each section. Both talk tracks are over 200 words.

## Slide 7 — Core Technologies

**Full talk track (~450 words)**

“This slide explains the technology choices behind the lab, and the screenshot helps show that this is a software system rather than just a chemistry presentation. We used Unity 6000.5.3f1. Unity provides the scene and GameObject system, camera, real-time rendering, input, physics queries, UI support, and the standalone build pipeline. C# is the language used for the runtime behavior and for Editor-side tools. Runtime code ships with the player; Editor code is used in the Unity Editor for tasks such as validation and build automation.

“The interface bullet refers to uGUI and TextMesh Pro. uGUI is Unity’s canvas-based UI system for panels, buttons, and controls. TextMesh Pro renders readable text in those controls and on world-space displays. In our game, that includes experiment selection and guidance, interaction prompts, vessel inspection, instrument readings, graphs, and result cards. The player interaction is connected to the interface: the camera raycast finds the object being aimed at, that object supplies a prompt, and the input is routed to the correct action.

“The data bullet does not mean every datum is stored in one JSON database. Experiment-guide content is loaded from a JSON resource. The curated chemical catalogue and reaction definitions are primarily C# records. Some local serialized data supports saved inventory, and PlayerPrefs is used for small preferences. PlayerPrefs is not a database, and the application does not use a remote SQL server or network backend.

“On the left, the Unity screenshot shows the editor’s Hierarchy and Inspector beside a small reaction-manager code example. The code communicates a simple design idea: when two chemicals are mixed, look for a matching reaction rule, then present a visual result. I should be precise: it is an illustrative example, not a full representation of every class in our final application. The current implementation separates responsibilities: LabInteractions handles player input and targeting, DesktopLabGame coordinates gameplay state, chemistry models produce outcomes, and DesktopLabHud presents them.

“The final bullet is the deployment target: a 64-bit Windows standalone player. We generated an executable and ZIP through the Editor build pipeline. The build log confirms those files were produced with zero warnings. That is evidence of a successful build; a clean-machine launch test is a separate step needed to confirm portability.”

**If asked about the code image:** Say it is a simplified conceptual example. The current project has a richer reaction flow with curated rules, condition checks, and separate presentation code.

**Transition:** “With the technology stack explained, the next slide shows how we grouped the student-facing experiment simulations.”

## Slide 8 — Simulation Modules

**Full talk track (~450 words)**

“This slide organizes our experiments by the scientific concept and instrument behavior. It is a map of the learning experiences, not a claim that every experiment uses the same calculation or reaction engine. I’ll briefly explain what the student changes and what the model returns in each group.

“First, titration: Experiments 0, 6, and 12. In Experiment 0, the student adds standard sodium hydroxide to an unknown hydrochloric acid sample. The model tracks dispensed volume and pH, and the indicator colour changes near the endpoint; the unknown concentration is estimated from the titration volumes. Experiment 6 applies the same general idea to battery sulfuric acid, but the original acid is represented as a diluted sample and the calculation converts back to the original strength. Experiment 12 estimates ferrous iron using dichromate, with a different model and a blue-violet endpoint. So, titration is the common method, but analyte, stoichiometry, indicator behavior, and result calculation vary.

“Next is spectroscopy. Experiment 1 models the absorption of a Ti(III) aqua complex and relates its maximum wavelength to crystal-field splitting, 10Dq. Experiment 8 demonstrates Beer–Lambert calibration: absorbance is related to concentration at a fixed wavelength, then standards are used to estimate an unknown. Experiment 9 scans visible spectra, and Experiment 10 shows modeled IR absorption bands for functional-group interpretation. These are calculated educational spectra, not measurements from a physical spectrometer.

“Conductometry covers Experiments 2, 3, and 4. In 2 and 3, conductivity changes as sodium hydroxide is added to a strong or weak acid, and the graph helps estimate equivalence. Experiment 4 is different: the student first measures known KCl to calculate the cell constant, then applies it to other solutions.

“The guided-synthesis group is Experiments 7 and 11. The player loads reagents and supplies conditions: heat for the Bakelite resin model, or precipitation followed by heating for ZnO. The game shows the modeled product, but does not simulate every real workup step.

“Finally, Experiment 5 is potentiometry. The student works with electrode half-cells, changes ion concentrations, records potential, and compares it with the Nernst relationship. Across the slide, the design goal is to link an action to an instrument response and then to a chemistry concept.”

**If asked what “guided synthesis” means:** Explain that it is the slide’s category label for a step-based synthesis workflow. The game includes an interactive modeled reaction, but the real-world procedure is not reproduced in full.

**If asked about accuracy:** Say each module uses a defined educational model and assumptions. Avoid claiming laboratory-grade instrument accuracy or complete real-world chemistry.

## Slide 7 — Understand each bullet well enough to defend it

### Unity 6000.5.3f1: what the engine contributes

Unity is the engine and editor used to assemble, run, inspect, and package the application. The engine supplies the runtime framework: a scene of GameObjects and components, camera and rendering, input access, physics queries such as raycasts, audio hooks, UI support, and the player build target. The Editor is the authoring and debugging application; it is not itself the delivered game. The exact version on the slide is Unity 6, version `6000.5.3f1`.

If asked what happens when the game starts, describe the project’s sequence at a high level: the enabled desktop scene contains the startup object with `DesktopLabGame`; its startup method validates and initializes the runtime systems, then constructs the room and stations. The room geometry is not all a hand-authored scene full of placed objects. Much of the lab is created through runtime builder methods, with resource art added to improve the result. That distinction is useful: the scene is the entry point and initial authored setup, while code creates much of the playable environment.

### C#: runtime code and Editor code

C# is used for two related but different jobs. Runtime scripts run in the player build. They coordinate the player, vessels, instruments, chemistry models, HUD, and feedback. Editor scripts run inside Unity Editor and provide developer-only actions such as data validation and Windows build automation. The project separates them with assembly definitions: the runtime assembly can be included in the player, while the Editor assembly references it and is restricted to editor tooling. A student-facing answer should not say the build executes the Editor scripts.

The principal runtime files are divided by responsibility. `DesktopLabGame.cs` coordinates the lab and shared state; `LabInteractions.cs` handles first-person controls, target selection, and station inputs; `DesktopLabHud.cs` presents menus, prompts, instrument displays, and analysis panels. Chemistry calculations and records live under `Runtime/Chemistry/`. These are cooperating modules rather than one giant `ReactionManager` that owns everything.

### uGUI and TextMesh Pro

uGUI is Unity’s Canvas-based interface system. It is used for screen-space controls and panels. TextMesh Pro is the text component used to render readable labels and formatted content. In this project those tools present the HUD, menus, experiment guide, instrument values, and analysis graphs. Some instrument boards are instead 3D objects with text and graph elements placed in world space, so the distinction is: uGUI describes the UI framework, while a specific display can be positioned in the screen or in the 3D scene. Both remain part of the same application.

If asked why have both a HUD and a physical-looking board, explain that they serve different roles. The HUD helps with controls and persistent status; a station board makes an instrument feel located in the lab and keeps its reading near its apparatus. The simulation still calculates values in C# models. The board is a visualization of model state, not a physical instrument or an independent chemistry engine.

### Data: JSON, C# records, local files, and PlayerPrefs

The slide’s “Data” bullet is shorthand; explain the separate kinds of data precisely. Experiment guide text is stored in a JSON resource (`Resources/Chemistry/experiment_guides.json`) and loaded through `ExperimentGuides`. Core chemical definitions and reviewed reaction data are primarily represented in C# data records. The runtime chemical registry provides a lookup facade across curated and runtime-added chemical records. A few systems store user-facing or generated state locally; `PlayerPrefs` is used for small preferences such as settings. These mechanisms do not constitute a central database server.

If asked “What DBMS did you use?”, answer directly: “We do not use a DBMS or remote backend. The application is a standalone Unity program. We use structured C# records for core chemistry, a JSON resource for experiment guide content, and local preference or save mechanisms for small pieces of state.” Do not call JSON a database management system. JSON is a text serialization format; PlayerPrefs is a simple local key-value preference store.

### Windows x64 standalone build

The target is a 64-bit Windows standalone player. “Standalone” means the user launches the generated executable and its accompanying data files without opening the Unity Editor. The source project and build output are different things: the Unity project contains editable assets, scripts, settings, and scenes; the standalone package contains what the player needs to run. A successful build log proves Unity produced the package on the development machine. To claim it runs on another PC, copy the complete package to that PC and launch it there; one must not infer cross-machine testing from a successful build alone.

### How to explain the Unity Editor screenshot

Point out that the screenshot is an authoring view. The Hierarchy lists the current scene’s GameObjects, the Scene view is the editor’s placement view, and the Inspector shows components and editable properties for the selected object. A named flask or burette object is a GameObject in the scene; its visible shape is supplied by a mesh/renderer or generated geometry, while its behavior comes from components and scripts. The screenshot communicates that the project combines scene objects, components, data, and code. Do not imply every screenshot object is the final production architecture or that every named object is a prefab unless you have checked that specific object.

### How to explain the code image without overclaiming

The code sample is a teaching-level sketch of the reaction idea, not a literal map of the production code. Walk through it in this order:

1. A `MonoBehaviour` is a C# component that can be attached to a GameObject and participate in Unity’s lifecycle.
2. A reaction database/list is the data the example searches. In a real implementation, the database needs reviewed definitions and safe handling for “no match.”
3. `OnMix(a, b)` represents an event or request to evaluate two selected chemicals. It is the entry point in the example, not necessarily the exact method name used by the current project.
4. `Find(a, b)` represents looking up a compatible reaction rule. The order and identity of inputs matter in real chemistry data, so robust lookup generally normalizes or checks both directions where appropriate.
5. `Play(r.particles, r.color)` represents presentation after a result is known. The reaction model should determine the result; the visual effect communicates it.

Then state the production distinction explicitly: “Our actual project spreads those responsibilities across interaction code, `DesktopLabGame`, chemistry models, and HUD/presentation code. Reaction resolution uses curated data first, then reviewed redox rules, then bounded dynamic rules, with reaction conditions determining whether and how a matched reaction proceeds. The slide’s small snippet is there to make the concept understandable, not to claim that the whole codebase is one class.” This honest distinction is stronger than pretending the sample is exact.

## Slide 8 — Explain the science and the interaction behind each group

Slide 8 groups experiments by the measurement or learning method. The experiment number identifies an entry in the guide. The group name is a useful summary, not a promise that every experiment uses the same apparatus or exactly the same model.

### Titration — experiments 0, 6, and 12

A titration estimates an unknown amount or concentration by adding a solution of known concentration until the chemical-equivalence condition is reached. The burette is the interaction metaphor: the player starts a session at a vessel, dispenses controlled volume, and sees a calculated reading and model response. In a simple acid-base titration, equivalence is based on stoichiometric neutralization; an indicator colour change is a visual way to signal a pH region near the endpoint. Endpoint and equivalence are related but are not identical terms: equivalence is the stoichiometric point, while endpoint is the observed signal used to identify it.

- **Exp 0, HCl with NaOH:** a 25 mL unknown HCl sample is titrated with 0.100 M NaOH. The model shows the pH response and pale-to-pink indicator transition around the configured endpoint region. At equivalence for a 1:1 reaction, moles HCl equal moles NaOH. The result uses the dispensed endpoint volume to estimate the unknown concentration.
- **Exp 6, battery acid:** the sample represents diluted sulfuric acid. Sulfuric acid can contribute two acid equivalents per mole in this model, so the result is expressed through normality and converted back using the known dilution factor. The displayed strength is an educational calculation, not a commercial battery test.
- **Exp 12, dichromate titration:** ferrous iron is titrated with dichromate using a dedicated model. The indicator state changes from pale green to blue-violet after the modeled equivalence point. It does not depend on the generic acid-base reaction engine in the same way as Exp 0.

The control idea is consistent across these stations: N starts the selected session, T dispenses, and the result panel reports the model’s reading. The visual burette level follows volume remaining. Mention that dispensing and colour change are simulated; no physical liquid or sensor is involved.

### Spectroscopy — experiments 1, 8, 9, and 10

Spectroscopy studies how matter interacts with electromagnetic radiation. In the project the student changes or scans a wavelength, records modeled absorbance, and interprets a graph. The meaning of the graph depends on the experiment; it is not a generic “wave picture.” The x-axis is wavelength for UV-visible experiments or wavenumber for the infrared model. The y-axis is absorbance or transmittance, depending on the station.

- **Exp 1, 10Dq:** the peak wavelength is used in a simplified crystal-field calculation. The model converts wavelength in nanometres to wavenumber using `10,000,000 / λ(nm)` to estimate `10Dq` in cm⁻¹, then converts that energy to kJ/mol. It is an educational estimate based on the modeled peak, not a full ligand-field analysis.
- **Exp 8, Beer–Lambert:** a set of KMnO₄ standards is measured at a fixed wavelength near 525 nm. The relation is `A = εlc`, where `A` is absorbance, `ε` is molar absorptivity, `l` is path length, and `c` is concentration. With path length and wavelength fixed, the calibration slope relates absorbance to concentration; an unknown can then be estimated from its absorbance. Multiple standards matter because they make a calibration line rather than a single-point guess. The project reports fit information such as slope and R² to show how linear the recorded points are.
- **Exp 9, UV–Vis:** scanning the visible-range model creates a spectrum, and the peak wavelength is interpreted as λmax. KMnO₄ and CuSO₄ have different modeled spectra, so the sample choice affects the curve.
- **Exp 10, IR:** the x-axis is wavenumber and the curve models absorption bands associated with functional-group regions. It is a pattern-recognition exercise, not a quantum-chemical prediction for arbitrary compounds.

The useful viva explanation is: “We turn a chemistry relationship into an interactive measurement sequence: choose or load a modeled sample, collect readings across a meaningful axis, plot the data, and interpret a feature such as a peak or calibration slope.” If asked about range, say the range is selected to cover the intended modeled feature for that exercise; it is not a universal range for every chemical or a replacement for a real instrument.

### Conductometry — experiments 2, 3, and 4

Conductivity describes how well a solution carries electric current through mobile ions. Conductance is the measured response for the particular cell; conductivity corrects for the cell geometry. In a titration, adding titrant changes the ions present and the total volume, so conductance changes. The experiment records readings as titrant volume increases and uses the shape or intersection of graph segments to estimate the equivalence volume.

- **Exp 2 and Exp 3:** strong-acid/strong-base and weak-acid/strong-base conductometric titrations. They record volume and corrected conductance, then analyze the graph after enough points are collected. The endpoint is inferred from the graph, not from the pink indicator used in Exp 0. The conductometric model also displays a pH value as a model readout; the central teaching graph is conductance versus dispensed volume.
- **Exp 4, cell constant:** KCl at 0.01 M is the known standard used first. Its reference conductivity in the model is 1.413 mS/cm. Because `κ = K × G` in the displayed unit convention, the student estimates cell constant `K = κstandard / Gstandard`. After calibration, the same K converts measured conductance for other solutions into conductivity; molar conductivity is then compared after accounting for concentration. The standard is therefore essential to this calibration task, not an arbitrary extra bottle.

Do not confuse conductance (`G`, cell reading, mS) with conductivity (`κ`, geometry-corrected property, mS/cm) or molar conductivity (conductivity divided by concentration with the appropriate unit conversion). The apparatus is a modeled cell and meter. It demonstrates calibration and trends, not the performance of a real probe.

### Guided synthesis — experiments 7 and 11

These two entries are grouped because the learning sequence is a preparation that combines materials and conditions to obtain a product. “Guided” describes the structured procedure in the experiment guide; it does not mean the student only reads static text. The player loads materials into a vessel and uses the modeled reaction/condition workflow to see a result.

- **Exp 7, Bakelite:** phenol and formaldehyde are modeled as undergoing condensation polymerisation with acid catalyst. Heating is part of the condition sequence. The project’s current workflow uses the reaction bench and heating controls; do not tell the examiner it requires a fume hood if the current build has no such station in the workflow. Explain that the game models the intended product and educational sequence, not safe real-world resin manufacture.
- **Exp 11, zinc oxide nanomaterial preparation:** zinc sulfate and sodium hydroxide form a zinc hydroxide precipitate in the model, followed by heating to represent conversion to zinc oxide. This helps teach precipitation followed by thermal transformation. It is not a particle-size simulation or a complete materials-characterisation experiment.

If asked why these are not called “fully realistic,” say that the software emphasizes the sequence, conditions, and observable educational outcome. Real laboratory synthesis requires detailed experimental controls and safety procedures beyond this desktop model.

### Potentiometry — experiment 5

Potentiometry relates an electrode potential to chemical activity or concentration. The project uses a Daniell-cell-style zinc/copper pair. The Nernst relationship gives the idealized dependence of cell voltage on the ratio of zinc-ion and copper-ion concentrations. In the model the standard voltage is 1.100 V and the slope per decade is `0.05916/2` volts at the reference temperature. Adjusting the modeled concentrations should move the predicted voltage in a direction consistent with the logarithmic ratio. The student can record readings and estimate a concentration from voltage.

Be careful with the phrase “Nernst equation”: the project’s equation is an idealized concentration-based form for the modeled cell. It does not include all real-solution activity corrections, electrode imperfections, temperature variation, or liquid-junction potentials. If asked what makes it potentiometry, say the measured quantity is potential (voltage) under effectively no-current measurement conditions, and the potential is interpreted through an electrochemical relationship.

## Viva questions you should be ready for

### Technology and architecture

**Why Unity?** Unity gives us a single environment for 3D scene construction, rendering, input, UI, physics queries, and Windows packaging. C# lets the team implement the behavior and models in the same engine ecosystem.

**What is the difference between Unity and C# here?** Unity is the engine/editor and runtime framework. C# is the programming language used to implement project behavior and tools inside that framework.

**What does `DesktopLabGame` do?** It coordinates the running lab: startup, shared gameplay state, room/station construction, and communication between interaction, chemistry, and presentation systems. It is a coordinator, not the location of every chemistry formula.

**What does `LabInteractions` do?** It handles first-person controls and interaction with the world: aiming/raycasting at objects, reading input, and invoking the appropriate load, instrument, or vessel action.

**What does `DesktopLabHud` do?** It builds and updates menus, prompts, status panels, experiment information, and instrument displays. It presents results produced by the models rather than being the source of chemistry calculations.

**Why is the code snippet on the slide so small compared with the actual system?** It isolates the core idea—identify inputs, resolve a rule, present the result—so the slide remains readable. The production code has more responsibilities and validation, divided among modules. It is illustrative pseudocode-level architecture, not a full source listing.

**What is the difference between a scene, GameObject, component, and prefab?** A scene is a saved arrangement/startup context. A GameObject is an entity in that scene. Components give a GameObject data or behavior, such as a Transform, renderer, collider, or script. A prefab is a reusable saved template for creating configured GameObjects. A model or texture file is an asset; it is not automatically a scene object until it is instantiated or placed.

**What is a collider, and is it the same as a mesh?** A collider provides a physics shape for queries and collision detection. A mesh is geometry used to render a shape. They can have similar outlines but serve different purposes. A raycast uses colliders to detect what the player is aiming at; it does not need to compute chemistry.

**Do you use a database?** No server-side DBMS or SQL database is used. Core chemical records and rules are in C# structures; guide content is JSON; small settings are in PlayerPrefs and some saved data is local. This is appropriate for a self-contained desktop learning app, though it is not designed for multi-user cloud synchronization.

**Why use both JSON and C# records?** JSON makes experiment-guide content structured and easier to edit as content. C# records are convenient for tightly typed chemistry models and reviewed rules used by runtime calculations. They serve different needs; it would be inaccurate to say all chemistry is stored in JSON.

**What is a chemical registry?** It is a lookup layer that finds a chemical definition by an identifier or formula. It gives gameplay and chemistry code a common way to resolve chemical properties without each screen keeping its own duplicate list.

### Chemistry and instruments

**How does the titration calculate unknown concentration?** At the endpoint, use the known titrant concentration and measured endpoint volume to estimate titrant moles, apply the reaction stoichiometry, then divide analyte moles by the original sample volume. For a 1:1 HCl/NaOH reaction, `Cacid Vacid = Cbase Vbase` at equivalence. The project reports a model estimate and error against its hidden generated value.

**Is endpoint the same as equivalence point?** Not exactly. Equivalence is the stoichiometric condition. Endpoint is the measured signal used to decide that equivalence has been reached. An indicator changes colour over a pH range; a conductometric titration identifies a change in graph trend. The endpoint can be close to, but not mathematically identical with, equivalence.

**What does the titration graph show?** In conductometric titration it plots corrected conductance against volume of titrant added. The change in slope around equivalence is the useful feature. It is not showing a wave or a random animation. The analyzer uses the recorded points to estimate where the trends meet.

**Explain Beer–Lambert law.** For a fixed wavelength and path length, absorbance is proportional to concentration: `A = εlc`. We measure several standards, fit a calibration line, and use the unknown’s absorbance to infer concentration. Multiple standards reveal whether readings follow a reasonably linear relationship; R² summarizes fit quality but does not prove every assumption is physically perfect.

**What is λmax?** It is the wavelength where the modeled sample’s absorbance is highest in the scanned range. It is a feature of the modeled spectrum and can help characterize or select a measurement wavelength. A peak from this simulation is not itself a complete chemical identification.

**What is 10Dq in this project?** It is a simplified crystal-field splitting estimate derived from the selected peak wavelength. Wavelength converts to wavenumber using `10^7/λ` when λ is in nanometres; the model then converts the value to an energy-per-mole unit. State the assumptions and avoid presenting it as a full spectroscopy package.

**Why calibrate the conductivity cell with KCl?** A cell’s geometry affects measured conductance. A standard with known conductivity lets us calculate the cell constant, then use it to convert subsequent conductance readings into conductivity. In the model the standard is 0.01 M KCl with 1.413 mS/cm reference conductivity.

**What does the Nernst equation tell you?** It relates electrode potential to the logarithm of a reaction quotient or concentration ratio. In this modeled zinc/copper cell, changing the Zn²⁺/Cu²⁺ ratio changes the predicted voltage by a fixed amount per tenfold change at the reference conditions.

**Are these real lab instruments?** They are interactive virtual instruments backed by simplified computational models. They demonstrate relationships and workflows, but they do not sample real chemicals, have physical sensors, or reproduce all experimental uncertainty.

### Testing, limits, and personal ownership

**How did you validate the chemistry?** The project has model-level self-checks for key equations and expected values, and an Editor validation command that checks data and reaction outcomes. Those checks catch regression and data errors but are not a substitute for peer-reviewed wet-lab validation. Runtime play testing checks that controls, displays, and experiment steps are connected correctly.

**What does a successful build prove?** It proves Unity produced the configured Windows package on that development setup. It does not alone prove every experiment is correct or that every unknown PC can run it. A portability check means copying the whole package to a separate compatible Windows machine and launching it there.

**What are the main limitations?** The simulations use bounded educational models, curated rules, and idealized calculations. They do not model every chemical, reaction pathway, activity coefficient, instrument error, or real safety condition. The interface communicates a learning model, not operational laboratory instructions.

**What was your role as lead developer?** Answer with only work you personally performed. A defensible structure is: “I coordinated the Unity implementation; I worked on [specific modules you personally changed], connected interaction, chemistry state, and presentation, and used validation/build tools to check integration. The chemistry data and experiment assumptions were reviewed with the team.” Replace the bracketed part with your true contribution. Do not claim authorship for code or assets you did not create.

## A practical rehearsal plan for these two slides

1. **Explain the headline before details.** Slide 7 is the software stack and how the implementation is organized. Slide 8 is the set of learning models grouped by measurement method.
2. **Use one concrete example per group.** For titration use HCl/NaOH; for spectroscopy use the Beer–Lambert standards; for conductometry use the KCl calibration or a conductometric endpoint; for synthesis use Zn(OH)₂ to ZnO; for potentiometry use the zinc/copper Nernst cell.
3. **Name the input, model, and output.** Example: “The player records absorbance for known standards; the model fits the calibration; the display reports the line and estimates the unknown.” This shows you understand the pipeline rather than memorizing labels.
4. **State one boundary honestly.** Say “idealized model,” “educational estimate,” or “not a physical sensor” when it is relevant. A precise limitation is a stronger viva answer than an exaggerated claim.
5. **For an unexpected question, use this order:** define the concept, connect it to the project, state the model’s assumption, then identify what the result means. If you do not know a detail, distinguish what you know from what you would verify in the source or model rather than guessing.

### Fast self-test before presenting

Without reading, be able to answer these in your own words: What does Unity provide? Which parts run in the build and which only run in the Editor? Where does experiment-guide JSON fit? Why is there no DBMS? What does the slide’s code image simplify? What are the axes on the Beer–Lambert and conductometric graphs? How are endpoint and equivalence different? Why measure KCl first in Exp 4? What does the Nernst model relate? Which parts of the experiment simulations are intentionally idealized?

If you can answer those clearly and then explain one specific experiment end-to-end, you are prepared to discuss these slides rather than merely recite them.
