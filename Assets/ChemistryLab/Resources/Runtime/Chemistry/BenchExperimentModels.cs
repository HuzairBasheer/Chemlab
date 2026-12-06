using System;
using System.Collections.Generic;

namespace ChemistryLab.Desktop
{
    public static class BenchExperimentModels
    {
        public const float ZincOxideCalcinationTemperatureC = 180f;
        private const double ZincHydroxideMolarMass = 99.396d;
        private const double ZincOxideMolarMass = 81.379d;

        public static double ZincOxideMassFromHydroxide(double zincHydroxideGrams)
        {
            return Math.Max(0d, zincHydroxideGrams) * ZincOxideMolarMass / ZincHydroxideMolarMass;
        }

        public static void SelfCheck()
        {
            var phenol = RuntimeChemicalRegistry.GetChemical("phenol");
            var formaldehyde = RuntimeChemicalRegistry.GetChemical("formaldehyde");
            var hydrochloricAcid = RuntimeChemicalRegistry.GetChemical("hydrochloric-acid");
            if (phenol == null || formaldehyde == null || hydrochloricAcid == null)
            {
                throw new InvalidOperationException("Bakelite reagent data validation failed.");
            }

            var polymerMixture = new List<VesselAddition>
            {
                new VesselAddition("phenol", .2d),
                new VesselAddition("formaldehyde", .1d),
                new VesselAddition("hydrochloric-acid", .01d)
            };
            var unheatedPolymer = ReactionSimulator.Evaluate(
                polymerMixture, LabStation.Workbench, new ReactionEnvironment(24f, .05d));
            var heatedPolymer = ReactionSimulator.Evaluate(
                polymerMixture, LabStation.Workbench, new ReactionEnvironment(80f, .05d));
            if (unheatedPolymer.Status != ReactionStatus.Blocked
                || heatedPolymer.Status != ReactionStatus.Reaction
                || heatedPolymer.Reaction == null
                || !string.Equals(heatedPolymer.Reaction.Id, "bakelite-condensation", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Bakelite preparation validation failed.");
            }

            var zincMixture = new List<VesselAddition>
            {
                new VesselAddition("zinc-sulfate", .16144d),
                new VesselAddition("sodium-hydroxide", .08d)
            };
            var precipitation = ReactionSimulator.Evaluate(
                zincMixture, LabStation.Workbench, new ReactionEnvironment(24f, .05d));
            if (precipitation.Status != ReactionStatus.Reaction || precipitation.Reaction == null
                || !string.Equals(precipitation.Reaction.Id, "zinc-hydroxide-precipitation", StringComparison.Ordinal)
                || Math.Abs(ZincOxideMassFromHydroxide(ZincHydroxideMolarMass) - ZincOxideMolarMass) > .001d)
            {
                throw new InvalidOperationException("Zinc oxide nanoparticle preparation validation failed.");
            }
        }
    }
}
