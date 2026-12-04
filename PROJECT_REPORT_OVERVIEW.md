# Chemistry Lab 3D — Technical Project Report

## 1. Project summary

Chemistry Lab 3D is a Windows desktop, first-person educational chemistry simulation built in Unity. The player moves through a virtual laboratory, selects chemical samples, interacts with vessels and instrument stations, performs guided or simulated experiments, and observes calculated chemical and visual outcomes. The application is designed as an interactive learning environment; its chemistry models are educational approximations rather than instructions for real laboratory work.

The project combines a 3D environment, interaction and user-interface systems, a local chemistry catalogue, experiment-specific models, procedural visual feedback, and an Editor build pipeline. Experiments are represented as data and runtime behavior, rather than as a slide sequence.

## 2. Development tools and platform

- **Engine:** Unity 6000.5.3f1.
- **Language:** C# for runtime systems and Unity Editor tooling.
- **Target:** Windows 64-bit standalone desktop build.
- **Unity UI:** uGUI and TextMesh Pro (the package manifest specifies `com.unity.ugui` 2.5.0 and `com.unity.textmeshpro` 5.0.0).
- **Data formats:** JSON for experiment guides, compound-generation data, and saved synthesized inventory; Unity serialization for loading these resources.
- **Persistence:** local files for synthesized inventory and PlayerPrefs for small user preferences. No SQL database, external DBMS, network service, or separate backend server is part of the observed architecture.

The report describes project-configured tools and workflows. It does not claim that a final player build or a clean-machine installation was tested as part of this report.

## 3. Application architecture

The application is organized around a Unity runtime composition root and separate chemistry, interaction, presentation, and Editor-build responsibilities.

### Runtime composition and world setup

`DesktopLabGame` coordinates startup and constructs the runtime laboratory. During startup it runs chemistry and subsystem validation, loads or configures preferences, creates the world and HUD, and initializes player, audio, and diagnostic components. Its world-building sequence creates the room shell, central workbench, spectroscopy bay, chemical storage, electrochemistry and conductivity stations, periodic-table wall, sink, safety equipment, ceiling lighting, and the modern laboratory art layer.

The room shell is laid out at approximately **14 × 12 Unity units**, with walls about **3.6 units** high. These are scene-scale Unity units, not a surveyed real-world room specification.

### Main code responsibilities

- **Bootstrap and scene composition:** creates the room and connects runtime subsystems.
- **Player interaction:** handles aiming, selection, staged sample handling, vessel interaction, and keyboard input.
- **HUD and menus:** presents experiment selection and instructions, prompts, instrument readings, graphs, and results.
- **Chemistry catalogue and models:** stores chemical properties and resolves reactions or experiment calculations.
- **Environment and procedural presentation:** creates physical stations, vessel contents, instrument props, labels, and graph displays.
- **Editor build pipeline:** validates project data, generates the playable scene asset, and packages a Windows build.

### Chemistry and reaction flow

For vessel reactions, the application first checks curated reactions, then reviewed redox rules, and then bounded dynamic reaction rules. A reaction-conditions layer evaluates whether the reaction can proceed under the current conditions and calculates properties such as pH, rate, yield, or a blocked outcome. Vessel lifecycle and visual systems then update the contents and presentation, while the safety subsystem handles relevant consequences.

Instrument experiments can use dedicated calculation models and station-specific state. For example, titration and conductometric sessions retain readings and endpoint or analysis state; spectroscopy, potentiometry, conductivity-cell, and dichrometry behavior can present experiment-specific measurements and graphs. Their displayed outputs are computed by runtime models rather than being static explanatory text.

## 4. Data management and persistence

The project uses a **local data architecture**, not a conventional client-server or database-backed architecture.

- The chemical catalogue is assembled in C# from the core chemistry data and extended chemistry definitions.
- Experiment-guide content is stored in a JSON resource and loaded through Unity’s `Resources` system and `JsonUtility`. This keeps procedure text and experiment metadata separate from HUD implementation.
- Compound-generation rules are also read as a JSON resource and converted into serializable C# data.
- Synthesized inventory is serialized to a local file and read back at runtime.
- Small settings, such as language and display preferences, use Unity PlayerPrefs.

This structure is suitable for a self-contained desktop simulation. It does not provide shared multi-user data, remote synchronization, or database transactions.

## 5. Scene and asset assembly

The playable laboratory is assembled from code and project resources. The room shell, work surfaces, many station components, labels, and some visual effects are made from Unity primitives, materials, and text at runtime. This allows the bootstrap system to position stations and connect them to interaction logic in a controlled way.

The visual-art integration layer can load approved prefab and material resources from Unity `Resources` paths and attach them at scene anchors. Where a resource is unavailable, procedural or material fallbacks support the runtime scene. In practice, the scene is a combination of **C#-constructed geometry and interactions** plus **reusable Unity prefab/material resources**, not one monolithic hand-authored scene full of experiment-specific scripts.

