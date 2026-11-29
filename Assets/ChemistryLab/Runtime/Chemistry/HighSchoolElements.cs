using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChemistryLab.Desktop
{
    public enum ElementCategory
    {
        AlkaliMetal,
        AlkalineEarth,
        TransitionMetal,
        PostTransitionMetal,
        Metalloid,
        Nonmetal,
        Halogen,
        NobleGas,
        Actinide
    }

    [Serializable]
    public sealed class PeriodicElementDefinition
    {
        public PeriodicElementDefinition(
            int atomicNumber,
            string symbol,
            string name,
            double atomicMass,
            int period,
            int group,
            ElementCategory category,
            string electronConfiguration,
            string phase,
            string appearance,
            string density,
            string meltingPoint,
            string boilingPoint,
            string oxidationStates,
            string chemicalProperties,
            string occurrence,
            string colour)
        {
            AtomicNumber = atomicNumber;
            Symbol = symbol;
            Name = name;
            AtomicMass = atomicMass;
            Period = period;
            Group = group;
            Category = category;
            ElectronConfiguration = electronConfiguration;
            Phase = phase;
            Appearance = appearance;
            Density = density;
            MeltingPoint = meltingPoint;
            BoilingPoint = boilingPoint;
            OxidationStates = oxidationStates;
            ChemicalProperties = chemicalProperties;
            Occurrence = occurrence;
            Color parsed;
            ModelColour = ColorUtility.TryParseHtmlString(colour, out parsed) ? parsed : Color.magenta;
        }

        public int AtomicNumber { get; private set; }
        public string Symbol { get; private set; }
        public string Name { get; private set; }
        public double AtomicMass { get; private set; }
        public int Period { get; private set; }
        public int Group { get; private set; }
        public ElementCategory Category { get; private set; }
        public string ElectronConfiguration { get; private set; }
        public string Phase { get; private set; }
        public string Appearance { get; private set; }
        public string Density { get; private set; }
        public string MeltingPoint { get; private set; }
        public string BoilingPoint { get; private set; }
        public string OxidationStates { get; private set; }
        public string ChemicalProperties { get; private set; }
        public string Occurrence { get; private set; }
        public Color ModelColour { get; private set; }

        public string CategoryLabel
        {
            get
            {
                switch (Category)
                {
                    case ElementCategory.AlkaliMetal: return "Alkali metal";
                    case ElementCategory.AlkalineEarth: return "Alkaline earth metal";
                    case ElementCategory.TransitionMetal: return "Transition metal";
                    case ElementCategory.PostTransitionMetal: return "Post-transition metal";
                    case ElementCategory.Metalloid: return "Metalloid";
                    case ElementCategory.Halogen: return "Halogen";
                    case ElementCategory.NobleGas: return "Noble gas";
                    case ElementCategory.Actinide: return "Actinide";
                    default: return "Nonmetal";
                }
            }
        }
    }

    public static class HighSchoolPeriodicTable
    {
        private static readonly List<PeriodicElementDefinition> Elements = BuildElements();
        private static readonly Dictionary<int, PeriodicElementDefinition> ByAtomicNumber = BuildIndex();

        public static IReadOnlyList<PeriodicElementDefinition> All
        {
            get { return Elements; }
        }

        public static PeriodicElementDefinition Get(int atomicNumber)
        {
            PeriodicElementDefinition element;
            return ByAtomicNumber.TryGetValue(atomicNumber, out element) ? element : null;
        }

        public static void ValidateOrThrow()
        {
            if (Elements.Count < 45)
            {
                throw new InvalidOperationException("The high-school periodic table must contain at least 45 elements.");
            }

            var symbols = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < Elements.Count; index++)
            {
                var element = Elements[index];
                if (element.AtomicNumber <= 0
                    || string.IsNullOrWhiteSpace(element.Symbol)
                    || element.AtomicMass <= 0d
                    || !symbols.Add(element.Symbol))
                {
                    throw new InvalidOperationException("Invalid element data at index " + index + ".");
                }
            }
        }

        public static Color CategoryColour(ElementCategory category)
        {
            switch (category)
            {
                case ElementCategory.AlkaliMetal: return Hex("#E66A4E");
                case ElementCategory.AlkalineEarth: return Hex("#E7A24A");
                case ElementCategory.TransitionMetal: return Hex("#58899A");
                case ElementCategory.PostTransitionMetal: return Hex("#75837C");
                case ElementCategory.Metalloid: return Hex("#4E8C79");
                case ElementCategory.Halogen: return Hex("#A46AA8");
                case ElementCategory.NobleGas: return Hex("#5575A8");
                case ElementCategory.Actinide: return Hex("#9A6655");
                default: return Hex("#678C62");
            }
        }

        private static Dictionary<int, PeriodicElementDefinition> BuildIndex()
        {
            var result = new Dictionary<int, PeriodicElementDefinition>();
            for (var index = 0; index < Elements.Count; index++)
            {
                result.Add(Elements[index].AtomicNumber, Elements[index]);
            }

            return result;
        }

        private static PeriodicElementDefinition E(
            int number,
            string symbol,
            string name,
            double mass,
            int period,
            int group,
            ElementCategory category,
            string configuration,
            string phase,
            string appearance,
            string density,
            string melting,
            string boiling,
            string oxidation,
            string chemistry,
            string occurrence,
            string colour)
        {
            return new PeriodicElementDefinition(
                number, symbol, name, mass, period, group, category, configuration,
                phase, appearance, density, melting, boiling, oxidation, chemistry, occurrence, colour);
        }

        private static List<PeriodicElementDefinition> BuildElements()
        {
            const ElementCategory alkali = ElementCategory.AlkaliMetal;
            const ElementCategory earth = ElementCategory.AlkalineEarth;
            const ElementCategory transition = ElementCategory.TransitionMetal;
            const ElementCategory post = ElementCategory.PostTransitionMetal;
            const ElementCategory metalloid = ElementCategory.Metalloid;
            const ElementCategory nonmetal = ElementCategory.Nonmetal;
            const ElementCategory halogen = ElementCategory.Halogen;
            const ElementCategory noble = ElementCategory.NobleGas;

            return new List<PeriodicElementDefinition>
            {
                E(1, "H", "Hydrogen", 1.008, 1, 1, nonmetal, "1s¹", "Gas", "Colourless", "0,0899 g/L", "−259,2 °C", "−252,9 °C", "−1, +1", "Burns in O₂ to form H₂O; reduces some metal oxides.", "Water, organic compounds and trace amounts in the atmosphere.", "#D9EEF0"),
                E(2, "He", "Helium", 4.0026, 1, 18, noble, "1s²", "Gas", "Colourless", "0,1785 g/L", "Does not freeze at 1 atm", "−268,9 °C", "0", "Chemically inert under ordinary conditions.", "Natural gas and radioactive decay products.", "#E9D7A8"),
                E(3, "Li", "Lithium", 6.94, 2, 1, alkali, "[He] 2s¹", "Solid", "Soft silvery metal", "0,534 g/cm³", "180,5 °C", "1.342 °C", "+1", "Reacts with water and halogens; less reactive than Na and K.", "Spodumene, lepidolite and brines.", "#B7BDC2"),
                E(4, "Be", "Beryllium", 9.0122, 2, 2, earth, "[He] 2s²", "Solid", "Steel-gray metal", "1,85 g/cm³", "1.287 °C", "2.469 °C", "+2", "Oxide and hydroxide are amphoteric; dust and compounds are toxic.", "Beryl minerals.", "#AEB8BA"),
                E(5, "B", "Boron", 10.81, 2, 13, metalloid, "[He] 2s² 2p¹", "Solid", "Dark brown metalloid", "2,34 g/cm³", "2.076 °C", "About 3.927 °C", "+3", "Stable under ordinary conditions; forms B₂O₃ and borates.", "Borax and kernite ores.", "#3F3B37"),
                E(6, "C", "Carbon", 12.011, 2, 14, nonmetal, "[He] 2s² 2p²", "Solid", "Black graphite or transparent diamond", "2,27 g/cm³ · graphite", "Sublimes at about 3.642 °C", "Sublimes", "−4, +2, +4", "Burns to form CO/CO₂; an important reducing agent at high temperatures.", "Coal, carbonates and all organic compounds.", "#262626"),
                E(7, "N", "Nitrogen", 14.007, 2, 15, nonmetal, "[He] 2s² 2p³", "Gas", "Colourless", "1,251 g/L", "−210,0 °C", "−195,8 °C", "−3 to +5", "N₂ is relatively inert; reacts with H₂ at high temperature and pressure with a catalyst.", "About 78% of the atmosphere by volume.", "#B8D6E8"),
                E(8, "O", "Oxygen", 15.999, 2, 16, nonmetal, "[He] 2s² 2p⁴", "Gas", "Colourless", "1,429 g/L", "−218,8 °C", "−183,0 °C", "−2; −1 in peroxides", "Oxidizer that supports combustion and respiration.", "About 21% of the atmosphere; common in oxides and water.", "#AFC9EE"),
                E(9, "F", "Fluorine", 18.998, 2, 17, halogen, "[He] 2s² 2p⁵", "Gas", "Pale yellow", "1,696 g/L", "−219,7 °C", "−188,1 °C", "−1", "The strongest oxidizing nonmetal; reacts with nearly all elements.", "Found only in compounds such as fluorite.", "#DDE66B"),
                E(10, "Ne", "Neon", 20.180, 2, 18, noble, "[He] 2s² 2p⁶", "Gas", "Colourless", "0,900 g/L", "−248,6 °C", "−246,1 °C", "0", "Chemically inert; glows orange-red in an electrical discharge.", "Trace amounts in the atmosphere.", "#E4A6A1"),
                E(11, "Na", "Sodium", 22.990, 3, 1, alkali, "[Ne] 3s¹", "Solid", "Soft silvery metal", "0,968 g/cm³", "97,8 °C", "883 °C", "+1", "Reacts vigorously with water to form NaOH and H₂; stored under oil.", "Rock salt and seawater; not found free in nature.", "#C9CED1"),
                E(12, "Mg", "Magnesium", 24.305, 3, 2, earth, "[Ne] 3s²", "Solid", "Bright silvery metal", "1,738 g/cm³", "650 °C", "1.091 °C", "+2", "Burns with a bright white light to form MgO; reacts with dilute acids to release H₂.", "Dolomite, magnesite and seawater.", "#D6DADD"),
                E(13, "Al", "Aluminium", 26.982, 3, 13, post, "[Ne] 3s² 3p¹", "Solid", "Silvery-white metal", "2,70 g/cm³", "660,3 °C", "2.470 °C", "+3", "Protected by an Al₂O₃ layer; Al₂O₃ and Al(OH)₃ are amphoteric.", "Bauxite ore.", "#CBD0D2"),
                E(14, "Si", "Silicon", 28.085, 3, 14, metalloid, "[Ne] 3s² 3p²", "Solid", "Blue-gray metalloid", "2,33 g/cm³", "1.414 °C", "3.265 °C", "−4, +4", "Stable under ordinary conditions; reacts with halogens, alkalis and heated O₂.", "Silicates and SiO₂ in sand and quartz.", "#697477"),
                E(15, "P", "Phosphorus", 30.974, 3, 15, nonmetal, "[Ne] 3s² 3p³", "Solid", "Waxy white or dark red", "1,82 g/cm³ · white P", "44,1 °C · white P", "280,5 °C", "−3, +3, +5", "White phosphorus is highly reactive and toxic; burns to form P₂O₅/P₄O₁₀.", "Phosphorite and apatite ores.", "#E6DAD0"),
                E(16, "S", "Sulfur", 32.06, 3, 16, nonmetal, "[Ne] 3s² 3p⁴", "Solid", "Yellow crystals", "2,07 g/cm³", "115,2 °C", "444,7 °C", "−2, +4, +6", "Burns with a blue flame to form SO₂; reacts with metals to form sulfides.", "Native sulfur, sulfides and sulfates.", "#E0C52B"),
                E(17, "Cl", "Chlorine", 35.45, 3, 17, halogen, "[Ne] 3s² 3p⁵", "Gas", "Yellow-green", "3,214 g/L", "−101,5 °C", "−34,0 °C", "−1, +1, +3, +5, +7", "Strong oxidizer; reacts with H₂ and many metals; toxic.", "Chloride salts, especially NaCl.", "#B7CB54"),
                E(18, "Ar", "Argon", 39.948, 3, 18, noble, "[Ne] 3s² 3p⁶", "Gas", "Colourless", "1,784 g/L", "−189,3 °C", "−185,8 °C", "0", "Chemically inert under ordinary conditions.", "About 0,93% of the atmosphere.", "#BFC7E9"),
                E(19, "K", "Potassium", 39.098, 4, 1, alkali, "[Ar] 4s¹", "Solid", "Soft silvery metal", "0,862 g/cm³", "63,4 °C", "759 °C", "+1", "Reacts very strongly with water; produces a violet flame.", "Sylvite and carnallite ores; not found free in nature.", "#BBB7C8"),
                E(20, "Ca", "Calcium", 40.078, 4, 2, earth, "[Ar] 4s²", "Solid", "Silvery-white metal", "1,55 g/cm³", "842 °C", "1.484 °C", "+2", "Reacts with water to form Ca(OH)₂ and H₂; burns with an orange-red flame.", "Limestone, gypsum and apatite.", "#C8CDD0"),
                E(21, "Sc", "Scandium", 44.956, 4, 3, transition, "[Ar] 3d¹ 4s²", "Solid", "Silvery metal", "2,99 g/cm³", "1.541 °C", "2.836 °C", "+3", "Oxidizes slowly in air; reacts with dilute acids.", "Rare minerals and rare-earth ores.", "#C7CCCE"),
                E(22, "Ti", "Titanium", 47.867, 4, 4, transition, "[Ar] 3d² 4s²", "Solid", "Silvery-gray metal", "4,51 g/cm³", "1.668 °C", "3.287 °C", "+2, +3, +4", "Corrosion-resistant due to its TiO₂ layer; more reactive when heated.", "Ilmenite and rutile.", "#AEB6BA"),
                E(23, "V", "Vanadium", 50.942, 4, 5, transition, "[Ar] 3d³ 4s²", "Solid", "Silvery-gray metal", "6,11 g/cm³", "1.910 °C", "3.407 °C", "+2, +3, +4, +5", "Has several oxidation states with characteristic solution colours.", "Vanadinite and titanium–iron ores.", "#9FA7A7"),
                E(24, "Cr", "Chromium", 51.996, 4, 6, transition, "[Ar] 3d⁵ 4s¹", "Solid", "Shiny silver metal", "7,15 g/cm³", "1.907 °C", "2.671 °C", "+2, +3, +6", "Cr(III) is relatively stable; Cr(VI) is a strong oxidizer and toxic.", "Chromite ore FeCr₂O₄.", "#C5C7C9"),
                E(25, "Mn", "Manganese", 54.938, 4, 7, transition, "[Ar] 3d⁵ 4s²", "Solid", "Silvery-gray metal", "7,21 g/cm³", "1.246 °C", "2.061 °C", "+2, +4, +6, +7", "KMnO₄ is a strong oxidizer; MnO₂ catalyses H₂O₂ decomposition.", "Pyrolusite MnO₂.", "#A9AAAC"),
                E(26, "Fe", "Iron", 55.845, 4, 8, transition, "[Ar] 3d⁶ 4s²", "Solid", "Silvery-gray metal", "7,87 g/cm³", "1.538 °C", "2.862 °C", "+2, +3", "Reacts with dilute acids; corrodes readily in moist air.", "Hematite, magnetite and siderite.", "#858A8D"),
                E(27, "Co", "Cobalt", 58.933, 4, 9, transition, "[Ar] 3d⁷ 4s²", "Solid", "Blue-gray metal", "8,90 g/cm³", "1.495 °C", "2.927 °C", "+2, +3", "Oxidizes when heated; Co(II) salts are often pink or blue depending on ligands.", "Cobaltite and nickel–copper ores.", "#8C9398"),
                E(28, "Ni", "Nickel", 58.693, 4, 10, transition, "[Ar] 3d⁸ 4s²", "Solid", "Silvery-white metal", "8,91 g/cm³", "1.455 °C", "2.913 °C", "+2, +3", "Corrosion-resistant and catalytic; Ni(II) salts are often green.", "Pentlandite and laterite.", "#B9BFC0"),
                E(29, "Cu", "Copper", 63.546, 4, 11, transition, "[Ar] 3d¹⁰ 4s¹", "Solid", "Reddish-orange metal", "8,96 g/cm³", "1.084,6 °C", "2.562 °C", "+1, +2", "Less reactive than H; reacts with oxidizers and displaces Ag from AgNO₃.", "Chalcopyrite, malachite and native copper.", "#B96843"),
                E(30, "Zn", "Zinc", 65.38, 4, 12, transition, "[Ar] 3d¹⁰ 4s²", "Solid", "Blue-gray metal", "7,14 g/cm³", "419,5 °C", "907 °C", "+2", "ZnO and Zn(OH)₂ are amphoteric; Zn displaces H₂ from dilute acids.", "Sphalerite ore ZnS.", "#ABB4B5"),
                E(31, "Ga", "Gallium", 69.723, 4, 13, post, "[Ar] 3d¹⁰ 4s² 4p¹", "Solid", "Soft silvery metal", "5,91 g/cm³", "29,8 °C", "2.204 °C", "+3", "Melts near body temperature; Ga(III) compounds predominate.", "By-product of bauxite and zinc ores.", "#C0C6C8"),
                E(32, "Ge", "Germanium", 72.630, 4, 14, metalloid, "[Ar] 3d¹⁰ 4s² 4p²", "Solid", "Silvery-gray metalloid", "5,32 g/cm³", "938,3 °C", "2.833 °C", "+2, +4", "Semiconductor; GeO₂ behaves as a weakly acidic oxide.", "Associated with zinc ores and coal.", "#8D9596"),
                E(33, "As", "Arsenic", 74.922, 4, 15, metalloid, "[Ar] 3d¹⁰ 4s² 4p³", "Solid", "Brittle steel-gray solid", "5,73 g/cm³", "Sublimes at about 615 °C", "Sublimes", "−3, +3, +5", "Many compounds are highly toxic; forms As₂O₃ and As₂O₅ oxides.", "Arsenopyrite FeAsS.", "#6E7472"),
                E(34, "Se", "Selenium", 78.971, 4, 16, nonmetal, "[Ar] 3d¹⁰ 4s² 4p⁴", "Solid", "Gray or red", "4,81 g/cm³", "221 °C", "685 °C", "−2, +4, +6", "Properties resemble sulfur; trace amounts are essential, but excess is toxic.", "Associated with metal sulfide ores.", "#6F7371"),
                E(35, "Br", "Bromine", 79.904, 4, 17, halogen, "[Ar] 3d¹⁰ 4s² 4p⁵", "Liquid", "Volatile reddish-brown liquid", "3,12 g/cm³", "−7,2 °C", "58,8 °C", "−1, +1, +3, +5, +7", "Oxidizer; less reactive than chlorine and more reactive than iodine; vapour is toxic.", "Seawater and brines.", "#7E2F23"),
                E(36, "Kr", "Krypton", 83.798, 4, 18, noble, "[Ar] 3d¹⁰ 4s² 4p⁶", "Gas", "Colourless", "3,75 g/L", "−157,4 °C", "−153,4 °C", "0, rarely +2", "Highly inert; forms a few compounds with fluorine under special conditions.", "Trace amounts in the atmosphere.", "#C3C8E3"),
                E(37, "Rb", "Rubidium", 85.468, 5, 1, alkali, "[Kr] 5s¹", "Solid", "Soft silvery metal", "1,53 g/cm³", "39,3 °C", "688 °C", "+1", "Ignites spontaneously in humid air; reacts violently with water.", "Dispersed in lepidolite and pollucite.", "#B9B1C4"),
                E(38, "Sr", "Strontium", 87.62, 5, 2, earth, "[Kr] 5s²", "Solid", "Silvery metal", "2,64 g/cm³", "777 °C", "1.382 °C", "+2", "Reacts with water; its salts produce a deep red flame.", "Celestine SrSO₄ and strontianite.", "#C8CDD0"),
                E(47, "Ag", "Silver", 107.868, 5, 11, transition, "[Kr] 4d¹⁰ 5s¹", "Solid", "Bright white metal", "10,49 g/cm³", "961,8 °C", "2.162 °C", "+1", "Relatively unreactive; Ag⁺ forms precipitates with Cl⁻, Br⁻ and I⁻.", "Acanthite and lead–zinc–copper ores.", "#D4D8DA"),
                E(48, "Cd", "Cadmium", 112.414, 5, 12, transition, "[Kr] 4d¹⁰ 5s²", "Solid", "Bluish-white metal", "8,65 g/cm³", "321,1 °C", "767 °C", "+2", "The metal and its compounds are toxic; CdS is yellow.", "By-product of zinc smelting.", "#AEB7B8"),
                E(50, "Sn", "Tin", 118.710, 5, 14, post, "[Kr] 4d¹⁰ 5s² 5p²", "Solid", "Silvery-white metal", "7,31 g/cm³", "231,9 °C", "2.602 °C", "+2, +4", "Relatively stable; SnO₂ is amphoteric and Sn(II) is reducing.", "Cassiterite ore SnO₂.", "#BBC2C3"),
                E(53, "I", "Iodine", 126.904, 5, 17, halogen, "[Kr] 4d¹⁰ 5s² 5p⁵", "Solid", "Dark violet crystals", "4,93 g/cm³", "113,7 °C", "184,3 °C", "−1, +1, +5, +7", "Sublimes to violet vapour; weaker oxidizer than bromine; forms a blue starch complex.", "Iodide in seawater and brines.", "#3D274E"),
                E(54, "Xe", "Xenon", 131.293, 5, 18, noble, "[Kr] 4d¹⁰ 5s² 5p⁶", "Gas", "Colourless", "5,89 g/L", "−111,8 °C", "−108,1 °C", "0, +2, +4, +6, +8", "Noble gas that can form fluorides and oxides.", "Very small trace amounts in the atmosphere.", "#BFC4DE"),
                E(55, "Cs", "Caesium", 132.905, 6, 1, alkali, "[Xe] 6s¹", "Solid", "Pale gold metal", "1,93 g/cm³", "28,4 °C", "671 °C", "+1", "One of the most reactive metals; explodes on contact with water.", "Pollucite minerals.", "#C8B891"),
                E(56, "Ba", "Barium", 137.327, 6, 2, earth, "[Xe] 6s²", "Solid", "Silvery-white metal", "3,62 g/cm³", "727 °C", "1.897 °C", "+2", "Reacts with water; Ba²⁺ forms sparingly soluble white BaSO₄; soluble salts are toxic.", "Barite BaSO₄ and witherite BaCO₃.", "#C5CBCD"),
                E(74, "W", "Tungsten", 183.84, 6, 6, transition, "[Xe] 4f¹⁴ 5d⁴ 6s²", "Solid", "Steel-gray metal", "19,25 g/cm³", "3.422 °C", "5.555 °C", "+4, +6", "Highly heat-resistant; WO₃ is an acidic oxide and forms tungstates.", "Wolframite and scheelite.", "#6F7476"),
                E(78, "Pt", "Platinum", 195.084, 6, 10, transition, "[Xe] 4f¹⁴ 5d⁹ 6s¹", "Solid", "Gray-white metal", "21,45 g/cm³", "1.768 °C", "3.825 °C", "+2, +4", "Noble, chemically stable and an effective catalyst; dissolves in aqua regia.", "Ni–Cu sulfide ores and placer deposits.", "#C8CBCD"),
                E(79, "Au", "Gold", 196.967, 6, 11, transition, "[Xe] 4f¹⁴ 5d¹⁰ 6s¹", "Solid", "Gold-coloured metal", "19,32 g/cm³", "1.064,2 °C", "2.856 °C", "+1, +3", "Very unreactive; dissolves in aqua regia and oxygenated cyanide solutions.", "Native gold and sulfide ores.", "#D5A52F"),
                E(80, "Hg", "Mercury", 200.592, 6, 12, transition, "[Xe] 4f¹⁴ 5d¹⁰ 6s²", "Liquid", "Silvery metal forming droplets", "13,53 g/cm³", "−38,8 °C", "356,7 °C", "+1, +2", "Forms amalgams with many metals; vapour and compounds are highly toxic.", "Cinnabar ore HgS.", "#BFC5C6"),
                E(82, "Pb", "Lead", 207.2, 6, 14, post, "[Xe] 4f¹⁴ 5d¹⁰ 6s² 6p²", "Solid", "Soft blue-gray metal", "11,34 g/cm³", "327,5 °C", "1.749 °C", "+2, +4", "Passivated by a sparingly soluble salt layer; compounds bioaccumulate and are toxic.", "Galena PbS.", "#6C7376"),
                E(88, "Ra", "Radium", 226, 7, 2, earth, "[Rn] 7s²", "Solid", "Radioactive silvery-white metal", "About 5,5 g/cm³", "About 700 °C", "About 1.737 °C", "+2", "Highly radioactive; chemically similar to barium and not used in high-school experiments.", "Trace amounts in uranium ores.", "#B9C1B8"),
                E(92, "U", "Uranium", 238.029, 7, 0, ElementCategory.Actinide, "[Rn] 5f³ 6d¹ 7s²", "Solid", "Radioactive silvery-gray metal", "19,05 g/cm³", "1.132 °C", "4.131 °C", "+3, +4, +5, +6", "Oxidizes readily; U(VI) uranyl compounds are often yellow; toxic and radioactive.", "Uraninite and phosphate ores.", "#7B806E")
            };
        }

        private static Color Hex(string value)
        {
            Color colour;
            return ColorUtility.TryParseHtmlString(value, out colour) ? colour : Color.magenta;
        }
    }
}
