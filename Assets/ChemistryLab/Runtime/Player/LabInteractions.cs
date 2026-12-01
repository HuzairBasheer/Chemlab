using System.Collections.Generic;
using UnityEngine;

namespace ChemistryLab.Desktop
{
    public abstract class LabInteractable : MonoBehaviour
    {
        protected DesktopLabGame Game { get; private set; }
        private GameObject highlight;
        private GameObject focusOutline;
        private static Material outlineMaterial;

        public abstract string Prompt { get; }

        public void Initialise(DesktopLabGame game, GameObject highlightObject = null)
        {
            Game = game;
            highlight = highlightObject;
            SetFocused(false);
        }

        public virtual void SetFocused(bool focused)
        {
            if (highlight != null)
            {
                highlight.SetActive(focused);
            }
            if (focused && focusOutline == null)
            {
                CreateFocusOutline();
            }
            if (focusOutline != null)
            {
                focusOutline.SetActive(focused);
            }
        }

        private void CreateFocusOutline()
        {
            var renderers = GetComponentsInChildren<Renderer>(false);
            var found = false;
            var bounds = new Bounds();
            for (var i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] is ParticleSystemRenderer || (highlight != null
                    && renderers[i].transform.IsChildOf(highlight.transform))) continue;
                if (!found) { bounds = renderers[i].bounds; found = true; }
                else bounds.Encapsulate(renderers[i].bounds);
            }
            if (!found) return;