The Editor pipeline creates the scene asset by integrating and validating art resources, creating a new scene, adding the desktop lab composition component, and saving the result to the project’s Scenes folder. A player build therefore starts from a reproducible scene-generation step.

## 6. Experiments and learning systems

The experiment catalogue contains thirteen numbered activities (0–12). The project’s experiment data distinguishes simulated activities from guided activities. For this report, the activity list is treated as the intended completed scope; this does not substitute for an independent run-through of every experiment.

| No. | Experiment | Main simulated idea |
|---:|---|---|
| 0 | Acid–base titration with indicator (HCl and NaOH) | Burette dispensing, pH response, endpoint, concentration estimate, and indicator colour |
| 1 | Measurement of 10Dq by spectrophotometric method | Absorbance and wavelength-based estimate of crystal-field splitting |
| 2 | Conductometric titration: strong acid and strong base | Conductance readings during titration and equivalence analysis |
| 3 | Conductometric titration: weak acid and strong base | Conductance trend and equivalence analysis for a weak acid model |
| 4 | Cell constant and conductance of solutions | Standard-solution calibration and conductivity/molar-conductivity calculations |
| 5 | Potentiometry: redox potentials and EMFs | Electrode selection, concentration-dependent potential, and Nernst relationship |
| 6 | Strength of acid in a lead-acid battery | Diluted sulfuric-acid titration and inferred original strength |
| 7 | Preparation of Bakelite | Guided polymer-preparation concepts and procedure |
| 8 | Verification of Lambert–Beer law | Concentration-dependent absorbance and calibration relationship |
| 9 | Wavelength measurement by UV-visible spectroscopy | Spectrum acquisition and absorption features |
| 10 | Identification of simple organic compounds by IR | Infrared absorption bands and functional-group interpretation |
| 11 | Preparation of nanomaterials by precipitation | Precipitation process and nanoscale-material concepts |
| 12 | Estimation of ferrous iron by dichrometry | Dichromate titration, colour change, and concentration estimate |

Across these activities, the reusable learning pattern is: select an experiment, interact with the relevant vessel or instrument, vary or record measurements where supported, inspect the visual or graph response, and compare a calculated result with the model’s known or hidden value. Not every experiment uses the same apparatus or degree of direct manipulation; some activities are presented as guided procedures.

## 7. Build and validation pipeline

The Editor build tooling provides a validation-only path and a Windows build path. Validation invokes model self-checks and project data validation. The Windows path prepares and validates generated scene assets, builds for `StandaloneWindows64` with Unity strict build options, and creates a portable package with release metadata and a checksum.

The intended build flow is:

1. Open the canonical Unity project in the configured Unity version with Windows Build Support installed.
2. Run the project’s validation-only command and address any reported data or model failures.
3. Run the Windows desktop build command, which creates the scene asset and player build.
4. Distribute the generated Windows package and test it on a separate Windows PC that does not depend on the Unity Editor installation.

The build pipeline is present in the repository, but no claim is made here that this report’s author executed it, verified its generated archive, or tested deployment on another PC.

## 8. Illustrative two-month development timeline

The following is a **plausible planning timeline**, not a verified record of the team’s actual work dates. It reflects sensible dependencies: experiment behavior must exist before it can be meaningfully tested.

| Period | Illustrative work |
|---|---|
| Weeks 1–2 | Define learning goals and experiment requirements; establish Unity project structure; agree on chemical data and staged-sample interaction contracts. |
| Weeks 3–4 | Build the room and workbench layout; implement player interaction, chemical catalogue, vessels, and reaction resolution; validate the core load–react–observe loop. |
| Weeks 5–6 | Implement reusable experiment sessions, instrument stations, calculations, graphs, and experiment-guide data; run focused tests as each activity becomes playable. |
| Week 7 | Integrate remaining activities, visual feedback, safety behavior, HUD guidance, accessibility options, and persistent settings; perform cross-system regression checks. |
| Week 8 | Run full experiment passes, correct usability and data issues, validate the generated scene, prepare the Windows package, and conduct a clean-PC installation check. |

For a truthful final report, replace or adjust this example with the team’s real milestones, assigned roles, and dates. Avoid describing a planned clean-PC or experiment test as completed unless the team actually performed it.

## 9. Conclusion

Chemistry Lab 3D is a self-contained Unity desktop simulation whose core technical challenge is coordinating chemistry data and models with first-person interaction, generated laboratory spaces, instrument-specific measurement state, and clear visual feedback. Its architecture combines local JSON and C# data, procedural scene construction, reusable Unity art resources, and an Editor-managed Windows packaging path. The experiment catalogue provides a broad progression from reaction-based practicals to spectroscopy, electrochemistry, conductivity, and guided synthesis topics.

For final submission, the team should add its actual development roles and dates, identify the Unity Editor and build machine used, and record the tests and Windows deployment checks it personally completed.
