using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockmapFramework;
using System.Linq;
using System.IO;
using BlockmapFramework.WorldGeneration;

namespace WorldEditor
{
    public class WorldGenTool : EditorTool
    {
        public override EditorToolId Id => EditorToolId.WorldGen;
        public override string Name => "World Generation";
        public override Sprite Icon => ResourceManager.LoadSprite(IconBasePath + "WorldGen");

        private List<string> SavedWorlds;
        private WorldGenerator ActiveGenerator;

        // Buttons to extend the world
        private const string ADD_CHUNK_BUTTON_PREFAB_PATH = "BlockEditor/Prefabs/AddChunkButton";
        private GameObject AddChunkButtonContainer;

        [Header("Elements")]
        public TMP_InputField NumChunksInput;

        public TMP_InputField SeedInput;
        public Toggle SeedRandomizeToggle;

        public TMP_Dropdown GeneratorDropdown;
        public Button GenerateButton;

        public TMP_Dropdown LoadDropdown;
        public Button LoadButton;

        public TMP_InputField SaveNameInput;
        public Button SaveButton;


        public override void Init(BlockEditor editor)
        {
            base.Init(editor);
            GenerateButton.onClick.AddListener(GenerateButton_OnClick);
            LoadButton.onClick.AddListener(LoadButton_OnClick);
            SaveButton.onClick.AddListener(SaveButton_OnClick);

            // Generator dropdown
            List<string> generators = editor.Generators.Select(x => x.Label).ToList();
            GeneratorDropdown.AddOptions(generators);

            UpdateLoadWorldDropdown();

            // Container for add chunk buttons (first in canvas so that all other UI is in front of it)
            Canvas canvas = GetComponentInParent<Canvas>(includeInactive: true);
            AddChunkButtonContainer = new GameObject("AddChunkButtons", typeof(RectTransform));
            AddChunkButtonContainer.transform.SetParent(canvas.transform, worldPositionStays: false);
            AddChunkButtonContainer.transform.SetAsFirstSibling();
            AddChunkButtonContainer.SetActive(false);
        }

        public override void OnSelect()
        {
            AddChunkButtonContainer.SetActive(true);
        }
        public override void OnDeselect()
        {
            AddChunkButtonContainer.SetActive(false);
        }
        public override void OnNewWorld()
        {
            UpdateAddChunkButtons();
        }

        public override void UpdateTool()
        {
            if (ActiveGenerator != null)
            {
                if (ActiveGenerator.IsDone)
                {
                    Editor.SetAndInitializeWorld(ActiveGenerator.World);
                    ActiveGenerator = null;
                }
                else ActiveGenerator.UpdateGeneration();
            }
        }

        private void UpdateLoadWorldDropdown(string initValue = "")
        {
            LoadDropdown.ClearOptions();

            string[] fullPaths = Directory.GetFiles(SaveLoadManager.SaveDataPath, "*.xml");
            SavedWorlds = fullPaths.Select(x => System.IO.Path.GetFileNameWithoutExtension(x)).ToList();
            LoadDropdown.AddOptions(SavedWorlds);

            if (initValue != "") LoadDropdown.value = LoadDropdown.options.IndexOf(LoadDropdown.options.First(x => x.text == initValue));
        }

        public void GenerateButton_OnClick()
        {
            if (ActiveGenerator != null) return; // Disabled while in generation process

            if (NumChunksInput.text == "") return;
            int numChunks = int.Parse(NumChunksInput.text);

            if (World.ChunkSize * numChunks > WorldGenerator.MAX_WORLD_SIZE) return;
            if (numChunks <= 0) return;

            if (World != null) Editor.DestroyWorld();
            ClearAddChunkButtons();
            WorldGenerator selectedGenerator = Editor.Generators[GeneratorDropdown.value];

            ActiveGenerator = selectedGenerator;
            bool generateRandomSeed = SeedRandomizeToggle.isOn || SeedInput.text == "";
            int seed = generateRandomSeed ? WorldGenerator.GetRandomSeed() : int.Parse(SeedInput.text);
            SeedInput.text = seed.ToString(); // Put seed in seed input field
            ActiveGenerator.StartGeneration(numChunks, seed);
        }

        /// <summary>
        /// Recreates the buttons that are shown on every free spot next to the current chunks.
        /// </summary>
        private void UpdateAddChunkButtons()
        {
            ClearAddChunkButtons();

            foreach (Vector2Int chunkCoordinates in World.GetAddableChunkCoordinates())
            {
                GameObject buttonObject = Instantiate(ResourceManager.LoadPrefab(ADD_CHUNK_BUTTON_PREFAB_PATH), AddChunkButtonContainer.transform);
                buttonObject.GetComponent<UI_AddChunkButton>().Init(World, chunkCoordinates, onClick: AddChunk);
            }
        }
        private void ClearAddChunkButtons()
        {
            foreach (Transform button in AddChunkButtonContainer.transform) Destroy(button.gameObject); // Not immediate, since this gets called from within the click of a button
        }

        /// <summary>
        /// Extends the world with a flat chunk, which is void if the void generator is selected, else grass.
        /// </summary>
        private void AddChunk(Vector2Int chunkCoordinates)
        {
            if (ActiveGenerator != null) return; // Disabled while in generation process
            if (!World.IsInitialized) return;

            bool isVoid = Editor.Generators[GeneratorDropdown.value] is WorldGenerator_Void;
            World.AddChunk(chunkCoordinates, isVoid, updateWorld: true);
            UpdateAddChunkButtons();
        }

        private void SaveButton_OnClick()
        {
            if (ActiveGenerator != null) return; // Disabled while in generation process
            if (SaveNameInput.text == "") return;

            World.Name = SaveNameInput.text;
            SaveLoadManager.Save(Editor.World, SaveNameInput.text);
            UpdateLoadWorldDropdown(initValue: SaveNameInput.text);
        }

        private void LoadButton_OnClick()
        {
            
            if (ActiveGenerator != null) return; // Disabled while in generation process
            if (SavedWorlds.Count == 0) return;

            string worldToLoad = SavedWorlds[LoadDropdown.value];

            World loadedWorld = SaveLoadManager.Load(worldToLoad);
            Editor.SetAndInitializeWorld(loadedWorld);

            SaveNameInput.text = worldToLoad;
            
        }
    }
}
