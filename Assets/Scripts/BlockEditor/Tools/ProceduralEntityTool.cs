using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace WorldEditor
{
    public class ProceduralEntityTool : EditorTool
    {
        private const Direction DEFAULT_ROTATION = Direction.N;

        public override EditorToolId Id => EditorToolId.ProceduralEntity;
        public override string Name => "Place Procedural Object";
        public override Sprite Icon => ResourceManager.LoadSprite(IconBasePath + "ProceduralEntity");

        private ObjectModel BuildPreview = new();
        private EntityDef SelectedEntity;
        private EntitySpawnProperties SpawnProperties;

        [Header("Elements")]
        public TMP_Dropdown PlayerDropdown;
        public TMP_InputField HeightInput;
        public UI_SelectionPanel EntitySelection;

        public override void Init(BlockEditor editor)
        {
            base.Init(editor);
            
            EntitySelection.Clear();
            foreach (EntityDef def in DefDatabase<EntityDef>.AllDefs.Where(x => x.RenderProperties.RenderType == EntityRenderType.Batch))
            {
                EntitySelection.AddElement(def.UiSprite, Color.white, def.LabelCapWord, () => SelectEntity(def));
            }

            EntitySelection.SelectFirstElement();
        }

        public override void OnNewWorld()
        {
            // Player Dropdown
            PlayerDropdown.ClearOptions();
            List<string> playerOptions = World.GetAllActors().Select(x => x.Label).ToList();
            PlayerDropdown.AddOptions(playerOptions);
        }

        public void SelectEntity(EntityDef def)
        {
            SelectedEntity = def;
        }

        public override void UpdateTool()
        {
            // Preview
            BuildPreview.Clear();
            if (World.HoveredNode != null)
            {
                if (HeightInput.text == "") return;
                int height = int.Parse(HeightInput.text);
                Actor owner = World.GetActor(PlayerDropdown.options[PlayerDropdown.value].text);

                // Check if can spawn
                SpawnProperties = new EntitySpawnProperties(World)
                {
                    Def = SelectedEntity,
                    Actor = owner,
                    PositionProperties = new EntitySpawnPositionProperties_ExactlyOnNode(World.HoveredNode),
                    Rotation = GetRotation(),
                    CustomHeight = height,
                };
                SpawnProperties.Validate(inWorldGen: false, out _);
                SpawnProperties.Resolve();

                bool canPlace = EntitySpawner.CanSpawnEntity(SpawnProperties, inWorldGen: false, out string failReason);

                BuildPreview.Add(SpawnProperties);
                BuildPreview.DrawPreview(canPlace);
                if (canPlace) Tooltip.Instance.gameObject.SetActive(false);
                else Tooltip.Instance.Init(Tooltip.TooltipType.TextOnly, "", failReason);
            }
        }

        /// <summary>
        /// Returns the rotation in which the selected entity stands on the hovered side or corner of the node. Only relevant for entities that stand on node sides.
        /// </summary>
        private Direction GetRotation()
        {
            if (!SelectedEntity.IsOnNodeSides) return DEFAULT_ROTATION;
            return HelperFunctions.GetSides().First(r => IsOn(World.NodeHoverModeSides, r) || IsOn(World.NodeHoverModeCorners, r));

            bool IsOn(Direction side, Direction rotation) => EntityManager.IsBlockedByShape(SelectedEntity.Shape, Vector2Int.one, World.HoveredNode, rotation, isMirrored: false, World.HoveredNode, side);
        }

        public override void HandleKeyboardInputs()
        {
            // Ctrl + mouse wheel: change height
            if (Input.GetKey(KeyCode.LeftControl))
            {
                if (Input.mouseScrollDelta.y < 0 && HeightInput.text != "")
                {
                    int height = int.Parse(HeightInput.text);
                    if (height > 1) height--;
                    HeightInput.text = height.ToString();
                }
                if (Input.mouseScrollDelta.y > 0 && HeightInput.text != "")
                {
                    int height = int.Parse(HeightInput.text);
                    height++;
                    HeightInput.text = height.ToString();
                }
            }
        }

        public override void HandleLeftClick()
        {
            EntitySpawner.TrySpawnEntity(SpawnProperties, inWorldGen: false, updateWorld: true);
        }

        public override IVisionTarget GetRemovableObject() => World.HoveredEntity != null && World.HoveredEntity.Def.RenderProperties.RenderType == EntityRenderType.Batch ? World.HoveredEntity : null;

        public override void OnDeselect()
        {
            BuildPreview.Clear();
            if (World.HoveredNode != null) World.HoveredNode.ShowOverlay(false);
            Tooltip.Instance.gameObject.SetActive(false);
        }
    }
}
