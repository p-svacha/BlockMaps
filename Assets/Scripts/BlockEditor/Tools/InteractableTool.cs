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
    /// Places entities that can be used to change their state, like doors.
    /// </summary>
    public class InteractableTool : EditorTool
    {
        public override EditorToolId Id => EditorToolId.Interactable;
        public override string Name => "Place Interactables";
        public override Sprite Icon => ResourceManager.LoadSprite(IconBasePath + "Interactable");

        private EntityPlacementPreview BuildPreview;
        private int Height => int.Parse(HeightInput.text);
        private EntityDef SelectedEntity;
        private Direction CurrentRotation;
        private EntitySpawnProperties SpawnProperties;

        [Header("Elements")]
        public UI_SelectionPanel EntitySelection;
        public TMP_InputField HeightInput;
        public Toggle MirrorToggle;

        public override void Init(BlockEditor editor)
        {
            base.Init(editor);

            CurrentRotation = Direction.N;

            EntitySelection.Clear();
            foreach (EntityDef def in DefDatabase<EntityDef>.AllDefs.Where(x => x.HasCompProperties<CompProperties_Interactable>()))
            {
                EntitySelection.AddElement(def.UiSprite, Color.white, def.LabelCap, () => SelectEntity(def));
            }

            EntitySelection.SelectFirstElement();
        }

        public void SelectEntity(EntityDef def)
        {
            SelectedEntity = def;
            if (BuildPreview != null) BuildPreview.SetDef(def);
        }

        public override void UpdateTool()
        {
            // Preview
            if (World.HoveredNode != null)
            {
                if (HeightInput.text == "") return;

                // Generate spawn properties
                EntitySpawnPositionProperties_CenteredOnPosition positionProperties = new EntitySpawnPositionProperties_CenteredOnPosition(World.HoveredNode, World.HoveredWorldPosition);
                SpawnProperties = new EntitySpawnProperties(World)
                {
                    Def = SelectedEntity,
                    PositionProperties = positionProperties,
                    Rotation = CurrentRotation,
                    Mirrored = MirrorToggle.isOn,
                    CustomHeight = SelectedEntity.VariableHeight ? Height : 0,
                };
                SpawnProperties.Validate(inWorldGen: false, out _);
                SpawnProperties.Resolve();

                // Check if entity can be placed
                bool canPlace = EntitySpawner.CanSpawnEntity(SpawnProperties, inWorldGen: false, out string failReason);

                BuildPreview.Show(SpawnProperties, positionProperties, canPlace);
                if (canPlace) Tooltip.Instance.gameObject.SetActive(false);
                else Tooltip.Instance.Init(Tooltip.TooltipType.TextOnly, "", failReason);
            }
            else BuildPreview.Hide();
        }

        public override void HandleKeyboardInputs()
        {
            // Ctrl + Scroll - Change height
            if (Input.GetKey(KeyCode.LeftControl) && HeightInput.text != "")
            {
                if (Input.mouseScrollDelta.y < 0) SetHeight(Height - 1);
                if (Input.mouseScrollDelta.y > 0) SetHeight(Height + 1);
            }

            // X / Y - Rotate object
            if (Input.GetKeyDown(KeyCode.X)) CurrentRotation = HelperFunctions.GetNextSideDirection(CurrentRotation);
            if (Input.GetKeyDown(KeyCode.Y)) CurrentRotation = HelperFunctions.GetPreviousSideDirection(CurrentRotation);

            // M - Toggle mirrored
            if (Input.GetKeyDown(KeyCode.M)) SetMirrored(!MirrorToggle.isOn);
        }
        private void SetHeight(int height)
        {
            HeightInput.text = Mathf.Clamp(height, 1, World.MAX_ALTITUDE).ToString();
        }
        private void SetMirrored(bool show)
        {
            MirrorToggle.isOn = show;
        }

        public override void HandleLeftClick()
        {
            if (World.HoveredNode == null) return;
            EntitySpawner.TrySpawnEntity(SpawnProperties, inWorldGen: false, updateWorld: true);
        }

        public override void HandleRightClick()
        {
            if (World.HoveredEntity == null) return;
            if (World.HoveredEntity.Interactable == null) return;

            World.RemoveEntity(World.HoveredEntity, updateWorld: true);
        }

        public override void HandleMiddleClick()
        {
            if (World.HoveredEntity == null) return;
            if (World.HoveredEntity.Interactable == null) return;

            Comp_Interactable interactable = World.HoveredEntity.Interactable;
            interactable.ChangeState(interactable.NextStateIndex);
        }

        public override void OnSelect()
        {
            BuildPreview = new EntityPlacementPreview(SelectedEntity);
        }
        public override void OnDeselect()
        {
            if (BuildPreview != null) BuildPreview.Destroy();
            BuildPreview = null;
            Tooltip.Instance.gameObject.SetActive(false);
        }
    }
}
