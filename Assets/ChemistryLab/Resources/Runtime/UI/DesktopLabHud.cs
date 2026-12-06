using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChemistryLab.Desktop
{
    public sealed class DesktopLabHud : MonoBehaviour
    {
        private sealed class ScrollIndicatorDriver
        {
            public ScrollRect Scroll;
            public RectTransform Viewport;
            public RectTransform Indicator;

            public void Refresh()
            {
                if (Scroll == null || Viewport == null || Indicator == null || Scroll.content == null) return;
                var viewportHeight = Viewport.rect.height;
                var contentHeight = Scroll.content.rect.height;
                if (viewportHeight <= 0f || contentHeight <= viewportHeight + .5f)
                {
                    Indicator.gameObject.SetActive(false);
                    return;
                }

                Indicator.gameObject.SetActive(true);
                var handleHeight = Mathf.Clamp(viewportHeight * viewportHeight / contentHeight, 16f, viewportHeight);
                var top = (1f - Mathf.Clamp01(Scroll.verticalNormalizedPosition)) * (viewportHeight - handleHeight);
                Indicator.offsetMax = new Vector2(-4f, -top);
                Indicator.offsetMin = new Vector2(-7f, -top - handleHeight);
            }
        }

        private DesktopLabGame game;
        private readonly List<ScrollIndicatorDriver> scrollIndicators = new List<ScrollIndicatorDriver>();
        private Font bodyFont;
        private Font displayFont;
        private Font monoFont;
        private Canvas rootCanvas;
        private Text zoneText;
        private Text temperatureText;
        private Text safetyText;
        private Text missionText;
        private Text missionBoardText;
        private Text quickSelectionText;
        private readonly Button[] quickSlotButtons = new Button[9];
        private int activeQuickSlot = -1;
        private Text promptText;
        private Text secondaryControlsText;
        private Text footerHintText;
        private Text buretteText;
        private Text titrationResultText;
        private Text selectedFormulaText;
        private Text selectedNameText;
        private Text selectedDetailsText;
        private Text vesselTitleText;
        private Text vesselEquationText;
        private Text vesselDetailsText;
        private Text transientText;
        private Text accessibilityText;
        private Text audioStatusText;
        private Text audioButtonText;
        private Text reducedMotionButtonText;
        private Text fullscreenButtonText;
        private Text debugText;
        private Text playerSafetyText;
        private Text respiratorButtonText;
        private Text gasTrapButtonText;
        private Text reactionTitleText;
        private Text reactionEquationText;
        private Text reactionDetailsText;
        private Text languageButtonText;
        private GameObject inspectorPanel;
        private CanvasGroup inspectorGroup;
        private RectTransform inspectorRect;
        private GameObject pauseOverlay;
        private GameObject mainMenuOverlay;
        private GameObject settingsOverlay;
        private GameObject reactionOverlay;
        private GameObject burettePanel;
        private GameObject titrationResultPanel;
        private GameObject debugPanel;
        private GameObject missionBoard;
        private GameObject experimentsPanel;
        private ScrollRect experimentListScroll;
        private Text experimentGuideText;
        private Button experimentSelectButton;
        private Button experimentCloseButton;
        private Button mainMenuExperimentsButton;
        private readonly List<Button> experimentEntryButtons = new List<Button>();
        private static Sprite roundedSprite;
        private static Sprite roundedBorderSprite;
        private string missionTitle = string.Empty;
        private bool missionCompleted;
        private Button resumeButton;
        private Button mainMenuStartButton;
        private Button settingsBackButton;
        private GameObject selectedSection;
        private GameObject vesselSection;
        private Coroutine inspectorAnimation;
        private Coroutine transientAnimation;
        private bool inspectorVisible;
        private GameObject inspectorPreviousSelection;
        private ScrollRect selectedDetailsScroll;
        private ScrollRect vesselDetailsScroll;
        private bool vesselAimed;
        private TitrationSession displayedTitrationSession;
        private ConductometricSession displayedConductometricSession;
        private double displayedTitrationPH = 7d;
        private bool displayedDichromateTitration;
        private double displayedDichromateReadingMl;
        private bool displayedDichromateEndpoint;
        private double displayedDichromateResultNormality;
        private double displayedDichromateTrueNormality;
        private double displayedDichromateError;
        private GameObject conductometricPanel;
        private GameObject conductometricGraphPanel;
        private RectTransform conductometricGraphDrawings;
        private Text conductometricText;
        private Text conductometricGraphStatus;
        private Text conductometricGraphResult;
        private Text[] conductometricXTicks = new Text[5];
        private Text[] conductometricYTicks = new Text[5];
        private Button conductometricAnalyseButton;
        private bool conductometricGraphVisible;
        private bool conductometricAnalysisVisible;
        private bool conductometricPreviousCursorLocked;
        private double conductometricEquivalenceMl;
        private double conductometricResultMolarity;
        private double conductometricResultError;
        private double conductometricTrueMolarity;
        private bool settingsReturnToMainMenu;
        private bool experimentPreviousCursorLocked;
        private GameObject experimentPreviousSelection;
        private int highlightedExperimentIndex;
        private GameObject touchControlsRoot;
        private GameObject touchRightActions;
        private bool touchControlsEnabled;
        public bool TouchControlsEnabled { get { return touchControlsEnabled; } }
        private LabTouchZone moveTouchZone;
        private LabTouchZone lookTouchZone;
        private Button touchInteractButton;
        private Button touchInspectButton;
        private Button touchPutAwayButton;
        private Button touchAmountMinusButton;
        private Button touchAmountPlusButton;
        private Button touchHeatButton;
        private Button touchCoolButton;
        private Button touchDiluteButton;
        private Button touchCollectButton;
        private Button touchInventoryButton;
        private Button touchPauseButton;
        private Button inspectorCloseButton;
        private Button inspectorHeatButton;
        private Button inspectorCoolButton;
        private Button inspectorDiluteButton;
        private Button inspectorCollectButton;
        private Button inspectorPutAwayButton;
        private Button inspectorInventoryButton;

        public LabTouchZone MoveTouchZone
        {
            get { return moveTouchZone; }
        }

        public LabTouchZone LookTouchZone
        {
            get { return lookTouchZone; }
        }

        public GameObject TouchControlsRoot
        {
            get { return touchControlsRoot; }
        }

        public bool InspectorVisible
        {
            get { return inspectorVisible; }
        }

        public bool ConductometricGraphVisible
        {
            get { return conductometricGraphVisible && displayedConductometricSession != null; }
        }

        public LabLanguage DisplayLanguage { get; private set; }

        public bool LanguageUiReady
        {
            get
            {
                return languageButtonText != null
                    && DisplayLanguage == LabLocalization.Current;
            }
        }

        public int PauseButtonCount
        {
            get
            {
                return pauseOverlay == null
                    ? 0
                    : pauseOverlay.GetComponentsInChildren<Button>(true).Length;
            }
        }

        public int MenuButtonCount
        {
            get
            {
                var count = 0;
                if (mainMenuOverlay != null)
                {
                    count += mainMenuOverlay.GetComponentsInChildren<Button>(true).Length;
                }

                if (pauseOverlay != null)
                {
                    count += pauseOverlay.GetComponentsInChildren<Button>(true).Length;
                }

                if (settingsOverlay != null)
                {
                    count += settingsOverlay.GetComponentsInChildren<Button>(true).Length;
                }

                return count;
            }
        }

        public bool MainMenuVisible
        {
            get { return mainMenuOverlay != null && mainMenuOverlay.activeSelf; }
        }

        public bool SettingsVisible
        {
            get { return settingsOverlay != null && settingsOverlay.activeSelf; }
        }

        public bool PauseMenuVisible
        {
            get { return pauseOverlay != null && pauseOverlay.activeSelf; }
        }

        public bool ExperimentsVisible
        {
            get { return experimentsPanel != null && experimentsPanel.activeSelf; }
        }

        public bool PointerInputReady
        {
            get
            {
                var eventSystem = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
                return rootCanvas != null
                    && rootCanvas.GetComponent<GraphicRaycaster>() != null
                    && eventSystem != null
                    && eventSystem.GetComponent<BaseInputModule>() != null;
            }
        }

        public bool RuntimeUiReady
        {
            get
            {
                return rootCanvas != null
                    && pauseOverlay != null
                    && mainMenuOverlay != null
                    && settingsOverlay != null
                    && debugPanel != null
                    && resumeButton != null
                    && mainMenuStartButton != null
                    && mainMenuExperimentsButton != null
                    && settingsBackButton != null
                    && (DesktopLabGame.StudentMode || playerSafetyText != null)
                    && missionBoard != null
                    && missionBoardText != null
                    && experimentsPanel != null
                    && experimentSelectButton != null
                    && experimentCloseButton != null
                    && quickSelectionText != null
                    && reactionOverlay != null
                    && LanguageUiReady
                    && PauseButtonCount == 4
                    && MenuButtonCount == 12
                    && PointerInputReady;
            }
        }

        public bool VerifyResumePointerRouting()
        {
            if (!PointerInputReady || resumeButton == null || game == null || game.Player == null)
            {
                return false;
            }

            game.Player.SetPausedFromUi(true);
            ShowPauseMenu();
            Canvas.ForceUpdateCanvases();

            var eventSystem = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            var rect = resumeButton.transform as RectTransform;
            if (eventSystem == null || rect == null)
            {
                return false;
            }

            var pointer = new PointerEventData(eventSystem)
            {
                button = PointerEventData.InputButton.Left,
                position = RectTransformUtility.WorldToScreenPoint(
                    rootCanvas.worldCamera,
                    rect.position)
            };
            var hits = new List<RaycastResult>();
            var raycaster = rootCanvas.GetComponent<GraphicRaycaster>();
            raycaster.Raycast(pointer, hits);
            var pointerDiagnostics = new StringBuilder(256);
            pointerDiagnostics.Append("DESKTOP_LAB_POINTER_TEST screen=")
                .Append(Screen.width).Append('x').Append(Screen.height)
                .Append(" pointer=")
                .Append(pointer.position.x.ToString("0.0")).Append(',')
                .Append(pointer.position.y.ToString("0.0"))
                .Append(" rect=")
                .Append(rect.position.x.ToString("0.0")).Append(',')
                .Append(rect.position.y.ToString("0.0"))
                .Append(" hits=");
            for (var hitIndex = 0; hitIndex < hits.Count; hitIndex++)
            {
                if (hitIndex > 0)
                {
                    pointerDiagnostics.Append('|');
                }

                pointerDiagnostics.Append(hits[hitIndex].gameObject.name);
            }

            Debug.Log(pointerDiagnostics.ToString());
            var resumeWasHit = false;
            for (var index = 0; index < hits.Count; index++)
            {
                if (hits[index].gameObject == resumeButton.gameObject)
                {
                    resumeWasHit = true;
                    break;
                }
            }

            if (resumeWasHit)
            {
                ExecuteEvents.Execute(
                    resumeButton.gameObject,
                    pointer,
                    ExecuteEvents.pointerClickHandler);
            }

            return resumeWasHit
                && !game.Player.IsPaused
                && !MainMenuVisible
                && !PauseMenuVisible
                && !SettingsVisible;
        }

        public void Initialise(DesktopLabGame owner)
        {
            game = owner;
            bodyFont = LabTheme.CreateBodyFont(16);
            displayFont = LabTheme.CreateDisplayFont(22);
            monoFont = LabTheme.CreateMonoFont(14);
            BuildInterface();
            RefreshLanguage();
            SetAccessibilityState(LabAccessibility.ReducedMotion);
            SetInspectorVisible(false, true);
            SetDebugVisible(false);
            SetPaused(false);
        }

        public void SetZone(string zone)
        {
            if (zoneText != null)
            {
                zoneText.text = zone;
            }
        }

        public void SetTemperature(float temperatureC)
        {
            if (temperatureText != null)
            {
                temperatureText.text = temperatureC.ToString("0.0") + " °C";
            }
        }

        public void SetSafety(bool safe, string message)
        {
            if (DesktopLabGame.StudentMode || safetyText == null)
            {
                return;
            }

            safetyText.text = safe
                ? LabLocalization.Text("SAFE", "SAFE")
                : LabLocalization.Text("LOCKED", "LOCKED");
            safetyText.color = safe ? LabTheme.UiSuccess : LabTheme.UiHazard;
            safetyText.gameObject.name = message;
        }

        public void SetSafetySystem(LabSafetySystem state)
        {
            if (DesktopLabGame.StudentMode || state == null || playerSafetyText == null)
            {
                return;
            }

            var incident = state.LastIncident;
            var warning = state.Health < 50f
                || incident != null && !incident.Controlled && incident.Severity >= HazardSeverity.Dangerous;
            playerSafetyText.text = LabLocalization.IsEnglish
                ? "HEALTH  " + state.Health.ToString("0.0") + " / 100"
                  + "     CREDITS  " + state.Credits + "\n"
                  + "RESPIRATOR  " + (state.RespiratorEquipped ? "WORN" : state.RespiratorOwned ? "REMOVED" : "NOT OWNED")
                  + "     GAS TRAP  " + (state.GasTrapConnected ? "CONNECTED" : "DISCONNECTED") + "\n"
                  + "EXHAUST  " + (state.FumeHoodFanOn ? "ON" : "OFF") + "\n"
                  + (incident == null ? "No incident recorded." : "Safety incident · review the warning and controls.")
                : "HEALTH  " + state.Health.ToString("0.0") + " / 100"
                  + "     CREDITS  " + state.Credits + "\n"
                  + "RESPIRATOR  " + (state.RespiratorEquipped ? "WORN" : state.RespiratorOwned ? "REMOVED" : "NOT OWNED")
                  + "     GAS TRAP  " + (state.GasTrapConnected ? "CONNECTED" : "DISCONNECTED") + "\n"
                  + "EXHAUST  " + (state.FumeHoodFanOn ? "ON" : "OFF") + "\n"
                  + (incident == null ? "No incident recorded." : incident.Title + " · " + incident.Message);
            playerSafetyText.color = warning ? LabTheme.UiHazard : LabTheme.UiTextDim;

            if (respiratorButtonText != null)
            {
                respiratorButtonText.text = !state.RespiratorOwned
                    ? LabLocalization.Text("PPE / F6 · MUA · ", "PPE / F6 · BUY · ") + LabSafetySystem.RespiratorPrice
                    : state.RespiratorEquipped
                ? LabLocalization.Text("PPE / F6 · REMOVE", "PPE / F6 · REMOVE")
                        : LabLocalization.Text("PPE / F6 · WEAR", "PPE / F6 · WEAR");
            }

            if (gasTrapButtonText != null)
            {
                gasTrapButtonText.text = state.GasTrapConnected
                    ? LabLocalization.Text("GAS TRAP / F7 · DISCONNECT", "GAS TRAP / F7 · DISCONNECT")
                    : LabLocalization.Text("GAS TRAP / F7 · CONNECT", "GAS TRAP / F7 · CONNECT");
            }

            if (safetyText != null)
            {
                safetyText.text = warning
                    ? LabLocalization.Text("WARNING", "WARNING")
                    : LabLocalization.Text("SAFE", "SAFE");
                safetyText.color = warning ? LabTheme.UiHazard : LabTheme.UiSuccess;
            }
        }

        public void SetMission(string title, bool completed)
        {
            missionTitle = title;
            missionCompleted = completed;
            RefreshPinnedMission();
            RefreshMissionBoard();
        }

        private void RefreshPinnedMission()
        {
            if (missionText == null) return;
            if (displayedTitrationSession != null)
            {
                missionText.text = missionCompleted
                    ? LabLocalization.Text("MISSION COMPLETE\n", "MISSION COMPLETE\n") + missionTitle
                    : LabLocalization.Text("PINNED MISSION\n", "PINNED MISSION\n") + missionTitle;
                missionText.color = missionCompleted ? LabTheme.UiSuccess : LabTheme.UiText;
            }
            else
            {
                var guide = ExperimentGuides.Selected;
                if (guide == null)
                {
                    missionText.text = LabLocalization.Text(
                        "PINNED EXPERIMENT\nPress Tab to choose an experiment",
                        "PINNED EXPERIMENT\nPress Tab to choose an experiment");
                }
                else
                {
                    var pinnedText = (guide.title ?? string.Empty) + "\n" + (guide.aim ?? string.Empty);
                    if (string.Equals(guide.mode, "guided", StringComparison.OrdinalIgnoreCase))
                    {
                        pinnedText += LabLocalization.Text(
                            "\n\nGuided only: read the procedure (Tab)",
                            "\n\nGuided only: read the procedure (Tab)");
                    }
                    missionText.text = LabLocalization.Text("PINNED EXPERIMENT\n", "PINNED EXPERIMENT\n")
                        + pinnedText;
                    missionText.color = LabTheme.UiText;
                }
            }
            missionText.transform.parent.gameObject.SetActive(true);
        }

        public void ToggleMissionBoard()
        {
            if (DesktopLabGame.StudentMode)
            {
                if (ExperimentsVisible) CloseExperimentsPanel();
                else ShowExperimentsPanel();
                return;
            }

            if (missionBoard != null)
            {
                missionBoard.SetActive(!missionBoard.activeSelf);
                if (game != null && game.AudioSystem != null)
                {
                    game.AudioSystem.PlayUiClick();
                }
            }
        }

        public void ShowExperimentsPanel()
        {
            if (experimentsPanel == null) return;
            experimentPreviousCursorLocked = Cursor.lockState == CursorLockMode.Locked;
            var eventSystem = EventSystem.current;
            experimentPreviousSelection = eventSystem == null ? null : eventSystem.currentSelectedGameObject;
            experimentsPanel.SetActive(true);

            var guides = ExperimentGuides.All;
            highlightedExperimentIndex = 0;
            if (ExperimentGuides.Selected != null)
            {
                for (var index = 0; index < guides.Length; index++)
                {
                    if (guides[index] == ExperimentGuides.Selected
                        || string.Equals(guides[index].id, ExperimentGuides.Selected.id, StringComparison.Ordinal))
                    {
                        highlightedExperimentIndex = index;
                        break;
                    }
                }
            }

            if (experimentEntryButtons.Count > 0)
            {
                HighlightExperiment(highlightedExperimentIndex);
            }
            else if (experimentGuideText != null)
            {
                experimentGuideText.text = LabLocalization.Text(
                    "No experiment guides are available.", "No experiment guides are available.");
            }

            if (game != null && game.Player != null)
            {
                game.Player.SetCursorLocked(false);
            }
            if (EventSystem.current != null && experimentEntryButtons.Count > 0)
            {
                EventSystem.current.SetSelectedGameObject(experimentEntryButtons[highlightedExperimentIndex].gameObject);
            }
        }

        public void CloseExperimentsPanel()
        {
            if (!ExperimentsVisible) return;
            experimentsPanel.SetActive(false);
            if (game != null && game.Player != null)
            {
                game.Player.SetCursorLocked(experimentPreviousCursorLocked);
            }
            if (EventSystem.current != null)
            {
                if (experimentPreviousSelection != null && experimentPreviousSelection.activeInHierarchy)
                {
                    EventSystem.current.SetSelectedGameObject(experimentPreviousSelection);
                }
                else
                {
                    EventSystem.current.SetSelectedGameObject(null);
                }
            }
            experimentPreviousSelection = null;
        }

        private void HighlightExperiment(int index)
        {
            var guides = ExperimentGuides.All;
            if (index < 0 || index >= guides.Length) return;
            highlightedExperimentIndex = index;
            for (var entryIndex = 0; entryIndex < experimentEntryButtons.Count; entryIndex++)
            {
                var button = experimentEntryButtons[entryIndex];
                var image = button.GetComponent<Image>();
                image.color = entryIndex == index ? LabTheme.UiButtonPrimary : LabTheme.UiButton;
            }

            RefreshExperimentGuide(guides[index]);
            if (experimentListScroll != null && guides.Length > 1)
            {
                experimentListScroll.verticalNormalizedPosition = 1f - index / (float)(guides.Length - 1);
            }
            if (EventSystem.current != null && index < experimentEntryButtons.Count)
            {
                EventSystem.current.SetSelectedGameObject(experimentEntryButtons[index].gameObject);
            }
        }

        private void SelectHighlightedExperiment()
        {
            var guides = ExperimentGuides.All;
            if (highlightedExperimentIndex < 0 || highlightedExperimentIndex >= guides.Length) return;
            ExperimentGuides.Selected = guides[highlightedExperimentIndex];
            RefreshPauseExperimentTitle();
            if (DesktopLabGame.StudentMode && game != null)
                SetQuickSelectionLegend(game.QuickChemicalLegend());
            RefreshPinnedMission();
            if (game != null && game.AudioSystem != null)
            {
                game.AudioSystem.PlayUiClick();
            }
            CloseExperimentsPanel();
        }

        private void Update()
        {
            for (var index = 0; index < scrollIndicators.Count; index++)
                scrollIndicators[index].Refresh();
            if (!ExperimentsVisible) return;
            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Q))
            {
                CloseExperimentsPanel();
                return;
            }
            if (Input.GetKeyDown(KeyCode.UpArrow))
            {
                HighlightExperiment(highlightedExperimentIndex - 1);
            }
            else if (Input.GetKeyDown(KeyCode.DownArrow))
            {
                HighlightExperiment(highlightedExperimentIndex + 1);
            }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                SelectHighlightedExperiment();
            }
        }

        public void SetQuickSelection(int slot, string formula)
        {
            activeQuickSlot = slot;
            RefreshQuickSlots();
        }

        public void SetQuickSelectionLegend(string legend)
        {
            activeQuickSlot = -1;
            RefreshQuickSlots();
        }

        public void RefreshQuickSelectionLegend()
        {
            if (DesktopLabGame.StudentMode) RefreshQuickSlots();
        }

        private void RefreshQuickSlots()
        {
            if (game == null) return;
            for (var slot = 0; slot < quickSlotButtons.Length; slot++)
            {
                var button = quickSlotButtons[slot];
                if (button == null) continue;
                var label = button.GetComponentInChildren<Text>();
                if (label != null && game != null)
                {
                    var formula = game.QuickChemicalFormula(slot);
                    var hydrateSeparator = formula.IndexOf('·');
                    if (hydrateSeparator >= 0) formula = formula.Substring(0, hydrateSeparator);
                    label.text = "<size=12>" + (slot + 1) + "</size>  <size=14>" + formula + "</size>";
                }
                var selected = slot == activeQuickSlot;
                var image = button.GetComponent<Image>();
                if (image != null) image.color = selected
                    ? new Color(0.22f, 0.16f, 0.08f, 0.90f)
                    : new Color(0.035f, 0.055f, 0.07f, 0.55f);
                var outline = button.GetComponent<Outline>();
                if (outline != null) outline.effectColor = selected
                    ? new Color(0.98f, 0.70f, 0.24f, 0.95f)
                    : new Color(0.91f, 0.66f, 0.25f, 0.30f);
                if (label != null)
                {
                    label.resizeTextForBestFit = true;
                    label.resizeTextMinSize = 14;
                    label.resizeTextMaxSize = 15;
                    label.horizontalOverflow = HorizontalWrapMode.Wrap;
                    label.verticalOverflow = VerticalWrapMode.Truncate;
                }
            }
        }

        public void SetDilutionVolume(double millilitres)
        {
            var label = "DILUTE " + millilitres.ToString("0") + " mL";
            SetButtonLabel("Inspector Dilute Button", label, label);
            SetButtonLabel("Touch Dilute Button", "F8 · " + label, "F8 · " + label);
            if (secondaryControlsText != null) UpdateSecondaryControls();
        }

        private void RefreshMissionBoard()
        {
            if (missionBoardText == null) return;
            missionBoardText.text = LabLocalization.Text("CURRENT MISSION", "CURRENT MISSION")
                + "\n\n" + missionTitle + "\n\n"
                + (missionCompleted
                    ? LabLocalization.Text("Complete. Collect the product and wash the vessel.",
                        "Complete. Collect the product and clean the vessel.")
                    : LabLocalization.Text("1  Select or pick up CuSO₄·5H₂O and NaOH\n"
                        + "2  Stage each sample on the tray with E\n"
                        + "3  Aim at the vessel and press F or E to load\n"
                        + "4  Heat with R if the conditions require it",
                        "1  Select or pick up CuSO₄·5H₂O and NaOH\n"
                        + "2  Stage each sample on the tray with E\n"
                        + "3  Aim at the vessel; press F or E to load\n"
                        + "4  Heat with R if conditions require"))
                + "\n\n" + LabLocalization.Text("QUICK SAMPLES", "QUICK SAMPLES")
                + "\n" + (game == null ? string.Empty : game.QuickChemicalLegend())
                + "\n\n" + LabLocalization.Text("Tab / Q  Close board", "Tab / Q  Close board");
        }

        public void SetInteractionPrompt(string prompt, bool aimingAtVessel = false)
        {
            if (promptText == null)
            {
                return;
            }
            promptText.text = prompt;
            promptText.transform.parent.gameObject.SetActive(!string.IsNullOrWhiteSpace(prompt));
            if (vesselAimed != aimingAtVessel)
            {
                vesselAimed = aimingAtVessel;
                UpdateSecondaryControls();
            }
        }

        public void SetTitrationDisplay(TitrationSession session, double pH, bool refreshLabels = false)
        {
            displayedDichromateTitration = false;
            var updateLabels = displayedTitrationSession != session || refreshLabels;
            displayedTitrationSession = session;
            displayedTitrationPH = pH;
            RefreshPinnedMission();
            if (updateLabels)
            {
                SetButtonLabel("Touch Collect Button",
                    session == null ? "C  Collect" : "C  Clear",
                    session == null ? "C  Collect" : "C  Clear");
                SetButtonLabel("Inspector Collect Button",
                    session == null ? "COLLECT" : "CLEAR VESSEL",
                    session == null ? "COLLECT" : "CLEAR VESSEL");
                if (vesselAimed)
                {
                    UpdateSecondaryControls();
                }
            }
            if (burettePanel == null || titrationResultPanel == null)
            {
                return;
            }

            var active = session != null;
            var complete = session != null && session.EndpointReached;
            var sulfuricAcid = session != null
                && string.Equals(session.AnalyteChemicalId, "sulfuric-acid", StringComparison.Ordinal);
            var resultRect = titrationResultPanel.GetComponent<RectTransform>();
            resultRect.offsetMin = sulfuricAcid ? new Vector2(-410f, 230f) : new Vector2(-210f, 254f);
            resultRect.offsetMax = sulfuricAcid ? new Vector2(410f, 370f) : new Vector2(210f, 334f);
            titrationResultText.fontSize = sulfuricAcid ? 13 : 15;
            titrationResultText.resizeTextMinSize = sulfuricAcid ? 13 : 15;
            titrationResultText.resizeTextMaxSize = sulfuricAcid ? 13 : 15;
            burettePanel.SetActive(active);
            titrationResultPanel.SetActive(complete);
            if (active)
            {
                buretteText.text = LabLocalization.Text("BURETTE · ", "BURETTE · ")
                    + session.ReadingMl.ToString("0.00") + " mL\npH " + pH.ToString("0.00")
                    + LabLocalization.Text(" · Indicator: ", " · Indicator: ")
                    + LabLocalization.Text(pH >= 8.2d ? "pink" : "colourless", pH >= 8.2d ? "pink" : "colourless");
            }
            if (complete)
            {
                if (string.Equals(session.AnalyteChemicalId, "sulfuric-acid", StringComparison.Ordinal))
                {
                    var dilutedNormality = session.ResultDilutedMolarity * session.AcidEquivalentsPerMole;
                    var originalNormality = session.ResultMolarity * session.AcidEquivalentsPerMole;
                    var trueDilutedNormality = session.TrueAnalyteMolarity / session.DilutionFactor
                        * session.AcidEquivalentsPerMole;
                    var trueOriginalNormality = session.TrueAnalyteMolarity * session.AcidEquivalentsPerMole;
                    titrationResultText.text = LabLocalization.Text("Diluted: ", "Diluted: ")
                        + dilutedNormality.ToString("0.000") + " N · "
                        + LabLocalization.Text("Battery acid: ", "Battery acid: ")
                        + originalNormality.ToString("0.00") + " N (" + session.ResultMolarity.ToString("0.00")
                        + " M) · " + LabLocalization.Text("Strength: ", "Strength: ")
                        + (originalNormality * 49.04d).ToString("0") + " g/L · "
                        + LabLocalization.Text("error ", "error ") + session.PercentError.ToString("0.0") + "%\n"
                        + LabLocalization.Text("True values: ", "True values: ")
                        + trueDilutedNormality.ToString("0.000") + " N diluted · "
                        + trueOriginalNormality.ToString("0.00") + " N (" + session.TrueAnalyteMolarity.ToString("0.00")
                        + " M) · " + (trueOriginalNormality * 49.04d).ToString("0") + " g/L";
                }
                else
                {
                    titrationResultText.text = LabLocalization.Text("Unknown HCl: ", "Unknown HCl: ")
                        + session.ResultMolarity.ToString("0.000") + " M · "
                        + LabLocalization.Text("error ", "error ") + session.PercentError.ToString("0.0") + "%\n"
                        + LabLocalization.Text("True molarity: ", "True molarity: ")
                        + session.TrueAnalyteMolarity.ToString("0.000") + " M";
                }
            }
        }

        public void SetDichromateDisplay(bool active, double readingMl, bool endpoint,
            double resultNormality, double trueNormality, double errorPercent)
        {
            displayedDichromateTitration = active;
            displayedDichromateReadingMl = readingMl;
            displayedDichromateEndpoint = endpoint;
            displayedDichromateResultNormality = resultNormality;
            displayedDichromateTrueNormality = trueNormality;
            displayedDichromateError = errorPercent;
            if (burettePanel == null || titrationResultPanel == null) return;

            burettePanel.SetActive(active);
            titrationResultPanel.SetActive(active && endpoint);
            if (active)
            {
                buretteText.text = LabLocalization.Text("DICHROMATE · ", "DICHROMATE · ")
                    + readingMl.ToString("0.00") + " mL\n"
                    + LabLocalization.Text("Indicator: ", "Indicator: ")
                    + LabLocalization.Text(endpoint ? "blue-violet" : "pale green", endpoint ? "blue-violet" : "pale green");
            }
            if (endpoint)
            {
                titrationResultText.text = "Fe²+: " + resultNormality.ToString("0.000") + " N · "
                    + (resultNormality * 55.85d).ToString("0.00") + " g/L · error "
                    + errorPercent.ToString("0.0") + "%\nTrue: " + trueNormality.ToString("0.000") + " N";
            }
            SetButtonLabel("Touch Collect Button", active ? "C  CLEAR" : "C  COLLECT", active ? "C  CLEAR" : "C  COLLECT");
            SetButtonLabel("Inspector Collect Button", active ? "CLEAR VESSEL" : "COLLECT", active ? "CLEAR VESSEL" : "COLLECT");
            if (vesselAimed) UpdateSecondaryControls();
        }

        public void SetConductometricDisplay(ConductometricSession session, bool refreshGraph = false)
        {
            var sessionChanged = displayedConductometricSession != session;
            if (sessionChanged)
            {
                if (conductometricGraphVisible) RestoreConductometricGraphFocus();
                displayedConductometricSession = session;
                conductometricGraphVisible = false;
                conductometricAnalysisVisible = false;
                UpdateSecondaryControls();
            }
            if (conductometricPanel == null) return;
            conductometricPanel.SetActive(session != null);
            if (conductometricGraphPanel != null)
                conductometricGraphPanel.SetActive(session != null && conductometricGraphVisible);
            if (session == null)
            {
                if (conductometricGraphResult != null) conductometricGraphResult.text = string.Empty;
                if (conductometricAnalyseButton != null) conductometricAnalyseButton.gameObject.SetActive(false);
                if (conductometricGraphDrawings != null)
                    for (var index = conductometricGraphDrawings.childCount - 1; index >= 0; index--)
                        Destroy(conductometricGraphDrawings.GetChild(index).gameObject);
                return;
            }

            conductometricText.text = LabLocalization.Text("BURETTE · ", "BURETTE · ")
                + session.ReadingMl.ToString("0.00") + " mL\n"
                + LabLocalization.Text("CONDUCTANCE · ", "CONDUCTANCE · ")
                + session.MeterReadingMilliSiemens.ToString("0.00") + " mS\n"
                + LabLocalization.Text("pH (model) · ", "pH (model) · ")
                + session.DisplayedPh.ToString("0.00") + "\n"
                + LabLocalization.Text("RECORDED POINTS · ", "RECORDED POINTS · ")
                + session.RecordedCount + "\nEnter: record · G: graph · A: analyse · C: clear";
            if (refreshGraph) conductometricAnalysisVisible = false;
            if (conductometricGraphVisible && (sessionChanged || refreshGraph))
            {
                DrawConductometricGraph(session);
            }
        }

        public void ToggleConductometricGraph()
        {
            if (displayedConductometricSession == null || conductometricGraphPanel == null) return;
            conductometricGraphVisible = !conductometricGraphVisible;
            conductometricGraphPanel.SetActive(conductometricGraphVisible);
            if (conductometricGraphVisible)
            {
                conductometricPreviousCursorLocked = Cursor.lockState == CursorLockMode.Locked;
                if (game != null && game.Player != null) game.Player.SetCursorLocked(false);
                DrawConductometricGraph(displayedConductometricSession);
            }
            else RestoreConductometricGraphFocus();
        }

        private void RestoreConductometricGraphFocus()
        {
            if (game != null && game.Player != null)
                game.Player.SetCursorLocked(conductometricPreviousCursorLocked);
        }

        public void SetConductometricAnalysis(
            double equivalenceMl, double acidMolarity, double percentError, double trueMolarity)
        {
            conductometricEquivalenceMl = equivalenceMl;
            conductometricResultMolarity = acidMolarity;
            conductometricResultError = percentError;
            conductometricTrueMolarity = trueMolarity;
            conductometricAnalysisVisible = true;
            if (conductometricGraphVisible && displayedConductometricSession != null)
                DrawConductometricGraph(displayedConductometricSession);
        }

        private void DrawConductometricGraph(ConductometricSession session)
        {
            if (session == null || conductometricGraphDrawings == null) return;
            for (var index = conductometricGraphDrawings.childCount - 1; index >= 0; index--)
                Destroy(conductometricGraphDrawings.GetChild(index).gameObject);

            var volumes = session.RecordedVolumesMl;
            var values = session.RecordedCorrectedMilliSiemens;
            var largestVolume = volumes.Count == 0 ? 0f : (float)volumes[volumes.Count - 1];
            var largestConductance = 0f;
            for (var index = 0; index < values.Count; index++)
                largestConductance = Mathf.Max(largestConductance, (float)values[index]);
            var xMax = RoundGraphMaximum(Mathf.Max(2f, largestVolume + 2f));
            var yMax = RoundGraphMaximum(Mathf.Max(.01f, largestConductance * 1.15f));
            for (var tick = 0; tick < 5; tick++)
            {
                var x = tick * 124f;
                var y = tick * 70f;
                if (conductometricXTicks[tick] != null)
                    conductometricXTicks[tick].text = (xMax * tick / 4f).ToString("0.##");
                if (conductometricYTicks[tick] != null)
                    conductometricYTicks[tick].text = (yMax * tick / 4f).ToString("0.##");
                CreateGraphLine(conductometricGraphDrawings, 0f, y, 620f, y, tick == 0 ? 2f : 1f,
                    tick == 0 ? LabTheme.UiTextDim : new Color(1f, 1f, 1f, .14f), "Conductance Grid");
                CreateGraphLine(conductometricGraphDrawings, x, 0f, x, 280f, tick == 0 ? 2f : 1f,
                    tick == 0 ? LabTheme.UiTextDim : new Color(1f, 1f, 1f, .14f), "Volume Grid");
            }
            for (var index = 1; index < volumes.Count; index++)
            {
                CreateGraphLine(conductometricGraphDrawings,
                    Mathf.Clamp01((float)volumes[index - 1] / xMax) * 620f,
                    Mathf.Clamp01((float)values[index - 1] / yMax) * 280f,
                    Mathf.Clamp01((float)volumes[index] / xMax) * 620f,
                    Mathf.Clamp01((float)values[index] / yMax) * 280f,
                    2f, new Color(.98f, .70f, .24f, .9f), "Conductance Segment");
            }
            for (var index = 0; index < volumes.Count; index++)
            {
                CreateGraphSquare(conductometricGraphDrawings,
                    Mathf.Clamp01((float)volumes[index] / xMax) * 620f,
                    Mathf.Clamp01((float)values[index] / yMax) * 280f,
                    new Color(.98f, .78f, .36f, 1f), "Conductance Point");
            }

            if (conductometricAnalysisVisible)
            {
                var x = Mathf.Clamp01((float)conductometricEquivalenceMl / xMax) * 620f;
                CreateGraphLine(conductometricGraphDrawings, x, 0f, x, 280f, 2f,
                    new Color(.42f, .83f, .98f, .95f), "Equivalence Line");
                conductometricGraphResult.text = LabLocalization.Text("Equivalence: ", "Equivalence: ")
                    + conductometricEquivalenceMl.ToString("0.00") + " mL · "
                    + LabLocalization.Text("Acid: ", "Acid: ") + conductometricResultMolarity.ToString("0.000")
                    + " M · " + LabLocalization.Text("error ", "error ")
                    + conductometricResultError.ToString("0.0") + "%\n"
                    + LabLocalization.Text("True molarity: ", "True molarity: ")
                    + conductometricTrueMolarity.ToString("0.000") + " M";
            }
            else
            {
                conductometricGraphResult.text = string.Empty;
            }

            var ready = session.RecordedCount >= ConductometricSession.MinimumPointsForAnalysis;
            conductometricAnalyseButton.gameObject.SetActive(ready);
            conductometricGraphStatus.text = conductometricAnalysisVisible ? string.Empty : ready
                ? LabLocalization.Text("Ready to analyse", "Ready to analyse")
                : LabLocalization.Text("Record at least 8 points", "Record at least 8 points");
        }

        private static float RoundGraphMaximum(float minimum)
        {
            var tickMinimum = Mathf.Max(.0001f, minimum / 4f);
            var magnitude = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(tickMinimum)));
            var scaled = tickMinimum / magnitude;
            var step = scaled <= 1f ? 1f : scaled <= 2f ? 2f : scaled <= 5f ? 5f : 10f;
            return step * magnitude * 4f;
        }

        private static void CreateGraphLine(
            RectTransform parent, float x1, float y1, float x2, float y2,
            float thickness, Color colour, string name)
        {
            var line = new GameObject(name, typeof(RectTransform), typeof(Image));
            line.transform.SetParent(parent, false);
            var rect = line.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(.5f, .5f);
            var dx = x2 - x1;
            var dy = y2 - y1;
            rect.anchoredPosition = new Vector2((x1 + x2) * .5f, (y1 + y2) * .5f);
            rect.sizeDelta = new Vector2(Mathf.Sqrt(dx * dx + dy * dy), thickness);
            rect.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
            var image = line.GetComponent<Image>();
            image.sprite = GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = colour;
            image.raycastTarget = false;
        }

        private static void CreateGraphSquare(RectTransform parent, float x, float y, Color colour, string name)
        {
            var square = new GameObject(name, typeof(RectTransform), typeof(Image));
            square.transform.SetParent(parent, false);
            var rect = square.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(8f, 8f);
            var image = square.GetComponent<Image>();
            image.sprite = GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = colour;
            image.raycastTarget = false;
        }

        public bool ReactionPresentationVisible
        {
            get { return reactionOverlay != null && reactionOverlay.activeSelf; }
        }

        public void ShowReactionPresentation(ReactionOutcome outcome, LabStation station)
        {
            if (reactionOverlay == null || outcome == null)
            {
                return;
            }

            if (touchControlsRoot != null)
            {
                touchControlsRoot.SetActive(false);
            }
            if (moveTouchZone != null) moveTouchZone.ResetPointer();
            if (lookTouchZone != null) lookTouchZone.ResetPointer();

            reactionTitleText.text = LabLocalization.IsEnglish
                ? "REACTION · " + DesktopLabGame.ZoneLabel(station)
                : outcome.Title + " · " + DesktopLabGame.ZoneLabel(station);
            reactionEquationText.text = string.IsNullOrWhiteSpace(outcome.Equation)
                ? LabLocalization.Text("Equation not identified", "Equation not identified")
                : outcome.Equation;
            reactionDetailsText.text =
                LabLocalization.Text("CONDITIONS  ", "CONDITIONS  ") + LocalizeCondition(outcome) + "\n"
                + LabLocalization.Text("CATALYST  ", "CATALYST  ") + LocalizeCatalyst(outcome.CatalystSummary) + "\n"
                + LabLocalization.Text("OBSERVATION  ", "OBSERVATION  ") + LocalizeObservation(outcome) + "\n"
                + LabLocalization.Text("SPACE / E · SKIP CLOSE-UP", "SPACE / E · SKIP CLOSE-UP");
            reactionOverlay.SetActive(true);
        }

        public void HideReactionPresentation()
        {
            if (reactionOverlay != null)
            {
                reactionOverlay.SetActive(false);
            }

            if (touchControlsRoot != null && !MainMenuVisible && !PauseMenuVisible && !SettingsVisible)
            {
                touchControlsRoot.SetActive(touchControlsEnabled);
            }
        }

        public void SetSelectedChemical(
            ChemicalDefinition chemical,
            float amountGrams,
            SynthesizedBatch batch = null,
            int inventoryCount = 0)
        {
            if (DesktopLabGame.StudentMode) batch = null;
            if (quickSelectionText != null)
                quickSelectionText.text = chemical == null
                    ? LabLocalization.Text("1–9  SELECT SAMPLE", "1–9  SELECT SAMPLE")
                    : chemical.Formula;
            if (DesktopLabGame.StudentMode) RefreshQuickSelectionLegend();
            if (selectedFormulaText == null)
            {
                return;
            }

            if (chemical == null)
            {
                selectedFormulaText.color = LabTheme.UiFormula;
                selectedFormulaText.text = "—";
                selectedNameText.text = LabLocalization.Text("No sample in hand", "No sample in hand");
                selectedDetailsText.text = DesktopLabGame.StudentMode
                    ? LabLocalization.Text(
                        "Go to chemical storage, aim at a bottle, and press E.",
                        "Go to chemical storage, aim at a bottle and press E.")
                    :
                    LabLocalization.Text(
                        "Go to chemical storage, aim at a bottle, and press E.\n\n"
                        + "SYNTHESIZED INVENTORY\n" + inventoryCount
                        + " batch(es) · press I to select a saved batch.",
                        "Go to chemical storage, aim at a bottle and press E.\n\n"
                        + "SYNTHESIZED INVENTORY\n" + inventoryCount
                        + " batch(es) · press I to select a saved batch.");
                ResetInspectorScroll(selectedDetailsScroll);
                return;
            }

            selectedFormulaText.color = LabTheme.UiFormula;
            selectedFormulaText.text = chemical.Formula;
            selectedNameText.text = DisplaySynthesizedText(chemical.Name) + " · " + chemical.PhaseLabel;
            selectedDetailsText.text =
                LabLocalization.Text("AMOUNT\n", "AMOUNT\n")
                + amountGrams.ToString("0.#") + LabLocalization.Text(
                    DesktopLabGame.StudentMode ? " g  ·  , / . adjust · Shift = 0.1 g\n\n" : " g  ·  [ / ] to adjust\n\n",
                    DesktopLabGame.StudentMode ? " g  ·  , / . adjust · Shift = 0.1 g\n\n" : " g  ·  [ / ] to adjust\n\n")
                + LabLocalization.Text("CLASS\n", "CLASS\n") + DisplayFamily(chemical.FamilyLabel) + "\n\n"
                + LabLocalization.Text("MOLAR MASS\n", "MOLAR MASS\n") + chemical.MolarMass.ToString("0.000") + " g/mol\n\n"
                + LabLocalization.Text("DENSITY\n", "DENSITY\n") + chemical.Density + "\n\n"
                + LabLocalization.Text("MELTING POINT\n", "MELTING POINT\n") + chemical.MeltingPoint + "\n\n"
                + LabLocalization.Text("BOILING / DECOMPOSITION\n", "BOILING / DECOMPOSITION\n") + chemical.BoilingPoint + "\n\n"
                + LabLocalization.Text("APPEARANCE\n", "APPEARANCE\n") + DisplaySynthesizedText(chemical.Appearance) + "\n\n"
                + LabLocalization.Text("SOLUBILITY\n", "SOLUBILITY\n") + chemical.Solubility + "\n\n"
                + LabLocalization.Text("REACTIVITY\n", "REACTIVITY\n") + chemical.ReactivitySummary + "\n\n"
                + LabLocalization.Text("HAZARDS\n", "HAZARDS\n") + chemical.Hazards + "\n\n"
                + LabLocalization.Text("HANDLING\n", "HANDLING\n") + chemical.Handling + "\n\n"
                + LabLocalization.Text("USE\n", "USE\n") + chemical.Use
                + (DesktopLabGame.StudentMode ? string.Empty
                    : LabLocalization.Text("\n\nSYNTHESIZED INVENTORY\n", "\n\nSYNTHESIZED INVENTORY\n")
                      + (batch == null
                          ? inventoryCount + LabLocalization.Text(
                              " batch(es) · press I to select a saved batch.",
                              " batch(es) · press I to select a saved batch.")
                          : LabLocalization.Text("Batch ", "Batch ")
                            + batch.BatchId.Substring(0, Mathf.Min(8, batch.BatchId.Length))
                            + LabLocalization.Text(" · remaining ", " · remaining ") + batch.AvailableGrams.ToString("0.000") + " g"
                            + LabLocalization.Text(" · purity ", " · purity ") + (batch.PurityFraction * 100f).ToString("0.0") + "%\n"
                            + LabLocalization.Text("Source: ", "Source: ") + batch.SourceEquation));
            ResetInspectorScroll(selectedDetailsScroll);
        }

        private static string DisplaySynthesizedText(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            const string productPrefix = "Sản phẩm điều chế";
            if (value.StartsWith(productPrefix, StringComparison.Ordinal))
                return "Synthesized product" + value.Substring(productPrefix.Length);
            if (string.Equals(value, "Khí vừa điều chế", StringComparison.Ordinal))
                return "Newly synthesized gas";
            return value;
        }

        public void SetSelectedElement(PeriodicElementDefinition element)
        {
            if (selectedFormulaText == null || element == null)
            {
                return;
            }

            selectedFormulaText.color = LabTheme.UiFormula;
            selectedFormulaText.text = element.AtomicNumber + "  " + element.Symbol;
            selectedNameText.text = element.Name + " · " + element.CategoryLabel;
            selectedDetailsText.text =
                LabLocalization.Text("ATOMIC MASS\n", "ATOMIC MASS\n") + element.AtomicMass.ToString("0.###") + " u\n\n"
                + LabLocalization.Text("PERIOD / GROUP\n", "PERIOD / GROUP\n") + element.Period + " / "
                + (element.Group <= 0 ? LabLocalization.Text("actinide", "actinide") : element.Group.ToString()) + "\n\n"
                + LabLocalization.Text("ELECTRON CONFIGURATION\n", "ELECTRON CONFIGURATION\n") + element.ElectronConfiguration + "\n\n"
                + LabLocalization.Text("PHASE · 25 °C\n", "PHASE · 25 °C\n") + element.Phase + "\n\n"
                + LabLocalization.Text("APPEARANCE / COLOUR\n", "APPEARANCE / COLOUR\n") + element.Appearance + "\n\n"
                + LabLocalization.Text("DENSITY\n", "DENSITY\n") + element.Density + "\n\n"
                + LabLocalization.Text("MELTING POINT\n", "MELTING POINT\n") + element.MeltingPoint + "\n\n"
                + LabLocalization.Text("BOILING / SUBLIMATION\n", "BOILING / SUBLIMATION\n") + element.BoilingPoint + "\n\n"
                + LabLocalization.Text("COMMON OXIDATION STATES\n", "COMMON OXIDATION STATES\n") + element.OxidationStates + "\n\n"
                + LabLocalization.Text("CHEMICAL PROPERTIES\n", "CHEMICAL PROPERTIES\n") + element.ChemicalProperties + "\n\n"
                + LabLocalization.Text("OCCURRENCE\n", "OCCURRENCE\n") + element.Occurrence;
            ResetInspectorScroll(selectedDetailsScroll);
            ShowChemicalSection();
        }

        public void SetVessel(
            IReadOnlyList<VesselAddition> additions,
            ReactionOutcome outcome,
            LabStation station,
            bool titration = false,
            bool conductometric = false)
        {
            if (vesselTitleText == null || outcome == null)
            {
                return;
            }

            vesselTitleText.text = conductometric
                ? LabLocalization.Text("CONDUCTOMETRIC TITRATION", "CONDUCTOMETRIC TITRATION")
                : titration
                ? LabLocalization.Text("HCl TITRATION", "HCl TITRATION")
                : LabLocalization.IsEnglish
                    ? LocalizeReactionStatus(outcome.Status)
                    : outcome.Title;
            if (!titration && outcome.ProductCollected)
                vesselTitleText.text = LabLocalization.Text("Collected · cleanup required", "Collected · cleanup required");
            vesselEquationText.text = conductometric
                ? LabLocalization.Text("ACID TITRATION WITH NaOH", "ACID TITRATION WITH NaOH")
                : titration
                ? LabLocalization.Text("HCl TITRATION WITH NaOH", "HCl TITRATION WITH NaOH")
                : outcome.Equation;

            var builder = new StringBuilder();
            if (outcome.ReactionCommitted && !titration && !conductometric)
            {
                builder.Append(LabLocalization.Text("REACTION COMMITTED · NO REPLAY\n", "REACTION COMMITTED · NO REPLAY\n"));
                builder.Append(outcome.ProductCollected
                    ? LabLocalization.Text("Use the sink before another experiment.\n", "Use the sink before another experiment.\n")
                    : LabLocalization.Text("Collect once, then clean up.\n", "Collect once, then clean up.\n"));
                builder.Append(LabLocalization.Text("Recorded inputs: ", "Recorded inputs: "));
                builder.Append(outcome.RecordedInputGrams.ToString("0.000"));
                builder.Append(LabLocalization.Text(" g · Collected: ", " g · Collected: "));
                builder.Append(outcome.CollectedProductGrams.ToString("0.000"));
                builder.Append(LabLocalization.Text(" g\nDifference: ", " g\nDifference: "));
                builder.Append(outcome.UnallocatedInputGrams.ToString("0.000"));
                builder.Append(LabLocalization.Text(" g (solvent/byproducts not modelled).\n\n", " g (solvent/byproducts not modelled).\n\n"));
            }
            builder.Append(LabLocalization.Text("LOCATION\n", "LOCATION\n"));
            builder.Append(DesktopLabGame.ZoneLabel(station));
            builder.Append(outcome.ReactionCommitted && !titration && !conductometric
                ? LabLocalization.Text("\n\nRECORDED INPUTS\n", "\n\nRECORDED INPUTS\n")
                : LabLocalization.Text("\n\nCONTENTS\n", "\n\nCONTENTS\n"));
            if (additions == null || additions.Count == 0)
            {
                builder.Append(LabLocalization.Text(
                    "Clean vessel — no chemicals loaded",
                    "Clean vessel — no chemical loaded"));
            }
            else
            {
                for (var index = 0; index < additions.Count; index++)
                {
                    var addition = additions[index];
                    var definition = RuntimeChemicalRegistry.GetChemical(addition.ChemicalId);
                    builder.Append(index + 1);
                    builder.Append(". ");
                    builder.Append(definition == null ? addition.ChemicalId : definition.Formula);
                    builder.Append("  ");
                    builder.Append(addition.Grams.ToString("0.#"));
                    builder.Append(" g");
                    if (definition != null)
                    {
                        builder.Append("  ·  ");
                        builder.Append((addition.Grams / definition.MolarMass).ToString("0.0000"));
                        builder.Append(" mol");
                    }

                    builder.Append('\n');
                }
            }

            builder.Append(LabLocalization.Text("\nCURRENT CONDITIONS\n", "\nCURRENT CONDITIONS\n"));
            builder.Append(LocalizeCondition(outcome));
            builder.Append(LabLocalization.Text("\nCATALYST\n", "\nCATALYST\n"));
            builder.Append(LocalizeCatalyst(outcome.CatalystSummary));

            if (titration || conductometric)
            {
                builder.Append(conductometric
                    ? LabLocalization.Text("\n\nCONDUCTOMETRIC TITRATION\nEnter records · G opens graph · C clears.",
                        "\n\nCONDUCTOMETRIC TITRATION\nEnter records · G opens graph · C clears.")
                    : LabLocalization.Text("\n\nTITRATION VESSEL\nPress C to clear the vessel; there is no product to collect.",
                        "\n\nTITRATION VESSEL\nPress C to clear; no product is available to collect."));
            }
            else if (outcome.Status == ReactionStatus.Reaction)
            {
                var limiting = RuntimeChemicalRegistry.GetChemical(outcome.LimitingChemicalId);
                builder.Append(LabLocalization.Text("\nSIMULATION SOURCE\n", "\nSIMULATION SOURCE\n"));
                builder.Append(outcome.GeneratedByRule
                    ? LabLocalization.Text("Inference rule · ", "Inference rule · ") + outcome.RuleFamily
                    : LabLocalization.Text("Reviewed reference reaction", "Reviewed reference reaction"));
                if (outcome.IsRedox)
                {
                    builder.Append(LabLocalization.Text("\n\nREDOX\n", "\n\nREDOX\n"));
                    builder.Append(outcome.ElectronTransferCount);
                    builder.Append(LabLocalization.Text(
                        " e⁻ transferred after balancing the two half-reactions",
                        " e⁻ transferred after balancing both half-reactions"));
                }

                builder.Append(LabLocalization.Text("\n\nESTIMATED KINETICS\n", "\n\nESTIMATED KINETICS\n"));
                builder.Append(outcome.RateClass);
                builder.Append(LabLocalization.Text(" · multiplier ", " · multiplier "));
                builder.Append(outcome.RateMultiplier.ToString("0.00"));
                builder.Append("× · ");
                builder.Append(outcome.EstimatedCompletionSeconds.ToString("0.0"));
                builder.Append(" s");
                if (outcome.GeneratedByRule)
                {
                    builder.Append(LabLocalization.Text("\n\nPRODUCT CONFIDENCE\n", "\n\nPRODUCT CONFIDENCE\n"));
                    builder.Append(outcome.ProductConfidence);
                    builder.Append(LabLocalization.Text("\n\nESTIMATION BASIS\n", "\n\nESTIMATION BASIS\n"));
                    builder.Append(outcome.GeneratedPropertyBasis);
                    if (outcome.ProductHazards != ChemicalHazardFlags.None)
                    {
                        builder.Append(LabLocalization.Text("\n\nPRODUCT HAZARD FLAGS\n", "\n\nPRODUCT HAZARD FLAGS\n"));
                        builder.Append(outcome.ProductHazards);
                    }
                }

                builder.Append(LabLocalization.Text("\n\nLIMITING REAGENT\n", "\n\nLIMITING REAGENT\n"));
                builder.Append(limiting == null ? "—" : limiting.Formula);
                builder.Append(LabLocalization.Text("\n\nTHEORETICAL YIELD\n", "\n\nTHEORETICAL YIELD\n"));
                builder.Append(outcome.TheoreticalProductGrams.ToString("0.000"));
                builder.Append(LabLocalization.Text(" g\n\nESTIMATED RECOVERY\n", " g\n\nESTIMATED RECOVERY\n"));
                builder.Append(outcome.EstimatedProductGrams.ToString("0.000"));
                builder.Append(LabLocalization.Text(" g\n\nBATCH PURITY\n", " g\n\nBATCH PURITY\n"));
                builder.Append((outcome.ProductPurity * 100f).ToString("0.0"));
                builder.Append(LabLocalization.Text("%\n\nCOLLECT PRODUCT\n", "%\n\nCOLLECT PRODUCT\n"));
                builder.Append(outcome.ProductCollected ? LabLocalization.Text("Already collected; cleanup required.", "Already collected; cleanup required.") : outcome.Effect == ReactionEffect.Gas
                    ? LabLocalization.Text(
                        "C · requires the spectroscopy bay and connected gas trap",
                        "C · requires the spectroscopy bay + connected gas trap")
                    : LabLocalization.Text(
                        "C or press E at the vessel with empty hands",
                        "C or press E at the vessel with empty hands"));
                builder.Append(LabLocalization.Text("\n\nOBSERVATION\n", "\n\nOBSERVATION\n"));
                builder.Append(LocalizeObservation(outcome));
                if (outcome.Hazard != null)
                {
                    builder.Append(LabLocalization.Text("\n\nHAZARDOUS GAS / VAPOUR\n", "\n\nHAZARDOUS GAS / VAPOUR\n"));
                    builder.Append(outcome.Hazard.Formula);
                    builder.Append(" · ");
                    builder.Append(outcome.Hazard.Severity);
                    builder.Append("\n");
                    builder.Append(outcome.Hazard.Warning);
                }
            }
            else
            {
                builder.Append(LabLocalization.Text("\n\nSTATUS\n", "\n\nSTATUS\n"));
                builder.Append(LocalizeObservation(outcome));
            }

            if (!DesktopLabGame.StudentMode)
            {
                builder.Append("\n\nSAFETY / HANDLING\n");
                builder.Append(outcome.Safety);
            }
            vesselDetailsText.text = builder.ToString();
        }

        public void ShowChemicalSection()
        {
            if (selectedSection != null)
            {
                selectedSection.SetActive(true);
            }

            if (vesselSection != null)
            {
                vesselSection.SetActive(false);
            }
        }

        public void ShowVesselSection()
        {
            if (selectedSection != null)
            {
                selectedSection.SetActive(false);
            }

            if (vesselSection != null)
            {
                vesselSection.SetActive(true);
            }
        }

        public void SetInspectorVisible(bool visible, bool immediate = false)
        {
            if (visible != inspectorVisible)
            {
                if (visible)
                {
                    inspectorPreviousSelection = EventSystem.current == null
                        ? null : EventSystem.current.currentSelectedGameObject;
                    if (game != null && game.Player != null) game.Player.SetCursorLocked(false);
                }
                else
                {
                    if (game != null && game.Player != null)
                        game.Player.SetCursorLocked(!touchControlsEnabled);
                    if (EventSystem.current != null)
                        EventSystem.current.SetSelectedGameObject(inspectorPreviousSelection != null
                            && inspectorPreviousSelection.activeInHierarchy ? inspectorPreviousSelection : null);
                    inspectorPreviousSelection = null;
                }
            }
            inspectorVisible = visible;
            if (touchRightActions != null) touchRightActions.SetActive(!visible);
            if (inspectorGroup == null || inspectorRect == null)
            {
                return;
            }

            if (inspectorAnimation != null)
            {
                StopCoroutine(inspectorAnimation);
            }

            if (immediate || LabAccessibility.ReducedMotion)
            {
                inspectorGroup.alpha = visible ? 1f : 0f;
                inspectorGroup.interactable = visible;
                inspectorGroup.blocksRaycasts = visible;
                inspectorRect.anchoredPosition = new Vector2(visible ? 0f : 36f, 0f);
                inspectorPanel.SetActive(visible);
                return;
            }

            inspectorAnimation = StartCoroutine(AnimateInspector(visible));
        }

        public void ScrollInspector(float direction)
        {
            var scroll = selectedSection != null && selectedSection.activeSelf
                ? selectedDetailsScroll : vesselDetailsScroll;
            if (scroll != null)
                scroll.verticalNormalizedPosition = Mathf.Clamp01(
                    scroll.verticalNormalizedPosition + direction * 0.12f);
        }

        public void SetPaused(bool paused)
        {
            if (!paused)
            {
                HideMenus();
                return;
            }

            ShowPauseMenu();
        }

        public void ShowMainMenu()
        {
            SetMenuState(true, false, false);
            settingsReturnToMainMenu = true;
            if (mainMenuStartButton != null)
            {
                mainMenuStartButton.Select();
            }
        }

        public void ShowPauseMenu()
        {
            RefreshPauseExperimentTitle();
            SetMenuState(false, true, false);
            settingsReturnToMainMenu = false;
            if (resumeButton != null)
            {
                resumeButton.Select();
            }
        }

        private void RefreshPauseExperimentTitle()
        {
            var title = ExperimentGuides.Selected == null
                ? "None" : (ExperimentGuides.Selected.title ?? "None");
            SetNamedText("Pause Copy Left",
                "CURRENT EXPERIMENT: " + title
                + "\n\nMOVE  WASD\nLOOK  Mouse\nZOOM  Z / wheel\nSELECT CHEMICAL  1–9\nTAKE / STAGE  E\nLOAD INTO VESSEL  F\nPUT AWAY  Backspace\nMASS  [ ]",
                "CURRENT EXPERIMENT: " + title
                + "\n\nMOVE  WASD\nLOOK  Mouse\nZOOM  Z / wheel\nSELECT CHEMICAL  1–9\nTAKE / STAGE  E\nLOAD INTO VESSEL  F\nPUT AWAY  Backspace\nMASS  [ ]");
        }

        public void ShowSettingsFromMainMenu()
        {
            settingsReturnToMainMenu = true;
            ShowSettings();
        }

        public void ShowSettingsFromPauseMenu()
        {
            settingsReturnToMainMenu = false;
            ShowSettings();
        }

        public void ReturnFromSettings()
        {
            if (settingsReturnToMainMenu)
            {
                ShowMainMenu();
            }
            else
            {
                ShowPauseMenu();
            }
        }

        public void HideMenus()
        {
            SetMenuState(false, false, false);
        }

        public void RefreshLanguage()
        {
            DisplayLanguage = LabLocalization.Current;
            SetNamedText("Pause Title", "PRACTICAL PAUSED", "PRACTICAL PAUSED");
            var selectedExperimentTitle = ExperimentGuides.Selected == null
                ? "None" : (ExperimentGuides.Selected.title ?? "None");
            SetNamedText("Pause Copy Left",
                "CURRENT EXPERIMENT: " + selectedExperimentTitle
                + "\n\nMOVE  WASD\nLOOK  Mouse\nZOOM  Z / wheel\nSELECT CHEMICAL  1–9\nTAKE / STAGE  E\nLOAD INTO VESSEL  F\nPUT AWAY  Backspace\nMASS  [ ]",
                "CURRENT EXPERIMENT: " + selectedExperimentTitle
                + "\n\nMOVE  WASD\nLOOK  Mouse\nZOOM  Z / wheel\nSELECT CHEMICAL  1–9\nTAKE / STAGE  E\nLOAD INTO VESSEL  F\nPUT AWAY  Backspace\nMASS  [ ]");
            SetNamedText("Pause Copy Right",
                "HEAT  R / PgUp\nCOOL  PgDn\nDILUTE  F8\nCOLLECT / CLEAR  C\nINSPECT  V · scroll · V/Esc close\nEXPERIMENTS  Tab / Q\nTITRATION  N start, T dispense\nAUDIO  F9\nREDUCED MOTION  F10\nPAUSE  Esc",
                "HEAT  R / PgUp\nCOOL  PgDn\nDILUTE  F8\nCOLLECT / CLEAR  C\nINSPECT  V · scroll · V/Esc close\nEXPERIMENTS  Tab / Q\nTITRATION  N start, T dispense\nAUDIO  F9\nREDUCED MOTION  F10\nPAUSE  Esc");
            SetNamedText("Main Menu Eyebrow", "CHEMISTRY SIMULATION · 3D LABORATORY", "CHEMISTRY SIMULATION · 3D LABORATORY");
            SetNamedText(
                "Main Menu Copy",
                "Freely explore chemicals, reaction conditions and laboratory safety.\n\n"
                + "STARTER MISSION\n"
                + "Take CuSO₄·5H₂O and NaOH, stage each sample on the vessel tray, then load them to form blue Cu(OH)₂.",
                "Freely explore chemicals, reaction conditions and laboratory safety.\n\n"
                + "STARTER MISSION\n"
                + "Take CuSO₄·5H₂O and NaOH, stage each sample on the vessel tray, then load them to form blue Cu(OH)₂.");
            if (DesktopLabGame.StudentMode)
            {
                var studentMenuCopy = "Freely explore chemicals, reaction conditions and laboratory safety.\n\n"
                    + "STARTER MISSION\nChoose an experiment to begin.";
                SetNamedText("Main Menu Copy", studentMenuCopy, studentMenuCopy);
            }
            SetNamedText("Settings Title", "SETTINGS", "SETTINGS");
            SetNamedText(
                "Settings Copy",
                "Changes are saved automatically for the next session.",
                "Changes are saved automatically for the next session.");
            SetNamedText(
                "Movement Controls",
                "WASD MOVE   1–9 SAMPLE   E TAKE/STAGE   F LOAD/TRAP   R HEAT   TAB/Q MISSIONS   Z/SCROLL ZOOM",
                "WASD MOVE   1–9 SAMPLE   E TAKE/STAGE   F LOAD/TRAP   R HEAT   TAB/Q MISSIONS   Z/SCROLL ZOOM");
            UpdateSecondaryControls();
            if (quickSelectionText != null && (quickSelectionText.text.Contains("CHỌN MẪU")
                || quickSelectionText.text.Contains("SELECT SAMPLE")))
                quickSelectionText.text = LabLocalization.Text("1–9  SELECT SAMPLE", "1–9  SELECT SAMPLE");
            RefreshMissionBoard();
            SetButtonLabel("Help Button", "GUIDE · ESC", "GUIDE · ESC");
            SetButtonLabel("Resume Button", "RESUME", "RESUME");
            SetButtonLabel("Pause Experiments Button", "EXPERIMENTS", "EXPERIMENTS");
            SetButtonLabel("Settings Button", "SETTINGS", "SETTINGS");
            SetButtonLabel("Back To Main Menu Button", "BACK TO MAIN MENU", "BACK TO MAIN MENU");
            SetButtonLabel("Start Game Button", "START / CONTINUE", "START / CONTINUE");
            SetButtonLabel("Main Menu Experiments Button", "EXPERIMENTS", "EXPERIMENTS");
            SetButtonLabel("Main Menu Settings Button", "SETTINGS", "SETTINGS");
            SetButtonLabel("Main Menu Quit Button", "QUIT TO DESKTOP", "QUIT TO DESKTOP");
            SetButtonLabel("Settings Back Button", "BACK", "BACK");
            SetButtonLabel("Reaction Skip Button", "SKIP", "SKIP");
            SetButtonLabel("Touch Interact Button", "E  Interact", "E  Interact");
            SetButtonLabel("Touch Inspect Button", "V  Inspect", "V  Inspect");
            SetButtonLabel("Touch Put Away Button", "BS  Put Away", "BS  Put Away");
            SetNamedText("Inspector Title", "ANALYSIS · V TO CLOSE", "ANALYSIS · V TO CLOSE");
            SetButtonLabel("Touch Pause Button", "ESC  Pause", "ESC  Pause");
            SetButtonLabel("Touch Amount Minus Button", "[  -1 g", "[  -1 g");
            SetButtonLabel("Touch Amount Plus Button", "]  +1 g", "]  +1 g");
            SetButtonLabel("Touch Heat Button", "PG↑  Heat +", "PG↑  Heat +");
            SetButtonLabel("Touch Cool Button", "PG↓  Cool -", "PG↓  Cool -");
            SetButtonLabel("Touch Dilute Button", "F8 · DILUTE " + game.SelectedDilutionMillilitres.ToString("0") + " mL",
                "F8 · DILUTE " + game.SelectedDilutionMillilitres.ToString("0") + " mL");
            SetButtonLabel("Touch Collect Button", "C  Collect", "C  Collect");
            SetButtonLabel("Touch Inventory Button", "I · STOCK", "I · STOCK");
            if (touchInventoryButton != null) touchInventoryButton.gameObject.SetActive(!DesktopLabGame.StudentMode);
            SetButtonLabel("Inspector Close Button", "CLOSE · V", "CLOSE · V");
            SetButtonLabel("Inspector Heat Button", "+25°C", "+25°C");
            SetButtonLabel("Inspector Cool Button", "-25°C", "-25°C");
            SetButtonLabel("Inspector Dilute Button", "DILUTE " + game.SelectedDilutionMillilitres.ToString("0") + " mL",
                "DILUTE " + game.SelectedDilutionMillilitres.ToString("0") + " mL");
            SetButtonLabel("Inspector Collect Button", "COLLECT", "COLLECT");
            SetButtonLabel("Inspector Put Away Button", "PUT AWAY", "PUT AWAY");
            SetButtonLabel("Inspector Inventory Button", "BATCH", "BATCH");
            if (inspectorInventoryButton != null) inspectorInventoryButton.gameObject.SetActive(!DesktopLabGame.StudentMode);
            if (languageButtonText != null)
            {
                languageButtonText.text = LabLocalization.IsEnglish
                    ? "LANGUAGE · ENGLISH"
                    : "LANGUAGE · ENGLISH";
            }
            if (displayedDichromateTitration)
                SetDichromateDisplay(true, displayedDichromateReadingMl, displayedDichromateEndpoint,
                    displayedDichromateResultNormality, displayedDichromateTrueNormality, displayedDichromateError);
            else SetTitrationDisplay(displayedTitrationSession, displayedTitrationPH, true);
        }

        public void SetAccessibilityState(bool reducedMotion)
        {
            if (accessibilityText != null)
            {
                accessibilityText.text = reducedMotion
                    ? LabLocalization.Text("F10 · REDUCED MOTION", "F10 · REDUCED MOTION")
                    : LabLocalization.Text("F10 · FULL MOTION", "F10 · FULL MOTION");
            }

            if (reducedMotionButtonText != null)
            {
                reducedMotionButtonText.text = reducedMotion
                    ? LabLocalization.Text("REDUCED MOTION · ON", "REDUCED MOTION · ON")
                    : LabLocalization.Text("REDUCED MOTION · OFF", "REDUCED MOTION · OFF");
            }
        }

        public void SetAudioState(bool enabled)
        {
            var state = enabled
                ? LabLocalization.Text("ON", "ON")
                : LabLocalization.Text("OFF", "OFF");
            if (audioStatusText != null)
            {
                audioStatusText.text = LabLocalization.Text("F9 · AUDIO ", "F9 · AUDIO ") + state;
            }

            if (audioButtonText != null)
            {
                audioButtonText.text = LabLocalization.Text("AUDIO · ", "AUDIO · ") + state;
            }
        }

        public void SetFullscreenState(bool fullscreen)
        {
            if (fullscreenButtonText != null)
            {
                fullscreenButtonText.text = fullscreen
                    ? LabLocalization.Text("DISPLAY · FULLSCREEN", "DISPLAY · FULLSCREEN")
                    : LabLocalization.Text("DISPLAY · WINDOWED", "DISPLAY · WINDOWED");
            }
        }

        public void SetDebugVisible(bool visible)
        {
            if (debugPanel != null)
            {
                debugPanel.SetActive(visible);
            }
        }

        public void SetDebugText(string content)
        {
            if (debugText != null)
            {
                debugText.text = content;
            }
        }

        public void ShowTransient(string message, bool warning = false)
        {
            if (transientText == null)
            {
                return;
            }

            if (transientAnimation != null)
            {
                StopCoroutine(transientAnimation);
            }

            transientText.text = message;
            transientText.color = warning ? LabTheme.UiHazard : LabTheme.UiText;
            transientText.transform.parent.gameObject.SetActive(true);
            transientAnimation = StartCoroutine(HideTransientLater());
        }

        private void BuildInterface()
        {
            var eventSystem = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                var eventSystemObject = new GameObject(
                    "Desktop UI Event System",
                    typeof(EventSystem),
                    typeof(StandaloneInputModule));
                eventSystemObject.transform.SetParent(transform, false);
                eventSystem = eventSystemObject.GetComponent<EventSystem>();
            }
            else if (eventSystem.GetComponent<BaseInputModule>() == null)
            {
                eventSystem.gameObject.AddComponent<StandaloneInputModule>();
            }

            var canvasObject = new GameObject(
                "Desktop HUD",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            rootCanvas = canvasObject.GetComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 100;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(LabTheme.ReferenceWidth, LabTheme.ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            touchControlsEnabled = Application.isMobilePlatform || Input.touchSupported
                || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-touchControls") >= 0;
            // Insets all HUD/menu elements once; child touch zones share this safe rectangle.
            var safeRoot = new GameObject("Safe HUD Content", typeof(RectTransform), typeof(LabSafeAreaHandler));
            safeRoot.transform.SetParent(canvasObject.transform, false);
            safeRoot.GetComponent<LabSafeAreaHandler>().ApplySafeArea();
            canvasObject = safeRoot;

            var topBar = CreatePanel(
                "Edge HUD",
                canvasObject.transform,
                new Vector2(0f, 1f),
                Vector2.one,
                new Vector2(0f, 1f),
                new Vector2(16f, -70f),
                new Vector2(-16f, -14f),
                LabTheme.WithAlpha(LabTheme.UiCard, 0.80f));
            AddOutline(topBar, LabTheme.WithAlpha(LabTheme.UiBorderGlow, 0.36f), new Vector2(1f, -1f));
            CreatePanel(
                "Edge HUD Bottom Rule",
                topBar.transform,
                Vector2.zero,
                new Vector2(1f, 0f),
                Vector2.zero,
                Vector2.zero,
                new Vector2(0f, 1f),
                LabTheme.WithAlpha(Color.white, 0.08f));

            CreateText(
                "Wordmark",
                topBar.transform,
                "CHEMISTRY LAB · 3D",
                displayFont,
                20,
                FontStyle.Bold,
                LabTheme.UiText,
                TextAnchor.MiddleLeft,
                new Vector2(0f, 0f),
                new Vector2(0.42f, 1f),
                new Vector2(238f, 0f),
                Vector2.zero);

            CreateButton(
                "Help Button",
                topBar.transform,
                "GUIDE · ESC",
                new Vector2(20f, 9f),
                new Vector2(220f, 51f),
                game.OpenHelpFromUi);

            zoneText = CreateText(
                "Zone",
                topBar.transform,
                "Reaction bench",
                bodyFont,
                14,
                FontStyle.Normal,
                LabTheme.UiTextDim,
                TextAnchor.MiddleRight,
                new Vector2(0.54f, 0f),
                new Vector2(0.72f, 1f),
                Vector2.zero,
                Vector2.zero);

            temperatureText = CreateText(
                "Temperature",
                topBar.transform,
                "24.0 °C",
                monoFont,
                14,
                FontStyle.Bold,
                LabTheme.UiText,
                TextAnchor.MiddleCenter,
                new Vector2(0.72f, 0f),
                new Vector2(0.84f, 1f),
                Vector2.zero,
                Vector2.zero);

            safetyText = CreateText(
                "Safety",
                topBar.transform,
                "SAFE",
                bodyFont,
                13,
                FontStyle.Bold,
                LabTheme.UiSuccess,
                TextAnchor.MiddleCenter,
                new Vector2(0.84f, 0f),
                Vector2.one,
                Vector2.zero,
                Vector2.zero);

            var missionPanel = CreatePanel(
                "Mission",
                canvasObject.transform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(20f, -242f),
                new Vector2(410f, -90f),
                LabTheme.WithAlpha(LabTheme.UiCard, 0.82f));
            AddOutline(missionPanel, LabTheme.WithAlpha(LabTheme.UiBorderGlow, 0.30f), new Vector2(1f, -1f));

            missionText = CreateText(
                "Mission Text",
                missionPanel.transform,
                "PINNED MISSION\nCreate blue Cu(OH)₂ precipitate",
                bodyFont,
                13,
                FontStyle.Bold,
                LabTheme.UiText,
                TextAnchor.MiddleLeft,
                Vector2.zero,
                Vector2.one,
                new Vector2(18f, 8f),
                new Vector2(-12f, -8f));
            missionText.fontSize = 13;
            missionText.resizeTextMinSize = 13;
            missionText.resizeTextMaxSize = 13;

            if (!DesktopLabGame.StudentMode)
            {
                CreateSafetyPanel(canvasObject.transform);
            }
            CreateMissionBoard(canvasObject.transform);

            var promptPanel = CreatePanel(
                "Interaction Prompt Surface",
                canvasObject.transform,
                new Vector2(0.25f, 0f),
                new Vector2(0.75f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 102f),
                new Vector2(0f, 156f),
                LabTheme.WithAlpha(LabTheme.UiCard, 0.84f));
            AddOutline(promptPanel, LabTheme.WithAlpha(LabTheme.UiBorderGlow, 0.42f), new Vector2(1f, -1f));

            promptText = CreateText(
                "Interaction Prompt",
                promptPanel.transform,
                string.Empty,
                displayFont,
                19,
                FontStyle.Bold,
                LabTheme.UiText,
                TextAnchor.MiddleCenter,
                Vector2.zero,
                Vector2.one,
                new Vector2(12f, 0f),
                new Vector2(-12f, 0f));
            promptPanel.SetActive(false);

            var transientPanel = CreatePanel(
                "Transient Surface",
                canvasObject.transform,
                Vector2.zero,
                new Vector2(0.48f, 0f),
                Vector2.zero,
                new Vector2(22f, 170f),
                new Vector2(-16f, 228f),
                LabTheme.WithAlpha(LabTheme.UiCard, 0.86f));
            AddOutline(transientPanel, LabTheme.WithAlpha(Color.white, 0.08f), new Vector2(1f, -1f));

            transientText = CreateText(
                "Transient",
                transientPanel.transform,
                string.Empty,
                bodyFont,
                16,
                FontStyle.Bold,
                LabTheme.UiText,
                TextAnchor.MiddleLeft,
                Vector2.zero,
                Vector2.one,
                new Vector2(16f, 0f),
                new Vector2(-12f, 0f));
            transientPanel.SetActive(false);

            CreateDebugPanel(canvasObject.transform);
            CreateCrosshair(canvasObject.transform);
            CreateFooter(canvasObject.transform);
            CreateQuickSlotStrip(canvasObject.transform);
            CreateTouchControls(canvasObject.transform);
            CreateTitrationPanels(canvasObject.transform);
            CreateConductometricPanels(canvasObject.transform);
            CreateInspector(canvasObject.transform);
            CreateReactionPresentation(canvasObject.transform);
            CreateMainMenuOverlay(canvasObject.transform);
            CreatePauseOverlay(canvasObject.transform);
            CreateSettingsOverlay(canvasObject.transform);
            CreateExperimentsPanel(canvasObject.transform);
        }

        private void CreateReactionPresentation(Transform parent)
        {
            reactionOverlay = CreatePanel(
                "Reaction Presentation",
                parent,
                new Vector2(0.22f, 0.64f),
                new Vector2(0.78f, 0.94f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                LabTheme.WithAlpha(LabTheme.UiCard, 0.96f));
            reactionOverlay.GetComponent<Image>().raycastTarget = false;
            AddOutline(reactionOverlay, LabTheme.WithAlpha(Color.white, 0.12f), new Vector2(1f, -1f));

            reactionTitleText = CreateText(
                "Reaction Presentation Title",
                reactionOverlay.transform,
                "REACTION",
                displayFont,
                20,
                FontStyle.Bold,
                LabTheme.UiAccent,
                TextAnchor.UpperLeft,
                new Vector2(0f, 1f),
                Vector2.one,
                new Vector2(26f, -48f),
                new Vector2(-26f, -14f));
            reactionEquationText = CreateText(
                "Reaction Presentation Equation",
                reactionOverlay.transform,
                "—",
                monoFont,
                27,
                FontStyle.Bold,
                LabTheme.UiEquation,
                TextAnchor.MiddleCenter,
                new Vector2(0f, 0.38f),
                new Vector2(1f, 0.78f),
                new Vector2(24f, 0f),
                new Vector2(-24f, 0f));
            reactionDetailsText = CreateText(
                "Reaction Presentation Details",
                reactionOverlay.transform,
                string.Empty,
                bodyFont,
                15,
                FontStyle.Normal,
                LabTheme.UiTextDim,
                TextAnchor.UpperLeft,
                Vector2.zero,
                new Vector2(1f, 0.38f),
                new Vector2(26f, 10f),
                new Vector2(-26f, -8f));

            reactionTitleText.raycastTarget = false;
            reactionEquationText.raycastTarget = false;
            reactionDetailsText.raycastTarget = false;
            var skipButton = CreateButton("Reaction Skip Button", reactionOverlay.transform,
                LabLocalization.Text("SKIP", "SKIP"), new Vector2(-172f, 8f), new Vector2(-8f, 60f),
                () => { if (game != null) game.SkipReactionCamera(); });
            var skipRect = skipButton.GetComponent<RectTransform>();
            skipRect.anchorMin = new Vector2(1f, 0f);
            skipRect.anchorMax = new Vector2(1f, 0f);
            reactionOverlay.SetActive(false);
        }

        private void CreateFooter(Transform parent)
        {
            var footer = CreatePanel(
                "Context Controls",
                parent,
                Vector2.zero,
                new Vector2(1f, 0f),
                Vector2.zero,
                new Vector2(0f, 0f),
                new Vector2(0f, 44f),
                LabTheme.WithAlpha(LabTheme.UiCard, 0.80f));
            AddOutline(footer, LabTheme.WithAlpha(LabTheme.UiBorderGlow, 0.28f), new Vector2(1f, -1f));
            CreatePanel(
                "Footer Top Rule",
                footer.transform,
                new Vector2(0f, 1f),
                Vector2.one,
                new Vector2(0f, 1f),
                Vector2.zero,
                new Vector2(0f, 1f),
                LabTheme.WithAlpha(Color.white, 0.08f));

            CreateText(
                "Movement Controls",
                footer.transform,
                "WASD MOVE   1–9 SAMPLE   E TAKE/STAGE   F LOAD/TRAP   R HEAT   TAB/Q MISSIONS   Z/SCROLL ZOOM",
                bodyFont,
                15,
                FontStyle.Bold,
                LabTheme.UiText,
                TextAnchor.MiddleLeft,
                Vector2.zero,
                Vector2.one,
                new Vector2(10f, 1f),
                new Vector2(-10f, -1f));
            footerHintText = footer.transform.Find("Movement Controls").GetComponent<Text>();
            footerHintText.fontSize = 13;
            footerHintText.resizeTextForBestFit = true;
            footerHintText.resizeTextMinSize = 13;
            footerHintText.resizeTextMaxSize = 13;
            footerHintText.horizontalOverflow = HorizontalWrapMode.Overflow;
            footerHintText.verticalOverflow = VerticalWrapMode.Truncate;

            quickSelectionText = CreateText("Quick Selection", footer.transform,
                LabLocalization.Text("1–9  SELECT SAMPLE", "1–9  SELECT SAMPLE"),
                monoFont, 13, FontStyle.Bold, LabTheme.UiEquation, TextAnchor.MiddleRight,
                new Vector2(0.62f, 0.48f), Vector2.one,
                Vector2.zero, new Vector2(-20f, 0f));
            quickSelectionText.resizeTextForBestFit = true;
            quickSelectionText.resizeTextMinSize = 9;
            quickSelectionText.resizeTextMaxSize = 13;
            quickSelectionText.horizontalOverflow = HorizontalWrapMode.Wrap;
            quickSelectionText.verticalOverflow = VerticalWrapMode.Overflow;

            CreateText(
                "Diagnostics Control",
                footer.transform,
                "F3 · DEBUG",
                bodyFont,
                12,
                FontStyle.Bold,
                LabTheme.UiAccent,
                TextAnchor.MiddleCenter,
                new Vector2(0.0f, 0f),
                new Vector2(0.14f, 0.46f),
                Vector2.zero,
                Vector2.zero);

            audioStatusText = CreateText(
                "Audio Control",
                footer.transform,
                "F9 · AUDIO ON",
                bodyFont,
                12,
                FontStyle.Bold,
                LabTheme.UiAccent,
                TextAnchor.MiddleCenter,
                new Vector2(0.14f, 0f),
                new Vector2(0.31f, 0.46f),
                Vector2.zero,
                Vector2.zero);

            accessibilityText = CreateText(
                "Accessibility",
                footer.transform,
                "F10 · FULL MOTION",
                bodyFont,
                14,
                FontStyle.Normal,
                LabTheme.UiTextDim,
                TextAnchor.MiddleRight,
                new Vector2(0.31f, 0f),
                new Vector2(0.58f, 0.46f),
                Vector2.zero,
                Vector2.zero);

            secondaryControlsText = CreateText("Secondary Controls", footer.transform,
                LabLocalization.Text("V INSPECT   BACKSPACE PUT AWAY   PG↑/↓ HEAT   C COLLECT   ESC PAUSE",
                    "V INSPECT   BACKSPACE PUT AWAY   PG↑/↓ HEAT   C COLLECT   ESC PAUSE"),
                bodyFont, 14, FontStyle.Normal, LabTheme.UiText, TextAnchor.MiddleRight,
                new Vector2(0.58f, 0f), new Vector2(1f, 0.46f),
                Vector2.zero, new Vector2(-20f, 0f));
            secondaryControlsText.gameObject.SetActive(false);
            quickSelectionText.gameObject.SetActive(false);
            for (var i = 0; i < footer.transform.childCount; i++)
            {
                var child = footer.transform.GetChild(i);
                if (child.name == "Diagnostics Control" || child.name == "Audio Control"
                    || child.name == "Accessibility") child.gameObject.SetActive(false);
            }
            UpdateSecondaryControls();
        }

        private void CreateTitrationPanels(Transform parent)
        {
            burettePanel = CreatePanel("Burette Readout Panel", parent,
                new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(.5f, 0f),
                new Vector2(-210f, 168f), new Vector2(210f, 248f),
                LabTheme.WithAlpha(LabTheme.UiCard, .94f));
            AddOutline(burettePanel, LabTheme.WithAlpha(LabTheme.UiBorderGlow, .42f), new Vector2(1f, -1f));
            buretteText = CreateText("Burette Readout", burettePanel.transform,
                LabLocalization.Text("BURETTE", "BURETTE"), bodyFont, 15, FontStyle.Bold,
                LabTheme.UiText, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                new Vector2(12f, 6f), new Vector2(-12f, -6f));

            titrationResultPanel = CreatePanel("Titration Result Card", parent,
                new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(.5f, 0f),
                new Vector2(-210f, 254f), new Vector2(210f, 334f),
                LabTheme.WithAlpha(LabTheme.UiCard, .97f));
            AddOutline(titrationResultPanel, LabTheme.WithAlpha(LabTheme.UiEquation, .52f), new Vector2(1f, -1f));
            titrationResultText = CreateText("Titration Result", titrationResultPanel.transform,
                LabLocalization.Text("TITRATION RESULT", "TITRATION RESULT"), bodyFont, 15,
                FontStyle.Bold, LabTheme.UiEquation, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(12f, 6f), new Vector2(-12f, -6f));
            burettePanel.SetActive(false);
            titrationResultPanel.SetActive(false);
        }

        private void CreateConductometricPanels(Transform parent)
        {
            conductometricPanel = CreatePanel("Conductometric Readout Panel", parent,
                new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(.5f, 0f),
                new Vector2(-245f, 132f), new Vector2(245f, 276f),
                LabTheme.WithAlpha(LabTheme.UiCard, .95f));
            AddOutline(conductometricPanel, LabTheme.WithAlpha(LabTheme.UiBorderGlow, .42f), new Vector2(1f, -1f));
            conductometricText = CreateText("Conductometric Readout", conductometricPanel.transform,
                string.Empty, bodyFont, 14, FontStyle.Bold, LabTheme.UiText, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(14f, 8f), new Vector2(-14f, -8f));
            conductometricPanel.SetActive(false);

            conductometricGraphPanel = CreatePanel("Conductometric Graph Panel", parent,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(-390f, -170f), new Vector2(390f, 330f),
                LabTheme.WithAlpha(LabTheme.UiCard, .98f));
            AddOutline(conductometricGraphPanel, LabTheme.WithAlpha(LabTheme.UiBorderGlow, .52f), new Vector2(1f, -1f));
            CreateText("Conductometric Graph Title", conductometricGraphPanel.transform,
                LabLocalization.Text("CORRECTED CONDUCTANCE GRAPH", "CORRECTED CONDUCTANCE GRAPH"),
                displayFont, 18, FontStyle.Bold, LabTheme.UiText, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.zero, new Vector2(24f, 452f), new Vector2(420f, 484f));
            conductometricGraphStatus = CreateText("Conductometric Graph Status", conductometricGraphPanel.transform,
                "Record at least 8 points", bodyFont, 13, FontStyle.Bold, LabTheme.UiAccent,
                TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero,
                new Vector2(24f, 420f), new Vector2(510f, 448f));
            conductometricGraphResult = CreateText("Conductometric Graph Result", conductometricGraphPanel.transform,
                string.Empty, bodyFont, 13, FontStyle.Bold, LabTheme.UiEquation, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.zero, new Vector2(24f, 416f), new Vector2(548f, 454f));
            conductometricAnalyseButton = CreateButton("Conductometric Analyse Button",
                conductometricGraphPanel.transform, "ANALYSE",
                new Vector2(574f, 440f), new Vector2(752f, 486f),
                () => { if (game != null) game.AnalyseConductometricTitration(); });
            conductometricAnalyseButton.gameObject.SetActive(false);

            var plotObject = new GameObject("Conductometric Graph Plot", typeof(RectTransform));
            plotObject.transform.SetParent(conductometricGraphPanel.transform, false);
            var plotRect = plotObject.GetComponent<RectTransform>();
            plotRect.anchorMin = plotRect.anchorMax = Vector2.zero;
            plotRect.pivot = Vector2.zero;
            plotRect.offsetMin = new Vector2(86f, 74f);
            plotRect.offsetMax = new Vector2(706f, 374f);
            CreateGraphLabel(conductometricGraphPanel.transform, "Conductance Axis Label",
                "Corrected conductance (mS)", new Vector2(86f, 378f), new Vector2(390f, 406f), TextAnchor.MiddleLeft);
            CreateGraphLabel(conductometricGraphPanel.transform, "Volume Axis Label",
                "Burette volume (mL)", new Vector2(300f, 18f), new Vector2(520f, 46f), TextAnchor.MiddleCenter);

            for (var tick = 0; tick < 5; tick++)
            {
                var y = tick * 70f;
                conductometricYTicks[tick] = CreateGraphLabel(conductometricGraphPanel.transform, "Conductance Tick",
                    "0", new Vector2(34f, 64f + y),
                    new Vector2(76f, 84f + y), TextAnchor.MiddleRight);
                var x = tick * 124f;
                conductometricXTicks[tick] = CreateGraphLabel(conductometricGraphPanel.transform, "Volume Tick",
                    "0", new Vector2(64f + x, 48f),
                    new Vector2(108f + x, 70f), TextAnchor.MiddleCenter);
            }
            var drawings = new GameObject("Conductometric Graph Drawings", typeof(RectTransform));
            drawings.transform.SetParent(plotRect, false);
            conductometricGraphDrawings = drawings.GetComponent<RectTransform>();
            conductometricGraphDrawings.anchorMin = conductometricGraphDrawings.anchorMax = Vector2.zero;
            conductometricGraphDrawings.pivot = Vector2.zero;
            conductometricGraphDrawings.offsetMin = conductometricGraphDrawings.offsetMax = Vector2.zero;
            conductometricGraphPanel.SetActive(false);
        }

        private Text CreateGraphLabel(
            Transform parent, string name, string value, Vector2 min, Vector2 max, TextAnchor alignment)
        {
            var label = CreateText(name, parent, value, bodyFont, 13, FontStyle.Normal,
                LabTheme.UiTextDim, alignment, Vector2.zero, Vector2.zero, min, max);
            label.resizeTextMinSize = 13;
            label.resizeTextMaxSize = 13;
            return label;
        }

        private void UpdateSecondaryControls()
        {
            var hint = footerHintText != null ? footerHintText : secondaryControlsText;
            if (hint == null)
            {
                return;
            }

            if (displayedDichromateTitration)
            {
                hint.text = LabLocalization.Text("T: dispense dichromate · C: clear vessel · Shift+T: x5",
                    "T: dispense dichromate · C: clear vessel · Shift+T: x5");
            }
            else if (vesselAimed && ExperimentGuides.Selected != null
                && (ExperimentGuides.Selected.id == "exp-07-bakelite"
                    || ExperimentGuides.Selected.id == "exp-11-nano"))
            {
                var loadHint = DesktopLabGame.StudentMode ? "F LOAD" : "E STAGE/LOAD";
                var experimentHint = "N START · " + loadHint + " · R HEAT · C COLLECT/CLEAR · ESC";
                hint.text = LabLocalization.Text(experimentHint, experimentHint);
            }
            else if (displayedConductometricSession != null)
            {
                hint.text = LabLocalization.Text("Enter: record · G: graph · A: analyse · T dispense · Shift+T: x5 · C: clear",
                    "Enter: record · G: graph · A: analyse · T dispense · Shift+T: x5 · C: clear");
            }
            else if (vesselAimed && displayedTitrationSession != null)
            {
                hint.text = LabLocalization.Text(
                    "V DATA · N TITRATE · T TAP/HOLD · Shift+T: x5 · C CLEAR · ESC",
                    "V DATA · N TITRATE · T TAP/HOLD · Shift+T: x5 · C CLEAR · ESC");
            }
            else if (vesselAimed)
            {
                hint.text = LabLocalization.Text(
                    "V DATA · BS STOW · PG HEAT · C COLLECT · N TITRATE · T TAP/HOLD · Shift+T: x5 · ESC",
                    "V DATA · BS STOW · PG HEAT · C COLLECT · N TITRATE · T TAP/HOLD · Shift+T: x5 · ESC");
            }
            else if (displayedTitrationSession != null)
            {
                hint.text = LabLocalization.Text(
                    "V INSPECT   BS STOW   PG HEAT   C CLEAR VESSEL   ESC PAUSE",
                    "V INSPECT   BS STOW   PG HEAT   C CLEAR VESSEL   ESC PAUSE");
            }
            else
            {
                hint.text = LabLocalization.Text(
                    "V INSPECT   BACKSPACE PUT AWAY   PG↑/↓ HEAT   C COLLECT   ESC PAUSE",
                    "V INSPECT   BACKSPACE PUT AWAY   PG↑/↓ HEAT   C COLLECT   ESC PAUSE");
            }
            hint.fontSize = 13;
            hint.resizeTextMinSize = 13;
            hint.resizeTextMaxSize = 13;
            if (displayedConductometricSession == null
                && vesselAimed && DesktopLabGame.StudentMode && game != null)
            {
                hint.text += " · F8 " + game.SelectedDilutionMillilitres.ToString("0") + " mL [ / ]";
            }
        }

        private void CreateQuickSlotStrip(Transform parent)
        {
            var strip = CreatePanel(
                "Quick Slot Strip",
                parent,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(-500f, 48f),
                new Vector2(500f, 98f),
                Color.clear);
            strip.GetComponent<Image>().raycastTarget = false;

            for (var slot = 0; slot < quickSlotButtons.Length; slot++)
            {
                var index = slot;
                quickSlotButtons[slot] = CreateButton(
                    "Quick Slot " + (slot + 1),
                    strip.transform,
                    (slot + 1) + " —",
                    new Vector2(2f + slot * 110f, 3f),
                    new Vector2(108f + slot * 110f, 47f),
                    () => { if (game != null) game.SelectQuickChemical(index); });
                quickSlotButtons[slot].transition = Selectable.Transition.None;
                SetTouchTarget(quickSlotButtons[slot],
                    new Vector2(2f + slot * 110f, 3f), new Vector2(108f + slot * 110f, 47f));
            }

            SetCompactTouchStyle(quickSlotButtons);
            RefreshQuickSlots();
        }

        private void CreateMissionBoard(Transform parent)
        {
            missionBoard = CreatePanel("Mission Board", parent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -752f), new Vector2(450f, -350f),
                LabTheme.WithAlpha(LabTheme.UiCard, 0.91f));
            AddOutline(missionBoard, LabTheme.WithAlpha(LabTheme.UiBorderGlow, 0.5f), new Vector2(2f, -2f));
            missionBoardText = CreateText("Mission Board Text", missionBoard.transform,
                string.Empty, bodyFont, 16, FontStyle.Normal, LabTheme.UiText,
                TextAnchor.UpperLeft, Vector2.zero, Vector2.one,
                new Vector2(24f, 20f), new Vector2(-24f, -20f));
            missionBoard.SetActive(false);
        }

        private void CreateExperimentsPanel(Transform parent)
        {
            experimentsPanel = CreatePanel("Experiments Overlay", parent,
                Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero,
                new Color(0.04f, 0.05f, 0.07f, .90f));
            experimentsPanel.GetComponent<Image>().raycastTarget = true;
            var card = CreatePanel("Experiments Card", experimentsPanel.transform,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(-590f, -340f), new Vector2(590f, 340f),
                LabTheme.WithAlpha(LabTheme.UiCard, .98f));
            AddOutline(card, LabTheme.WithAlpha(Color.white, .14f), new Vector2(1f, -1f));
            CreateText("Experiments Title", card.transform,
                LabLocalization.Text("EXPERIMENTS", "EXPERIMENTS"), displayFont, 28,
                FontStyle.Bold, LabTheme.UiText, TextAnchor.UpperLeft,
                Vector2.zero, Vector2.one, new Vector2(28f, 640f), new Vector2(-28f, -22f));
            CreateText("Experiments List Header", card.transform,
                LabLocalization.Text("ALL EXPERIMENTS · ↑/↓ BROWSE · ENTER SELECT", "ALL EXPERIMENTS · ↑/↓ BROWSE · ENTER SELECT"),
                bodyFont, 12, FontStyle.Bold, LabTheme.UiAccent, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(24f, 610f), new Vector2(-776f, -50f));
            CreateText("Experiment Guide Header", card.transform,
                LabLocalization.Text("GUIDE", "GUIDE"), bodyFont, 12, FontStyle.Bold,
                LabTheme.UiAccent, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                new Vector2(420f, 610f), new Vector2(-24f, -50f));

            var listViewport = CreatePanel("Experiment List Viewport", card.transform,
                Vector2.zero, Vector2.one, new Vector2(.5f, .5f),
                new Vector2(24f, 82f), new Vector2(-776f, -78f),
                LabTheme.WithAlpha(LabTheme.UiCardHeader, .78f));
            listViewport.GetComponent<Image>().raycastTarget = true;
            listViewport.AddComponent<RectMask2D>();
            experimentListScroll = listViewport.AddComponent<ScrollRect>();
            experimentListScroll.viewport = listViewport.GetComponent<RectTransform>();
            experimentListScroll.horizontal = false;
            experimentListScroll.vertical = true;
            experimentListScroll.movementType = ScrollRect.MovementType.Clamped;
            experimentListScroll.scrollSensitivity = 34f;

            var contentObject = new GameObject("Experiment List Content", typeof(RectTransform));
            contentObject.transform.SetParent(listViewport.transform, false);
            var contentRect = contentObject.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            var guides = ExperimentGuides.All;
            const float rowHeight = 56f;
            const float rowSpacing = 5f;
            var contentHeight = Mathf.Max(8f, 8f + guides.Length * (rowHeight + rowSpacing));
            contentRect.sizeDelta = new Vector2(0f, contentHeight);
            experimentListScroll.content = contentRect;

            for (var index = 0; index < guides.Length; index++)
            {
                var guideIndex = index;
                var guide = guides[index];
                var entry = CreateButton("Experiment Entry " + guide.id, contentObject.transform,
                    guide.number + ". " + guide.title,
                    Vector2.zero, Vector2.zero, () => HighlightExperiment(guideIndex));
                var entryRect = entry.GetComponent<RectTransform>();
                var rowTop = 6f + index * (rowHeight + rowSpacing);
                entryRect.anchorMin = new Vector2(0f, 1f);
                entryRect.anchorMax = new Vector2(1f, 1f);
                entryRect.pivot = new Vector2(.5f, 1f);
                entryRect.offsetMin = new Vector2(6f, -rowTop - rowHeight);
                entryRect.offsetMax = new Vector2(-6f, -rowTop);

                var entryLabel = entry.GetComponentInChildren<Text>();
                entryLabel.rectTransform.offsetMin = new Vector2(8f, 2f);
                entryLabel.rectTransform.offsetMax = new Vector2(-104f, -2f);
                entryLabel.fontSize = 13;
                entryLabel.resizeTextMinSize = 13;
                entryLabel.horizontalOverflow = HorizontalWrapMode.Wrap;

                var mode = string.Equals(guide.mode, "simulated", StringComparison.OrdinalIgnoreCase)
                    ? "SIMULATED" : "GUIDED";
                var badge = CreatePanel("Experiment Mode Badge", entry.transform,
                    new Vector2(1f, .5f), new Vector2(1f, .5f), new Vector2(1f, .5f),
                    new Vector2(-100f, -13f), new Vector2(-6f, 13f),
                    LabTheme.WithAlpha(LabTheme.UiAccent, .22f));
                CreateText("Experiment Mode Label", badge.transform, mode, monoFont, 13,
                    FontStyle.Bold, LabTheme.UiEquation, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, new Vector2(2f, 0f), new Vector2(-2f, 0f));
                experimentEntryButtons.Add(entry);
            }

            AttachScrollIndicator(experimentListScroll, listViewport.GetComponent<RectTransform>(),
                "Experiment List Scroll Indicator");

            var guidePanel = CreatePanel("Experiment Guide Panel", card.transform,
                Vector2.zero, Vector2.one, new Vector2(.5f, .5f),
                new Vector2(420f, 82f), new Vector2(-24f, -78f),
                LabTheme.WithAlpha(LabTheme.UiCardHeader, .78f));
            AddOutline(guidePanel, LabTheme.WithAlpha(LabTheme.UiBorderGlow, .25f), new Vector2(1f, -1f));
            experimentGuideText = CreateText("Experiment Guide Text", guidePanel.transform,
                string.Empty, bodyFont, 14, FontStyle.Normal, LabTheme.UiText,
                TextAnchor.UpperLeft, Vector2.zero, Vector2.one,
                new Vector2(14f, 14f), new Vector2(-14f, -14f));
            MakeScrollable(experimentGuideText);
            var guideViewport = experimentGuideText.transform.parent.GetComponent<Image>();
            if (guideViewport != null) guideViewport.raycastTarget = true;

            experimentSelectButton = CreateButton("Select Experiment Button", card.transform,
                LabLocalization.Text("SELECT", "SELECT"), new Vector2(816f, 22f),
                new Vector2(974f, 68f), SelectHighlightedExperiment, true);
            experimentCloseButton = CreateButton("Close Experiments Button", card.transform,
                LabLocalization.Text("CLOSE", "CLOSE"), new Vector2(988f, 22f),
                new Vector2(1128f, 68f), CloseExperimentsPanel);
            experimentSelectButton.interactable = guides.Length > 0;
            experimentsPanel.SetActive(false);
            if (guides.Length == 0)
            {
                experimentGuideText.text = LabLocalization.Text(
                    "No experiment guides are available.", "No experiment guides are available.");
            }
        }

        private void RefreshExperimentGuide(ExperimentGuide guide)
        {
            if (experimentGuideText == null || guide == null) return;
            var builder = new StringBuilder();
            builder.Append(guide.title).Append("\n")
                .Append(string.Equals(guide.mode, "simulated", StringComparison.OrdinalIgnoreCase)
                    ? LabLocalization.Text("SIMULATED", "SIMULATED")
                    : LabLocalization.Text("GUIDED", "GUIDED"))
                .Append("\n\n")
                .Append(LabLocalization.Text("AIM\n", "AIM\n"))
                .Append(guide.aim).Append("\n\n")
                .Append(LabLocalization.Text("THEORY\n", "THEORY\n"))
                .Append(guide.theory).Append("\n\n");
            AppendGuideItems(builder, "APPARATUS", guide.apparatus);
            AppendGuideItems(builder, "CHEMICALS", guide.chemicals);
            builder.Append(LabLocalization.Text("PROCEDURE\n", "PROCEDURE\n"));
            if (guide.procedure != null)
            {
                for (var index = 0; index < guide.procedure.Length; index++)
                {
                    builder.Append(index + 1).Append(". ").AppendLine(guide.procedure[index]);
                }
            }
            builder.Append("\n").Append(LabLocalization.Text("OBSERVATION\n", "OBSERVATION\n"))
                .Append(guide.observation).Append("\n\n")
                .Append(LabLocalization.Text("CALCULATION\n", "CALCULATION\n"))
                .Append(guide.calculation);
            experimentGuideText.text = builder.ToString();
            Canvas.ForceUpdateCanvases();
        }

        private static void AppendGuideItems(StringBuilder builder, string heading, string[] items)
        {
            builder.Append(LabLocalization.Text(heading + "\n", heading + "\n"));
            if (items != null)
            {
                for (var index = 0; index < items.Length; index++)
                {
                    builder.Append("• ").AppendLine(items[index]);
                }
            }
            builder.AppendLine();
        }

        private void CreateDebugPanel(Transform parent)
        {
            debugPanel = CreatePanel(
                "Runtime Debug Panel",
                parent,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(20f, -614f),
                new Vector2(390f, -350f),
                LabTheme.WithAlpha(LabTheme.UiCard, 0.94f));
            AddOutline(debugPanel, LabTheme.WithAlpha(Color.white, 0.08f), new Vector2(1f, -1f));

            CreateText(
                "Debug Title",
                debugPanel.transform,
                "RUNTIME DIAGNOSTICS · F3",
                bodyFont,
                13,
                FontStyle.Bold,
                LabTheme.UiAccent,
                TextAnchor.UpperLeft,
                new Vector2(0f, 1f),
                Vector2.one,
                new Vector2(18f, -38f),
                new Vector2(-14f, -10f));

            debugText = CreateText(
                "Debug Values",
                debugPanel.transform,
                "Reading runtime state…",
                monoFont,
                13,
                FontStyle.Normal,
                LabTheme.UiText,
                TextAnchor.UpperLeft,
                Vector2.zero,
                Vector2.one,
                new Vector2(18f, 12f),
                new Vector2(-14f, -48f));
        }

        private void CreateSafetyPanel(Transform parent)
        {
            var panel = CreatePanel(
                "Safety Consequence Panel",
                parent,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(20f, -334f),
                new Vector2(410f, -170f),
                LabTheme.WithAlpha(LabTheme.UiCard, 0.94f));
            AddOutline(panel, LabTheme.WithAlpha(Color.white, 0.08f), new Vector2(1f, -1f));

            playerSafetyText = CreateText(
                "Safety State",
                panel.transform,
                "HEALTH  100 / 100     CREDITS  1200\n"
                + "RESPIRATOR  NOT OWNED     GAS TRAP  DISCONNECTED\nNo incident recorded.",
                bodyFont,
                13,
                FontStyle.Bold,
                LabTheme.UiTextDim,
                TextAnchor.UpperLeft,
                Vector2.zero,
                Vector2.one,
                new Vector2(18f, 58f),
                new Vector2(-14f, -12f));

            var respiratorButton = CreateButton(
                "Respirator Button",
                panel.transform,
                "PPE / F6 · BUY · 250",
                new Vector2(18f, 12f),
                new Vector2(191f, 50f),
                () => { if (game.Player != null) game.Player.DispatchRespirator(); });
            respiratorButtonText = respiratorButton.GetComponentInChildren<Text>();

            var trapButton = CreateButton(
                "Gas Trap Button",
                panel.transform,
                "GAS TRAP / F7 · CONNECT",
                new Vector2(203f, 12f),
                new Vector2(380f, 50f),
                () => { if (game.Player != null) game.Player.DispatchGasTrap(); });
            gasTrapButtonText = trapButton.GetComponentInChildren<Text>();
        }

        private void CreateTouchControls(Transform parent)
        {
            var touchCanvasObject = new GameObject("Touch Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            touchCanvasObject.transform.SetParent(transform, false);
            var touchCanvas = touchCanvasObject.GetComponent<Canvas>();
            touchCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            touchCanvas.sortingOrder = 99; // Inspectors and modal menus retain pointer ownership.
            var touchScaler = touchCanvasObject.GetComponent<CanvasScaler>();
            touchScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            touchScaler.referenceResolution = new Vector2(1280f, 720f);
            touchScaler.matchWidthOrHeight = 1f;
            touchControlsRoot = CreatePanel(
                "Touch Controls",
                touchCanvasObject.transform,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                Color.clear);
            touchControlsRoot.AddComponent<LabSafeAreaHandler>();


            // Left Movement Pad
            var movePadArea = CreatePanel(
                "Touch Move Area",
                touchControlsRoot.transform,
                new Vector2(0f, 0f),
                new Vector2(0.35f, 0.42f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                Color.clear);
            var movePadImg = movePadArea.GetComponent<Image>();
            if (movePadImg != null)
            {
                movePadImg.color = new Color(0f, 0f, 0f, 0.001f);
                movePadImg.raycastTarget = true;
            }

            var moveBasePlate = CreatePanel(
                "Move Base Plate",
                movePadArea.transform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-75f, -75f),
                new Vector2(75f, 75f),
                LabTheme.WithAlpha(LabTheme.Graphite, 0.42f));
            var moveBasePlateImg = moveBasePlate.GetComponent<Image>();
            if (moveBasePlateImg != null)
            {
                moveBasePlateImg.raycastTarget = false;
            }

            var moveKnob = CreatePanel(
                "Move Knob",
                moveBasePlate.transform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-28f, -28f),
                new Vector2(28f, 28f),
                LabTheme.WithAlpha(LabTheme.PaperRaised, 0.75f));
            var moveKnobImg = moveKnob.GetComponent<Image>();
            if (moveKnobImg != null)
            {
                moveKnobImg.raycastTarget = false;
            }

            moveTouchZone = movePadArea.AddComponent<LabTouchZone>();
            moveTouchZone.Initialise(TouchZoneMode.Movement, moveKnob.GetComponent<RectTransform>());
            moveBasePlate.SetActive(Application.isMobilePlatform);

            // Right Look Pad (swiping outside buttons rotates camera)
            var lookPadArea = CreatePanel(
                "Touch Look Area",
                touchControlsRoot.transform,
                new Vector2(0.40f, 0.12f),
                new Vector2(0.82f, 0.85f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                Color.clear);
            var lookPadImg = lookPadArea.GetComponent<Image>();
            if (lookPadImg != null)
            {
                lookPadImg.color = new Color(0f, 0f, 0f, 0.001f);
                lookPadImg.raycastTarget = true;
            }

            lookTouchZone = lookPadArea.AddComponent<LabTouchZone>();
            lookTouchZone.Initialise(TouchZoneMode.Look, null);

            // Right Touch Action Column (stacked vertically above bottom bar)
            var rightActions = CreatePanel(
                "Touch Primary Actions",
                touchControlsRoot.transform,
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(-160f, -139f),
                new Vector2(-10f, 139f),
                Color.clear);
            touchRightActions = rightActions;
            var leftActions = CreatePanel(
                "Touch Left Actions",
                touchControlsRoot.transform,
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(10f, -116f),
                new Vector2(160f, 116f),
                Color.clear);
            var rightImg = rightActions.GetComponent<Image>();
            if (rightImg != null)
            {
                rightImg.raycastTarget = false;
            }

            touchInteractButton = CreateButton(
                "Touch Interact Button",
                rightActions.transform,
                "E  Interact",
                new Vector2(0f, 0f),
                new Vector2(180f, 54f),
                () => { if (game != null && game.Player != null) game.Player.DispatchInteract(); });
            var interactImg = touchInteractButton.GetComponent<Image>();
            if (interactImg != null)
            {
                interactImg.color = LabTheme.Focus;
            }

            touchInspectButton = CreateButton(
                "Touch Inspect Button",
                rightActions.transform,
                "V  Inspect",
                new Vector2(0f, 62f),
                new Vector2(180f, 116f),
                () => { if (game != null && game.Player != null) game.Player.DispatchInspect(); });

            touchPutAwayButton = CreateButton(
                "Touch Put Away Button",
                rightActions.transform,
                "BS  Put Away",
                new Vector2(0f, 124f),
                new Vector2(180f, 178f),
                () => { if (game != null && game.Player != null) game.Player.DispatchPutAway(); });

            touchPauseButton = CreateButton(
                "Touch Pause Button",
                rightActions.transform,
                "ESC  Pause",
                new Vector2(0f, 186f),
                new Vector2(180f, 240f),
                () => { if (game != null) game.HandleEscape(); });

            // Bottom Action Bar (Contextual physical controls)
            var bottomActions = CreatePanel(
                "Touch Secondary Actions",
                touchControlsRoot.transform,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(-280f, 6f),
                new Vector2(280f, 58f),
                Color.clear);
            var bottomImg = bottomActions.GetComponent<Image>();
            if (bottomImg != null)
            {
                bottomImg.raycastTarget = false;
            }

            touchAmountMinusButton = CreateButton(
                "Touch Amount Minus Button",
                bottomActions.transform,
                "[ -1g",
                new Vector2(0f, 2f),
                new Vector2(68f, 50f),
                () => { if (game != null && game.Player != null) game.Player.DispatchAmount(-1f); });

            touchAmountPlusButton = CreateButton(
                "Touch Amount Plus Button",
                bottomActions.transform,
                "] +1g",
                new Vector2(72f, 2f),
                new Vector2(140f, 50f),
                () => { if (game != null && game.Player != null) game.Player.DispatchAmount(1f); });

            touchHeatButton = CreateButton(
                "Touch Heat Button",
                bottomActions.transform,
                "HEAT +",
                new Vector2(144f, 2f),
                new Vector2(218f, 50f),
                () => { if (game != null && game.Player != null) game.Player.DispatchTemperatureStep(1f); });

            touchCoolButton = CreateButton(
                "Touch Cool Button",
                bottomActions.transform,
                "COOL -",
                new Vector2(222f, 2f),
                new Vector2(296f, 50f),
                () => { if (game != null && game.Player != null) game.Player.DispatchTemperatureStep(-1f); });

            touchDiluteButton = CreateButton(
                "Touch Dilute Button",
                bottomActions.transform,
                "F8 · DILUTE",
                new Vector2(300f, 2f),
                new Vector2(382f, 50f),
                () => { if (game != null && game.Player != null) game.Player.DispatchDilute(); });

            touchCollectButton = CreateButton(
                "Touch Collect Button",
                bottomActions.transform,
                "C · COLLECT",
                new Vector2(386f, 2f),
                new Vector2(468f, 50f),
                () => { if (game != null && game.Player != null) game.Player.DispatchCollect(); });

            touchInventoryButton = CreateButton(
                "Touch Inventory Button",
                bottomActions.transform,
                "I · STOCK",
                new Vector2(472f, 2f),
                new Vector2(554f, 50f),
                () => { if (game != null && game.Player != null) game.Player.DispatchInventory(); });

            touchInventoryButton.gameObject.SetActive(!DesktopLabGame.StudentMode);
            var left = new[] { touchAmountMinusButton, touchAmountPlusButton, touchHeatButton, touchCoolButton, touchDiluteButton };
            for (var i = 0; i < left.Length; i++)
            {
                left[i].transform.SetParent(leftActions.transform, false);
                var row = left.Length - 1 - i;
                SetTouchTarget(left[i], new Vector2(0f, 4f + row * 46f), new Vector2(150f, 44f + row * 46f));
            }
            var right = new[] { touchCollectButton, touchInteractButton, touchInspectButton,
                touchPutAwayButton, touchPauseButton, touchInventoryButton };
            for (var i = 0; i < right.Length; i++)
            {
                right[i].transform.SetParent(rightActions.transform, false);
                SetTouchTarget(right[i], new Vector2(0f, 4f + i * 46f), new Vector2(150f, 44f + i * 46f));
            }
            SetCompactTouchStyle(left);
            SetCompactTouchStyle(right);
            touchControlsRoot.SetActive(touchControlsEnabled);
        }

        private static void SetTouchTarget(Button button, Vector2 min, Vector2 max)
        {
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.offsetMin = min; rect.offsetMax = max;
            var label = button.GetComponentInChildren<Text>();
            label.fontSize = 14;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 13;
            label.resizeTextMaxSize = 14;
            label.rectTransform.offsetMin = new Vector2(6f, 0f);
            label.rectTransform.offsetMax = new Vector2(-6f, 0f);
        }

        private static void SetCompactTouchStyle(Button[] buttons)
        {
            for (var i = 0; i < buttons.Length; i++)
            {
                var image = buttons[i].GetComponent<Image>();
                var outline = buttons[i].GetComponent<Outline>();
                var normal = new Color(0.035f, 0.055f, 0.07f, 0.55f);
                var hover = new Color(0.20f, 0.15f, 0.08f, 0.88f);
                var colors = buttons[i].colors;
                colors.normalColor = normal;
                colors.highlightedColor = hover;
                colors.selectedColor = hover;
                colors.pressedColor = new Color(0.30f, 0.21f, 0.08f, 0.92f);
                buttons[i].colors = colors;
                image.color = normal;
                outline.effectColor = new Color(0.91f, 0.66f, 0.25f, 0.72f);
                outline.effectDistance = new Vector2(1f, -1f);
            }
        }

        private void CreateInspector(Transform parent)
        {
            inspectorPanel = CreatePanel(
                "Inspector",
                parent,
                new Vector2(1f, 0f),
                Vector2.one,
                new Vector2(1f, 0.5f),
                new Vector2(-430f, 66f),
                new Vector2(-16f, -16f),
                LabTheme.WithAlpha(LabTheme.UiCard, 0.96f));
            inspectorRect = inspectorPanel.GetComponent<RectTransform>();
            inspectorGroup = inspectorPanel.AddComponent<CanvasGroup>();
            AddOutline(inspectorPanel, LabTheme.WithAlpha(Color.white, 0.10f), new Vector2(1f, -1f));

            var rule = CreatePanel(
                "Inspector Header",
                inspectorPanel.transform,
                new Vector2(0f, 1f),
                Vector2.one,
                new Vector2(0f, 1f),
                Vector2.zero,
                new Vector2(0f, 72f),
                LabTheme.UiCardHeader);
            CreatePanel(
                "Inspector Header Rule",
                rule.transform,
                Vector2.zero,
                new Vector2(1f, 0f),
                Vector2.zero,
                Vector2.zero,
                new Vector2(0f, 1f),
                LabTheme.WithAlpha(Color.white, 0.08f));

            CreateText(
                "Inspector Title",
                rule.transform,
                "ANALYSIS · V TO CLOSE",
                bodyFont,
                13,
                FontStyle.Bold,
                LabTheme.UiText,
                TextAnchor.MiddleLeft,
                Vector2.zero,
                Vector2.one,
                new Vector2(18f, 0f),
                new Vector2(-120f, 0f));

            inspectorCloseButton = CreateButton(
                "Inspector Close Button",
                rule.transform,
                "CLOSE · F",
                new Vector2(296f, 14f),
                new Vector2(398f, 58f),
                () => { if (game != null && game.Player != null) game.Player.DispatchInspect(); });

            selectedSection = new GameObject("Chemical Section", typeof(RectTransform));
            selectedSection.transform.SetParent(inspectorPanel.transform, false);
            Stretch(selectedSection.GetComponent<RectTransform>(), new Vector2(0f, 0f), Vector2.one, new Vector2(18f, 106f), new Vector2(-18f, -84f));

            selectedFormulaText = CreateText(
                "Chemical Formula",
                selectedSection.transform,
                "—",
                monoFont,
                30,
                FontStyle.Bold,
                LabTheme.UiFormula,
                TextAnchor.UpperLeft,
                new Vector2(0f, 1f),
                Vector2.one,
                new Vector2(0f, -50f),
                Vector2.zero);

            selectedNameText = CreateText(
                "Chemical Name",
                selectedSection.transform,
                "No sample in hand",
                displayFont,
                18,
                FontStyle.Bold,
                LabTheme.UiText,
                TextAnchor.UpperLeft,
                new Vector2(0f, 1f),
                Vector2.one,
                new Vector2(0f, -88f),
                new Vector2(0f, -54f));

            selectedDetailsText = CreateText(
                "Chemical Details",
                selectedSection.transform,
                "Go to chemical storage and press E to pick up a sample.",
                bodyFont,
                15,
                FontStyle.Normal,
                LabTheme.UiTextDim,
                TextAnchor.UpperLeft,
                Vector2.zero,
                Vector2.one,
                new Vector2(0f, 0f),
                new Vector2(0f, -96f));
            selectedDetailsText.resizeTextMinSize = 13;

            vesselSection = new GameObject("Vessel Section", typeof(RectTransform));
            vesselSection.transform.SetParent(inspectorPanel.transform, false);
            Stretch(vesselSection.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(18f, 106f), new Vector2(-18f, -84f));

            vesselTitleText = CreateText(
                "Vessel Title",
                vesselSection.transform,
                "Clean reaction vessel",
                displayFont,
                24,
                FontStyle.Bold,
                LabTheme.UiText,
                TextAnchor.UpperLeft,
                new Vector2(0f, 1f),
                Vector2.one,
                new Vector2(0f, -46f),
                Vector2.zero);

            vesselEquationText = CreateText(
                "Equation",
                vesselSection.transform,
                "—",
                monoFont,
                15,
                FontStyle.Bold,
                LabTheme.UiEquation,
                TextAnchor.UpperLeft,
                new Vector2(0f, 1f),
                Vector2.one,
                new Vector2(0f, -86f),
                new Vector2(0f, -50f));

            vesselDetailsText = CreateText(
                "Vessel Details",
                vesselSection.transform,
                "Clean vessel — no chemicals loaded.",
                bodyFont,
                15,
                FontStyle.Normal,
                LabTheme.UiTextDim,
                TextAnchor.UpperLeft,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                new Vector2(0f, -96f));
            vesselDetailsText.resizeTextMinSize = 13;

            selectedDetailsScroll = MakeScrollable(selectedDetailsText);
            vesselDetailsScroll = MakeScrollable(vesselDetailsText);
            selectedDetailsScroll.scrollSensitivity = 0f;
            vesselDetailsScroll.scrollSensitivity = 0f;

            var inspectorActions = CreatePanel(
                "Inspector Actions Bar",
                inspectorPanel.transform,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 98f),
                LabTheme.UiCardHeader);
            CreatePanel(
                "Inspector Actions Rule",
                inspectorActions.transform,
                new Vector2(0f, 1f),
                Vector2.one,
                new Vector2(0f, 1f),
                Vector2.zero,
                new Vector2(0f, 1f),
                LabTheme.WithAlpha(Color.white, 0.08f));

            inspectorHeatButton = CreateButton(
                "Inspector Heat Button",
                inspectorActions.transform,
                "+25°C",
                new Vector2(8f, 4f),
                new Vector2(132f, 42f),
                () => { if (game != null && game.Player != null) game.Player.DispatchTemperatureStep(1f); });

            inspectorCoolButton = CreateButton(
                "Inspector Cool Button",
                inspectorActions.transform,
                "-25°C",
                new Vector2(142f, 4f),
                new Vector2(266f, 42f),
                () => { if (game != null && game.Player != null) game.Player.DispatchTemperatureStep(-1f); });

            inspectorDiluteButton = CreateButton(
                "Inspector Dilute Button",
                inspectorActions.transform,
                "DILUTE 50 mL",
                new Vector2(276f, 4f),
                new Vector2(406f, 42f),
                () => { if (game != null && game.Player != null) game.Player.DispatchDilute(); });

            inspectorCollectButton = CreateButton(
                "Inspector Collect Button",
                inspectorActions.transform,
                "COLLECT",
                new Vector2(8f, 52f),
                new Vector2(132f, 90f),
                () => { if (game != null && game.Player != null) game.Player.DispatchCollect(); });

            inspectorPutAwayButton = CreateButton(
                "Inspector Put Away Button",
                inspectorActions.transform,
                "PUT AWAY",
                new Vector2(142f, 52f),
                new Vector2(266f, 90f),
                () => { if (game != null && game.Player != null) game.Player.DispatchPutAway(); });

            inspectorInventoryButton = CreateButton(
                "Inspector Inventory Button",
                inspectorActions.transform,
                "KHO",
                new Vector2(276f, 52f),
                new Vector2(406f, 90f),
                () => { if (game != null && game.Player != null) game.Player.DispatchInventory(); });
            inspectorInventoryButton.gameObject.SetActive(!DesktopLabGame.StudentMode);
            FitInspectorAction(inspectorHeatButton);
            FitInspectorAction(inspectorCoolButton);
            FitInspectorAction(inspectorDiluteButton);
            FitInspectorAction(inspectorCollectButton);
            FitInspectorAction(inspectorPutAwayButton);
            FitInspectorAction(inspectorInventoryButton);

            ShowChemicalSection();
        }

        private static void FitInspectorAction(Button button)
        {
            var label = button == null ? null : button.GetComponentInChildren<Text>();
            if (label == null) return;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 13;
            label.resizeTextMaxSize = 15;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private void CreatePauseOverlay(Transform parent)
        {
            pauseOverlay = CreatePanel(
                "Pause Overlay",
                parent,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.04f, 0.05f, 0.07f, 0.88f));
            pauseOverlay.GetComponent<Image>().raycastTarget = true;

            var card = CreatePanel(
                "Pause Card",
                pauseOverlay.transform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-330f, -250f),
                new Vector2(330f, 250f),
                LabTheme.WithAlpha(LabTheme.UiCard, 0.96f));
            AddOutline(card, LabTheme.WithAlpha(Color.white, 0.12f), new Vector2(1f, -1f));

            CreateText(
                "Pause Title",
                card.transform,
                "PRACTICAL PAUSED",
                displayFont,
                27,
                FontStyle.Bold,
                LabTheme.UiText,
                TextAnchor.UpperLeft,
                Vector2.zero,
                Vector2.one,
                new Vector2(36f, 368f),
                new Vector2(-36f, -30f));

            var pauseCopyLeft = CreateText(
                "Pause Copy Left",
                card.transform,
                "CURRENT EXPERIMENT: None\n\nMOVE  WASD\nLOOK  Mouse\nZOOM  Z / wheel\nSELECT CHEMICAL  1–9\nTAKE / STAGE  E\nLOAD INTO VESSEL  F\nPUT AWAY  Backspace\nMASS  [ ]",
                bodyFont,
                15,
                FontStyle.Normal,
                LabTheme.UiTextDim,
                TextAnchor.UpperLeft,
                Vector2.zero,
                Vector2.one,
                new Vector2(36f, 190f),
                new Vector2(-340f, -98f));
            pauseCopyLeft.resizeTextMinSize = 13;

            var pauseCopyRight = CreateText(
                "Pause Copy Right",
                card.transform,
                "HEAT  R / PgUp\nCOOL  PgDn\nDILUTE  F8\nCOLLECT / CLEAR  C\nINSPECT  V · scroll · V/Esc close\nEXPERIMENTS  Tab / Q\nTITRATION  N start, T dispense\nAUDIO  F9\nREDUCED MOTION  F10\nPAUSE  Esc",
                bodyFont,
                15,
                FontStyle.Normal,
                LabTheme.UiTextDim,
                TextAnchor.UpperLeft,
                Vector2.zero,
                Vector2.one,
                new Vector2(340f, 190f),
                new Vector2(-36f, -98f));
            pauseCopyRight.resizeTextMinSize = 13;

            resumeButton = CreateButton(
                "Resume Button",
                card.transform,
                "START / RESUME PRACTICAL",
                new Vector2(36f, 112f),
                new Vector2(624f, 162f),
                game.ResumeFromUi,
                true);

            CreateButton("Pause Experiments Button", card.transform,
                "EXPERIMENTS", new Vector2(36f, 48f), new Vector2(220f, 98f),
                ShowExperimentsPanel);

            CreateButton(
                "Settings Button",
                card.transform,
                "SETTINGS",
                new Vector2(232f, 48f),
                new Vector2(416f, 98f),
                ShowSettingsFromPauseMenu);

            CreateButton(
                "Back To Main Menu Button",
                card.transform,
                "BACK TO MAIN MENU",
                new Vector2(428f, 48f),
                new Vector2(624f, 98f),
                game.ReturnToMainMenuFromUi);
        }

        private void CreateMainMenuOverlay(Transform parent)
        {
            mainMenuOverlay = CreatePanel(
                "Main Menu Overlay",
                parent,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.04f, 0.05f, 0.07f, 0.88f));
            mainMenuOverlay.GetComponent<Image>().raycastTarget = true;

            var card = CreatePanel(
                "Main Menu Card",
                mainMenuOverlay.transform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-330f, -250f),
                new Vector2(330f, 250f),
                LabTheme.WithAlpha(LabTheme.UiCard, 0.96f));
            AddOutline(card, LabTheme.WithAlpha(Color.white, 0.12f), new Vector2(1f, -1f));

            CreateText(
                "Main Menu Eyebrow",
                card.transform,
                "CHEMISTRY SIMULATION · 3D LABORATORY",
                bodyFont,
                13,
                FontStyle.Bold,
                LabTheme.UiAccent,
                TextAnchor.UpperLeft,
                Vector2.zero,
                Vector2.one,
                new Vector2(36f, 410f),
                new Vector2(-36f, -28f));

            CreateText(
                "Main Menu Title",
                card.transform,
                "CHEMISTRY LAB",
                displayFont,
                38,
                FontStyle.Bold,
                LabTheme.UiText,
                TextAnchor.UpperLeft,
                Vector2.zero,
                Vector2.one,
                new Vector2(36f, 334f),
                new Vector2(-36f, -68f));

            CreateText(
                "Main Menu Copy",
                card.transform,
                "Freely explore chemicals, reaction conditions and laboratory safety.\n\n"
                + "STARTER MISSION\n"
                + "Take CuSO₄·5H₂O and NaOH, stage each sample on the vessel tray, then load them to form blue Cu(OH)₂.",
                bodyFont,
                16,
                FontStyle.Normal,
                LabTheme.UiTextDim,
                TextAnchor.UpperLeft,
                Vector2.zero,
                Vector2.one,
                new Vector2(36f, 210f),
                new Vector2(-36f, -146f));

            mainMenuStartButton = CreateButton(
                "Start Game Button",
                card.transform,
                "START / CONTINUE",
                new Vector2(36f, 120f),
                new Vector2(376f, 174f),
                game.ResumeFromUi,
                true);

            mainMenuExperimentsButton = CreateButton(
                "Main Menu Experiments Button",
                card.transform,
                "EXPERIMENTS",
                new Vector2(390f, 120f),
                new Vector2(624f, 174f),
                ShowExperimentsPanel);

            CreateButton(
                "Main Menu Settings Button",
                card.transform,
                "SETTINGS",
                new Vector2(36f, 50f),
                new Vector2(314f, 104f),
                ShowSettingsFromMainMenu);

            CreateButton(
                "Main Menu Quit Button",
                card.transform,
                "QUIT TO DESKTOP",
                new Vector2(336f, 50f),
                new Vector2(624f, 104f),
                game.QuitToDesktop);
        }

        private void CreateSettingsOverlay(Transform parent)
        {
            settingsOverlay = CreatePanel(
                "Settings Overlay",
                parent,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.04f, 0.05f, 0.07f, 0.88f));
            settingsOverlay.GetComponent<Image>().raycastTarget = true;

            var card = CreatePanel(
                "Settings Card",
                settingsOverlay.transform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-330f, -285f),
                new Vector2(330f, 285f),
                LabTheme.WithAlpha(LabTheme.UiCard, 0.96f));
            AddOutline(card, LabTheme.WithAlpha(Color.white, 0.12f), new Vector2(1f, -1f));

            CreateText(
                "Settings Title",
                card.transform,
                "SETTINGS",
                displayFont,
                32,
                FontStyle.Bold,
                LabTheme.UiText,
                TextAnchor.UpperLeft,
                Vector2.zero,
                Vector2.one,
                new Vector2(36f, 470f),
                new Vector2(-36f, -34f));

            CreateText(
                "Settings Copy",
                card.transform,
                "Changes are saved automatically for the next session.",
                bodyFont,
                15,
                FontStyle.Normal,
                LabTheme.UiTextDim,
                TextAnchor.UpperLeft,
                Vector2.zero,
                Vector2.one,
                new Vector2(36f, 414f),
                new Vector2(-36f, -92f));

            var languageButton = CreateButton(
                "Language Button",
                card.transform,
                "LANGUAGE · ENGLISH",
                new Vector2(36f, 320f),
                new Vector2(624f, 374f),
                game.ToggleLanguage);
            languageButtonText = languageButton.GetComponentInChildren<Text>();

            var audioButton = CreateButton(
                "Settings Audio Button",
                card.transform,
                "AUDIO · ON",
                new Vector2(36f, 250f),
                new Vector2(624f, 304f),
                game.ToggleAudio);
            audioButtonText = audioButton.GetComponentInChildren<Text>();

            var reducedMotionButton = CreateButton(
                "Reduced Motion Button",
                card.transform,
                "REDUCED MOTION · OFF",
                new Vector2(36f, 180f),
                new Vector2(624f, 234f),
                game.ToggleReducedMotion);
            reducedMotionButtonText = reducedMotionButton.GetComponentInChildren<Text>();

            var fullscreenButton = CreateButton(
                "Fullscreen Button",
                card.transform,
                "DISPLAY · FULLSCREEN",
                new Vector2(36f, 110f),
                new Vector2(624f, 164f),
                game.ToggleFullscreen);
            fullscreenButtonText = fullscreenButton.GetComponentInChildren<Text>();

            settingsBackButton = CreateButton(
                "Settings Back Button",
                card.transform,
                "BACK",
                new Vector2(36f, 40f),
                new Vector2(624f, 94f),
                ReturnFromSettings);
        }

        private void ShowSettings()
        {
            SetMenuState(false, false, true);
            if (settingsBackButton != null)
            {
                settingsBackButton.Select();
            }
        }

        private void SetMenuState(bool mainMenu, bool pause, bool settings)
        {
            if (ExperimentsVisible) CloseExperimentsPanel();
            var inMenu = mainMenu || pause || settings;
            if (touchControlsRoot != null)
            {
                touchControlsRoot.SetActive(touchControlsEnabled && !inMenu && !ReactionPresentationVisible);
            }

            if (inMenu)
            {
                if (moveTouchZone != null) moveTouchZone.ResetPointer();
                if (lookTouchZone != null) lookTouchZone.ResetPointer();
            }

            if (mainMenuOverlay != null)
            {
                mainMenuOverlay.SetActive(mainMenu);
            }

            if (pauseOverlay != null)
            {
                pauseOverlay.SetActive(pause);
            }

            if (settingsOverlay != null)
            {
                settingsOverlay.SetActive(settings);
            }
        }

        private void SetNamedText(string objectName, string vietnamese, string english)
        {
            if (rootCanvas == null)
            {
                return;
            }

            var texts = rootCanvas.GetComponentsInChildren<Text>(true);
            for (var index = 0; index < texts.Length; index++)
            {
                if (texts[index].gameObject.name == objectName)
                {
                    texts[index].text = LabLocalization.Text(vietnamese, english);
                    return;
                }
            }
        }

        private void SetButtonLabel(string objectName, string vietnamese, string english)
        {
            if (rootCanvas == null)
            {
                return;
            }

            var buttons = rootCanvas.GetComponentsInChildren<Button>(true);
            for (var index = 0; index < buttons.Length; index++)
            {
                if (buttons[index].gameObject.name != objectName)
                {
                    continue;
                }

                var label = buttons[index].GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    label.text = LabLocalization.Text(vietnamese, english);
                }

                return;
            }
        }

        private static string DisplayFamily(string family)
        {
            if (family == "Axit") return "Acid";
            if (family == "Bazơ") return "Base";
            if (family == "Muối") return "Salt";
            if (family == "Kim loại") return "Metal";
            if (family == "Oxit / peoxit") return "Oxide / peroxide";
            return family;
        }

        private static string LocalizeCondition(ReactionOutcome outcome)
        {
            if (outcome == null || !LabLocalization.IsEnglish)
            {
                return outcome == null ? "—" : outcome.ConditionSummary;
            }

            return outcome.TemperatureC.ToString("0.#") + " °C · "
                + (outcome.VolumeLitres * 1000d).ToString("0") + " mL · pH "
                + outcome.EstimatedPH.ToString("0.00") + " · "
                + outcome.TotalConcentrationMolar.ToString("0.000") + " M · "
                + outcome.RateClass;
        }

        private static string LocalizeCatalyst(string summary)
        {
            if (!LabLocalization.IsEnglish)
            {
                return summary;
            }

            if (string.IsNullOrWhiteSpace(summary))
            {
                return "No catalyst required";
            }

            if (summary.IndexOf("Không yêu cầu", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "No catalyst required";
            }

            return "Reaction profile: " + summary;
        }

        private static string LocalizeObservation(ReactionOutcome outcome)
        {
            if (outcome == null || !LabLocalization.IsEnglish)
            {
                return outcome == null ? "—" : outcome.Message;
            }

            if (outcome.Status != ReactionStatus.Reaction)
            {
                switch (outcome.Status)
                {
                    case ReactionStatus.Blocked:
                        return "Reaction blocked. Adjust the required conditions or safety controls.";
                    case ReactionStatus.Waiting:
                        return "Waiting for another reagent or a required condition.";
                    case ReactionStatus.NoMatch:
                        return "No supported reaction is predicted for the current mixture.";
                    default:
                        return "The vessel is ready.";
                }
            }

            switch (outcome.Effect)
            {
                case ReactionEffect.Precipitate:
                    return "A solid precipitate forms. Observe the product colour and settling.";
                case ReactionEffect.Gas:
                    return "Gas is released. Keep the vessel in the extraction bay and use the gas trap.";
                case ReactionEffect.Heat:
                    return "The mixture changes temperature as the reaction proceeds.";
                case ReactionEffect.Colour:
                    return "A visible colour change occurs in the mixture.";
                default:
                    return "A chemical transformation is observed in the vessel.";
            }
        }

        private static string LocalizeReactionStatus(ReactionStatus status)
        {
            switch (status)
            {
                case ReactionStatus.Reaction: return "REACTION";
                case ReactionStatus.Blocked: return "REACTION BLOCKED";
                case ReactionStatus.Waiting: return "WAITING FOR REAGENT";
                case ReactionStatus.NoMatch: return "NO PREDICTED REACTION";
                default: return "CLEAN VESSEL";
            }
        }

        private void CreateCrosshair(Transform parent)
        {
            var horizontal = CreatePanel(
                "Crosshair Horizontal",
                parent,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-5f, -0.75f),
                new Vector2(5f, 0.75f),
                new Color(0.92f, 0.94f, 0.96f, 0.65f));
            var vertical = CreatePanel(
                "Crosshair Vertical",
                parent,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-0.75f, -5f),
                new Vector2(0.75f, 5f),
                new Color(0.92f, 0.94f, 0.96f, 0.65f));
            horizontal.GetComponent<Image>().raycastTarget = false;
            vertical.GetComponent<Image>().raycastTarget = false;
        }

        private IEnumerator AnimateInspector(bool visible)
        {
            if (visible)
            {
                inspectorPanel.SetActive(true);
            }

            inspectorGroup.interactable = false;
            inspectorGroup.blocksRaycasts = false;
            var fromAlpha = inspectorGroup.alpha;
            var toAlpha = visible ? 1f : 0f;
            var fromPosition = inspectorRect.anchoredPosition;
            var toPosition = new Vector2(visible ? 0f : 36f, 0f);
            var elapsed = 0f;

            while (elapsed < LabTheme.DurationShort)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / LabTheme.DurationShort);
                var eased = 1f - Mathf.Pow(1f - t, 4f);
                inspectorGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, eased);
                inspectorRect.anchoredPosition = Vector2.LerpUnclamped(fromPosition, toPosition, eased);
                yield return null;
            }

            inspectorGroup.alpha = toAlpha;
            inspectorRect.anchoredPosition = toPosition;
            inspectorGroup.interactable = visible;
            inspectorGroup.blocksRaycasts = visible;
            if (!visible)
            {
                inspectorPanel.SetActive(false);
            }
        }

        private IEnumerator HideTransientLater()
        {
            yield return new WaitForSecondsRealtime(3.6f);
            transientText.transform.parent.gameObject.SetActive(false);
        }

        private ScrollRect MakeScrollable(Text text)
        {
            var oldRect = text.rectTransform;
            var viewport = new GameObject(text.name + " Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            viewport.transform.SetParent(oldRect.parent, false);
            var rect = viewport.GetComponent<RectTransform>();
            rect.anchorMin = oldRect.anchorMin; rect.anchorMax = oldRect.anchorMax;
            rect.offsetMin = oldRect.offsetMin; rect.offsetMax = oldRect.offsetMax;
            viewport.GetComponent<Image>().color = Color.clear;
            text.transform.SetParent(viewport.transform, false);
            oldRect.anchorMin = new Vector2(0f, 1f); oldRect.anchorMax = Vector2.one;
            oldRect.pivot = new Vector2(.5f, 1f); oldRect.offsetMin = Vector2.zero; oldRect.offsetMax = Vector2.zero;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var fitter = text.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.GetComponent<ScrollRect>();
            scroll.viewport = rect; scroll.content = oldRect; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35f;
            AttachScrollIndicator(scroll, rect, text.name + " Scroll Indicator");
            return scroll;
        }

        private void AttachScrollIndicator(ScrollRect scroll, RectTransform viewport, string name)
        {
            var indicator = new GameObject(name, typeof(RectTransform), typeof(Image));
            indicator.transform.SetParent(viewport.transform, false);
            var indicatorRect = indicator.GetComponent<RectTransform>();
            indicatorRect.anchorMin = indicatorRect.anchorMax = new Vector2(1f, 1f);
            indicatorRect.pivot = new Vector2(1f, 1f);
            indicatorRect.offsetMin = new Vector2(-7f, 0f);
            indicatorRect.offsetMax = new Vector2(-4f, 0f);
            var image = indicator.GetComponent<Image>();
            image.sprite = GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = new Color(.90f, .66f, .30f, .35f);
            image.raycastTarget = false;
            scrollIndicators.Add(new ScrollIndicatorDriver
            {
                Scroll = scroll,
                Viewport = viewport,
                Indicator = indicatorRect
            });
            scroll.verticalScrollbar = null;
        }

        private static void ResetInspectorScroll(ScrollRect scroll)
        {
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
        }

        private static GameObject CreatePanel(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color colour)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            var image = panel.GetComponent<Image>();
            image.color = colour;
            if (colour.a > 0.001f && name.IndexOf("Rule", System.StringComparison.Ordinal) < 0)
            {
                image.sprite = GetRoundedSprite();
                image.type = Image.Type.Sliced;
            }
            image.raycastTarget = false;
            return panel;
        }

        private static Sprite GetRoundedSprite()
        {
            if (roundedSprite != null) return roundedSprite;
            const int size = 64;
            const float radius = 15f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Lab Rounded Surface";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var nearestX = Mathf.Clamp(x + 0.5f, radius, size - radius);
                var nearestY = Mathf.Clamp(y + 0.5f, radius, size - radius);
                var distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f),
                    new Vector2(nearestX, nearestY));
                pixels[y * size + x] = new Color(1f, 1f, 1f,
                    Mathf.Clamp01(radius - distance + 0.5f));
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            roundedSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect,
                new Vector4(16f, 16f, 16f, 16f));
            roundedSprite.name = "Lab Rounded Surface";
            return roundedSprite;
        }

        private static Sprite GetRoundedBorderSprite()
        {
            if (roundedBorderSprite != null) return roundedBorderSprite;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Lab Rounded Border";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var outer = RoundedCoverage(x + 0.5f, y + 0.5f, size, 0f, 15f);
                var inner = RoundedCoverage(x + 0.5f, y + 0.5f, size, 2.5f, 12.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Max(0f, outer - inner));
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            roundedBorderSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect,
                new Vector4(16f, 16f, 16f, 16f));
            roundedBorderSprite.name = "Lab Rounded Border";
            return roundedBorderSprite;
        }

        private static float RoundedCoverage(float x, float y, float size, float inset, float radius)
        {
            var nearestX = Mathf.Clamp(x, inset + radius, size - inset - radius);
            var nearestY = Mathf.Clamp(y, inset + radius, size - inset - radius);
            var distance = Vector2.Distance(new Vector2(x, y), new Vector2(nearestX, nearestY));
            return Mathf.Clamp01(radius - distance + 0.5f);
        }

        private static Text CreateText(
            string name,
            Transform parent,
            string content,
            Font font,
            int fontSize,
            FontStyle style,
            Color colour,
            TextAnchor alignment,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            var rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            var text = textObject.GetComponent<Text>();
            text.text = content;
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = colour;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(13, fontSize - 3);
            text.resizeTextMaxSize = Mathf.Max(13, fontSize);
            text.supportRichText = true;
            text.raycastTarget = false;
            text.lineSpacing = 1.08f;
            return text;
        }

        private static void AddOutline(GameObject target, Color color, Vector2 distance)
        {
            var border = new GameObject("Glow Border", typeof(RectTransform), typeof(Image));
            border.transform.SetParent(target.transform, false);
            var rect = border.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            var padding = new Vector2(Mathf.Abs(distance.x), Mathf.Abs(distance.y));
            rect.offsetMin = -padding;
            rect.offsetMax = padding;
            var image = border.GetComponent<Image>();
            image.sprite = GetRoundedBorderSprite();
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
        }

        private Button CreateButton(
            string name,
            Transform parent,
            string label,
            Vector2 offsetMin,
            Vector2 offsetMax,
            UnityEngine.Events.UnityAction onClick,
            bool isPrimary = false)
        {
            var buttonObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(Image),
                typeof(Outline),
                typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            var normalBg = isPrimary ? LabTheme.UiButtonPrimary : LabTheme.UiButton;
            var hoverBg = isPrimary ? LabTheme.UiButtonPrimaryHover : LabTheme.UiButtonHover;
            var pressedBg = isPrimary ? LabTheme.UiButtonPrimaryPressed : LabTheme.UiButtonPressed;

            var image = buttonObject.GetComponent<Image>();
            image.color = normalBg;
            image.sprite = GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = true;

            var focusOutline = buttonObject.GetComponent<Outline>();
            focusOutline.effectColor = isPrimary
                ? new Color(0.90f, 0.66f, 0.24f, 0.65f)
                : new Color(1f, 1f, 1f, 0.12f);
            focusOutline.effectDistance = new Vector2(1f, -1f);
            focusOutline.useGraphicAlpha = false;
            focusOutline.enabled = true;

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = normalBg,
                highlightedColor = hoverBg,
                pressedColor = pressedBg,
                selectedColor = hoverBg,
                disabledColor = LabTheme.WithAlpha(LabTheme.UiButton, 0.4f),
                colorMultiplier = 1f,
                fadeDuration = LabTheme.DurationMicro
            };
            button.onClick.AddListener(onClick);

            var labelText = CreateText(
                "Label",
                buttonObject.transform,
                label,
                bodyFont,
                14,
                FontStyle.Bold,
                isPrimary ? LabTheme.UiEquation : LabTheme.UiText,
                TextAnchor.MiddleCenter,
                Vector2.zero,
                Vector2.one,
                new Vector2(14f, 0f),
                new Vector2(-14f, 0f));
            labelText.horizontalOverflow = HorizontalWrapMode.Overflow;
            labelText.verticalOverflow = VerticalWrapMode.Truncate;

            var feedback = buttonObject.AddComponent<DesktopLabButtonFeedback>();
            feedback.Initialise(game, focusOutline, isPrimary);
            return button;
        }

        private static void Stretch(
            RectTransform rect,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }

    public sealed class DesktopLabButtonFeedback :
        MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        ISelectHandler,
        IDeselectHandler
    {
        private DesktopLabGame game;
        private Outline focusOutline;
        private bool isPrimary;
        private bool isSelected;

        public void Initialise(DesktopLabGame owner, Outline outline, bool primary = false)
        {
            game = owner;
            focusOutline = outline;
            isPrimary = primary;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (focusOutline != null)
            {
                focusOutline.effectColor = isPrimary
                    ? new Color(0.96f, 0.75f, 0.28f, 0.95f)
                    : new Color(0.90f, 0.66f, 0.24f, 0.75f);
                focusOutline.effectDistance = new Vector2(1f, -1f);
            }

            PlayHover();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (focusOutline != null && !isSelected)
            {
                focusOutline.effectColor = isPrimary
                    ? new Color(0.90f, 0.66f, 0.24f, 0.65f)
                    : new Color(1f, 1f, 1f, 0.12f);
                focusOutline.effectDistance = new Vector2(1f, -1f);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (game != null && game.AudioSystem != null)
            {
                game.AudioSystem.PlayUiClick();
            }
        }

        public void OnSelect(BaseEventData eventData)
        {
            isSelected = true;
            if (focusOutline != null)
            {
                focusOutline.effectColor = isPrimary
                    ? new Color(0.96f, 0.75f, 0.28f, 0.95f)
                    : new Color(0.90f, 0.66f, 0.24f, 0.85f);
                focusOutline.effectDistance = new Vector2(1f, -1f);
            }

            PlayHover();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            isSelected = false;
            if (focusOutline != null)
            {
                focusOutline.effectColor = isPrimary
                    ? new Color(0.90f, 0.66f, 0.24f, 0.65f)
                    : new Color(1f, 1f, 1f, 0.12f);
                focusOutline.effectDistance = new Vector2(1f, -1f);
            }
        }

        private void PlayHover()
        {
            if (game != null && game.AudioSystem != null)
            {
                game.AudioSystem.PlayUiHover();
            }
        }
    }
}
