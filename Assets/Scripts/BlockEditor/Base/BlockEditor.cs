using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using BlockmapFramework;
using TMPro;
using BlockmapFramework.WorldGeneration;
using TheThoriumChallenge.WorldGeneration;
using TheThoriumChallenge;

namespace WorldEditor
{
    public class BlockEditor : GameLoop
    {
        [Header("Prefabs")]
        public UI_EditorToolButton EditorToolButtonPrefab;
        public GameObject ArrowPrefab;

        [Header("Elements")]
        public GameObject ToolButtonContainer;
        public GameObject ToolNamePanel;
        public TextMeshProUGUI ToolNameText;
        public Dictionary<EditorToolId, UI_EditorToolButton> ToolButtons;
        public TextMeshProUGUI TileInfoText;
        public UI_ToolWindow ToolWindow;
        public UI_WorldDisplayOptions DisplayOptions;
        public GameObject AltitudeHelperPlane;

        [Header("Tools")]
        public WorldGenTool WorldGenTool;
        public GroundSculptingTool GroundSculptingTool;
        public NodeShapingTool NodeShapingTool;
        public SurfacePaintTool SurfacePaintTool;
        public VoidTool VoidTool;
        public AirNodeTool AirNodeTool;
        public BlockTool BlockTool;
        public SpawnCharacterTool SpawnCharacterTool;
        public SelectAndMoveTool SelectAndMoveTool;
        public SpawnObjectTool SpawnObjectTool;
        public ProceduralEntityTool ProceduralEntityTool;
        public WaterTool WaterTool;
        public LadderTool LadderTool;
        public WallTool WallTool;
        [FormerlySerializedAs("DoorTool")] public InteractableTool InteractableTool;
        public MapGenFeatureTool MapGenFeatureTool;
        public WorldModifierTool WorldModifierTool;
        public DestroyTool DestroyTool;

        // Editor
        private bool isInitialized = false;
        float deltaTime; // for fps
        public List<WorldGenerator> Generators;
        private Dictionary<EditorToolId, EditorTool> Tools;
        public EditorTool CurrentTool;

        // Colors
        public static Color ButtonSelectedColor = new Color(0.4f, 0.4f, 0.11f);
        public static Color ButtonUnselectedColor = new Color(0.27f, 0.27f, 0.27f);

        public World World { get; private set; }
        private List<IVisionTarget> HighlightedObjects = new();

        void Start()
        {
            DefDatabaseRegistry.ClearAllDatabases();

            // Load defs
            DefDatabaseRegistry.AddAllGlobalDefs();
            DefDatabase<WorldModifierDef>.AddDefs(WorldModifierDefs.Defs);
            DefDatabase<EntityDef>.AddDefs(EntityDefs.Defs);
            CaptureTheFlag.CtfDefs.AddAllDefs();
            DefDatabaseRegistry.ResolveAllReferences();
            DefDatabaseRegistry.OnLoadingDone();

            // Init materials
            MaterialManager.InitializeBlendableSurfaceMaterial();

            // Init generators
            Generators = new List<WorldGenerator>()
            {
                new WorldGenerator_Flat(),
                new WorldGenerator_Void(),
                new WorldGenerator_SimplePerlin(),
                new WorldGenerator_Forest(),
                new WorldGenerator_Desert(),
                new WorldGenerator_Exodus(),
                new TtcStageGenerator_Forest(),
                new WorldGenerator_PoolDay(),
                new ParcelWorldGenerator_Pool(),
            };

            // Init tools
            Tools = new Dictionary<EditorToolId, EditorTool>()
            {
                { EditorToolId.WorldGen, WorldGenTool },
                { EditorToolId.GroundSculpting, GroundSculptingTool },
                { EditorToolId.NodeShaping, NodeShapingTool },
                { EditorToolId.SurfacePaint, SurfacePaintTool },
                { EditorToolId.Void, VoidTool },
                { EditorToolId.AirNode, AirNodeTool },
                { EditorToolId.Block, BlockTool },
                { EditorToolId.SpawnObject, SpawnObjectTool },
                { EditorToolId.ProceduralEntity, ProceduralEntityTool },
                { EditorToolId.Wall, WallTool },
                { EditorToolId.Interactable, InteractableTool },
                { EditorToolId.Ladder, LadderTool },
                { EditorToolId.Destroy, DestroyTool },
                { EditorToolId.Water, WaterTool },
                { EditorToolId.MapGenFeature, MapGenFeatureTool },
                { EditorToolId.WorldModifier, WorldModifierTool },
                { EditorToolId.SpawnCharacter, SpawnCharacterTool },
                { EditorToolId.SelectAndMove, SelectAndMoveTool },
            };
            foreach (EditorTool tool in Tools.Values) tool.Init(this);

            // Init tool buttons
            ToolButtons = new Dictionary<EditorToolId, UI_EditorToolButton>();  
            foreach (EditorTool tool in Tools.Values)
            {
                UI_EditorToolButton btn = Instantiate(EditorToolButtonPrefab, ToolButtonContainer.transform);
                btn.Init(this, tool);
                ToolButtons.Add(tool.Id, btn);
            }

            SelectTool(EditorToolId.WorldGen);

            // Start world generation process
            WorldGenTool.GenerateButton_OnClick();

            // Init display options
            DisplayOptions.Init(this);

            // Set initialized to true if everything here did run through without throwing an error
            isInitialized = true;
        }
        /// <summary>
        /// Sets a world object as the new world of this game.
        /// <br/>Also starts the initialization of that world (drawing, navmesh, vision etc.).
        /// </summary>
        public virtual void SetAndInitializeWorld(World world)
        {
            // Destroy GameObject of previous world
            if (World != null) World.Destroy();

            // Set new world
            World = world;
            HighlightedObjects.Clear();

            // Set initial display settings
            World.DisplaySettings.ShowTextures(true);
            World.DisplaySettings.ShowTileBlending(true);
            World.DisplaySettings.SetVisionCutoffPerspectiveHeight(4);

            // Start world initialization
            World.Initialize();
            DisplayOptions.OnNewWorld();

            // Init hooks
            World.OnHoveredGroundNodeChanged += OnHoveredSurfaceNodeChanged;
            World.OnHoveredNodeChanged += OnHoveredNodeChanged;
            World.OnHoveredChunkChanged += OnHoveredChunkChanged;
            World.OnHoveredEntityChanged += OnHoveredEntityChanged;

            // Feedback
            foreach (EditorTool tool in Tools.Values) tool.OnNewWorld();
        }

