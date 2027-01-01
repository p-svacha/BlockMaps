using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockmapFramework;
using System.Linq;

namespace WorldEditor
{
    public class UI_WorldDisplayOptions : MonoBehaviour
    {
        private BlockEditor Editor;
        private World World => Editor.World;

        [Header("Camera Info")]
        public TMP_InputField CameraPositionInput;
        public TMP_InputField CameraZoomInput;
        public TMP_InputField CameraAngleInput;
        public TMP_InputField CameraDirectionInput;

        [Header("World Content")]
        public TextMeshProUGUI NumGroundNodesText;
        public TextMeshProUGUI NumAirNodesText;
        public TextMeshProUGUI NumWallsText;
        public TextMeshProUGUI NumEntitiesText;
        public TextMeshProUGUI NumFencesText;

        [Header("Vision")]
        public TMP_Dropdown VisionModeDropdown;
        public GameObject VisionActorRow;
        public TMP_Dropdown VisionDropdown;
        public GameObject ExplorationRow;
        public Button ResetExplorationButton;
        public Button ExploreEverythingButton;

        [Header("Display Settings")]
        public TMP_Dropdown VisionCutoffDropdown;
        public TMP_InputField VisionCutoffAltitudeInput;
        public TMP_InputField VisionCutoffPerspectiveHeightInput;
        public TMP_InputField VisionCutoffTargetInput;

        public Toggle GridToggle;
        public Toggle TextureToggle;
        public Toggle BlendToggle;
        public Toggle NavmeshToggle;

        public void Init(BlockEditor editor)
        {
            Editor = editor;

            VisionModeDropdown.onValueChanged.AddListener(VisionModeDropdown_OnValueChanged);
            VisionDropdown.onValueChanged.AddListener(VisionDropdown_OnValueChanged);
            ResetExplorationButton.onClick.AddListener(ResetExplorationButton_OnClick);
            ExploreEverythingButton.onClick.AddListener(ExploreEverythingButton_OnClick);

            GridToggle.onValueChanged.AddListener((b) => World.ShowGridOverlay(b));
            TextureToggle.onValueChanged.AddListener((b) => World.ShowTextures(b));
            BlendToggle.onValueChanged.AddListener((b) => World.ShowTileBlending(b));
            NavmeshToggle.onValueChanged.AddListener((b) => World.ShowNavmesh(b));
            VisionCutoffDropdown.onValueChanged.AddListener((v) => World.SetVisionCutoffMode((VisionCutoffMode)v));
            VisionCutoffAltitudeInput.onValueChanged.AddListener(VisionCutoffAltitudeInput_OnValueChanged);
            VisionCutoffPerspectiveHeightInput.onValueChanged.AddListener(VisionCutoffHeightInput_OnValueChanged);

            // Vision mode dropdown
            List<string> visionModeOptions = new List<string>();
            foreach (VisionMode mode in System.Enum.GetValues(typeof(VisionMode))) visionModeOptions.Add(mode.ToString());
            VisionModeDropdown.AddOptions(visionModeOptions);

            // Vision cutoff dropdown
            List<string> visionCutoffOptions = new List<string>();
            foreach(VisionCutoffMode mode in System.Enum.GetValues(typeof(VisionCutoffMode))) visionCutoffOptions.Add(mode.ToString());
            VisionCutoffDropdown.AddOptions(visionCutoffOptions);
        }
        public void OnNewWorld()
        {
            gameObject.SetActive(true);

            // Hooks
            World.OnWorldContentChanged += UpdateWorldContent;

            // Vision Dropdown
            VisionDropdown.ClearOptions();
            List<string> visionOptions = new List<string>() { "Everything" };
            foreach (Actor p in World.GetAllActors()) visionOptions.Add(p.Label);
            VisionDropdown.AddOptions(visionOptions);

            RefreshSettings();

            UpdateWorldContent();
        }

        private void Update()
        {
            UpdateCameraInfo();
        }
        public void HandleKeyboardInputs()
        {
            // G - Toggle Grid
            if (Input.GetKeyDown(KeyCode.G))
            {
                World.ToggleGridOverlay();
                RefreshSettings();
            }

            // N - Toggle Navmesh
            if (Input.GetKeyDown(KeyCode.N))
            {
                World.ToggleNavmesh();
                RefreshSettings();
            }

            // T - Texture mode
            if (Input.GetKeyDown(KeyCode.T))
            {
                World.ToggleTextureMode();
                RefreshSettings();
            }

            // B - Surface blending
            if (Input.GetKeyDown(KeyCode.B))
            {
                World.ToggleTileBlending();
                RefreshSettings();
            }

            // V - Enable perspective vision cutoff
            if(Input.GetKeyDown(KeyCode.V))
            {
                if(World.HoveredEntity != null && World.HoveredEntity.IsInWorld)
                {
                    World.EnablePerspectiveVisionCutoff(World.HoveredEntity);
                    RefreshSettings();
                }
            }

            // Alt + Scroll - Enable absolute vision cutoff and change its altitude
            if (Input.GetKey(KeyCode.LeftAlt))
            {
                if (Input.mouseScrollDelta.y < 0)
                {
                    SetVisionCutoffAlitude(World.DisplaySettings.VisionCutoffAltitude - 1);
                }
                if (Input.mouseScrollDelta.y > 0)
                {
                    SetVisionCutoffAlitude(World.DisplaySettings.VisionCutoffAltitude + 1);
                }
            }
        }

