using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace WorldEditor
{
    public class SpawnObjectTool : EditorTool
    {
        public override EditorToolId Id => EditorToolId.SpawnObject;
        public override string Name => "Spawn Object";
        public override Sprite Icon => ResourceManager.LoadSprite(IconBasePath + "SpawnObject");

        private EntityPlacementPreview BuildPreview;

        private EntityDef SelectedEntity;
        private Direction CurrentRotation;
        private EntitySpawnProperties SpawnProperties;

        [Header("Elements")]
        public TMP_Dropdown PlayerDropdown;
        public UI_SelectionPanel EntitySelection;
        public Toggle MirrorToggle;
        public Toggle AllowCollisionsToggle;
        public TMP_Dropdown VariantDropdown;

        public override void Init(BlockEditor editor)
        {
            base.Init(editor);

            CurrentRotation = Direction.N;

            EntitySelection.Clear();
            foreach (EntityDef def in DefDatabase<EntityDef>.AllDefs.Where(x => CanBeSpawned(x)))
            {
                EntitySelection.AddElement(def.UiSprite, Color.white, def.LabelCapWord, () => SelectEntity(def));
            }

            EntitySelection.SelectFirstElement();
        }

        private bool CanBeSpawned(EntityDef def)
        {
            if (def.HasCompProperties<CompProperties_Movement>()) return false; // Has its own tool
            if (def.HasCompProperties<CompProperties_Interactable>()) return false; // Has its own tool
            if (def.RenderProperties.PositionType == PositionType.Custom) return false; // Ladders have their own tool

            return def.RenderProperties.RenderType == EntityRenderType.StandaloneModel || def.RenderProperties.RenderType == EntityRenderType.StandaloneGenerated;
        }

        public override void OnNewWorld()
        {
            // Player Dropdown
            PlayerDropdown.ClearOptions();
            List<string> playerOptions = World.GetAllActors().Select(x => x.Label).ToList();
            PlayerDropdown.AddOptions(playerOptions);
        }

        public override void UpdateTool()
        {
            // Preview
            if (World.HoveredNode != null)
            {
                // Generate spawn properties
                Actor owner = World.GetActor(PlayerDropdown.options[PlayerDropdown.value].text);
                EntitySpawnPositionProperties_CenteredOnPosition positionProperties = new EntitySpawnPositionProperties_CenteredOnPosition(World.HoveredNode, World.HoveredWorldPosition);
                SpawnProperties = new EntitySpawnProperties(World)
                {
                    Def = SelectedEntity,
                    Actor = owner,
                    PositionProperties = positionProperties,
                    Rotation = CurrentRotation,
                    Mirrored = MirrorToggle.isOn,
                    VariantName = VariantDropdown.options[VariantDropdown.value].text,
                    AllowCollisionWithOtherEntities = AllowCollisionsToggle.isOn,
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
            // X / Y - Rotate object
            if (Input.GetKeyDown(KeyCode.X)) CurrentRotation = HelperFunctions.GetNextSideDirection(CurrentRotation);
            if (Input.GetKeyDown(KeyCode.Y)) CurrentRotation = HelperFunctions.GetPreviousSideDirection(CurrentRotation);

            // M: Toggle mirrored
            if (Input.GetKeyDown(KeyCode.M)) SetMirrored(!MirrorToggle.isOn);

            // C: Allow collisions
            if (Input.GetKeyDown(KeyCode.C)) SetAllowCollisions(!AllowCollisionsToggle.isOn);
        }

        private void SetMirrored(bool show)
        {
            MirrorToggle.isOn = show;
        }
        private void SetAllowCollisions(bool value)
        {
            AllowCollisionsToggle.isOn = value;
        }

        public override void HandleLeftClick()
        {
            if (World.HoveredNode == null) return;
            EntitySpawner.TrySpawnEntity(SpawnProperties, inWorldGen: false, updateWorld: true);
        }

        public override void HandleRightClick()
        {
            if (World.HoveredEntity == null) return;
            if (!World.HoveredEntity.IsStandaloneEntity) return;
                
            World.RemoveEntity(World.HoveredEntity, updateWorld: true);
        }

        public void SelectEntity(EntityDef def)
        {
            SelectedEntity = def;

            // Update preview
            if (BuildPreview != null) BuildPreview.SetDef(def);

            // Update variant dropdown
            string prevSelectedOption = VariantDropdown.options.Count == 0 ? "" : VariantDropdown.options[VariantDropdown.value].text;
            VariantDropdown.ClearOptions();
            if(SelectedEntity.RenderProperties.Variants.Count == 0) // No variants
            {
                VariantDropdown.AddOptions(new List<string> { "Default" });
                VariantDropdown.interactable = false;
            }
            else
            {
                VariantDropdown.AddOptions(SelectedEntity.RenderProperties.Variants.Select(v => v.VariantName).ToList());
                VariantDropdown.interactable = true;

                // If there's a variant with the same name as the previously selected variant, select it again
                EntityVariant matchingVariant = SelectedEntity.RenderProperties.Variants.FirstOrDefault(v => v.VariantName == prevSelectedOption);
                if (matchingVariant != null) VariantDropdown.value = SelectedEntity.RenderProperties.Variants.IndexOf(matchingVariant);
            }
        }

        public override void OnSelect()
        {
            BuildPreview = new EntityPlacementPreview(SelectedEntity);
        }
        public override void OnDeselect()
        {
            if (BuildPreview != null) BuildPreview.Destroy();
            BuildPreview = null;
        }
    }
}
