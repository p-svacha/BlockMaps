using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WorldEditor
{
    /// <summary>
    /// Tool to build and remove solid blocks.
    /// <br/>With the helper grid enabled, blocks are built on the chosen altitude. Else they are attached to the hovered face. Removing always affects the hovered block.
    /// </summary>
    public class BlockTool : EditorTool
    {
        public override EditorToolId Id => EditorToolId.Block;
        public override string Name => "Build Blocks";
        public override Sprite Icon => ResourceManager.LoadSprite(IconBasePath + "Block");

        private const float PREVIEW_SCALE = 1.02f;

        private int BuildAltitude => int.Parse(AltitudeInput.text);

        private SurfaceDef SelectedSurface;
        private WallMaterialDef SelectedWallMaterial;

        private GameObject BuildPreview;

        [Header("Elements")]
        public UI_SelectionPanel SurfaceSelection;
        public UI_SelectionPanel MaterialSelection;
        public TMP_InputField AltitudeInput;
        public Toggle HelperGridToggle;

        public override void Init(BlockEditor editor)
        {
            base.Init(editor);
            HelperGridToggle.onValueChanged.AddListener((b) => ShowHelperGrid(b));

            SetAltitude(5);

            SurfaceSelection.Clear();
            foreach (SurfaceDef def in DefDatabase<SurfaceDef>.AllDefs.Where(x => x.Paintable))
                SurfaceSelection.AddElement(def.GetPreviewSprite(), Color.white, def.LabelCap, () => SelectSurface(def));
            SurfaceSelection.SelectFirstElement();

            MaterialSelection.Clear();
            foreach (WallMaterialDef def in DefDatabase<WallMaterialDef>.AllDefs)
                MaterialSelection.AddElement(def.UiSprite, Color.white, def.Label, () => SelectWallMaterial(def));
            MaterialSelection.SelectFirstElement();
        }

        private void SelectSurface(SurfaceDef def)
        {
            SelectedSurface = def;
        }
        private void SelectWallMaterial(WallMaterialDef def)
        {
            SelectedWallMaterial = def;
        }

        public override void UpdateTool()
        {
            UpdatePreview();
        }

        public override void HandleKeyboardInputs()
        {
            // Ctrl + mouse wheel: change altitude
            if (Input.GetKey(KeyCode.LeftControl))
            {
                if (Input.mouseScrollDelta.y < 0) SetAltitude(BuildAltitude - 1);
                if (Input.mouseScrollDelta.y > 0) SetAltitude(BuildAltitude + 1);
            }

            // H: Toggle helper grid
            if (Input.GetKeyDown(KeyCode.H)) ShowHelperGrid(!HelperGridToggle.isOn);
        }

        private void SetAltitude(int altitude)
        {
            if (altitude < 0) altitude = 0;
            if (altitude > World.MAX_ALTITUDE) altitude = World.MAX_ALTITUDE;
            AltitudeInput.text = altitude.ToString();
            Editor.AltitudeHelperPlane.transform.position = new Vector3(Editor.AltitudeHelperPlane.transform.position.x, BuildAltitude * World.NodeHeight, Editor.AltitudeHelperPlane.transform.position.z);
        }

        private void ShowHelperGrid(bool show)
        {
            Editor.AltitudeHelperPlane.SetActive(show);
            HelperGridToggle.isOn = show;
        }

        private void UpdatePreview()
        {
            // Check if we are hovering something to build on
            if (!TryGetBuildPosition(out Vector2Int coordinates, out int altitude) || !World.IsInWorld(coordinates))
            {
                BuildPreview.SetActive(false);
                return;
            }
            BuildPreview.SetActive(true);

            BuildPreview.transform.position = new Vector3(coordinates.x + 0.5f, (altitude + 0.5f) * World.NodeHeight, coordinates.y + 0.5f);
            BuildPreview.GetComponent<MeshRenderer>().material.color = World.CanBuildBlock(coordinates, altitude) ? Color.white : Color.red;
        }

        /// <summary>
        /// Returns if there is a position where a block would be built with the current mouse position, and which one it is.
        /// </summary>
        private bool TryGetBuildPosition(out Vector2Int coordinates, out int altitude)
        {
            // Build on helper grid
            if (HelperGridToggle.isOn)
            {
                coordinates = World.GetHoveredCoordinates(BuildAltitude);
                altitude = BuildAltitude;
                return true;
            }

            // Attach to side of hovered block
            if (World.HoveredWall != null && World.HoveredWall.IsBlockWall)
            {
                coordinates = HelperFunctions.GetCoordinatesInDirection(World.HoveredWall.WorldCoordinates, World.HoveredWall.Side);
                altitude = World.HoveredWall.MinAltitude;
                return true;
            }

            // Attach to top or underside of hovered node
            if (World.HoveredDynamicNode != null)
            {
                coordinates = World.HoveredDynamicNode.WorldCoordinates;
                altitude = IsHoveringUnderside() ? World.HoveredDynamicNode.BottomAltitude - 1 : World.HoveredDynamicNode.BaseAltitude;
                return true;
            }

            coordinates = Vector2Int.zero;
            altitude = 0;
            return false;
        }

        /// <summary>
        /// Returns if a block is currently hovered, and at which position it is.
        /// </summary>
        private bool TryGetHoveredBlock(out Vector2Int coordinates, out int altitude)
        {
            // Side of block is hovered
            if (World.HoveredWall != null && World.HoveredWall.IsBlockWall)
            {
                coordinates = World.HoveredWall.WorldCoordinates;
                altitude = World.HoveredWall.MinAltitude;
                return true;
            }

            // Top or underside of block is hovered
            if (World.HoveredDynamicNode != null && World.HoveredDynamicNode.HasBody)
            {
                DynamicNode node = World.HoveredDynamicNode;
                coordinates = node.WorldCoordinates;
                if (IsHoveringUnderside()) altitude = node.BottomAltitude;
                else altitude = node.IsFlat() ? node.BaseAltitude - 1 : node.BaseAltitude;
                return true;
            }

            coordinates = Vector2Int.zero;
            altitude = 0;
            return false;
        }

        /// <summary>
        /// Returns if the mouse is on the flat underside of the solid body of the hovered node.
        /// </summary>
        private bool IsHoveringUnderside()
        {
            DynamicNode node = World.HoveredDynamicNode;
            return node.HasBody && !node.IsGround && World.HoveredWorldPosition.y < (node.BottomAltitude + 0.5f) * World.NodeHeight && World.Camera.Camera.transform.position.y < World.HoveredWorldPosition.y;
        }

        public override void HandleLeftClick()
        {
            if (!TryGetBuildPosition(out Vector2Int coordinates, out int altitude)) return;
            if (!World.CanBuildBlock(coordinates, altitude)) return;

            World.BuildBlock(coordinates, altitude, SelectedSurface, SelectedWallMaterial, updateWorld: true);
        }

        public override void HandleRightClick()
        {
            if (!TryGetHoveredBlock(out Vector2Int coordinates, out int altitude)) return;
            if (!World.CanRemoveBlock(coordinates, altitude)) return;

            World.RemoveBlock(coordinates, altitude, SelectedSurface, updateWorld: true);
        }

        public override void OnSelect()
        {
            BuildPreview = GameObject.CreatePrimitive(PrimitiveType.Cube);
            GameObject.Destroy(BuildPreview.GetComponent<BoxCollider>());
            BuildPreview.GetComponent<MeshRenderer>().material = MaterialManager.BuildPreviewMaterial;
            BuildPreview.transform.localScale = new Vector3(1f, World.NodeHeight, 1f) * PREVIEW_SCALE;

            ShowHelperGrid(HelperGridToggle.isOn);
            SetAltitude(int.Parse(AltitudeInput.text));
        }
        public override void OnDeselect()
        {
            GameObject.Destroy(BuildPreview);
            BuildPreview = null;

            Editor.AltitudeHelperPlane.SetActive(false);
        }
    }
}