        #region Camera Info

        private void UpdateCameraInfo()
        {
            CameraPositionInput.text = BlockmapCamera.Instance.CurrentPosition.ToString();
            CameraZoomInput.text = BlockmapCamera.Instance.CurrentZoom.ToString("0.#");
            CameraAngleInput.text = BlockmapCamera.Instance.CurrentAngle.ToString("0.#");
            CameraDirectionInput.text = BlockmapCamera.Instance.CurrentFacingDirection.ToString();
        }

        #endregion

        #region World Content

        private void UpdateWorldContent()
        {
            NumGroundNodesText.text = World.GetAllGroundNodes().Count.ToString();
            NumAirNodesText.text = World.GetAllAirNodes().Count.ToString();
            NumWallsText.text = World.GetAllWalls().Count.ToString();
            NumEntitiesText.text = World.GetAllEntities().Count.ToString();
            NumFencesText.text = World.GetAllFences().Count.ToString();
        }

        #endregion

        #region Vision

        private void VisionModeDropdown_OnValueChanged(int value)
        {
            World.SetVisionMode((VisionMode)value);
            RefreshVisionRows();
        }

        /// <summary>
        /// Hides everything that has no effect while the vision is off.
        /// </summary>
        private void RefreshVisionRows()
        {
            VisionActorRow.SetActive(World.VisionMode != VisionMode.Off);
            ExplorationRow.SetActive(World.VisionMode != VisionMode.Off);
        }

        private void VisionDropdown_OnValueChanged(int value)
        {
            World.SetActiveVisionActor(GetSelectedPlayer());
        }
        private void ResetExplorationButton_OnClick()
        {
            Actor p = GetSelectedPlayer();
            if(p != null) World.ResetExploration(p);
        }
        private void ExploreEverythingButton_OnClick()
        {
            Actor p = GetSelectedPlayer();
            if (p != null) World.ExploreEverything(p);
        }

        private Actor GetSelectedPlayer()
        {
            if (VisionDropdown.value == 0) return null;
            else return World.GetActor(VisionDropdown.options[VisionDropdown.value].text);
        }

        #endregion

        #region Display Settings

        private void VisionCutoffAltitudeInput_OnValueChanged(string value)
        {
            if(int.TryParse(value, out int v)) World.SetVisionCutoffAltitude(v);
        }
        private void VisionCutoffHeightInput_OnValueChanged(string value)
        {
            if (int.TryParse(value, out int v)) World.SetVisionCutoffPerspectiveHeight(v);
        }
        private void SetVisionCutoffAlitude(int alt)
        {
            VisionCutoffDropdown.value = (int)VisionCutoffMode.AbsoluteCutoff;
            World.SetVisionCutoffAltitude(alt);
            VisionCutoffAltitudeInput.text = World.DisplaySettings.VisionCutoffAltitude.ToString();
        }

        public void RefreshSettings()
        {
            gameObject.SetActive(World != null);
            if (World == null) return;

            VisionModeDropdown.value = (int)World.VisionMode;
            RefreshVisionRows();
            if (World.ActiveVisionActor == null) VisionDropdown.value = 0;
            else VisionDropdown.value = VisionDropdown.options.Where(x => x.text == World.ActiveVisionActor.Label).Select(x => VisionDropdown.options.IndexOf(x)).First();

            GridToggle.isOn = World.DisplaySettings.IsShowingGrid;
            TextureToggle.isOn = World.DisplaySettings.IsShowingTextures;
            BlendToggle.isOn = World.DisplaySettings.IsShowingTileBlending;
            NavmeshToggle.isOn = World.DisplaySettings.IsShowingNavmesh;
            VisionCutoffDropdown.value = (int)World.DisplaySettings.VisionCutoffMode;
            VisionCutoffAltitudeInput.text = World.DisplaySettings.VisionCutoffAltitude.ToString();
            VisionCutoffPerspectiveHeightInput.text = World.DisplaySettings.VisionCutoffPerpectiveHeight.ToString();
            VisionCutoffTargetInput.text = World.DisplaySettings.PerspectiveVisionCutoffTarget?.LabelCapWord;
        }

        #endregion
    }
}