        public void DestroyWorld()
        {
            World.Destroy();
            World = null;
        }

        protected override void HandleInputs()
        {
            // Click
            bool isMouseOverUi = HelperFunctions.IsMouseOverUi();
            HelperFunctions.UnfocusNonInputUiElements();
            bool isUiElementFocussed = HelperFunctions.IsUiFocussed();

            if (Input.GetMouseButtonDown(0) && !isMouseOverUi) CurrentTool.HandleLeftClick();
            if (Input.GetMouseButton(0) && !isMouseOverUi) CurrentTool.HandleLeftDrag();

            if (Input.GetMouseButtonDown(1) && !isMouseOverUi) CurrentTool.HandleRightClick();
            if (Input.GetMouseButton(1) && !isMouseOverUi) CurrentTool.HandleRightDrag();

            if (Input.GetMouseButtonDown(2) && !isMouseOverUi) CurrentTool.HandleMiddleClick();

            if (isUiElementFocussed) return; // Don't check for keyboard inputs when a ui element is focussed

            DisplayOptions.HandleKeyboardInputs();
            CurrentTool.HandleKeyboardInputs();
        }
        protected override void Tick()
        {
            World?.Tick();
        }
        protected override void OnFrame()
        {
            CurrentTool.UpdateTool();
            UpdateHighlightedObjects();
        }
        protected override void Render(float alpha)
        {
            if (!isInitialized) return;
            UpdateHoverInfoText();

            World?.Render(alpha);
        }

        #region Controls

        /// <summary>
        /// Highlights what a click with the current tool would remove or destroy.
        /// </summary>
        private void UpdateHighlightedObjects()
        {
            if (World == null) return;

            foreach (IVisionTarget target in HighlightedObjects) World.SetHighlighted(target, HighlightType.None);
            HighlightedObjects = HelperFunctions.IsMouseOverUi() ? new List<IVisionTarget>() : CurrentTool.GetHighlightedObjects();
            foreach (IVisionTarget target in HighlightedObjects) World.SetHighlighted(target, HighlightType.Strong);
        }

        private void UpdateHoverInfoText()
        {
            if (World == null) return;

            bool isShowingExpandedDebugInfo = Input.GetKey(KeyCode.LeftAlt);

            string text = "";
            if (World.IsHoveringWorld) text += World.HoveredWorldCoordinates.ToString();
            if (World.HoveredNode != null)
            {
                if (isShowingExpandedDebugInfo) text += "\n" + World.HoveredNode.DebugInfoLong();
                else text += "\n" + World.HoveredNode;
            }
            if (World.HoveredEntity != null) text += "\nEntity: " + World.HoveredEntity.ToString();
            if (World.HoveredWaterBody != null) text += "\nWaterbody";
            if (World.HoveredWall != null)
            {
                if (isShowingExpandedDebugInfo) text += "\n" + World.HoveredWall.DebugInfoLong();
                else text += "\nWall: " + World.HoveredWall.ToString();
            }

            deltaTime += (Time.deltaTime - deltaTime) * 0.1f;
            float fps = 1.0f / deltaTime;
            text += "\n" + Mathf.Ceil(fps).ToString() + " FPS";
            text += "\n" + GameLoop.TPS.ToString() + " TPS";
            text += "\nHold alt for more info";

            text = text.TrimStart('\n');
            TileInfoText.text = text;
        }

        private void OnHoveredSurfaceNodeChanged(DynamicNode oldNode, DynamicNode newNode)
        {
            CurrentTool.OnHoveredGroundNodeChanged(oldNode, newNode);
        }
        private void OnHoveredNodeChanged(BlockmapNode oldNode, BlockmapNode newNode)
        {
            CurrentTool.OnHoveredNodeChanged(oldNode, newNode);
        }
        private void OnHoveredChunkChanged(Chunk oldChunk, Chunk newChunk)
        {
            CurrentTool.OnHoveredChunkChanged(oldChunk, newChunk);
        }
        private void OnHoveredEntityChanged(Entity oldEntity, Entity newEntity)
        {
            CurrentTool.OnHoveredEntityChanged(oldEntity, newEntity);
        }

        private KeyCode GetKeycodeForNumber(int hotkeyNumber) => (KeyCode)(48 + hotkeyNumber);

        #endregion

        #region Tools

        public void SelectTool(EditorToolId id)
        {
            EditorTool oldTool = CurrentTool;
            EditorTool newTool = Tools[id];

            // Handle de-delection of previous tool
            if (oldTool != null)
            {
                ToolButtons[oldTool.Id].SetSelected(false);
                oldTool.OnDeselect();
                Tooltip.Instance.Hide();
            }

            // Handle selection of new tool
            ToolButtons[newTool.Id].SetSelected(true);
            newTool.OnSelect();
            ToolWindow.SelectTool(newTool);

            // Set new tool as current
            CurrentTool = newTool;
        }

        #endregion

    }


}
