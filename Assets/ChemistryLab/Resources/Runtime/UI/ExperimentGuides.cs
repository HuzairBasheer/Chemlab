using System;
using UnityEngine;

namespace ChemistryLab.Desktop
{
    [Serializable]
    public sealed class ExperimentGuide
    {
        public string id;
        public int number;
        public string title;
        public string mode;
        public string aim;
        public string theory;
        public string[] apparatus;
        public string[] chemicals;
        public string[] stock;
        public string[] procedure;
        public string observation;
        public string calculation;
    }

    [Serializable]
    public sealed class ExperimentGuideSet
    {
        public ExperimentGuide[] experiments;
    }

    public static class ExperimentGuides
    {
        public static ExperimentGuide[] All { get; private set; } = new ExperimentGuide[0];
        public static ExperimentGuide Selected { get; set; }

        static ExperimentGuides()
        {
            Load();
        }

        private static void Load()
        {
            try
            {
                var asset = Resources.Load<TextAsset>("Chemistry/experiment_guides");
                if (asset == null)
                {
                    Debug.LogWarning("Experiment guides are missing; the experiment list is empty.");
                    return;
                }

                var guideSet = JsonUtility.FromJson<ExperimentGuideSet>(asset.text);
                if (guideSet == null || guideSet.experiments == null)
                {
                    Debug.LogWarning("Experiment guides could not be read; the experiment list is empty.");
                    return;
                }

                All = guideSet.experiments;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Experiment guides could not be loaded: " + exception.Message);
            }
        }
    }
}
