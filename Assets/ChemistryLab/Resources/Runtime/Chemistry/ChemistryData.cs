using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChemistryLab.Desktop
{
    public enum ChemicalPhase
    {
        Solid,
        Liquid,
        Aqueous,
        Gas
    }

    public enum ChemicalModelKind
    {
        Liquid,
        Crystals,
        Powder,
        Metal
    }

    public enum LabStation
    {
        Workbench,
        FumeHood,
        Sink,
        Storage,
        Analysis
    }

    public enum ReactionEffect
    {
        None,
        Heat,
        Precipitate,
        Gas,
        Colour
    }

    public enum ReactionStatus
    {
        Idle,
        Waiting,
        Reaction,
        Blocked,
        NoMatch
    }

    [Serializable]
    public sealed class ChemicalDefinition
    {
        public ChemicalDefinition(
            string id,
            string name,
            string formula,
            ChemicalPhase phase,
            ChemicalModelKind modelKind,
            double molarMass,
            string density,
            string meltingPoint,
            string boilingPoint,
            string appearance,
            string solubility,
            string hazards,
            string handling,
            string use,
            string modelColour,
            float metallic,
            float smoothness,
            bool transparent)
        {
            Id = id;
            Name = name;
            Formula = formula;
            Phase = phase;
            ModelKind = modelKind;
            MolarMass = molarMass;
            Density = density;
            MeltingPoint = meltingPoint;
            BoilingPoint = boilingPoint;
            Appearance = appearance;
            Solubility = solubility;
            Hazards = hazards;
            Handling = handling;
            Use = use;
            ModelColour = ParseColour(modelColour);
            Metallic = metallic;
            Smoothness = smoothness;
            Transparent = transparent;
        }

        public string Id { get; private set; }
        public string Name { get; private set; }
        public string Formula { get; private set; }
        public ChemicalPhase Phase { get; private set; }
        public ChemicalModelKind ModelKind { get; private set; }
        public double MolarMass { get; private set; }
        public string Density { get; private set; }
        public string MeltingPoint { get; private set; }
        public string BoilingPoint { get; private set; }
        public string Appearance { get; private set; }
        public string Solubility { get; private set; }
        public string Hazards { get; private set; }
        public string Handling { get; private set; }
        public string Use { get; private set; }
        public Color ModelColour { get; private set; }
        public float Metallic { get; private set; }
        public float Smoothness { get; private set; }
        public bool Transparent { get; private set; }

        public string FamilyLabel
        {
            get
            {
                if (string.Equals(Id, "water", StringComparison.Ordinal))
                {
                    return "Solvent";
                }

                if (Id.EndsWith("-acid", StringComparison.Ordinal))
                {
                    return "Axit";
                }

                if (Id.EndsWith("-hydroxide", StringComparison.Ordinal)
                    || string.Equals(Id, "ammonia", StringComparison.Ordinal))
                {
                    return "Bazơ";
                }

                if (ModelKind == ChemicalModelKind.Metal)
                {
                    return "Kim loại";
                }

                if (Id.EndsWith("-oxide", StringComparison.Ordinal)
                    || string.Equals(Id, "hydrogen-peroxide", StringComparison.Ordinal))
                {
                    return "Oxit / peoxit";
                }

                return "Muối";
            }
        }

        public string ReactivitySummary
        {
            get
            {
                switch (FamilyLabel)
                {
                    case "Axit":
                        return "Neutralizes bases; reacts with carbonates/bicarbonates to form CO₂; "
                            + "non-oxidizing acids react with metals above H to form H₂.";
                    case "Bazơ":
                        return "Neutralizes acids; soluble bases may exchange ions with salts to form "
                            + "slightly soluble hydroxides. Strong bases react with ammonium salts to release NH₃.";
                    case "Muối":
                        return "Exchange reactions occur when a precipitate, gas or weak electrolyte forms; "
                            + "a more reactive metal can displace a less reactive metal from a salt solution.";
                    case "Kim loại":
                        return "Reactivity follows the activity series; metals above H react "
                            + "with dilute acids, and more reactive metals displace less reactive metals from salts.";
                    case "Oxit / peoxit":
                        return "Basic oxides react with acids; some oxides react with water. "
                            + "Peroxides may decompose and release O₂ in the presence of a catalyst.";
                    default:
                        return "Reaction environment and polar solvents.";
                }
            }
        }

        public string PhaseLabel
        {
            get
            {
                switch (Phase)
                {
                    case ChemicalPhase.Liquid: return "Liquid";
                    case ChemicalPhase.Aqueous: return "Aqueous";
                    case ChemicalPhase.Gas: return "Gas";
                    default: return "Solid";
                }
            }
        }

        private static Color ParseColour(string value)
        {
            Color colour;
            return ColorUtility.TryParseHtmlString(value, out colour) ? colour : Color.magenta;
        }
    }

    [Serializable]
    public sealed class ReactionDefinition
    {
        public ReactionDefinition(
            string id,
            string name,
            string reactantA,
            double coefficientA,
            string reactantB,
            double coefficientB,
            string equation,
            string productFormula,
            double productMolarMass,
            float yieldFraction,
            ReactionEffect effect,
            string productColour,
            float temperatureDelta,
            bool requiresFumeHood,
            string observation,
            string disposal)
        {
            Id = id;
            Name = name;
            ReactantA = reactantA;
            CoefficientA = coefficientA;
            ReactantB = reactantB;
            CoefficientB = coefficientB;
            Equation = equation;
            ProductFormula = productFormula;
            ProductMolarMass = productMolarMass;
            YieldFraction = yieldFraction;
            Effect = effect;
            ProductColour = ParseColour(productColour);
            TemperatureDelta = temperatureDelta;
            RequiresFumeHood = requiresFumeHood;
            Observation = observation;
            Disposal = disposal;
        }

        public string Id { get; private set; }
        public string Name { get; private set; }
        public string ReactantA { get; private set; }
        public double CoefficientA { get; private set; }
        public string ReactantB { get; private set; }
        public double CoefficientB { get; private set; }
        public string Equation { get; private set; }
        public string ProductFormula { get; private set; }
        public double ProductMolarMass { get; private set; }
        public float YieldFraction { get; private set; }
        public ReactionEffect Effect { get; private set; }
        public Color ProductColour { get; private set; }
        public float TemperatureDelta { get; private set; }
        public bool RequiresFumeHood { get; private set; }
        public string Observation { get; private set; }
        public string Disposal { get; private set; }

        private static Color ParseColour(string value)
        {
            Color colour;
            return ColorUtility.TryParseHtmlString(value, out colour) ? colour : Color.magenta;
        }
    }

    public sealed class VesselAddition
    {
        public VesselAddition(string chemicalId, double grams)
        {
            ChemicalId = chemicalId;
            Grams = grams;
        }

        public string ChemicalId { get; private set; }
        public double Grams { get; private set; }
    }

    public sealed class ReactionOutcome
    {
        public ReactionStatus Status;
        public ReactionDefinition Reaction;
        public bool GeneratedByRule;
        public string RuleFamily;
        public bool IsRedox;
        public int ElectronTransferCount;
        public CompoundConfidence ProductConfidence;
        public ChemicalHazardFlags ProductHazards;
        public string GeneratedPropertyBasis;
        public string Title;
        public string Equation;
        public string Message;
        public string Safety;
        public bool SafetyViolation;
        public AirborneHazard Hazard;
        public double ReleasedGasGrams;
        public string LimitingChemicalId;
        public double TheoreticalProductGrams;
        public double EstimatedProductGrams;
        public double EstimatedPH;
        public double TotalConcentrationMolar;
        public double VolumeLitres;
        public ReactionRateClass RateClass;
        public float RateMultiplier;
        public float EstimatedCompletionSeconds;
        public float ProductPurity;
        public bool CanCollectProduct;
        public bool ReactionCommitted;
        public bool ProductCollected;
        public double RecordedInputGrams;
        public double CollectedProductGrams;
        public double UnallocatedInputGrams;
        public string CatalystSummary;
        public string ConditionSummary;
        public float TemperatureC;
        public Color DisplayColour;
        public ReactionEffect Effect;
    }

    public static class DesktopChemistryDatabase
    {
        private static readonly List<ChemicalDefinition> Chemicals = BuildChemicals();
        private static readonly List<ReactionDefinition> Reactions = BuildReactions();
        private static readonly Dictionary<string, ChemicalDefinition> ChemicalById = BuildIndex(Chemicals);

        public static IReadOnlyList<ChemicalDefinition> AllChemicals
        {
            get { return Chemicals; }
        }

        public static IReadOnlyList<ReactionDefinition> AllReactions
        {
            get { return Reactions; }
        }

        public static ChemicalDefinition GetChemical(string id)
        {
            ChemicalDefinition definition;
            return id != null && ChemicalById.TryGetValue(id, out definition) ? definition : null;
        }

        public static ReactionDefinition GetReaction(string id)
        {
            for (var index = 0; index < Reactions.Count; index++)
            {
                if (string.Equals(Reactions[index].Id, id, StringComparison.Ordinal))
                {
                    return Reactions[index];
                }
            }

            return null;
        }

        public static void ValidateOrThrow()
        {
            if (Chemicals.Count < 40)
            {
                throw new InvalidOperationException("Desktop chemistry catalogue must contain at least 40 chemicals.");
            }

            if (Reactions.Count < 35)
            {
                throw new InvalidOperationException("Desktop reaction catalogue must contain at least 35 reactions.");
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < Chemicals.Count; index++)
            {
                var chemical = Chemicals[index];
                if (chemical == null
                    || string.IsNullOrWhiteSpace(chemical.Id)
                    || string.IsNullOrWhiteSpace(chemical.Formula)
                    || chemical.MolarMass <= 0d
                    || !ids.Add(chemical.Id))
                {
                    throw new InvalidOperationException("Invalid or duplicate chemical entry at index " + index + ".");
                }
            }

            var reactionIds = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < Reactions.Count; index++)
            {
                var reaction = Reactions[index];
                if (reaction == null
                    || !reactionIds.Add(reaction.Id)
                    || GetChemical(reaction.ReactantA) == null
                    || GetChemical(reaction.ReactantB) == null
                    || reaction.CoefficientA <= 0d
                    || reaction.CoefficientB <= 0d
                    || reaction.ProductMolarMass <= 0d
                    || reaction.YieldFraction <= 0f
                    || reaction.YieldFraction > 1f)
                {
                    throw new InvalidOperationException("Invalid reaction entry at index " + index + ".");
                }
            }
        }

        private static Dictionary<string, ChemicalDefinition> BuildIndex(IEnumerable<ChemicalDefinition> chemicals)
        {
            var result = new Dictionary<string, ChemicalDefinition>(StringComparer.Ordinal);
            foreach (var chemical in chemicals)
            {
                result.Add(chemical.Id, chemical);
            }

            return result;
        }

        private static List<ChemicalDefinition> BuildChemicals()
        {
            var chemicals = new List<ChemicalDefinition>
            {
                new ChemicalDefinition(
                    "water", "Distilled water", "H₂O", ChemicalPhase.Liquid, ChemicalModelKind.Liquid,
                    18.015, "0,998 g/mL · 20 °C", "0 °C", "100 °C",
                    "Clear, colourless liquid", "Completely miscible with many polar solvents",
                    "Low risk under ordinary laboratory conditions",
                    "Keep equipment clean to avoid ion contamination", "Solvent and control sample",
                    "#D8F2F4", 0f, 0.82f, true),
                new ChemicalDefinition(
                    "sodium-chloride", "Sodium chloride", "NaCl", ChemicalPhase.Solid, ChemicalModelKind.Crystals,
                    58.443, "2,165 g/cm³", "801 °C", "1.465 °C",
                    "White cubic crystals", "35,9 g/100 mL H₂O · 25 °C",
                    "Low risk; dust may cause mild irritation",
                    "Avoid creating dust; seal after sampling", "Prepare chloride solutions",
                    "#F2F1E9", 0f, 0.35f, false),
                new ChemicalDefinition(
                    "hydrochloric-acid", "Hydrochloric acid", "HCl (aq)", ChemicalPhase.Aqueous, ChemicalModelKind.Liquid,
                    36.461, "About 1,18 g/mL · 37% solution", "About −27 °C", "About 110 °C",
                    "Clear solution; may fume", "Completely miscible with water",
                    "Corrosive; vapour irritates the respiratory tract",
                    "Wear goggles and gloves; handle concentrated solutions in a fume hood", "Acid–base titration",
                    "#F3EAD2", 0f, 0.78f, true),
                new ChemicalDefinition(
                    "sodium-hydroxide", "Sodium hydroxide", "NaOH", ChemicalPhase.Solid, ChemicalModelKind.Crystals,
                    40.000, "2,13 g/cm³", "318 °C", "1.388 °C",
                    "White pellets; strongly hygroscopic", "Dissolves readily in water and releases heat",
                    "Highly corrosive; causes skin and eye burns",
                    "Keep sealed; add slowly to water; never pour water onto the solid", "Base titration and hydroxide precipitation",
                    "#ECEBE4", 0f, 0.38f, false),
                new ChemicalDefinition(
                    "copper-sulfate", "Copper(II) sulfate pentahydrate", "CuSO₄·5H₂O", ChemicalPhase.Solid, ChemicalModelKind.Crystals,
                    249.680, "2,28 g/cm³", "Dehydrates from about 110 °C", "Decomposes before boiling",
                    "Blue crystals", "About 32 g/100 mL H₂O · 20 °C",
                    "Harmful if swallowed; hazardous to aquatic life",
                    "Wear gloves; collect as heavy-metal waste", "Demonstrate Cu(OH)₂ formation",
                    "#187FC4", 0f, 0.42f, false),
                new ChemicalDefinition(
                    "sulfuric-acid", "Sulfuric acid", "H₂SO₄", ChemicalPhase.Liquid, ChemicalModelKind.Liquid,
                    98.079, "1,84 g/mL · concentrated solution", "10,3 °C", "About 337 °C",
                    "Colourless, viscous liquid", "Miscible with water; releases substantial heat",
                    "Highly corrosive; reacts violently with water and organic materials",
                    "Always add acid to water; work behind a shield", "Sulfate precipitation and acid catalysis",
                    "#E7DEBF", 0f, 0.8f, true),
                new ChemicalDefinition(
                    "potassium-permanganate", "Potassium permanganate", "KMnO₄", ChemicalPhase.Solid, ChemicalModelKind.Crystals,
                    158.034, "2,70 g/cm³", "About 240 °C · decomposes", "Decomposes",
                    "Dark purple crystals", "About 6,4 g/100 mL H₂O · 20 °C",
                    "Oxidizer; causes burns; harmful to the environment",
                    "Keep away from organic materials and reducing agents", "Oxidizer in titrations",
                    "#50106F", 0f, 0.34f, false),
                new ChemicalDefinition(
                    "barium-chloride", "Barium chloride dihydrate", "BaCl₂·2H₂O", ChemicalPhase.Solid, ChemicalModelKind.Crystals,
                    244.260, "3,86 g/cm³", "About 113 °C · dehydrates", "Decomposes",
                    "White crystals", "Soluble in water",
                    "Toxic if swallowed; soluble barium salts require strict control",
                    "Avoid bare-skin contact; keep in the toxic-material tray", "Identify sulfate ions",
                    "#EDEDE8", 0f, 0.36f, false),
                new ChemicalDefinition(
                    "silver-nitrate", "Silver nitrate", "AgNO₃", ChemicalPhase.Solid, ChemicalModelKind.Crystals,
                    169.873, "4,35 g/cm³", "212 °C", "About 440 °C · decomposes",
                    "Colourless, light-sensitive crystals", "Highly soluble in water",
                    "Oxidizing and corrosive; causes eye damage and stains skin black",
                    "Store in an amber bottle; collect silver separately", "Identify halides",
                    "#E3E6E0", 0.05f, 0.42f, false),
                new ChemicalDefinition(
                    "potassium-iodide", "Potassium iodide", "KI", ChemicalPhase.Solid, ChemicalModelKind.Crystals,
                    166.003, "3,13 g/cm³", "681 °C", "1.330 °C",
                    "White crystals; may turn yellow", "About 144 g/100 mL H₂O · 25 °C",
                    "Low risk at laboratory quantities; avoid prolonged use",
                    "Keep dry and away from strong oxidizers", "Form PbI₂ precipitate",
                    "#ECE8D4", 0f, 0.38f, false),
                new ChemicalDefinition(
                    "lead-nitrate", "Lead(II) nitrate", "Pb(NO₃)₂", ChemicalPhase.Solid, ChemicalModelKind.Crystals,
                    331.209, "4,53 g/cm³", "About 470 °C · decomposes", "Decomposes",
                    "White crystals", "About 52 g/100 mL H₂O · 20 °C",
                    "Toxic oxidizer; reproductive and environmental hazard",
                    "Use only in the lead tray; avoid dust; collect separately", "Form lead iodide precipitate",
                    "#E6E4D9", 0f, 0.35f, false),
                new ChemicalDefinition(
                    "iron-chloride", "Iron(III) chloride hexahydrate", "FeCl₃·6H₂O", ChemicalPhase.Solid, ChemicalModelKind.Crystals,
                    270.300, "About 1,82 g/cm³", "About 37 °C", "Decomposes",
                    "Hygroscopic yellow-brown crystals", "Highly soluble in water",
                    "Corrosive; causes irritation and stains surfaces",
                    "Wear gloves; close the lid immediately after sampling", "Form Fe(OH)₃ precipitate",
                    "#A45C24", 0f, 0.32f, false),
                new ChemicalDefinition(
                    "ammonia", "Ammonia solution", "NH₃ (aq)", ChemicalPhase.Aqueous, ChemicalModelKind.Liquid,
                    17.031, "About 0,90 g/mL · 25% solution", "Concentration-dependent", "Concentration-dependent",
                    "Colourless solution with a strong pungent odour", "Completely miscible with water",
                    "Corrosive; vapour is toxic and severely irritates the respiratory tract",
                    "Handle only in a fume hood; do not inhale directly", "Complex formation and acid–base reactions",
                    "#DCEAF1", 0f, 0.8f, true),
                new ChemicalDefinition(
                    "hydrogen-peroxide", "Hydrogen peroxide", "H₂O₂", ChemicalPhase.Liquid, ChemicalModelKind.Liquid,
                    34.015, "1,11 g/mL · 30% solution", "−26 °C · 30% solution", "About 108 °C",
                    "Clear liquid", "Completely miscible with water",
                    "Oxidizer; causes burns; decomposes to release O₂",
                    "Avoid light, metals and catalytic impurities", "Controlled oxygen generation",
                    "#D8EDF2", 0f, 0.83f, true),
                new ChemicalDefinition(
                    "acetic-acid", "Acetic acid", "CH₃COOH", ChemicalPhase.Liquid, ChemicalModelKind.Liquid,
                    60.052, "1,049 g/mL", "16,6 °C", "118,1 °C",
                    "Colourless liquid with a vinegar odour", "Completely miscible with water",
                    "Concentrated solution is corrosive and flammable",
                    "Use ventilation; keep away from heat sources", "Weak-acid titration",
                    "#E8E0CF", 0f, 0.78f, true),
                new ChemicalDefinition(
                    "calcium-carbonate", "Calcium carbonate", "CaCO₃", ChemicalPhase.Solid, ChemicalModelKind.Powder,
                    100.087, "2,71 g/cm³", "Decomposes at about 825 °C", "Decomposes",
                    "White powder", "Practically insoluble in water",
                    "Dust may cause mechanical irritation",
                    "Avoid creating dust; keep sealed", "Generate CO₂ with acids",
                    "#E8E6DC", 0f, 0.25f, false),
                new ChemicalDefinition(
                    "zinc", "Zinc", "Zn", ChemicalPhase.Solid, ChemicalModelKind.Metal,
                    65.380, "7,14 g/cm³", "419,5 °C", "907 °C",
                    "Blue-gray metal", "Insoluble in water; soluble in acids",
                    "Zinc dust is flammable; reacts with acids to form H₂",
                    "Use metal pieces; avoid fine powder", "Demonstrate metal–acid reactions",
                    "#A8B2B1", 0.82f, 0.68f, false),
                new ChemicalDefinition(
                    "copper", "Copper", "Cu", ChemicalPhase.Solid, ChemicalModelKind.Metal,
                    63.546, "8,96 g/cm³", "1.084,6 °C", "2.562 °C",
                    "Reddish-orange metal", "Insoluble in water",
                    "Low risk as a solid; collect copper dust and salts separately",
                    "Keep surfaces clean and avoid dispersing dust", "Displacement reaction with AgNO₃",
                    "#B9673D", 0.9f, 0.72f, false),
                new ChemicalDefinition(
                    "magnesium", "Magnesium", "Mg", ChemicalPhase.Solid, ChemicalModelKind.Metal,
                    24.305, "1,738 g/cm³", "650 °C", "1.091 °C",
                    "Shiny silver metal", "Practically insoluble in cold water",
                    "Flammable as strips or powder; reacts with acids to form H₂",
                    "Do not use water or CO₂ on burning magnesium", "Generate H₂ and demonstrate metal reactivity",
                    "#C8CDD0", 0.86f, 0.76f, false),
                new ChemicalDefinition(
                    "manganese-dioxide", "Manganese(IV) oxide", "MnO₂", ChemicalPhase.Solid, ChemicalModelKind.Powder,
                    86.936, "About 5,0 g/cm³", "About 535 °C · decomposes", "Decomposes",
                    "Black-brown powder", "Insoluble in water",
                    "Harmful if dust is inhaled; prolonged exposure affects the nervous system",
                    "Handle small quantities; avoid dust", "Catalyse H₂O₂ decomposition",
                    "#342F2A", 0.05f, 0.22f, false)
            };
            chemicals.AddRange(ExtendedChemistryData.BuildChemicals());
            return chemicals;
        }

        private static List<ReactionDefinition> BuildReactions()
        {
            var reactions = new List<ReactionDefinition>
            {
                new ReactionDefinition(
                    "neutralization", "Acid–base neutralization",
                    "hydrochloric-acid", 1d, "sodium-hydroxide", 1d,
                    "HCl + NaOH → NaCl + H₂O", "H₂O", 18.015, 0.98f,
                    ReactionEffect.Heat, "#E3F0EF", 8f, false,
                    "The solution warms without forming a precipitate.", "Neutralize to a suitable pH before disposal according to procedure."),
                new ReactionDefinition(
                    "copper-hydroxide", "Copper(II) hydroxide",
                    "copper-sulfate", 1d, "sodium-hydroxide", 2d,
                    "CuSO₄ + 2NaOH → Cu(OH)₂↓ + Na₂SO₄", "Cu(OH)₂", 97.561, 0.94f,
                    ReactionEffect.Precipitate, "#48A8D2", 1.2f, false,
                    "A blue precipitate appears.", "Collect the precipitate in the heavy-metal waste container."),
                new ReactionDefinition(
                    "barium-sulfate", "Bari sunfat",
                    "barium-chloride", 1d, "sulfuric-acid", 1d,
                    "BaCl₂ + H₂SO₄ → BaSO₄↓ + 2HCl", "BaSO₄", 233.389, 0.97f,
                    ReactionEffect.Precipitate, "#EEECE5", 0.6f, false,
                    "A fine white precipitate forms quickly.", "Keep all barium waste in the toxic-material container."),
                new ReactionDefinition(
                    "silver-chloride", "Silver chloride",
                    "silver-nitrate", 1d, "sodium-chloride", 1d,
                    "AgNO₃ + NaCl → AgCl↓ + NaNO₃", "AgCl", 143.321, 0.95f,
                    ReactionEffect.Precipitate, "#ECEAE0", 0.4f, false,
                    "A milky-white precipitate that darkens in light.", "Collect in the silver-waste container."),
                new ReactionDefinition(
                    "lead-iodide", "Lead(II) iodide",
                    "lead-nitrate", 1d, "potassium-iodide", 2d,
                    "Pb(NO₃)₂ + 2KI → PbI₂↓ + 2KNO₃", "PbI₂", 461.010, 0.91f,
                    ReactionEffect.Precipitate, "#EACB35", 0.7f, false,
                    "A bright yellow precipitate appears.", "Collect lead waste separately."),
                new ReactionDefinition(
                    "iron-hydroxide", "Iron(III) hydroxide",
                    "iron-chloride", 1d, "sodium-hydroxide", 3d,
                    "FeCl₃ + 3NaOH → Fe(OH)₃↓ + 3NaCl", "Fe(OH)₃", 106.867, 0.92f,
                    ReactionEffect.Precipitate, "#8A4D2C", 1.0f, false,
                    "A reddish-brown gelatinous precipitate forms.", "Collect metal waste in the designated container."),
                new ReactionDefinition(
                    "zinc-hydrogen", "Zinc and hydrochloric acid",
                    "zinc", 1d, "hydrochloric-acid", 2d,
                    "Zn + 2HCl → ZnCl₂ + H₂↑", "H₂", 2.016, 0.90f,
                    ReactionEffect.Gas, "#DDEBEA", 9f, true,
                    "The metal gradually dissolves and H₂ bubbles are released.", "Do not ignite the gas; vent it through the fume hood system."),
                new ReactionDefinition(
                    "magnesium-hydrogen", "Magnesium and hydrochloric acid",
                    "magnesium", 1d, "hydrochloric-acid", 2d,
                    "Mg + 2HCl → MgCl₂ + H₂↑", "H₂", 2.016, 0.93f,
                    ReactionEffect.Gas, "#DDEBEA", 14f, true,
                    "Vigorous bubbling occurs as magnesium dissolves and the solution warms.", "Do not seal the gas-generating vessel; use the fume hood."),
                new ReactionDefinition(
                    "carbonate-acid", "Calcium carbonate and acid",
                    "calcium-carbonate", 1d, "hydrochloric-acid", 2d,
                    "CaCO₃ + 2HCl → CaCl₂ + CO₂↑ + H₂O", "CO₂", 44.009, 0.92f,
                    ReactionEffect.Gas, "#D8E7E7", 2f, true,
                    "CO₂ bubbles form as the solid gradually dissolves.", "Vent gas through the fume hood; neutralize the remaining solution."),
                new ReactionDefinition(
                    "peroxide-decomposition", "Hydrogen peroxide decomposition",
                    "hydrogen-peroxide", 2d, "manganese-dioxide", 0.02d,
                    "2H₂O₂ —MnO₂→ 2H₂O + O₂↑", "O₂", 31.998, 0.88f,
                    ReactionEffect.Gas, "#D8ECEF", 10f, true,
                    "O₂ bubbles form rapidly; MnO₂ acts as a catalyst.", "Do not seal; keep away from flammable materials."),
                new ReactionDefinition(
                    "acetic-neutralization", "Acetic acid neutralization",
                    "acetic-acid", 1d, "sodium-hydroxide", 1d,
                    "CH₃COOH + NaOH → CH₃COONa + H₂O", "CH₃COONa", 82.034, 0.96f,
                    ReactionEffect.Heat, "#E5ECE9", 5f, false,
                    "The solution warms and the acid odour fades.", "Check pH before handling."),
                new ReactionDefinition(
                    "ammonium-chloride", "Amoni clorua",
                    "ammonia", 1d, "hydrochloric-acid", 1d,
                    "NH₃ + HCl → NH₄Cl", "NH₄Cl", 53.491, 0.93f,
                    ReactionEffect.Heat, "#E8ECE6", 6f, true,
                    "White NH₄Cl smoke may form near the vessel opening.", "Perform only in a fume hood."),
                new ReactionDefinition(
                    "copper-silver", "Copper–silver displacement reaction",
                    "copper", 1d, "silver-nitrate", 2d,
                    "Cu + 2AgNO₃ → Cu(NO₃)₂ + 2Ag↓", "Ag", 215.736, 0.89f,
                    ReactionEffect.Colour, "#B9C2C4", 1.5f, false,
                    "Silver crystals deposit on copper; the solution turns blue.", "Recover the silver and collect the copper solution separately.")
            };
            reactions.AddRange(ExtendedChemistryData.BuildReactions());
            return reactions;
        }
    }

    public static class ReactionSimulator
    {
        public static ReactionOutcome Evaluate(
            IReadOnlyList<VesselAddition> additions,
            LabStation station,
            float baselineTemperatureC)
        {
            return Evaluate(
                additions,
                station,
                new ReactionEnvironment(baselineTemperatureC, .100d));
        }

        public static ReactionOutcome Evaluate(
            IReadOnlyList<VesselAddition> additions,
            LabStation station,
            ReactionEnvironment environment)
        {
            environment = environment ?? new ReactionEnvironment(24f, .100d);
            var baselineTemperatureC = environment.TemperatureC;
            var idle = new ReactionOutcome
            {
                Status = additions == null || additions.Count == 0 ? ReactionStatus.Idle : ReactionStatus.Waiting,
                Title = additions == null || additions.Count == 0 ? "Clean reaction vessel" : "Waiting for reactants",
                Equation = "—",
                Message = additions == null || additions.Count == 0
                    ? "Select a bottle in chemical storage and load it into the vessel."
                    : "Load another suitable chemical to simulate a reaction.",
                Safety = "PPE: goggles, lab coat and nitrile gloves.",
                EstimatedPH = 7d,
                VolumeLitres = environment.VolumeLitres,
                CatalystSummary = "Không yêu cầu xúc tác",
                ConditionSummary = environment.TemperatureC.ToString("0.#") + " °C · "
                    + (environment.VolumeLitres * 1000d).ToString("0") + " mL · pH 7.00",
                TemperatureC = baselineTemperatureC,
                DisplayColour = LabTheme.Glass,
                Effect = ReactionEffect.None
            };

            if (additions == null || additions.Count == 0)
            {
                return idle;
            }

            var gramsById = new Dictionary<string, double>(StringComparer.Ordinal);
            for (var index = 0; index < additions.Count; index++)
            {
                var addition = additions[index];
                double current;
                gramsById.TryGetValue(addition.ChemicalId, out current);
                gramsById[addition.ChemicalId] = current + Math.Max(0d, addition.Grams);
            }

            if (additions.Count < 2)
            {
                var singleMixture = ReactionConditionEngine.Assess(null, gramsById, environment);
                ApplyConditionFields(idle, singleMixture, environment);
                return idle;
            }

            ReactionDefinition match = null;
            var generatedByRule = false;
            string ruleFamily = null;
            var isRedox = false;
            var electronTransferCount = 0;
            var rules = DesktopChemistryDatabase.AllReactions;
            for (var index = 0; index < rules.Count; index++)
            {
                var rule = rules[index];
                if (gramsById.ContainsKey(rule.ReactantA) && gramsById.ContainsKey(rule.ReactantB))
                {
                    match = rule;
                    break;
                }
            }

            if (match == null)
            {
                generatedByRule = RedoxReactionEngine.TryResolve(
                    gramsById,
                    environment,
                    out match,
                    out ruleFamily,
                    out electronTransferCount);
                isRedox = generatedByRule;
            }

            if (match == null)
            {
                generatedByRule = DynamicReactionEngine.TryResolve(
                    gramsById,
                    out match,
                    out ruleFamily);
            }

            if (match == null)
            {
                idle.Status = ReactionStatus.NoMatch;
                idle.Title = "No suitable reaction model found";
                idle.Message =
                    "No reference reaction or rule matches this mixture. This does not prove that no real-world reaction exists.";
                idle.Safety = "The mixture remains in the vessel; do not heat without a thermal-decomposition rule.";
                var mixture = ReactionConditionEngine.Assess(null, gramsById, environment);
                ApplyConditionFields(idle, mixture, environment);
                return idle;
            }

            var conditions = ReactionConditionEngine.Assess(match, gramsById, environment);
            if (!conditions.ConditionsMet)
            {
                idle.Status = ReactionStatus.Blocked;
                idle.Reaction = match;
                idle.GeneratedByRule = generatedByRule;
                idle.RuleFamily = ruleFamily;
                idle.IsRedox = isRedox;
                idle.ElectronTransferCount = electronTransferCount;
                idle.Title = match.Name + " · CONDITIONS NOT MET";
                idle.Equation = match.Equation;
                idle.Message = conditions.BlockingReason;
                idle.Safety = "Adjust temperature, concentration, pH or catalyst, then evaluate again.";
                idle.DisplayColour = match.ProductColour;
                ApplyConditionFields(idle, conditions, environment);
                return idle;
            }

            var chemicalA = RuntimeChemicalRegistry.GetChemical(match.ReactantA);
            var chemicalB = RuntimeChemicalRegistry.GetChemical(match.ReactantB);
            if (chemicalA == null || chemicalB == null)
            {
                idle.Status = ReactionStatus.NoMatch;
                idle.Title = "Missing reactant data";
                idle.Message = "Cannot calculate moles because a chemical has no valid molar mass.";
                ApplyConditionFields(idle, conditions, environment);
                return idle;
            }
            var molesA = gramsById[match.ReactantA] / chemicalA.MolarMass;
            var molesB = gramsById[match.ReactantB] / chemicalB.MolarMass;
            var extentA = molesA / match.CoefficientA;
            var extentB = molesB / match.CoefficientB;
            var catalystA = ReactionConditionEngine.IsCatalystParticipant(match, match.ReactantA);
            var catalystB = ReactionConditionEngine.IsCatalystParticipant(match, match.ReactantB);
            var extent = catalystA
                ? extentB
                : catalystB
                    ? extentA
                    : Math.Min(extentA, extentB);
            var limiting = catalystA
                ? chemicalB
                : catalystB
                    ? chemicalA
                    : extentA <= extentB ? chemicalA : chemicalB;
            var theoreticalMass = extent * match.ProductMolarMass;
            var estimatedMass = theoreticalMass * match.YieldFraction * conditions.YieldMultiplier;
            var hazard = match.Effect == ReactionEffect.Gas
                ? AirborneHazardCatalog.Find(match.ProductFormula)
                : null;
            var safetyViolation = match.RequiresFumeHood && station != LabStation.FumeHood;
            GeneratedCompoundDefinition generatedProduct = null;
            var hasGeneratedProduct = CompoundGenerationMatrix.TryFindByFormula(
                    match.ProductFormula,
                    out generatedProduct);
            var purity = Mathf.Clamp(
                .72f + conditions.YieldMultiplier * .23f
                - (generatedByRule && !hasGeneratedProduct ? .06f : 0f),
                .50f,
                .99f);

            var outcome = new ReactionOutcome
            {
                Status = ReactionStatus.Reaction,
                Reaction = match,
                GeneratedByRule = generatedByRule,
                RuleFamily = ruleFamily,
                IsRedox = isRedox,
                ElectronTransferCount = electronTransferCount,
                ProductConfidence = hasGeneratedProduct
                    ? generatedProduct.Confidence
                    : generatedByRule
                        ? CompoundConfidence.RuleDerived
                        : CompoundConfidence.Reviewed,
                ProductHazards = hasGeneratedProduct
                    ? generatedProduct.Hazards
                    : ChemicalHazardFlags.None,
                GeneratedPropertyBasis = hasGeneratedProduct
                    ? generatedProduct.Family + " · "
                        + generatedProduct.Solubility + " · "
                        + generatedProduct.ValidationNotes
                    : generatedByRule
                        ? "Reaction-rule output; no compound-property record matched the primary product."
                        : "Reviewed reaction catalogue.",
                Title = match.Name,
                Equation = match.Equation,
                Message = safetyViolation
                    ? match.Observation + " The reaction still occurs outside the fume hood."
                    : match.Observation,
                Safety = safetyViolation
                    ? "SAFETY VIOLATION: " + match.Disposal
                    : match.Disposal,
                SafetyViolation = safetyViolation,
                Hazard = hazard,
                ReleasedGasGrams = hazard == null ? 0d : estimatedMass,
                LimitingChemicalId = limiting.Id,
                TheoreticalProductGrams = theoreticalMass,
                EstimatedProductGrams = estimatedMass,
                ProductPurity = purity,
                CanCollectProduct = estimatedMass > .0001d,
                TemperatureC = baselineTemperatureC + match.TemperatureDelta,
                DisplayColour = match.ProductColour,
                Effect = match.Effect
            };
            ApplyConditionFields(outcome, conditions, environment);
            return outcome;
        }

        private static void ApplyConditionFields(
            ReactionOutcome outcome,
            ReactionConditionAssessment conditions,
            ReactionEnvironment environment)
        {
            if (outcome == null || conditions == null)
            {
                return;
            }

            outcome.EstimatedPH = conditions.PH;
            outcome.TotalConcentrationMolar = conditions.TotalConcentrationMolar;
            outcome.VolumeLitres = environment.VolumeLitres;
            outcome.RateClass = conditions.RateClass;
            outcome.RateMultiplier = conditions.RateMultiplier;
            outcome.EstimatedCompletionSeconds = conditions.EstimatedCompletionSeconds;
            outcome.CatalystSummary = conditions.CatalystSummary;
            outcome.ConditionSummary = conditions.Summary;
        }
    }

}