            if (outlineMaterial == null)
            {
                var shader = Shader.Find("Standard");
                if (shader == null) return;
                outlineMaterial = new Material(shader) { name = "Lab Interaction Outline" };
                outlineMaterial.color = LabTheme.UiEquation;
                outlineMaterial.EnableKeyword("_EMISSION");
                outlineMaterial.SetColor("_EmissionColor", LabTheme.UiEquation);
            }
            focusOutline = new GameObject("Hover Outline");
            focusOutline.transform.SetParent(transform, false);
            bounds.Expand(0.08f);
            var min = bounds.min;
            var max = bounds.max;
            var corners = new[] {
                new Vector3(min.x, min.y, min.z), new Vector3(max.x, min.y, min.z),
                new Vector3(max.x, min.y, max.z), new Vector3(min.x, min.y, max.z),
                new Vector3(min.x, max.y, min.z), new Vector3(max.x, max.y, min.z),
                new Vector3(max.x, max.y, max.z), new Vector3(min.x, max.y, max.z)
            };
            var edges = new[] { 0,1, 1,2, 2,3, 3,0, 4,5, 5,6, 6,7, 7,4, 0,4, 1,5, 2,6, 3,7 };
            for (var i = 0; i < edges.Length; i += 2)
            {
                var start = corners[edges[i]];
                var end = corners[edges[i + 1]];
                var segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
                segment.name = "Outline Edge";
                segment.transform.SetParent(focusOutline.transform, true);
                segment.transform.position = (start + end) * 0.5f;
                segment.transform.rotation = Quaternion.FromToRotation(Vector3.up, end - start);
                segment.transform.localScale = new Vector3(0.018f, (end - start).magnitude, 0.018f);
                var collider = segment.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
                segment.GetComponent<Renderer>().sharedMaterial = outlineMaterial;
            }
        }

        public abstract void Interact();
    }

    public sealed class ChemicalBottleInteractable : LabInteractable
    {
        public string ChemicalId { get; set; }

        public override string Prompt
        {
            get
            {
                var chemical = DesktopChemistryDatabase.GetChemical(ChemicalId);
                return chemical == null
                    ? LabLocalization.Text("E · Inspect bottle", "E · Inspect bottle")
                    : LabLocalization.Text("E · Pick up ", "E · Pick up ")
                      + chemical.Formula + " — " + chemical.Name;
            }
        }

        public override void Interact()
        {
            if (Game != null)
            {
                Game.SelectChemical(ChemicalId);
            }
        }
    }

    public sealed class VesselInteractable : LabInteractable
    {
        public LabStation Station { get; set; }

        public override string Prompt
        {
            get
            {
                if (Game == null)
                {
                    return LabLocalization.Text(
                        "E · Inspect reaction vessel",
                        "E · Inspect reaction vessel");
                }

                if (Game.SelectedChemical != null)
                {
                    if (DesktopLabGame.StudentMode)
                    {
                        return LabLocalization.Text("F · Load ", "F · Load ")
                            + Game.SelectedChemical.Formula
                            + LabLocalization.Text(" into vessel", " into vessel");
                    }

                    if (Game.HasStagedSample(Station))
                    {
                        return LabLocalization.Text(
                            "Backspace · Put away held sample before loading ",
                            "Backspace · Put away held sample before loading ")
                            + Game.GetStagedSampleLabel(Station);
                    }

                    return LabLocalization.Text("Place ", "Place ")
                        + Game.SelectedChemical.Formula
                        + LabLocalization.Text(
                            " on the tray before loading the vessel",
                            " on the tray before loading the vessel");
                }

                if (Game.HasStagedSample(Station))
                {
                    return LabLocalization.Text("F / E · Load ", "F / E · Load ")
                        + Game.GetStagedSampleLabel(Station)
                        + LabLocalization.Text(" from preparation tray", " from preparation tray");
                }

                if (Game.SelectedChemical == null)
                {
                    if (Game.CanCollectProduct(Station))
                    {
                        return LabLocalization.Text(
                        "E · Collect and store product",
                            "E · Collect and store product");
                    }

                    return LabLocalization.Text(
                        "E · Reaction vessel — sample tray is empty",
                        "E · Reaction vessel — sample tray is empty");
                }

                return LabLocalization.Text(
                    "E · Inspect reaction vessel",
                    "E · Inspect reaction vessel");
            }
        }

        public override void Interact()
        {
            if (Game != null)
            {
                if (!Game.HasStagedSample(Station)
                    && Game.SelectedChemical == null
                    && Game.CanCollectProduct(Station))
                {
                    Game.CollectProduct(Station);
                }
                else
                {
                    Game.AddSelectedToVessel(Station);
                }
            }
        }
    }

    public sealed class SamplePreparationInteractable : LabInteractable
    {
        public LabStation Station { get; set; }

        public override string Prompt
        {
            get
            {
                if (Game == null)
                {
                    return LabLocalization.Text(
                        "E · Inspect preparation tray",
                        "E · Inspect preparation tray");
                }

                if (Game.SelectedChemical != null)
                {
                    if (Game.HasStagedSample(Station))
                    {
                        return LabLocalization.Text("Tray contains ", "Tray contains ")
                            + Game.GetStagedSampleLabel(Station)
                            + LabLocalization.Text(
                                " · Backspace to put away held sample",
                                " · Backspace to put away held sample");
                    }

                    return LabLocalization.Text("E · Place ", "E · Place ")
                        + Game.SelectedChemical.Formula
                        + LabLocalization.Text(" on tray · ", " on tray · ")
                        + Game.SelectedAmountGrams.ToString("0.#") + " g";
                }

                return Game.HasStagedSample(Station)
                    ? LabLocalization.Text("E · Pick up ", "E · Pick up ")
                      + Game.GetStagedSampleLabel(Station)
                      + LabLocalization.Text(" from tray", " from tray")
                    : LabLocalization.Text(
                        "Preparation tray is empty",
                        "Preparation tray is empty");
            }
        }

        public override void Interact()
        {
            if (Game != null)
            {
                Game.ToggleSampleOnPreparationSurface(Station);
            }
        }
    }

    public sealed class ThermalControlInteractable : LabInteractable
    {
        public LabStation Station { get; set; }

        public override string Prompt
        {
            get
            {
                return LabLocalization.Text(
                    "R / E · Heat vessel by 25 °C",
                    "R / E · Heat vessel by 25 °C");
            }
        }

        public override void Interact()
        {
            if (Game != null)
            {
                Game.AdjustVesselTemperature(Station, 25f);
            }
        }
    }

    public sealed class SinkInteractable : LabInteractable
    {
        public override string Prompt
        {
            get
            {
                return LabLocalization.Text(
                    "E · Wash all reaction vessels",
                    "E · Wash all reaction vessels");
            }
        }

        public override void Interact()
        {
            if (Game != null)
            {
                Game.WashVessels();
            }
        }
    }

    public sealed class AnalysisInteractable : LabInteractable
    {
        public VirtualSpectrophotometer spectrophotometer;

        public override string Prompt
        {
            get
            {
                if (spectrophotometer != null && spectrophotometer.SupportsSelectedExperiment)
                {
                    return spectrophotometer.Prompt;
                }

                return LabLocalization.Text(
                    "E · Open physical and chemical data",
                    "E · Open physical and chemical data");
            }
        }

        public override void SetFocused(bool focused)
        {
            base.SetFocused(focused);
            if (spectrophotometer != null) spectrophotometer.SetFocused(focused);
        }

        public override void Interact()
        {
            if (spectrophotometer != null && spectrophotometer.SupportsSelectedExperiment)
            {
                spectrophotometer.Measure();
                return;
            }

            if (Game != null)
            {
                Game.ToggleInspector(true);
            }
        }
    }

    public sealed class SpectrometerSampleInteractable : LabInteractable
    {
        private VirtualSpectrophotometer instrument;
        private double concentration;
        private int standardNumber;
        private bool unknown;
        private bool copper;
        private string sampleLabel;

        public override string Prompt
        {
            get
            {
                var guide = ExperimentGuides.Selected;
                if (guide != null && guide.id == "exp-08-beer-lambert")
                    return LabLocalization.Text("E · Load and measure " + sampleLabel, "E · Load and measure " + sampleLabel);
                if (guide != null && guide.id == "exp-09-uvvis")
                    return LabLocalization.Text("E · Load " + sampleLabel + " · then E on instrument to record", "E · Load " + sampleLabel + " · then E on instrument to record");
                return LabLocalization.Text("Select experiment 8 or 9 first", "Select experiment 8 or 9 first");
            }
        }

        public void Configure(VirtualSpectrophotometer target, double molarity, int standard, bool isUnknown, bool isCopper, string label)
        {
            instrument = target;
            concentration = molarity;
            standardNumber = standard;
            unknown = isUnknown;
            copper = isCopper;
            sampleLabel = label;
        }

        public override void Interact()
        {
            if (instrument == null || !instrument.SupportsSelectedExperiment) return;
            var guide = ExperimentGuides.Selected;
            if (guide.id == "exp-08-beer-lambert")
            {
                if (unknown) instrument.LoadBeerLambertUnknown();
                else instrument.LoadBeerLambertStandard(concentration, standardNumber);
                return;
            }
            instrument.LoadSpectrumSample(copper, concentration);
        }
    }

    public sealed class VirtualSpectrophotometer : MonoBehaviour
    {
        private TextMesh display;
        private TextMesh xAxisLabel;
        private TextMesh xMinLabel;
        private TextMesh xMaxLabel;
        private TextMesh yMaxLabel;
        private Transform wavelengthKnob;
        private Transform graphRoot;
        private Renderer beam;
        private Renderer cuvette;
        private Quaternion targetWavelengthRotation = Quaternion.identity;
        private Material axisMaterial;
        private Material plotMaterial;
        private Material pointMaterial;
        private Material fitMaterial;
        private int standardCount;
        private int standardReadings;
        private double unknownConcentration;
        private double slope;
        private double intercept;
        private double fitR2;
        private float scanTime;
        private bool measureCopper;
        private int concentrationStep = 4;
        private bool focused;
        private bool unknownShown;
        private bool unknownSelected;
        private double selectedStandardConcentration = .0001d;
        private int selectedStandardNumber = 1;
        private float wavelengthNm = 525f;
        private readonly List<float> graphX = new List<float>();
        private readonly List<float> graphY = new List<float>();
        private string activeExperimentId;

        public bool SupportsSelectedExperiment
        {
            get
            {
                var guide = ExperimentGuides.Selected;
                return guide != null
                    && (guide.id == "exp-08-beer-lambert" || guide.id == "exp-09-uvvis");
            }
        }

        public string Prompt
        {
            get
            {
                var guide = ExperimentGuides.Selected;
                if (guide != null && guide.id == "exp-08-beer-lambert")
                {
                    return LabLocalization.Text(
                        "J/L scan wavelength · Shift = 25 nm\nAim at Std 1–5 · E measures calibration point",
                        "J/L scan wavelength · Shift = 25 nm\nAim at Std 1–5 · E measures calibration point");
                }

                return LabLocalization.Text(
                    "J/L scan λ · Shift = 25 nm\nSpace or E record · O/P concentration · U sample",
                    "J/L scan λ · Shift = 25 nm\nSpace or E record · O/P concentration · U sample");
            }
        }

        public void Initialise(
            TextMesh instrumentDisplay,
            TextMesh horizontalAxisLabel,
            TextMesh horizontalMinLabel,
            TextMesh horizontalMaxLabel,
            TextMesh verticalMaxLabel,
            Transform knob,
            Transform chart,
            Renderer scanBeam,
            Renderer sampleCuvette,
            Material axes,
            Material plot,
            Material points,
            Material fit)
        {
            display = instrumentDisplay;
            xAxisLabel = horizontalAxisLabel;
            xMinLabel = horizontalMinLabel;
            xMaxLabel = horizontalMaxLabel;
            yMaxLabel = verticalMaxLabel;
            wavelengthKnob = knob;
            graphRoot = chart;
            beam = scanBeam;
            cuvette = sampleCuvette;
            axisMaterial = axes;
            plotMaterial = plot;
            pointMaterial = points;
            fitMaterial = fit;
            unknownConcentration = UnityEngine.Random.Range(.00015f, .00046f);
            if (display != null) display.text = "READY\nAim at a labeled sample\nPress E to measure";
            UpdateWavelengthKnob();
            RedrawGraph(false);
        }

        public void SetFocused(bool value)
        {
            focused = value;
        }

        private void EnsureExperimentState()
        {
            if (activeExperimentId == ExperimentGuides.Selected.id) return;
            activeExperimentId = ExperimentGuides.Selected.id;
            standardCount = 0;
            standardReadings = 0;
            slope = intercept = fitR2 = 0d;
            measureCopper = false;
            concentrationStep = 4;
            wavelengthNm = 525f;
            unknownConcentration = UnityEngine.Random.Range(.00015f, .00046f);
            graphX.Clear();
            graphY.Clear();
            unknownShown = false;
            unknownSelected = false;
            UpdateWavelengthKnob();
            if (xAxisLabel != null) xAxisLabel.text = activeExperimentId == "exp-08-beer-lambert" ? "c (M)" : "λ (nm)";
            if (xMinLabel != null) xMinLabel.text = activeExperimentId == "exp-08-beer-lambert" ? "0" : "350";
            if (xMaxLabel != null) xMaxLabel.text = activeExperimentId == "exp-08-beer-lambert" ? ".0005" : "900";
            if (yMaxLabel != null) yMaxLabel.text = activeExperimentId == "exp-08-beer-lambert" ? "1.3" : "2.0";
            RedrawGraph(false);
        }

        public void LoadBeerLambertStandard(double concentration, int standardNumber)
        {
            EnsureExperimentState();
            unknownSelected = false;
            selectedStandardConcentration = concentration;
            selectedStandardNumber = standardNumber;
            Measure();
        }

        public void LoadBeerLambertUnknown()
        {
            EnsureExperimentState();
            unknownSelected = true;
            Measure();
        }

        public void LoadSpectrumSample(bool copperSample, double concentration)
        {
            EnsureExperimentState();
            measureCopper = copperSample;
            concentrationStep = copperSample
                ? Mathf.Clamp(Mathf.RoundToInt((float)(concentration / .01d)), 1, 10)
                : Mathf.Clamp(Mathf.RoundToInt((float)(concentration / .0001d)), 1, 8);
            graphX.Clear();
            graphY.Clear();
            unknownSelected = false;
            UpdateCuvetteTint();
            Measure();
        }

        public void Measure()
        {
            if (!SupportsSelectedExperiment || display == null) return;
            if (activeExperimentId != ExperimentGuides.Selected.id)
            {
                activeExperimentId = ExperimentGuides.Selected.id;
                standardCount = 0;
                standardReadings = 0;
                slope = intercept = fitR2 = 0d;
                measureCopper = false;
                concentrationStep = 4;
                wavelengthNm = 525f;
                unknownConcentration = UnityEngine.Random.Range(.00015f, .00046f);
                graphX.Clear();
                graphY.Clear();
                unknownShown = false;
                UpdateWavelengthKnob();
                if (xAxisLabel != null) xAxisLabel.text = activeExperimentId == "exp-08-beer-lambert" ? "c (M)" : "λ (nm)";
                if (xMinLabel != null) xMinLabel.text = activeExperimentId == "exp-08-beer-lambert" ? "0" : "350";
                if (xMaxLabel != null) xMaxLabel.text = activeExperimentId == "exp-08-beer-lambert" ? ".0005" : "900";
                if (yMaxLabel != null) yMaxLabel.text = activeExperimentId == "exp-08-beer-lambert" ? "1.3" : "2.0";
                RedrawGraph(false);
            }

            EnsureExperimentState();
            if (ExperimentGuides.Selected.id == "exp-08-beer-lambert") MeasureBeerLambert();
            else MeasureSpectrum();

            scanTime = LabAccessibility.ReducedMotion ? 0f : .32f;
            if (beam != null) beam.enabled = scanTime > 0f;
        }

        private void MeasureBeerLambert()
        {
            if (!unknownSelected)
            {
                var absorbance = SpectrophotometerModel.MeterAbsorbance(
                    SpectrumSpecies.Permanganate, selectedStandardConcentration, 1d, wavelengthNm);
                var concentrationPoint = (float)selectedStandardConcentration / .0005f;
                var alreadyRecorded = false;
                for (var i = 0; i < graphX.Count; i++)
                {
                    if (Mathf.Abs(graphX[i] - concentrationPoint) < .0001f)
                    {
                        alreadyRecorded = true;
                        break;
                    }
                }
                if (!alreadyRecorded) standardCount++;
                graphX.Add(concentrationPoint);
                graphY.Add((float)absorbance / 1.3f);
                standardReadings++;
                FitStandards();
                RedrawGraph(standardCount >= 2);
                display.text = "CALIBRATION · KMnO4\nSTD " + selectedStandardNumber
                    + " · c " + selectedStandardConcentration.ToString("F4") + " M\nA "
                    + absorbance.ToString("F3") + " · " + standardReadings + " reads / " + standardCount + "/5 standards";
                return;
            }

            var unknownAbsorbance = SpectrophotometerModel.MeterAbsorbance(
                SpectrumSpecies.Permanganate, unknownConcentration, 1d, wavelengthNm);
            if (slope < 1d)
            {
                display.text = "CALIBRATION TOO WEAK\nChoose a wavelength near 525 nm\n←/→ to adjust";
                return;
            }
            var estimated = System.Math.Max(0d, (unknownAbsorbance - intercept) / System.Math.Max(slope, 1d));
            if (!unknownShown)
            {
                const float left = -.34f;
                const float right = .34f;
                const float bottom = -.15f;
                const float top = .12f;
                var point = new Vector3(
                    left + Mathf.Clamp01((float)(estimated / .0005d)) * (right - left),
                    bottom + Mathf.Clamp01((float)(unknownAbsorbance / 1.3d)) * (top - bottom),
                    .01f);
                GraphBlock("Unknown Sample Point", point, new Vector3(.015f, .018f, .014f), pointMaterial);
                unknownShown = true;
            }
            display.text = "UNKNOWN KMnO4 · A " + unknownAbsorbance.ToString("F3")
                + "\nCALC c " + estimated.ToString("F5") + " M\nFIT R2 " + fitR2.ToString("F3");
        }

        private void MeasureSpectrum()
        {
            var species = measureCopper ? SpectrumSpecies.CopperSulfate : SpectrumSpecies.Permanganate;
            var concentration = GetSampleConcentration();
            var absorbance = SpectrophotometerModel.MeterAbsorbance(species, concentration, 1d, wavelengthNm);
            var normalizedWavelength = (wavelengthNm - 350f) / 550f;
            var index = 0;
            while (index < graphX.Count && graphX[index] < normalizedWavelength) index++;
            if (index < graphX.Count && Mathf.Abs(graphX[index] - normalizedWavelength) < .0001f)
            {
                graphY[index] = (float)absorbance / 2f;
            }
            else
            {
                graphX.Insert(index, normalizedWavelength);
                graphY.Insert(index, (float)absorbance / 2f);
                if (graphX.Count > 24)
                {
                    graphX.RemoveAt(graphX.Count - 1);
                    graphY.RemoveAt(graphY.Count - 1);
                }
            }
            RedrawGraph(false);
            UpdateSpectrumReadout(species, absorbance);
            UpdateCuvetteTint();
        }

        private void UpdateSpectrumReadout(SpectrumSpecies species, double absorbance)
        {
            var peakIndex = -1;
            var peakValue = -1f;
            for (var i = 0; i < graphY.Count; i++)
            {
                if (graphY[i] > peakValue)
                {
                    peakValue = graphY[i];
                    peakIndex = i;
                }
            }

            var peakWavelength = peakIndex < 0 ? wavelengthNm : 350f + graphX[peakIndex] * 550f;
            display.text = "SPECTRUM · " + (measureCopper ? "CuSO4" : "KMnO4") + " "
                + GetSampleConcentration().ToString("F4") + " M\nλ " + wavelengthNm.ToString("F0")
                + " nm · A " + absorbance.ToString("F3") + "\nPeak "
                + peakWavelength.ToString("F0") + " nm · " + graphX.Count + " points recorded";
        }

        private void Update()
        {
            if (scanTime > 0f)
            {
                scanTime -= Time.deltaTime;
                if (beam != null && beam.material.HasProperty("_Color"))
                {
                    var colour = beam.material.color;
                    colour.a = Mathf.Clamp01(scanTime / .32f);
                    beam.material.color = colour;
                }
                if (scanTime <= 0f && beam != null) beam.enabled = false;
            }

            if (!focused || !SupportsSelectedExperiment) return;
            if (activeExperimentId != ExperimentGuides.Selected.id)
            {
                activeExperimentId = ExperimentGuides.Selected.id;
                standardCount = 0;
                standardReadings = 0;
                slope = intercept = fitR2 = 0d;
                measureCopper = false;
                concentrationStep = 4;
                unknownConcentration = UnityEngine.Random.Range(.00015f, .00046f);
                wavelengthNm = 525f;
                graphX.Clear();
                graphY.Clear();
                unknownShown = false;
                if (xAxisLabel != null) xAxisLabel.text = activeExperimentId == "exp-08-beer-lambert" ? "c (M)" : "λ (nm)";
                if (xMinLabel != null) xMinLabel.text = activeExperimentId == "exp-08-beer-lambert" ? "0" : "350";
                if (xMaxLabel != null) xMaxLabel.text = activeExperimentId == "exp-08-beer-lambert" ? ".0005" : "900";
                if (yMaxLabel != null) yMaxLabel.text = activeExperimentId == "exp-08-beer-lambert" ? "1.3" : "2.0";
                UpdateWavelengthKnob();
                UpdateCuvetteTint();
                display.text = activeExperimentId == "exp-08-beer-lambert"
                    ? "A vs concentration c\nAim at Standard 1–5\nE measures selected standard"
                    : "A vs wavelength λ (nm)\nJ/L scan · Space records point\nO/P concentration · U sample";
                RedrawGraph(false);
            }

            if (activeExperimentId == "exp-09-uvvis" && Input.GetKeyDown(KeyCode.Space))
            {
                Measure();
            }

            if (activeExperimentId == "exp-09-uvvis" && Input.GetKeyDown(KeyCode.U))
            {
                measureCopper = !measureCopper;
                concentrationStep = 4;
                graphX.Clear();
                graphY.Clear();
                display.text = (measureCopper ? "CuSO4" : "KMnO4") + " selected\n←/→ wavelength · ↑/↓ c\nE records the graph";
                UpdateCuvetteTint();
                RedrawGraph(false);
            }

            if (activeExperimentId == "exp-09-uvvis")
            {
                var concentrationChanged = false;
                var maxStep = measureCopper ? 10 : 8;
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.P))
                {
                    concentrationStep = Mathf.Min(maxStep, concentrationStep + 1);
                    concentrationChanged = true;
                }
                else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.O))
                {
                    concentrationStep = Mathf.Max(1, concentrationStep - 1);
                    concentrationChanged = true;
                }

                if (concentrationChanged)
                {
                    graphX.Clear();
                    graphY.Clear();
                    UpdateCuvetteTint();
                    var species = measureCopper ? SpectrumSpecies.CopperSulfate : SpectrumSpecies.Permanganate;
                    var currentA = SpectrophotometerModel.MeterAbsorbance(species, GetSampleConcentration(), 1d, wavelengthNm);
                    UpdateSpectrumReadout(species, currentA);
                    RedrawGraph(false);
                }
            }

            var wavelengthStep = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 25f : 5f;
            var changed = false;
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.J))
            {
                wavelengthNm = Mathf.Max(350f, wavelengthNm - wavelengthStep);
                changed = true;
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.L))
            {
                wavelengthNm = Mathf.Min(900f, wavelengthNm + wavelengthStep);
                changed = true;
            }

            if (changed)
            {
                UpdateWavelengthKnob();
                if (activeExperimentId == "exp-08-beer-lambert")
                {
                    standardCount = 0;
                    standardReadings = 0;
                    slope = intercept = fitR2 = 0d;
                    graphX.Clear();
                    graphY.Clear();
                    display.text = "NEW WAVELENGTH\nCalibration cleared\nE records standard 1";
                    RedrawGraph(false);
                }
                else
                {
                    var species = measureCopper ? SpectrumSpecies.CopperSulfate : SpectrumSpecies.Permanganate;
                    var concentration = GetSampleConcentration();
                    var value = SpectrophotometerModel.MeterAbsorbance(species, concentration, 1d, wavelengthNm);
                    UpdateSpectrumReadout(species, value);
                }
            }

            if (wavelengthKnob != null)
            {
                wavelengthKnob.localRotation = LabAccessibility.ReducedMotion
                    ? targetWavelengthRotation
                    : Quaternion.Slerp(wavelengthKnob.localRotation, targetWavelengthRotation, 1f - Mathf.Exp(-12f * Time.deltaTime));
            }
        }

        private void UpdateWavelengthKnob()
        {
            if (wavelengthKnob == null) return;
            var angle = Mathf.Lerp(-135f, 135f, (wavelengthNm - 350f) / 550f);
            targetWavelengthRotation = Quaternion.Euler(90f, 0f, angle);
            if (LabAccessibility.ReducedMotion) wavelengthKnob.localRotation = targetWavelengthRotation;
        }

        private double GetSampleConcentration()
        {
            return measureCopper ? concentrationStep * .01d : concentrationStep * .0001d;
        }

        private void UpdateCuvetteTint()
        {
            if (cuvette == null) return;
            var strength = measureCopper ? concentrationStep / 10f : concentrationStep / 8f;
            var low = measureCopper ? new Color(.61f, .80f, .92f, .58f) : new Color(.81f, .61f, .88f, .58f);
            var high = measureCopper ? new Color(.10f, .44f, .92f, .82f) : new Color(.58f, .10f, .78f, .82f);
            cuvette.material.color = Color.Lerp(low, high, strength);
        }

        private void FitStandards()
        {
            if (graphX.Count < 2) return;
            var concentrations = new double[graphX.Count];
            var absorbances = new double[graphY.Count];
            for (var i = 0; i < graphX.Count; i++)
            {
                concentrations[i] = graphX[i] * .0005d;
                absorbances[i] = graphY[i] * 1.3d;
            }
            LabLinearFit.TryFit(concentrations, absorbances, out slope, out intercept, out fitR2);
        }

        private void RedrawGraph(bool showFit)
        {
            if (graphRoot == null) return;
            for (var child = graphRoot.childCount - 1; child >= 0; child--)
            {
                Destroy(graphRoot.GetChild(child).gameObject);
            }

            const float left = -.34f;
            const float right = .34f;
            const float bottom = -.15f;
            const float top = .12f;
            GraphBlock("Graph Y Axis", new Vector3(left, (bottom + top) * .5f, 0f), new Vector3(.012f, top - bottom, .01f), axisMaterial);
            GraphBlock("Graph X Axis", new Vector3((left + right) * .5f, bottom, 0f), new Vector3(right - left, .012f, .01f), axisMaterial);
            for (var line = 1; line <= 3; line++)
            {
                var y = bottom + (top - bottom) * line / 4f;
                GraphBlock("Graph Grid", new Vector3((left + right) * .5f, y, -.001f), new Vector3(right - left, .004f, .006f), axisMaterial);
            }

            for (var i = 0; i < graphX.Count; i++)
            {
                var sameValueBefore = 0;
                var sameValueTotal = 0;
                if (activeExperimentId == "exp-08-beer-lambert")
                {
                    for (var sampleIndex = 0; sampleIndex < graphX.Count; sampleIndex++)
                    {
                        if (Mathf.Abs(graphX[sampleIndex] - graphX[i]) < .0001f)
                        {
                            if (sampleIndex < i) sameValueBefore++;
                            sameValueTotal++;
                        }
                    }
                }
                var replicateOffset = sameValueTotal > 1
                    ? (sameValueBefore - (sameValueTotal - 1) * .5f) * .002f
                    : 0f;
                var point = new Vector3(left + graphX[i] * (right - left) + replicateOffset,
                    bottom + graphY[i] * (top - bottom), .006f);
                var markerSize = .009f + Mathf.Max(0, Mathf.Min(sameValueTotal - 1, 4)) * .0015f;
                GraphBlock("Absorbance Point", point, new Vector3(markerSize, .012f, .014f), pointMaterial);
                if (i > 0)
                {
                    var previousOffset = 0f;
                    if (activeExperimentId == "exp-08-beer-lambert")
                    {
                        var samePreviousBefore = 0;
                        var samePreviousTotal = 0;
                        for (var sampleIndex = 0; sampleIndex < graphX.Count; sampleIndex++)
                        {
                            if (Mathf.Abs(graphX[sampleIndex] - graphX[i - 1]) < .0001f)
                            {
                                if (sampleIndex < i - 1) samePreviousBefore++;
                                samePreviousTotal++;
                            }
                        }
                        previousOffset = samePreviousTotal > 1
                            ? (samePreviousBefore - (samePreviousTotal - 1) * .5f) * .002f
                            : 0f;
                    }
                    var previous = new Vector3(left + graphX[i - 1] * (right - left) + previousOffset,
                        bottom + graphY[i - 1] * (top - bottom), .004f);
                    GraphSegment(previous, point, plotMaterial);
                }
            }

            if (showFit && standardCount >= 2)
            {
                var y0 = Mathf.Clamp(bottom + (float)(intercept / 1.3d) * (top - bottom), bottom, top);
                var y1 = Mathf.Clamp(bottom + (float)((slope * .0005d + intercept) / 1.3d) * (top - bottom), bottom, top);
                GraphSegment(new Vector3(left, y0, .003f), new Vector3(right, y1, .003f), fitMaterial);
            }
        }

        private void GraphBlock(string name, Vector3 position, Vector3 scale, Material material)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(graphRoot, false);
            block.transform.localPosition = position;
            block.transform.localScale = scale;
            block.GetComponent<Renderer>().sharedMaterial = material;
            var collider = block.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }

        private void GraphSegment(Vector3 start, Vector3 end, Material material)
        {
            var segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
            segment.name = "Graph Trace";
            segment.transform.SetParent(graphRoot, false);
            segment.transform.localPosition = (start + end) * .5f;
            var delta = end - start;
            segment.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            segment.transform.localScale = new Vector3(delta.magnitude, .004f, .008f);
            segment.GetComponent<Renderer>().sharedMaterial = material;
            var collider = segment.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }
    }

    public sealed class ElementTileInteractable : LabInteractable
    {
        public int AtomicNumber { get; set; }

        public override string Prompt
        {
            get
            {
                var element = HighSchoolPeriodicTable.Get(AtomicNumber);
                return element == null
                    ? LabLocalization.Text(
                        "E · Inspect element tile",
                        "E · Inspect element tile")
                    : LabLocalization.Text("E · Analyse ", "E · Analyse ")
                      + element.Symbol + " — " + element.Name;
            }
        }

        public override void Interact()
        {
            if (Game != null)
            {
                Game.InspectElement(AtomicNumber);
            }
        }
    }

    public sealed class RespiratorStationInteractable : LabInteractable
    {
        public override string Prompt
        {
            get
            {
                if (DesktopLabGame.StudentMode) return string.Empty;
                var safety = Game == null ? null : Game.SafetySystem;
                if (safety == null)
                {
                    return LabLocalization.Text(
                        "E · Inspect PPE cabinet",
                        "E · Inspect PPE cabinet");
                }

                if (!safety.RespiratorOwned)
                {
                    return LabLocalization.Text(
                        "E · Buy and wear respirator · ",
                        "E · Buy and wear respirator · ")
                        + LabSafetySystem.RespiratorPrice
                        + LabLocalization.Text(" credits", " credits");
                }

                return safety.RespiratorEquipped
                    ? LabLocalization.Text(
                        "E · Tháo mặt nạ lọc độc",
                        "E · Remove respirator")
                    : LabLocalization.Text(
                        "E · Wear respirator",
                        "E · Wear respirator");
            }
        }

        public override void Interact()
        {
            if (Game != null)
            {
                Game.ToggleRespirator();
            }
        }
    }

    public sealed class GasTrapInteractable : LabInteractable
    {
        public override string Prompt
        {
            get
            {
                if (DesktopLabGame.StudentMode) return string.Empty;
                var safety = Game == null ? null : Game.SafetySystem;
                return safety != null && safety.GasTrapConnected
                    ? LabLocalization.Text(
                        "F / E · Disconnect isolation trap",
                        "F / E · Disconnect isolation trap")
                    : LabLocalization.Text(
                        "F / E · Connect isolation trap",
                        "F / E · Connect isolation trap");
            }
        }

        public override void Interact()
        {
            if (Game != null)
            {
                Game.ToggleGasTrap();
            }
        }
    }

    public sealed class HoodVentilationInteractable : LabInteractable
    {
        public override string Prompt
        {
            get
            {
                if (DesktopLabGame.StudentMode) return string.Empty;
                var safety = Game == null ? null : Game.SafetySystem;
                return safety != null && safety.FumeHoodFanOn
                    ? LabLocalization.Text("F / E · Turn off extraction fan", "F / E · Turn off extraction fan")
                    : LabLocalization.Text("F / E · Turn on extraction fan", "F / E · Turn on extraction fan");
            }
        }

        public override void Interact()
        {
            if (Game != null) Game.ToggleFumeHoodFan();
        }
    }

    public sealed class TestTubeRackInteractable : LabInteractable
    {
        public override string Prompt
        {
            get { return LabLocalization.Text("E · Inspect test tube rack", "E · Inspect test tube rack"); }
        }

        public override void Interact()
        {
            if (Game != null && Game.Hud != null)
                Game.Hud.ShowTransient(LabLocalization.Text(
                    "Test tubes are for observation. Stage samples on the tray before loading a vessel.",
                    "Test tubes are for observation. Stage samples on the tray before loading a vessel."));
        }
    }

    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonChemistController : MonoBehaviour
    {
        private const float WalkSpeed = 3.6f;
        private const float RunSpeed = 6.2f;
        private const float Gravity = -22f;
        private const float LookSensitivity = 2.1f;
        private const float InteractionDistance = 3.4f;
        private const float NormalFieldOfView = 66f;
        private const float MinimumFieldOfView = 34f;

        private CharacterController controller;
        private Camera viewCamera;
        private DesktopLabGame game;
        private Transform handsRoot;
        private Vector3 handsBasePosition;
        private Vector3 cameraBasePosition;
        private LabInteractable focusedInteractable;
        private LabTouchZone moveTouchZone;
        private LabTouchZone lookTouchZone;
        private float verticalVelocity;
        private float pitch;
        private float bobPhase;
        private float stepTimer;
        private bool paused;
        private bool cinematic;
        private bool moving;
        private bool running;
        private bool sprintRequested;
        private float titrantKeyHeldSeconds;
        private bool titrantHoldDispensing;
        private float zoomFieldOfView = NormalFieldOfView;

        public bool IsPaused
        {
            get { return paused; }
        }

        public Camera ViewCamera
        {
            get { return viewCamera; }
        }

        public string FocusedPrompt
        {
            get { return focusedInteractable == null ? "—" : focusedInteractable.Prompt; }
        }

        public bool IsMoving
        {
            get { return moving; }
        }

        public bool IsRunning
        {
            get { return running; }
        }

        public void SetTouchZones(LabTouchZone moveZone, LabTouchZone lookZone)
        {
            moveTouchZone = moveZone;
            lookTouchZone = lookZone;
        }

        public void SetSprintRequested(bool requested)
        {
            sprintRequested = requested;
        }

        public bool CanUseGameplayActions
        {
            get { return game != null && !paused && !cinematic && !game.ReactionCameraActive
                && (game.Hud == null || (!game.Hud.MainMenuVisible && !game.Hud.PauseMenuVisible
                    && !game.Hud.SettingsVisible && !game.Hud.ExperimentsVisible)); }
        }

        public void DispatchInteract()
        {
            if (!CanUseGameplayActions) return;
            RaycastHit hit;
            if (viewCamera != null && Physics.Raycast(viewCamera.transform.position,
                viewCamera.transform.forward, out hit, InteractionDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var target = hit.collider.GetComponentInParent<LabInteractable>();
                if (target != null) target.Interact();
            }
        }

        public void DispatchInspect()
        {
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.ToggleInspector();
            }
        }

        public void DispatchPutAway()
        {
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.ClearSelectedChemical();
            }
        }

        public void DispatchAmount(float delta)
        {
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.AdjustSelectedAmount(delta);
            }
        }

        public void DispatchTemperature(float deltaC)
        {
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.AdjustVesselTemperature(deltaC);
            }
        }

        public void DispatchTemperatureStep(float direction)
        {
            DispatchTemperature(TemperatureStep(direction));
        }

        private static float TemperatureStep(float direction)
        {
            var shiftHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            return direction * (DesktopLabGame.StudentMode && !shiftHeld ? 5f : 25f);
        }

        public void DispatchDilute()
        {
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.DiluteCurrentVessel();
            }
        }

        public void DispatchCollect()
        {
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.CollectProduct(game.CurrentVesselStation);
            }
        }

        private VesselInteractable GetAimedVessel()
        {
            if (viewCamera == null)
            {
                return null;
            }

            RaycastHit hit;
            if (!Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward,
                out hit, InteractionDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return null;
            }

            return hit.collider.GetComponentInParent<VesselInteractable>();
        }

        public void DispatchInventory()
        {
            if (DesktopLabGame.StudentMode) return;
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.CycleSynthesizedBatch();
            }
        }

        public void DispatchRespirator()
        {
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.ToggleRespirator();
            }
        }

        public void DispatchGasTrap()
        {
            if (!CanUseGameplayActions) return;
            if (game != null)
            {
                game.ToggleGasTrap();
            }
        }

        private void DispatchContextAction()
        {
            if (!CanUseGameplayActions || viewCamera == null) return;
            RaycastHit hit;
            if (!Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward,
                out hit, InteractionDistance, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)) return;
            var target = hit.collider.GetComponentInParent<LabInteractable>();
            if (target is VesselInteractable || target is GasTrapInteractable
                || target is HoodVentilationInteractable) target.Interact();
        }

        private void DispatchHeatAction()
        {
            if (!CanUseGameplayActions || viewCamera == null) return;
            RaycastHit hit;
            if (!Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward,
                out hit, InteractionDistance, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)) return;
            var target = hit.collider.GetComponentInParent<LabInteractable>();
            var vessel = target as VesselInteractable;
            if (vessel != null)
            {
                game.AdjustVesselTemperature(vessel.Station, TemperatureStep(1f));
                if (game != null && game.AudioSystem != null)
                {
                    game.AudioSystem.PlayUiClick();
                }
            }
            var heater = target as ThermalControlInteractable;
            if (heater != null) heater.Interact();
        }

        public void DispatchPause()
        {
            if (game != null)
            {
                game.HandleEscape();
            }
        }

        public void SetCursorLocked(bool locked)
        {
            if (paused)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void ToggleCursorLock()
        {
            if (paused)
            {
                return;
            }

            SetCursorLocked(Cursor.lockState != CursorLockMode.Locked);
        }

        public void SetCinematicMode(bool value)
        {
            cinematic = value;
            moving = false;
            running = false;
            if (moveTouchZone != null) moveTouchZone.ResetPointer();
            if (lookTouchZone != null) lookTouchZone.ResetPointer();

            if (handsRoot != null)
            {
                handsRoot.gameObject.SetActive(!value);
            }

            if (value)
            {
                if (focusedInteractable != null)
                {
                    focusedInteractable.SetFocused(false);
                    focusedInteractable = null;
                }

                if (game != null && game.Hud != null)
                {
                    game.Hud.SetInteractionPrompt(string.Empty);
                }
            }
        }

        public void Initialise(DesktopLabGame owner, Camera camera, Transform handRig)
        {
            game = owner;
            viewCamera = camera;
            handsRoot = handRig;
            handsBasePosition = handRig == null ? Vector3.zero : handRig.localPosition;
            cameraBasePosition = camera.transform.localPosition;
            controller = GetComponent<CharacterController>();
            SetPaused(false);
        }

        private void Update()
        {
            if (game == null || viewCamera == null)
            {
                return;
            }

            if (moveTouchZone == null && game.Hud != null)
            {
                moveTouchZone = game.Hud.MoveTouchZone;
                lookTouchZone = game.Hud.LookTouchZone;
            }

            if (cinematic || game.ReactionCameraActive)
            {
                if (moveTouchZone != null) moveTouchZone.ResetPointer();
                if (lookTouchZone != null) lookTouchZone.ResetPointer();

                if (Input.GetKeyDown(KeyCode.Space)
                    || Input.GetKeyDown(KeyCode.E)
                    || Input.GetKeyDown(KeyCode.Escape))
                {
                    game.SkipReactionCamera();
                }

                AnimateHands(0f, 0f);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (moveTouchZone != null) moveTouchZone.ResetPointer();
                if (lookTouchZone != null) lookTouchZone.ResetPointer();
                if (game.Hud != null && game.Hud.ConductometricGraphVisible)
                    game.Hud.ToggleConductometricGraph();
                else if (game.Hud != null && game.Hud.InspectorVisible) game.ToggleInspector(false);
                else game.HandleEscape();
                return;
            }

            // Gated strictly when paused or when menus are active!
            if (paused || (game.Hud != null && (game.Hud.MainMenuVisible || game.Hud.SettingsVisible
                || game.Hud.PauseMenuVisible || game.Hud.ExperimentsVisible)))
            {
                if (moveTouchZone != null) moveTouchZone.ResetPointer();
                if (lookTouchZone != null) lookTouchZone.ResetPointer();
                AnimateHands(0f, 0f);
                UpdateCameraMotion();
                return;
            }

            var inspectorFocused = game.Hud != null && game.Hud.InspectorVisible;
            var graphFocused = game.Hud != null && game.Hud.ConductometricGraphVisible;
            if (inspectorFocused)
            {
                if (Input.GetKeyDown(KeyCode.UpArrow)) game.Hud.ScrollInspector(1f);
                if (Input.GetKeyDown(KeyCode.DownArrow)) game.Hud.ScrollInspector(-1f);
                var inspectorWheel = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(inspectorWheel) > 0.001f)
                    game.Hud.ScrollInspector(Mathf.Sign(inspectorWheel));
            }

            // Contextual desktop mouse cursor release without stranding pointer lock
            if (!inspectorFocused
                && (Input.GetKeyDown(KeyCode.LeftAlt) || Input.GetKeyDown(KeyCode.RightAlt)))
            {
                ToggleCursorLock();
            }

            if (Cursor.lockState != CursorLockMode.Locked && !paused && !inspectorFocused
                && !game.Hud.TouchControlsEnabled)
            {
                if (Input.GetMouseButtonDown(0))
                {
                    var eventSystem = UnityEngine.EventSystems.EventSystem.current;
                    var isPointerOverUi = eventSystem != null && eventSystem.IsPointerOverGameObject();
                    if (!isPointerOverUi)
                    {
                        SetCursorLocked(true);
                    }
                }
            }

            // Active gameplay hotkeys - using shared dispatch
            if (Input.GetKeyDown(KeyCode.F))
            {
                DispatchContextAction();
            }

            if (Input.GetKeyDown(KeyCode.V)) DispatchInspect();
            if (Input.GetKeyDown(KeyCode.R)) DispatchHeatAction();
            if (Input.GetKeyDown(KeyCode.N))
            {
                var vessel = GetAimedVessel();
                if (vessel != null) game.StartTitration(vessel.Station);
            }
            var aimedVessel = GetAimedVessel();
            if (Input.GetKeyDown(KeyCode.T))
            {
                titrantKeyHeldSeconds = 0f;
                titrantHoldDispensing = false;
            }
            if (Input.GetKey(KeyCode.T) && aimedVessel != null
                && game.IsTitrationActive(aimedVessel.Station))
            {
                titrantKeyHeldSeconds += Time.deltaTime;
                var titrantMultiplier = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 5d : 1d;
                if (!titrantHoldDispensing && titrantKeyHeldSeconds >= .2f)
                {
                    game.DispenseTitrant(.5d * titrantKeyHeldSeconds * titrantMultiplier);
                    titrantHoldDispensing = true;
                }
                else if (titrantHoldDispensing)
                {
                    game.DispenseTitrant(.5d * Time.deltaTime * titrantMultiplier);
                }
            }
            if (Input.GetKeyUp(KeyCode.T) && !titrantHoldDispensing
                && aimedVessel != null && game.IsTitrationActive(aimedVessel.Station))
            {
                var tapMultiplier = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 5d : 1d;
                game.DispenseTitrant(.1d * tapMultiplier);
            }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                game.RecordConductometricReading();
            if (Input.GetKeyDown(KeyCode.G)) game.ToggleConductometricGraph();
            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Q))
                game.Hud.ToggleMissionBoard();
            if (Input.GetKeyDown(KeyCode.Backspace)) DispatchPutAway();
            for (var slot = 0; slot < 9; slot++)
            {
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + slot)))
                {
                    game.SelectQuickChemical(slot);
                    break;
                }
            }

            if (Input.GetKeyDown(KeyCode.F10))
            {
                game.ToggleReducedMotion();
                game.AudioSystem.PlayUiClick();
            }

            if (Input.GetKeyDown(KeyCode.F9))
            {
                game.ToggleAudio();
            }

            if (Input.GetKeyDown(KeyCode.F3))
            {
                game.ToggleDiagnostics();
            }

            if (Input.GetKeyDown(KeyCode.F6))
            {
                DispatchRespirator();
            }

            if (Input.GetKeyDown(KeyCode.F7))
            {
                DispatchGasTrap();
            }

            if (Input.GetKeyDown(KeyCode.LeftBracket))
            {
                if (DesktopLabGame.StudentMode && game != null)
                    game.SetDilutionVolumeStep(-1);
                else DispatchAmount(-1f);
            }

            if (Input.GetKeyDown(KeyCode.RightBracket))
            {
                if (DesktopLabGame.StudentMode && game != null)
                    game.SetDilutionVolumeStep(1);
                else DispatchAmount(1f);
            }

            if (Input.GetKeyDown(KeyCode.PageUp))
            {
                DispatchTemperatureStep(1f);
            }

            if (Input.GetKeyDown(KeyCode.PageDown))
            {
                DispatchTemperatureStep(-1f);
            }

            if (Input.GetKeyDown(KeyCode.F8))
            {
                DispatchDilute();
            }

            if (Input.GetKeyDown(KeyCode.C))
            {
                DispatchCollect();
            }

            if (Input.GetKeyDown(KeyCode.I))
            {
                DispatchInventory();
            }

            if (!inspectorFocused && !graphFocused)
            {
                UpdateLook();
                UpdateMovement();
            }
            UpdateInteraction();
            if (!inspectorFocused && !graphFocused)
            {
                UpdateZoom();
                UpdateCameraMotion();
            }
            game.UpdatePlayerZone(transform.position);
        }

        private void UpdateLook()
        {
            var mouseX = 0f;
            var mouseY = 0f;
            if (Cursor.lockState == CursorLockMode.Locked && !game.Hud.TouchControlsEnabled)
            {
                mouseX = Input.GetAxisRaw("Mouse X") * LookSensitivity;
                mouseY = Input.GetAxisRaw("Mouse Y") * LookSensitivity;
            }

            var touchLook = lookTouchZone != null ? lookTouchZone.ConsumeLookDelta() : Vector2.zero;
            var totalLookX = mouseX + touchLook.x;
            var totalLookY = mouseY + touchLook.y;

            transform.Rotate(Vector3.up, totalLookX, Space.Self);
            pitch = Mathf.Clamp(pitch - totalLookY, -78f, 78f);
            viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            AnimateHands(totalLookX, totalLookY);
        }

        private void UpdateMovement()
        {
            var horizontal = Input.GetAxisRaw("Horizontal");
            var vertical = Input.GetAxisRaw("Vertical");
            var touchMove = moveTouchZone != null ? moveTouchZone.InputVector : Vector2.zero;
            var combined = new Vector2(horizontal + touchMove.x, vertical + touchMove.y);
            var input = Vector2.ClampMagnitude(combined, 1f);
            running = (Input.GetKey(KeyCode.LeftShift) || sprintRequested) && input.sqrMagnitude > 0.01f;
            var speed = running ? RunSpeed : WalkSpeed;
            var planar = (transform.right * input.x + transform.forward * input.y) * speed;

            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            verticalVelocity += Gravity * Time.deltaTime;
            controller.Move((planar + Vector3.up * verticalVelocity) * Time.deltaTime);
            moving = input.sqrMagnitude > 0.01f;

            if (moving && controller.isGrounded)
            {
                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    game.AudioSystem.PlayFootstep(running);
                    stepTimer = running ? 0.31f : 0.48f;
                }
            }
            else
            {
                stepTimer = Mathf.Min(stepTimer, 0.08f);
            }
        }

        private void UpdateInteraction()
        {
            RaycastHit hit;
            LabInteractable next = null;
            if (Physics.Raycast(
                viewCamera.transform.position,
                viewCamera.transform.forward,
                out hit,
                InteractionDistance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
            {
                next = hit.collider.GetComponentInParent<LabInteractable>();
            }

            if (next != focusedInteractable)
            {
                if (focusedInteractable != null)
                {
                    focusedInteractable.SetFocused(false);
                }

                focusedInteractable = next;
                if (focusedInteractable != null)
                {
                    focusedInteractable.SetFocused(true);
                }
            }

            game.Hud.SetInteractionPrompt(
                focusedInteractable == null ? string.Empty : focusedInteractable.Prompt,
                focusedInteractable is VesselInteractable);

            if (focusedInteractable != null && Input.GetKeyDown(KeyCode.E))
            {
                DispatchInteract();
            }
        }

        private void UpdateZoom()
        {
            if (!game.Hud.TouchControlsEnabled && Cursor.lockState == CursorLockMode.Locked)
            {
                var scroll = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(scroll) > 0.001f)
                    zoomFieldOfView = Mathf.Clamp(zoomFieldOfView - Mathf.Sign(scroll) * 4f,
                        MinimumFieldOfView, NormalFieldOfView);
            }
        }

        private void AnimateHands(float mouseX, float mouseY)
        {
            if (handsRoot == null)
            {
                return;
            }

            if (LabAccessibility.ReducedMotion)
            {
                handsRoot.localPosition = handsBasePosition;
                handsRoot.localRotation = Quaternion.identity;
                return;
            }

            var walkBob = moving ? Mathf.Sin(Time.time * 9f) * 0.012f : Mathf.Sin(Time.time * 1.4f) * 0.002f;
            var targetPosition = handsBasePosition
                + Vector3.up * walkBob
                + Vector3.right * Mathf.Clamp(-mouseX * 0.0015f, -0.012f, 0.012f);
            var targetRotation = Quaternion.Euler(
                Mathf.Clamp(mouseY * 0.18f, -2f, 2f),
                Mathf.Clamp(-mouseX * 0.22f, -3f, 3f),
                0f);
            handsRoot.localPosition = Vector3.Lerp(handsRoot.localPosition, targetPosition, 12f * Time.deltaTime);
            handsRoot.localRotation = Quaternion.Slerp(handsRoot.localRotation, targetRotation, 10f * Time.deltaTime);
        }

        private void UpdateCameraMotion()
        {
            if (viewCamera == null)
            {
                return;
            }

            if (cinematic)
            {
                return;
            }

            var holdingZoom = !paused && !game.Hud.TouchControlsEnabled
                && ((Cursor.lockState == CursorLockMode.Locked && Input.GetMouseButton(1))
                    || Input.GetKey(KeyCode.Z));
            var targetFov = holdingZoom ? Mathf.Min(zoomFieldOfView, 40f) : zoomFieldOfView;
            if (paused || LabAccessibility.ReducedMotion)
            {
                viewCamera.transform.localPosition = cameraBasePosition;
                viewCamera.fieldOfView = paused ? NormalFieldOfView : targetFov;
                return;
            }

            if (moving && controller.isGrounded)
            {
                bobPhase += Time.deltaTime * (running ? 12.2f : 8.8f);
            }
            else
            {
                bobPhase = Mathf.Lerp(bobPhase, 0f, 5f * Time.deltaTime);
            }

            var bobStrength = moving ? (running ? 1.25f : 1f) : 0f;
            var bob = new Vector3(
                Mathf.Cos(bobPhase * 0.5f) * 0.008f,
                Mathf.Sin(bobPhase) * 0.017f,
                0f) * bobStrength;
            viewCamera.transform.localPosition = Vector3.Lerp(
                viewCamera.transform.localPosition,
                cameraBasePosition + bob,
                14f * Time.deltaTime);
            viewCamera.fieldOfView = Mathf.Lerp(
                viewCamera.fieldOfView,
                holdingZoom || zoomFieldOfView < NormalFieldOfView ? targetFov : running ? 70f : NormalFieldOfView,
                1f - Mathf.Exp(-10f * Time.deltaTime));
        }

        public void SetPausedFromUi(bool value)
        {
            SetPaused(value);
        }

        private void SetPaused(bool value)
        {
            paused = value;
            if (value && focusedInteractable != null)
            {
                focusedInteractable.SetFocused(false);
                focusedInteractable = null;
                if (game != null && game.Hud != null)
                    game.Hud.SetInteractionPrompt(string.Empty);
            }
            if (moveTouchZone != null) moveTouchZone.ResetPointer();
            if (lookTouchZone != null) lookTouchZone.ResetPointer();
            var touch = game != null && game.Hud != null && game.Hud.TouchControlsEnabled;
            Cursor.lockState = value || touch ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = value || touch;
            if (game != null)
            {
                game.SetPaused(value);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && !paused)
            {
                SetPaused(true);
            }
        }
    }
}
