using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// All objects that exist in the world in a specific location (node) are entities.
    /// <br/>Together with nodes they make up everything in the world.
    /// </summary>
    public class Entity : WorldDatabaseObject, IVisionTarget, ISaveAndLoadable
    {
        private int id;
        public override int Id => id;

        /// <summary>
        /// The world in which this entity exists.
        /// </summary>
        public World World { get; protected set; }

        /// <summary>
        /// The blueprint that defines the looks, attributes and behaviour rules of this entity.
        /// </summary>
        public EntityDef Def;

        /// <summary>
        /// Components that add custom behaviour to this entity.
        /// </summary>
        public List<EntityComp> Components;

        /// <summary>
        /// If this flag is true, then this entity does not actually exist, but rather marks the position of where a now destroyed entity has last been seen.
        /// <br/>If true, this entity will only be rendered for its owner, and always in the Explored state, until one of the nodes it is attached (OccupiedNodes) to is visible again. At that point, it will be destroyed.
        /// <br/>Ghost markers are not registered anywhere except for the actors that see them.
        /// </summary>
        public bool IsGhostMarker { get; private set; }

        /// <summary>
        /// How this entity is positioned in the world.
        /// </summary>
        public EntityPlacementType PlacementType;

        /// <summary>
        /// Node that the southwest corner of this entity is on at this moment.
        /// </summary>
        public BlockmapNode OriginNode;

        /// <summary>
        /// The chunk that the origin of this entity is on.
        /// </summary>
        public Chunk Chunk => OriginNode.Chunk;

        /// <summary>
        /// What direction this entity is facing. [N/E/S/W]
        /// </summary>
        public Direction Rotation;

        /// <summary>
        /// For entities with a variable height, this value is used for height.
        /// </summary>
        protected int overrideHeight;

        /// <summary>
        /// Flag if this is the mirrored variant of the entity.
        /// </summary>
        public bool IsMirrored;

        /// <summary>
        /// The index of the variant of the index. Variants can change certain materials on entities.
        /// </summary>
        public int Variant;

        /// <summary>
        /// How other actors can see this entity at the moment. Starts with the value of the Def.
        /// </summary>
        public VisibilityMode VisibilityMode => visibilityMode;
        private VisibilityMode visibilityMode;

        /// <summary>
        /// How this entity sees, if it's different from the rest of the world. Null means that it uses the VisionMode of the world. Starts with the value of the Def.
        /// </summary>
        public VisionMode? VisionModeOverride => visionModeOverride;
        private VisionMode? visionModeOverride;

        /// <summary>
        /// All models that are attached to this entity at the moment. Only a visual effect and not saved, change with SetAttachments().
        /// </summary>
        public List<Attachment> Attachments { get; private set; } = new();

        /// <summary>
        /// The exact world position this entity is at the moment.
        /// <br/> Equals transform.position when the entity is visible (in vision system).
        /// </summary>
        public Vector3 WorldPosition { get; private set; }

        /// <summary>
        /// Exact world position of the previous tick. Used for smooth render interpolation.
        /// </summary>
        public Vector3 WorldPositionPrev { get; private set; }

        /// <summary>
        /// The exact world rotation this entity is rotated at at the moment.
        /// <br/> Equals transform.position when the entity is visible (in vision system).
        /// </summary>
        public Quaternion WorldRotation { get; private set; }

        /// <summary>
        /// The world position this entity has according to its OriginNode, without the effect of its current state or movement.
        /// </summary>
        public Vector3 BaseWorldPosition => GetWorldPosition(OriginNode, Rotation, Height, IsMirrored);

        /// <summary>
        /// The world rotation this entity has according to its Rotation, without the effect of its current state.
        /// </summary>
        public Quaternion BaseWorldRotation => HelperFunctions.Get2dRotationByDirection(Rotation);

        /// <summary>
        /// Exact world rotation of the previous tick. Used for smooth render interpolation.
        /// </summary>
        public Quaternion WorldRotationPrev { get; private set; }

        /// <summary>
        /// The component that lets this entity have different states. Null for entities that always stay the same.
        /// </summary>
        public Comp_States States { get; private set; }

        /// <summary>
        /// The component that lets characters use this entity to change its state. Null for entities that can't be interacted with.
        /// </summary>
        public Comp_Interactable Interactable { get; private set; }

        /// <summary>
        /// List of tiles that this entity is currently on.
        /// </summary>
        public HashSet<BlockmapNode> OccupiedNodes { get; private set; }

        /// <summary>
        /// List of all entities currently held by this entity.
        /// </summary>
        public List<Entity> Inventory { get; private set; }

        /// <summary>
        /// Entity currently holding this entity.
        /// </summary>
        public Entity Holder;

        /// <summary>
        /// List of all objects that are currenlty visible or half-visible by this entity.
        /// <br/>Half-visible means that the object will be marked as explored but is not currently in vision.
        /// </summary>
        public VisionData CurrentVision { get; private set; }

        /// <summary>
        /// The actor this entity will provide vision for.
        /// </summary>
        public Actor Actor;

        // GameObjects
        /// <summary>
        /// Root GameObject of all GameObjects belonging to this entity.
        /// </summary>
        protected GameObject Wrapper;

        /// <summary>
        /// The GameObject that holds the MeshRenderer and MeshCollider for standalone entities.
        /// <br/>Null for entities that are not standalone.
        /// </summary>
        public GameObject MeshObject;

        /// <summary>
        /// The MeshRenderer that renders standalone entities.
        /// <br/>Null for entities that are not standalone.
        /// </summary>
        public MeshRenderer MeshRenderer { get; private set; }

        /// <summary>
        /// The MeshRenderers of all attached models that are currently drawn, which are the last seen ones when the entity is in fog of war.
        /// </summary>
        private Dictionary<Attachment, MeshRenderer> AttachmentRenderers = new();

        /// <summary>
        /// The BatchEntityMesh that this entity belongs to.
        /// <br/>Null for entities that are not batch entities.
        /// </summary>
        public BatchEntityMesh BatchEntityMesh { get; private set; }

        /// <summary>
        /// The collider that is used for hovering and selecting the entity with the cursor.
        /// <br/>Null for entities that are not standalone. Detection there is handled with custom logic in World.UpdateHoveredObjects.
        /// </summary>
        public MeshCollider MeshCollider { get; protected set; }

        /// <summary>
        /// The object holding the vision collider(s) that are used for the vision sytem.
        /// </summary>
        public GameObject VisionColliderObject { get; protected set; }
        private Dictionary<int, List<Collider>> VisionCollidersByState = new();

        /// <summary>
        /// Object that gets activated when this entity is selected. Created the first time it is needed.
        /// </summary>
        private SelectionIndicator SelectionIndicator;
        private Color? HighlightColor;

        /// <summary>
        /// How transparent invisible moving entities are drawn for those who can see them.
        /// </summary>
        private const float INVISIBLE_TRANSPARENCY = 0.5f;
        /// <summary>
        /// How transparent moving entities are drawn where they were last seen.
        /// </summary>
        private const float LAST_SEEN_TRANSPARENCY = 0.7f;

        // Performance Profilers
        static readonly ProfilerMarker pm_SetOriginNode = new ProfilerMarker("SetOriginNode");
        static readonly ProfilerMarker pm_UpdateVision = new ProfilerMarker("UpdateVision");
        static readonly ProfilerMarker pm_CalculateVision = new ProfilerMarker("CalculateVision");
        static readonly ProfilerMarker pm_HandleVisibilityChange = new ProfilerMarker("HandleVisibilityChange");

        #region Initialize

        public Entity() { }

        /// <summary>
        /// Gets called after this Entity got instantiated when spawned in the world attached to a node.
        /// </summary>
        public void OnCreate(EntityDef def, int id, World world, BlockmapNode origin, int height, Direction rotation, Actor owner, bool isMirrored, int variant)
        {
            Def = def;

            if (!Def.VariableHeight && height > 0) throw new System.Exception($"Cannot create entity with def {def.DefName} with a custom height because that def doesn't support variable heights.");

            this.id = id;
            World = world;
            OriginNode = origin;
            overrideHeight = height;
            Rotation = rotation;
            Actor = owner;
            IsMirrored = isMirrored;
            Variant = variant;
            visibilityMode = Def.VisibilityMode;
            visionModeOverride = Def.VisionModeOverride;
            PlacementType = EntityPlacementType.AttachedToNode;

            // Initialize components
            InitializeComps();

            OnCreated();
        }

        public override void PostLoad()
        {
            World.RegisterEntity(this, registerInWorld: false, updateWorld: false);

            OnPostLoad();
            Init();
        }

        /// <summary>
        /// Gets called after this Entity got instantiated, either through being spawned or when being loaded.
        /// </summary>
        public void Init()
        {
            // Subclass hook
            OnStartInitialization();

            // Validate
            if (Height <= 0) throw new System.Exception($"Cannot create an entity with height = {Height}. Must be positive.");

            // Initialize some objects
            Inventory = new List<Entity>();
            OccupiedNodes = new HashSet<BlockmapNode>();
            CurrentVision = new VisionData();
            LastSeenInfo = new Dictionary<Actor, LastSeenInfo>();
            foreach (Actor p in World.GetAllActors()) LastSeenInfo.Add(p, null);

            // Set position and rotation
            ResetWorldPositonAndRotation();

            // Initialize game objects
            InitializeGameObject();

            // Create a collider for entity vision on a seperate object
            CreateVisionCollider();

            // Move entity to spawn position (also registers it on all nodes)
            SetOriginNode(OriginNode);

            // Subclass hook
            OnInitialized();
        }

        /// <summary>
        /// Initializes this entity as a ghost marker.
        /// <br/>See IsGhostMarker attribute for more info.
        /// <br/>It looks like the removed entity and is only known by the given actor, where they have last seen it.
        /// </summary>
        public void InitAsGhostMarker(World world, Entity removedEntity, Actor seenBy, LastSeenInfo lastSeenInfo)
        {
            IsGhostMarker = true;

            World = world;
            Def = removedEntity.Def;
            Actor = removedEntity.Actor;
            overrideHeight = removedEntity.overrideHeight;
            Rotation = removedEntity.Rotation;
            IsMirrored = removedEntity.IsMirrored;
            Variant = removedEntity.Variant;

            OriginNode = lastSeenInfo.OriginNode;
            OccupiedNodes = new HashSet<BlockmapNode>(lastSeenInfo.OccupiedNodes);
            LastSeenInfo = new Dictionary<Actor, LastSeenInfo>();
            foreach (Actor a in World.GetAllActors()) LastSeenInfo.Add(a, a == seenBy ? lastSeenInfo : null);

            InitializeGameObject();
            Wrapper.name = $"{Label}_ghost-marker";
            UpdateMeshObjectTransform();
            DrawAttachments(lastSeenInfo.Attachments);
            SetTintAndTransparency(isInFogOfWar: true);
        }

        /// <summary>
        /// Creates all components 
        /// </summary>
        private void InitializeComps()
        {
            Components = new List<EntityComp>();
            foreach (CompProperties compProps in Def.Components)
            {
                try
                {
                    EntityComp newComp = (EntityComp)System.Activator.CreateInstance(compProps.CompClass);
                    Components.Add(newComp);
                    newComp.Initialize(compProps, this);

                    try
                    {
                        newComp.Validate();
                        Debug.Log($"Comp {newComp} has been initialized on {LabelCap}.");
                    }
                    catch (System.Exception e)
                    {
                        throw new System.Exception($"The EntityComp {newComp.GetType()} is not valid on the entity {Label} (DefName={Def.DefName}).\nReason: {e.Message}");
                    }

                    if (newComp is Comp_States states) States = states;
                    if (newComp is Comp_Interactable interactable) Interactable = interactable;
                    OnCompInitialized(newComp);
                }
                catch(System.Exception e)
                {
                    throw new System.Exception($"Failed to initialize comp {compProps.GetType()} on {Def.DefName}: {e.Message}\n\n{e.StackTrace}");
                }
            }
        }

        protected virtual void OnCompInitialized(EntityComp comp) { }

        /// <summary>
        /// Creates the Unity GameObjects related to this entity.
        /// </summary>
        private void InitializeGameObject()
        {
            // Create a wrapper that acts as a container for all entity-related objects (mesh, mesh collider, vision collider)
            Wrapper = new GameObject(Label + "_wrapper");
            Wrapper.transform.SetParent(World.WorldObject.transform);

            // Create object that holds the mesh and mesh collider
            if (IsStandaloneEntity)
            {
                MeshObject = new GameObject(Label);
                MeshObject.layer = World.Layer_EntityMesh;
                MeshObject.transform.SetParent(Wrapper.transform);

                // Mesh
                if (Def.RenderProperties.RenderType == EntityRenderType.StandaloneModel)
                {
                    MeshFilter meshFilter = MeshObject.AddComponent<MeshFilter>();
                    meshFilter.mesh = RenderModel.GetComponent<MeshFilter>().sharedMesh;
                    MeshRenderer = MeshObject.AddComponent<MeshRenderer>();
                    MeshRenderer.sharedMaterials = RenderModel.GetComponent<MeshRenderer>().sharedMaterials;
                    MeshCollider = MeshObject.AddComponent<MeshCollider>();

                    // Scale
                    MeshObject.transform.localScale = Def.RenderProperties.ModelScale;
                    if (IsMirrored) HelperFunctions.SetAsMirrored(MeshObject);
                }
                if (Def.RenderProperties.RenderType == EntityRenderType.StandaloneGenerated)
                {
                    MeshBuilder meshBuilder = new MeshBuilder(MeshObject);
                    Def.RenderProperties.StandaloneRenderFunction(meshBuilder, Height, IsMirrored, false);
                    meshBuilder.ApplyMesh();
                    MeshRenderer = MeshObject.GetComponent<MeshRenderer>();
                    MeshCollider = MeshObject.GetComponent<MeshCollider>();
                }

                // Variant materials
                if (Def.RenderProperties.Variants.Count > 0)
                {
                    EntityVariant variant = Def.RenderProperties.Variants[Variant];
                    Material[] modelMaterials = MeshRenderer.materials;
                    foreach (var variantMat in variant.OverwrittenMaterials)
                    {
                        modelMaterials[variantMat.Key] = variantMat.Value;
                    }
                    MeshRenderer.materials = modelMaterials;
                }

                // Player color
                if (Def.RenderProperties.PlayerColorMaterialIndex != -1)
                {
                    MeshRenderer.materials[Def.RenderProperties.PlayerColorMaterialIndex].color = Actor.Color;
                    MeshRenderer.materials[Def.RenderProperties.PlayerColorMaterialIndex].SetColor("_TintColor", new Color(Actor.Color.r, Actor.Color.g, Actor.Color.b, 0.5f));
                }

                // Draw mode
                ShowTextures(World.DisplaySettings.IsShowingTextures);

                // Reference entity in its collider
                WorldObjectCollider ec = MeshObject.AddComponent<WorldObjectCollider>();
                ec.Object = this;
            }

            // Subclass hook
            OnGameObjectInitialized();
        }

        /// <summary>
        /// Creates the box collider(s) for this entity that are used to calculate the vision of other entities around it and adds them to the wrapper.
        /// </summary>
        private void CreateVisionCollider()
        {
            VisionColliderObject = new GameObject("visionCollider");
            VisionColliderObject.layer = World.Layer_EntityVisionCollider;
            VisionColliderObject.transform.SetParent(Wrapper.transform);

            if (States == null)
            {
                AddVisionColliders(VisionColliderObject, state: 0);
                return;
            }

            // Entities with states have non-moving colliders in place for each of them. Because if you see one of those, you know the state for sure.
            for (int i = 0; i < States.Props.States.Count; i++)
            {
                GameObject stateColliderObject = new GameObject($"visionCollider_state{i}");
                stateColliderObject.layer = World.Layer_EntityVisionCollider;
                stateColliderObject.transform.SetParent(VisionColliderObject.transform);
                stateColliderObject.transform.localRotation = States.GetRotation(i);
                AddVisionColliders(stateColliderObject, i);
            }
        }

        /// <summary>
        /// Adds the vision collider(s) for one state of this entity to the given object, according to the VisionColliderType.
        /// </summary>
        private void AddVisionColliders(GameObject colliderObject, int state)
        {
            VisionCollidersByState[state] = new List<Collider>();

            if (Def.VisionColliderType == VisionColliderType.FullBox || (Def.VisionColliderType == VisionColliderType.EntityShape && Def.Shape.OverrideHeights.Count == 0)) // Create a single box collider with the bounds of the whole entity
            {
                BoxCollider collider = colliderObject.AddComponent<BoxCollider>();
                collider.size = new Vector3(Dimensions.x, (Dimensions.y * World.NodeHeight), Dimensions.z);
                collider.center = new Vector3(0f, collider.size.y / 2, 0f);
                VisionCollidersByState[state].Add(collider);

                WorldObjectCollider evc = colliderObject.AddComponent<WorldObjectCollider>();
                evc.Object = this;
                evc.State = state;
            }
            else if (Def.VisionColliderType == VisionColliderType.MeshCollider) // Create a vision collider that is the same as the entitys mesh collider
            {
                if (MeshObject != null) colliderObject.transform.localScale = MeshObject.transform.localScale;
                MeshCollider collider = colliderObject.AddComponent<MeshCollider>();
                collider.sharedMesh = MeshCollider.sharedMesh;
                VisionCollidersByState[state].Add(collider);

                WorldObjectCollider evc = colliderObject.AddComponent<WorldObjectCollider>();
                evc.Object = this;
                evc.State = state;
            }
            else if(Def.VisionColliderType == VisionColliderType.EntityShape) // Create a box collider per node, each one with its own height, according the entity shape
            {
                for (int x = 0; x < Dimensions.x; x++)
                {
                    for (int y = 0; y < Dimensions.z; y++)
                    {
                        Vector2Int localCoords = new Vector2Int(x, y);

                        float height = Def.Shape.GetHeight(localCoords, defaultHeight: Dimensions.y);
                        if (height == 0) continue; // no vision collider needed here

                        GameObject perNodeColliderObject = new GameObject("visionCollider_" + x + "_" + y);
                        perNodeColliderObject.layer = World.Layer_EntityVisionCollider;
                        perNodeColliderObject.transform.SetParent(colliderObject.transform);
                        BoxCollider collider = perNodeColliderObject.AddComponent<BoxCollider>();

                        if (MeshObject != null) collider.size = new Vector3(1f, height * World.NodeHeight, 1f);
                        collider.center = new Vector3((Dimensions.x / 2f) - x - 0.5f, collider.size.y / 2, (Dimensions.z / 2f) - y - 0.5f);
                        if (IsMirrored) collider.center = new Vector3(collider.center.x * -1f, collider.center.y, collider.center.z);
                        VisionCollidersByState[state].Add(collider);

                        WorldObjectCollider evc = perNodeColliderObject.AddComponent<WorldObjectCollider>();
                        evc.Object = this;
                        evc.State = state;
                    }
                }
            }
        }

        public void DestroyGameObject()
        {
            GameObject.Destroy(Wrapper);
        }

        #endregion

        #region Hooks

        /// <summary>
        /// Gets called right after the entity has been created and before it has been initialized.
        /// </summary>
        protected virtual void OnCreated() { }

        /// <summary>
        /// Gets called when loading a world after all values have been loaded from the save file and before initialization of this entity.
        /// </summary>
        protected virtual void OnPostLoad() { }

        /// <summary>
        /// Gets called when an entity gets registered in the world. Useful if subtypes need additional registering in specific places.
        /// </summary>
        public virtual void OnRegister() { }

        /// <summary>
        /// Gets called when an entity gets de-registered from the world. Useful if subtypes need additional de-registering in specific places.
        /// </summary>
        public virtual void OnDeregister() { }

        /// <summary>
        /// Gets called when main intialization is done so subtype-specific initialization steps can be performed.
        /// </summary>
        protected virtual void OnInitialized() { }

        /// <summary>
        /// Gets called when the mesh of this entity has been created, so that subtypes can change how it looks.
        /// <br/>Also gets called for ghost markers, which have no components.
        /// </summary>
        protected virtual void OnGameObjectInitialized() { }

        /// <summary>
        /// Gets called before intialization is started.
        /// </summary>
        protected virtual void OnStartInitialization() { }

        /// <summary>
        /// Gets called every tick.
        /// </summary>
        protected virtual void OnTick() { }

        #endregion

        #region Update

        /// <summary>
        /// Gets called every tick.
        /// </summary>
        public void Tick()
        {
            WorldPositionPrev = WorldPosition;
            WorldRotationPrev = WorldRotation;

            foreach (EntityComp comp in Components) comp.Tick();

            OnTick();
        }

        /// <summary>
        /// Gets called when a moving entity arrives on a node that this entity is on.
        /// </summary>
        public void OnEntityEntered(MovingEntity enteringEntity)
        {
            foreach (EntityComp comp in Components) comp.OnEntityEntered(enteringEntity);
        }

        /// <summary>
        /// Gets called every frame. Used to set the actual transform.position and transform.rotation of the Entity based on its WorldPosition, WorldRotation (if visible) or LastKnowPosition, LastKnownRotation (if explored).
        /// </summary>
        public virtual void Render(float alpha) { }

        /// <summary>
        /// Called every frame for ghost markers.
        /// </summary>
        public void RenderGhostMarker()
        {
            if (!IsGhostMarker) throw new System.Exception("Only call for ghost markers");
            UpdateMeshObjectTransform();
        }

        /// <summary>
        /// Sets OccupiedNodes according to the current OriginNode and Dimensions of the entity. 
        /// </summary>
        private void UpdateOccupiedNodes()
        {
            // Remove entity from all currently occupied nodes and chunks
            if (OccupiedNodes != null) // OccupiedNodes is null if the entity had no position in the world
            {
                foreach (BlockmapNode t in OccupiedNodes)
                {
                    t.RemoveEntity(this);
                    t.Chunk.RemoveEntity(this);
                }
            }

            // Get list of nodes that are currently occupied
            OccupiedNodes = GetOccupiedNodes();

            // Add entity to all newly occupies nodes and chunks
            foreach (BlockmapNode node in OccupiedNodes)
            {
                node.AddEntity(this);
                node.Chunk.AddEntity(this);
            }
        }

        #endregion

        #region Vision Target

        /// <summary>
        /// List containing all entities that currently see this entity.
        /// </summary>
        public HashSet<Entity> SeenBy = new HashSet<Entity>();

        /// <summary>
        /// Stores all information about where and in what state this entity has last been seen by each actor.
        /// </summary>
        private Dictionary<Actor, LastSeenInfo> LastSeenInfo;

        public void AddVisionBy(Entity e)
        {
            SeenBy.Add(e);
            UpdateLastSeenInformationFor(e.Actor);
        }
        public void RemoveVisionBy(Entity e)
        {
            if (IsVisibleBy(e)) LastSeenInfo[e.Actor]?.SetTick(World.CurrentTick); // Only the time, because the entity can already be somewhere else
            SeenBy.Remove(e);
        }

        public bool IsVisibleBy(Entity e)
        {
            return SeenBy.Contains(e) && (e.CurrentVision.SeesInvisible || !IsInvisibleFor(e.Actor));
        }
        public bool IsVisibleBy(Actor actor)
        {
            if (!IsInWorld) return false; // An entity without a position can never be visible
            if (IsGhostMarker) return false; // Doesn't exist anymore

            if (World.SeesEverything(actor)) return true;
            if (Actor == actor) return true; // This entity belongs to the given actor
            if (IsHiddenFrom(actor)) return false; // Entity is invisible and the given actor can't see that
            if (VisibilityMode == VisibilityMode.Revealed) return true; // Entity is always visible for everyone
            if (SeenBy.FirstOrDefault(x => x.Actor == actor) != null) return true; // Entity is seen by an entity of given actor
            if (OccupiedNodes.Any(n => n.Zones.Any(z => z.ProvidesVision && z.Actor == actor))) return true; // Entity is inside a zone of actor that provides vision
            if (actor.Entities.Any(e => e is MovingEntity && e.OriginNode == OriginNode)) return true; // Someone of the given actor is on the same node as this (objects like traps don't see anything)

            return false;
        }

        /// <summary>
        /// Returns if this entity is invisible for the given actor, no matter if someone of them sees it anyway. The same for all clients in multiplayer, so use this for rules.
        /// </summary>
        public bool IsInvisibleFor(Actor actor) => VisibilityMode == VisibilityMode.Invisible && actor != Actor && World.VisionMode != VisionMode.Off;

        /// <summary>
        /// Returns if this entity is invisible for the given actor and none of their entities that see invisible things sees it right now.
        /// </summary>
        public bool IsHiddenFrom(Actor actor) => IsInvisibleFor(actor) && !SeenBy.Any(e => e.Actor == actor && e.CurrentVision.SeesInvisible);

        /// <summary>
        /// Changes how other actors can see this entity and updates everything that depends on it.
        /// </summary>
        public void SetVisibilityMode(VisibilityMode mode)
        {
            if (mode == VisibilityMode) return;

            UpdateLastSeenInformation(); // For actors that may not see it anymore afterwards
            visibilityMode = mode;
            UpdateLastSeenInformation(); // For actors that may see it now

            UpdateVisibility();
        }

        /// <summary>
        /// Replaces all models that are attached to this entity. Actors that don't see it right now keep seeing the previous ones.
        /// </summary>
        public void SetAttachments(List<Attachment> attachments)
        {
            foreach (Attachment attachment in attachments)
            {
                if (!Def.RenderProperties.AttachmentPoints.ContainsKey(attachment.Properties.Point)) throw new System.Exception($"Can't attach a model to {LabelCap} because {Def.DefName} has no attachment point {attachment.Properties.Point}.");
            }

            Attachments = attachments;
            UpdateLastSeenInformation();
            UpdateVisibility();
        }

        public bool IsExploredBy(Actor actor)
        {
            if (IsVisibleBy(actor)) return true; // Is currently visible by the given actor
            if (World.SeesEverything(actor)) return false; // Everything that has a position is already visible, so nothing is in the explored state

            return LastSeenInfo[actor] != null; // There is a last known position for the given actor meaning they have discovered this entity
        }

        #endregion

        #region Draw

        /// <summary>
        /// Updates the visibility according to the current active vision actor.
        /// </summary>
        public void UpdateVisibility() => SetVisibility(World.ActiveVisionActor);

        /// <summary>
        /// Shows, hides or tints (fog of war) this entity according to if its visible by the given player.
        /// <br/> Also Moves the entitiy to the last or currently known position for the given player.
        /// </summary>
        public virtual void SetVisibility(Actor player)
        {
            // Recursively also set the visibility for entities in this entitys inventory
            foreach (Entity e in Inventory) e.SetVisibility(player);

            if (Def.RenderProperties.RenderType == EntityRenderType.NoRender) return; // Entities doesn't need to be rendered
            if (Def.RenderProperties.RenderType == EntityRenderType.Batch) return; // Visibility of batch entities is handled through chunk mesh shader

            // Enable / Disable colliders based on if this entity currently has a position in the world
            if (MeshCollider != null) // Only applies if entity is properly initialized 
            {
                if (!IsInWorld)
                {
                    MeshCollider.enabled = IsExploredBy(player); // Still drawn where the actor has last seen it, so it must also still be possible to hover it there
                    VisionColliderObject.SetActive(false);
                }
                else
                {
                    MeshCollider.enabled = true;
                    VisionColliderObject.SetActive(true);
                }
            }

            if (IsStandaloneEntity)
            {
                // Update transform where the entity gets rendered
                UpdateMeshObjectTransform();

                // Entity is currently visible => fully opaque, or slightly transparent if it can move and is invisible for others
                if (IsVisibleBy(player))
                {
                    DrawAttachments(Attachments);
                    SetTintAndTransparency(isInFogOfWar: false);
                }

                // Entity was explored before but not currently visible => tinted, and transparent if it can move
                else if (IsExploredBy(player))
                {
                    DrawAttachments(LastSeenInfo[player].Attachments);
                    SetTintAndTransparency(isInFogOfWar: true);
                }

                else DrawAttachments(new List<Attachment>());
            }
        }

        /// <summary>
        /// Tints the whole entity in the given color to make it stand out, until it gets called with null. The alpha of the color is the strength of the tint.
        /// <br/>Can only be done for standalone entities.
        /// </summary>
        public void ShowHighlight(Color? color)
        {
            if (MeshRenderer == null) return; // Not in the scene anymore, like after the end of a match

            HighlightColor = color;
            UpdateVisibility();
        }

        /// <summary>
        /// Only entities that can move are drawn transparent, because they may already be somewhere else. Checks the def because ghost markers have no components.
        /// </summary>
        private bool CanBeTransparent => Def.HasCompProperties<CompProperties_Movement>();

        /// <summary>
        /// Adjusts the shaders to render the entity and everything attached to it as being visible or in fog of war.
        /// <br/>Can only be done for standalone entities.
        /// </summary>
        private void SetTintAndTransparency(bool isInFogOfWar)
        {
            if (!IsStandaloneEntity) throw new System.Exception($"Can't set the tint and transparency of a not standalone entity: {LabelCap}");

            float transparency = 0f;
            if (CanBeTransparent && isInFogOfWar) transparency = LAST_SEEN_TRANSPARENCY;
            else if (CanBeTransparent && VisibilityMode == VisibilityMode.Invisible) transparency = INVISIBLE_TRANSPARENCY;

            SetTintAndTransparency(MeshRenderer, Def.RenderProperties.PlayerColorMaterialIndex, Actor, isInFogOfWar, transparency);
            foreach (var attached in AttachmentRenderers) SetTintAndTransparency(attached.Value, attached.Key.Properties.PlayerColorMaterialIndex, attached.Key.Actor, isInFogOfWar, transparency);
        }

        private void SetTintAndTransparency(MeshRenderer renderer, int playerColorMaterialIndex, Actor actor, bool isInFogOfWar, float transparency)
        {
            Material[] materials = renderer.materials;
            for (int i = 0; i < materials.Length; i++)
            {
                // Transparency (will only have an effect on materials with EntityShaderTransparent, not EntityShaderOpaque)
                materials[i].SetFloat("_Transparency", transparency);

                // Highlight, player color or fog of war tint
                Color tint = isInFogOfWar ? new Color(0f, 0f, 0f, 0.4f) : Color.clear;
                if (i == playerColorMaterialIndex)
                {
                    float brightness = isInFogOfWar ? 0.5f : 1f;
                    tint = new Color(actor.Color.r * brightness, actor.Color.g * brightness, actor.Color.b * brightness, 0.5f);
                }
                if (HighlightColor != null) tint = (Color)HighlightColor;
                materials[i].SetColor("_TintColor", tint);
            }
        }

        /// <summary>
        /// Creates the objects of the given attached models as children of the mesh object, so that they always move with it.
        /// </summary>
        private void DrawAttachments(List<Attachment> attachments)
        {
            if (!attachments.SequenceEqual(AttachmentRenderers.Keys))
            {
                foreach (MeshRenderer renderer in AttachmentRenderers.Values) GameObject.Destroy(renderer.gameObject);
                AttachmentRenderers.Clear();
                foreach (Attachment attachment in attachments) AttachmentRenderers.Add(attachment, CreateAttachmentObject(attachment));

                ShowTextures(World.DisplaySettings.IsShowingTextures);
            }

            foreach (MeshRenderer renderer in AttachmentRenderers.Values) renderer.enabled = MeshRenderer.enabled;
        }

        private MeshRenderer CreateAttachmentObject(Attachment attachment)
        {
            AttachmentPoint point = Def.RenderProperties.AttachmentPoints[attachment.Properties.Point];

            GameObject attachmentObject = new GameObject($"attachment_{attachment.Properties.Point}");
            attachmentObject.layer = World.Layer_EntityMesh;
            attachmentObject.transform.SetParent(MeshObject.transform, worldPositionStays: false);
            attachmentObject.transform.localPosition = point.Position;
            attachmentObject.transform.localRotation = Quaternion.Euler(point.Rotation);
            attachmentObject.transform.localScale = point.Scale;

            attachmentObject.AddComponent<MeshFilter>().sharedMesh = attachment.Properties.Model.GetComponent<MeshFilter>().sharedMesh;
            MeshRenderer renderer = attachmentObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = attachment.Properties.Model.GetComponent<MeshRenderer>().sharedMaterials;
            if (attachment.Properties.PlayerColorMaterialIndex != -1) renderer.materials[attachment.Properties.PlayerColorMaterialIndex].color = attachment.Actor.Color;

            return renderer;
        }

        /// <summary>
        /// Returns the world position and rotation where this entity should be rendered based on the currently active vision actor.
        /// </summary>
        public void GetCurrentRenderPosition(out bool doRender, out Vector3? position, out Quaternion? rotation)
        {
            VisibilityType visibility = GetVisibility(World.ActiveVisionActor);

            // Render at real position if currently visible
            if (visibility == VisibilityType.Visible)
            {
                doRender = true;
                position = WorldPosition;
                rotation = WorldRotation;
            }

            // Render at last known position if visibility is fog of war
            else if(visibility == VisibilityType.FogOfWar)
            {
                doRender = true;
                position = LastSeenInfo[World.ActiveVisionActor].Position;
                rotation = LastSeenInfo[World.ActiveVisionActor].Rotation;
            }

            // Don't render if visibility is hidden
            else
            {
                doRender = false;
                position = null;
                rotation = null;
            }
        }

        /// <summary>
        /// Returns the visibility of this entity taking into account the given active vision actor and current world display settings.
        /// </summary>
        public virtual VisibilityType GetVisibility(Actor activeVisionActor)
        {
            if (IsVisibleBy(activeVisionActor))
            {
                if(IsHiddenByVisionCutoff(activeVisionActor)) return VisibilityType.Unrevealed;
                else return VisibilityType.Visible;
            }

            else if (IsExploredBy(activeVisionActor))
            {
                if (IsHiddenByVisionCutoff(activeVisionActor)) return VisibilityType.Unrevealed;
                else return VisibilityType.FogOfWar;
            }

            return VisibilityType.Unrevealed;
        }

        /// <summary>
        /// Returns if this entity gets hidden by the current vision altitude cutoff settings, given the vision of the provided actor.
        /// </summary>
        private bool IsHiddenByVisionCutoff(Actor activeVisionActor)
        {
            if (!World.DisplaySettings.IsVisionCutoffEnabled) return false;

            BlockmapNode lastSeenNode = GetLastSeenInfo(activeVisionActor).OriginNode; // Entities in an inventory have no origin node themselves
            if (GetMinAltitude(lastSeenNode) <= World.DisplaySettings.VisionCutoffAltitude) return false;
            if (lastSeenNode is WaterNode waterNode && !waterNode.IsHiddenByVisionCutoff) return false; // same for entities in water
            if (lastSeenNode is DynamicNode dynamicNode && dynamicNode.HasBody && !dynamicNode.IsHiddenByVisionCutoff) return false; // we always render entities attached to solid bodies that are drawn

            return true;
        }

        protected void UpdateMeshObjectTransform()
        {
            if (!IsStandaloneEntity) throw new System.Exception("Can't update transform for entities that are not rendered as standalone objects.");

            GetCurrentRenderPosition(out bool doRender, out Vector3? position, out Quaternion? rotation);

            if (doRender)
            {
                MeshRenderer.enabled = true;
                SetMeshObjectTransform((Vector3)position, (Quaternion)rotation);
            }
            else
            {
                MeshRenderer.enabled = false;
            }
        }

        /// <summary>
        /// Sets the transform.position and transform.rotation of this Entity.
        /// <br/>The parameters are the position and rotation the entity needs to be rendered at.
        /// </summary>
        protected virtual void SetMeshObjectTransform(Vector3 position, Quaternion rotation)
        {
            MeshObject.transform.position = position;
            MeshObject.transform.rotation = rotation;
        }

        /// <summary>
        /// Sets the draw mode of this entity to textured or flat mode. Only works for standalone entites, else it's handled through the batch mesh.
        /// </summary>
        public void ShowTextures(bool show)
        {
            if (!IsStandaloneEntity) throw new System.Exception($"Cannot set draw mode of an entity that's not drawn as a standalone object. ({Label} / DefName = {Def.DefName})");

            foreach (MeshRenderer renderer in AttachmentRenderers.Values.Prepend(MeshRenderer))
                foreach (Material material in renderer.materials) material.SetFloat("_UseTextures", show ? 1 : 0);
        }

        public void SetBatchEntityMesh(BatchEntityMesh mesh)
        {
            BatchEntityMesh = mesh;
        }

        #endregion

        #region Getters

        public virtual string Label => Def.Label;
        public virtual string LabelCap => Label.CapitalizeFirst();
        public virtual string LabelCapWord => Label.CapitalizeEachWord();
        public virtual string Description => Def.Description;
        public virtual Sprite UiSprite => Def.UiSprite;

        public virtual bool Impassable => Def.Impassable;
        public virtual float MovementSlowdown => Def.MovementSlowdown;

        public virtual float VisionRange => Def.VisionRange;
        public virtual bool SeesInvisible => Def.SeesInvisible;
        public virtual bool BlocksVision() => Def.BlocksVision;
        public bool BlocksVision(WorldObjectCollider collider) => BlocksVision() && collider.State == StateIndex;
        public virtual bool RequiresFlatTerrain => Def.RequiresFlatTerrain;
        public virtual Vector3Int Dimensions => Def.VariableHeight ? new Vector3Int(Def.Dimensions.x, overrideHeight, Def.Dimensions.z) : Def.Dimensions;
        public Vector2Int Dimensions2d => new Vector2Int(Dimensions.x, Dimensions.z);

        public int MinAltitude => GetMinAltitude(OriginNode);
        private int GetMinAltitude(BlockmapNode originNode) => Mathf.FloorToInt(GetWorldPosition(originNode, Rotation, Height, IsMirrored).y / World.NodeHeight); // Rounded down to y-position of its center
        public int MaxAltitude => Mathf.CeilToInt((GetWorldPosition(OriginNode, Rotation, Height, IsMirrored).y / World.NodeHeight) + (Height - 1)); // Rounded up to y-position of its center + height
        public int Height => Dimensions.y;
        public float WorldHeight => World.GetWorldY(Height);

        /// <summary>
        /// How high the eyes are above the position of the entity.
        /// </summary>
        public float EyeHeight => WorldHeight - (World.NodeHeight * 0.4f);
        public Vector3 WorldSize => Vector3.Scale(MeshObject.GetComponent<MeshFilter>().mesh.bounds.size, MeshObject.transform.localScale);

        public virtual ExploredBehaviour ExploredBehaviour => Def.ExploredBehaviour;
        public VisionMode VisionMode => World.VisionMode == VisionMode.Off ? VisionMode.Off : (VisionModeOverride ?? World.VisionMode);
        /// <summary>
        /// The index of the state the entity is in right now. Always 0 for entities without states.
        /// </summary>
        public int StateIndex => States == null ? 0 : States.StateIndex;
        /// <summary>
        /// The vision colliders of the state the entity is in right now. Empty if its visibility is node-based.
        /// </summary>
        public List<Collider> VisionColliders => VisionCollidersByState[StateIndex];
        public bool CanSee => IsInWorld && VisionRange > 0 && VisionMode != VisionMode.Off;
        public virtual bool CanBeHeldByOtherEntities => Def.CanBeHeldByOtherEntities;
        public bool IsInInventory => Holder != null;

        /// <summary>
        /// If this entity has a position in the world right now. If not (for example in an inventory), OriginNode and OccupiedNodes are null.
        /// </summary>
        public bool IsInWorld => PlacementType != EntityPlacementType.OutsideWorld;
        public bool IsVisible => IsVisibleBy(World.ActiveVisionActor);

        // Render properties
        protected virtual GameObject RenderModel => Def.RenderProperties.Model;


        /// <summary>
        /// Returns how far this entity is below the surface when it is on the given node, which is only the case when swimming.
        /// </summary>
        public float GetWaterDepth(BlockmapNode node) => node.Type == NodeType.Water && Def.WaterBehaviour == WaterBehaviour.HalfBelowWaterSurface ? WorldHeight / 2f : 0f;

        /// <summary>
        /// Returns how much headspace this entity needs on the given node. Less when swimming, because a part of it is below the surface.
        /// </summary>
        public int GetRequiredHeadspace(BlockmapNode node) => Mathf.CeilToInt((WorldHeight - GetWaterDepth(node)) / World.NodeHeight);

        /// <summary>
        /// Returns the height this entity has on the given node.
        /// </summary>
        public int GetHeightAt(BlockmapNode node)
        {
            if (!OccupiedNodes.Contains(node)) throw new System.Exception("Can't return height for a node that is entity is not on.");
            Vector2Int localCoordinates = node.WorldCoordinates - OriginNode.WorldCoordinates;
            localCoordinates = EntityManager.GetTranslatedPosition(localCoordinates, Dimensions2d, Rotation, IsMirrored);
            return Def.Shape.GetHeight(localCoordinates, defaultHeight: Height);
        }

        /// <summary>
        /// Returns the maximum altitude this entity covers on the given node.
        /// </summary>
        public int GetMaxAltitudeAt(BlockmapNode node) => MinAltitude + GetHeightAt(node);

        /// <summary>
        /// Returns if this entity blocks the given part (None = center, side or corner) of a node it is on.
        /// </summary>
        public bool Blocks(BlockmapNode node, Direction part) => Blocks(node, part, States == null ? Def.Shape : States.GetShape(StateIndex));

        /// <summary>
        /// Returns if this entity would block the given part (None = center, side or corner) of a node it is on if it had the given shape.
        /// </summary>
        public bool Blocks(BlockmapNode node, Direction part, EntityShape shape)
        {
            if (Impassable) return true;
            if (shape.BlockedParts.Count == 0) return false;

            return EntityManager.IsBlockedByShape(shape, Dimensions2d, OriginNode, Rotation, IsMirrored, node, part);
        }

        /// <summary>
        /// Returns if this entity was built on the given side or corner of a node, no matter in which state it currently is.
        /// </summary>
        public bool IsBuiltOn(BlockmapNode node, Direction side) => !Impassable && Blocks(node, side, Def.Shape);

        /// <summary>
        /// Returns the dimensions of this object taking into account its current rotation.
        /// </summary>
        public Vector3Int GetTranslatedDimensions()
        {
            return EntityManager.GetTranslatedDimensions(Def, Rotation, overrideHeight);
        }

        /// <summary>
        /// Returns if this entity has a specific comp.
        /// </summary>
        public bool HasComponent<T>() where T : EntityComp
        {
            if (Components != null)
            {
                int i = 0;
                for (int count = Components.Count; i < count; i++)
                {
                    if (Components[i] is T result)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Retrieve a specific comp of this entity. Throws an error if it doesn't have it.
        /// </summary>
        public T GetComponent<T>() where T : EntityComp
        {
            if (Components != null)
            {
                int i = 0;
                for (int count = Components.Count; i < count; i++)
                {
                    if (Components[i] is T result)
                    {
                        return result;
                    }
                }
            }
            throw new System.Exception($"Component {typeof(T)} not found on Entity {LabelCap}. Entity has {Components.Count} components.");
        }

        /// <summary>
        /// Returns the world position of this entity when placed on the given originNode.
        /// <br/>By default this is in the center of the entity in the x and z axis and on the bottom in the y axis. (see EntityManager.GetWorldPosition)
        /// </summary>
        public virtual Vector3 GetWorldPosition(BlockmapNode originNode, Direction rotation, int height, bool isMirrored)
        {
            return Def.RenderProperties.GetWorldPositionFunction(Def, World, originNode, rotation, height, isMirrored);
        }

        /// <summary>
        /// Returns the all information about where and in what state this entity has last been seen by the given actor.
        /// Equals the entity's current state if it is currently visible by the actor. Null if they don't know it.
        /// </summary>
        public LastSeenInfo GetLastSeenInfo(Actor actor)
        {
            if (IsVisibleBy(actor)) return new LastSeenInfo(WorldPosition, WorldRotation, OriginNode, OccupiedNodes, StateIndex, Attachments, World.CurrentTick);
            if (World.SeesEverything(actor)) return null; // It has no position at the moment
            return LastSeenInfo[actor];
        }

        /// <summary>
        /// Returns the world position of the center of this entity.
        /// </summary>
        public virtual Vector3 GetWorldCenter() => GetWorldPosition(OriginNode, Rotation, Height, IsMirrored) + new Vector3(0f, WorldHeight / 2f, 0f);

        /// <summary>
        /// Returns the translated local coordinate in x/y direction depending the rotation of the entity.
        /// </summary>
        /// <returns></returns>
        public Vector2Int GetLocalPosition(Vector2Int localCoord)
        {
            return Rotation switch
            {
                Direction.N => localCoord,
                Direction.E => new Vector2Int(localCoord.y, Dimensions.z - localCoord.y - 1),
                Direction.S => new Vector2Int(Dimensions.x - localCoord.x - 1, Dimensions.z - localCoord.y - 1),
                Direction.W => new Vector2Int(Dimensions.z - localCoord.y - 1, localCoord.x),
                _ => throw new System.Exception("invalid direction")
            };
        }

        /// <summary>
        /// Returns all nodes this entity is currently occupying (as in standing on). 
        /// </summary>
        public HashSet<BlockmapNode> GetOccupiedNodes()
        {
            return EntityManager.GetOccupiedNodes(Def, World, OriginNode, Rotation, IsMirrored, overrideHeight);
        }

        /// <summary>
        /// Returns if this entity is drawn as its own object with its own MeshObject.
        /// </summary>
        public bool IsStandaloneEntity => Def.RenderProperties.RenderType == EntityRenderType.StandaloneModel || Def.RenderProperties.RenderType == EntityRenderType.StandaloneGenerated;

        public override string ToString()
        {
            return $"{Label} ({Def.DefName}) alt: {MinAltitude} - {MaxAltitude} {Rotation} mir?{IsMirrored}";
        }

        #endregion

        #region Vision

        /// <summary>
        /// Updates all references of what this entity currently sees according to its vision range and vision mode.
        /// </summary>
        public void UpdateVision(bool debugVisionRays = false)
        {
            if (!CanSee && CurrentVision.IsEmpty) return; // This entity cannot see and also didn't before
            pm_UpdateVision.Begin();

            // Remove entity vision from everything that was visible before
            foreach (BlockmapNode n in CurrentVision.VisibleNodes) n.RemoveVisionBy(this);
            foreach (Entity e in CurrentVision.VisibleEntities) e.RemoveVisionBy(this);
            foreach (WallColumn c in CurrentVision.VisibleWallColumns) c.RemoveVisionBy(this);
            HashSet<Chunk> changedVisibilityChunks = CurrentVision.GetVisibleChunks();

            // Get everything that this entity currently sees
            pm_CalculateVision.Begin();
            CurrentVision = CanSee ? new VisionCalculator(this, debugVisionRays: debugVisionRays).GetVision() : new VisionData();
            pm_CalculateVision.End();

            // Add entity vision to everything that is visible now
            pm_HandleVisibilityChange.Begin();
            foreach (BlockmapNode n in CurrentVision.VisibleNodes) n.AddVisionBy(this);
            foreach (Entity e in CurrentVision.VisibleEntities) e.AddVisionBy(this);
            foreach (WallColumn c in CurrentVision.VisibleWallColumns) c.AddVisionBy(this);
            changedVisibilityChunks.UnionWith(CurrentVision.GetVisibleChunks());

            // Set nodes as explored that are explored by this entity but not visible (in fog of war)
            foreach (BlockmapNode n in CurrentVision.ExploredNodes) n.AddExploredBy(Actor);

            // Forget everything that is not where we last saw it anymore
            foreach (Entity e in World.GetAllEntities()) e.ForgetIfGone(Actor, CurrentVision.VisibleNodes);
            World.RemoveGhostMarkers(Actor, CurrentVision.VisibleNodes);

            foreach (Chunk c in changedVisibilityChunks) World.OnVisibilityChanged(c, Actor);

            pm_HandleVisibilityChange.End();
            pm_UpdateVision.End();
        }

        /// <summary>
        /// Changes how this entity sees and updates what it sees. Null means that it uses the VisionMode of the world.
        /// </summary>
        public void SetVisionModeOverride(VisionMode? mode)
        {
            if (mode == VisionMode.Off) throw new System.Exception($"Can't turn off the vision of {LabelCap}, that's only possible for the whole world.");
            if (mode == VisionModeOverride) return;

            visionModeOverride = mode;
            UpdateVision();
        }

        /// <summary>
        /// Returns what this entity would see from the given node, as far as its actor knows the world. Doesn't change anything.
        /// </summary>
        public VisionData GetVisionFrom(BlockmapNode node)
        {
            if (node == OriginNode) return CurrentVision;
            return CanSee ? new VisionCalculator(this, previewNode: node).GetVision() : new VisionData();
        }

        #endregion

        #region Setters

        /// <summary>
        /// Shows/hides the selection indicator of this entity.
        /// </summary>
        public void ShowSelectionIndicator(bool value)
        {
            if (SelectionIndicator == null)
            {
                if (!value) return;

                GameObject indicatorObject = new GameObject("selectionIndicator");
                indicatorObject.transform.SetParent(Wrapper.transform);
                SelectionIndicator = indicatorObject.AddComponent<SelectionIndicator>();
                SelectionIndicator.Init(this);
            }
            SelectionIndicator.gameObject.SetActive(value);
        }

        /// <summary>
        /// Instantly teleports this entity to the given node.
        /// </summary>
        public void Teleport(BlockmapNode targetNode, Direction newRotation = Direction.None)
        {
            if (PlacementType != EntityPlacementType.AttachedToNode) throw new System.Exception("Teleport is only supported for entities attached to node.");

            BlockmapNode sourceNode = OriginNode;
            SetOriginNode(targetNode);
            if (newRotation != Direction.None) Rotation = newRotation;
            ResetWorldPositonAndRotation();

            // Update vision from entities around source and target position
            List<Entity> entitiesNearSourcePosition = World.GetNearbyEntities(sourceNode.MeshCenterWorldPosition);
            List<Entity> entitiesNearTargetPosition = World.GetNearbyEntities(targetNode.MeshCenterWorldPosition);
            List<Entity> entitiesToUpdate = entitiesNearSourcePosition.Union(entitiesNearTargetPosition).ToList();

            if (BlocksVision()) World.UpdateEntityVisionDelayed(entitiesToUpdate, callback: OnPostTeleportVisionCalcDone);
            else
            {
                // Only update the vision of itself and of entities from other actors
                entitiesToUpdate = entitiesToUpdate.Where(x => x.Actor != Actor).ToList(); 
                World.UpdateEntityVisionDelayed(entitiesToUpdate, callback: OnPostTeleportVisionCalcDone);
                UpdateVision();
            }
        }
        /// <summary>
        /// Gets called when the vision of all entities is recalculated after this entity teleported.
        /// <br/>Updates its visibility and removes last known position of all actors that can't see it anymore.
        /// </summary>
        private void OnPostTeleportVisionCalcDone()
        {
            // Remove last know position for all players that don't see it anymore
            foreach(Actor actor in World.GetAllActors())
            {
                if (actor == Actor) continue;
                if (!IsVisibleBy(actor))
                {
                    RemoveLastSeenInformationFor(actor);
                }
            }

            // Update visibility
            UpdateVisibility();
        }

        /// <summary>
        /// Sets the height of the entity. Does not affect anything immediately.
        /// </summary>
        public void SetHeight(int height)
        {
            if (!Def.VariableHeight) throw new System.Exception($"Cannot set height of an entity without variable height (defName = {Def.DefName}");
            this.overrideHeight = height;
        }

        /// <summary>
        /// Changes the origin node and updates all relevant information with it.
        /// </summary>
        public void SetOriginNode(BlockmapNode node)
        {
            pm_SetOriginNode.Begin();

            if (PlacementType != EntityPlacementType.AttachedToNode) throw new System.Exception($"Can't set origin node of {LabelCap} because its placement type is not 'AttachedToNode'.");

            // Before setting new origin, update last known position for all players seeing this entity
            if (OriginNode != null) UpdateLastSeenInformation(); // Only if it had an origin node before

            // Set new origin
            OriginNode = node;
            UpdateOccupiedNodes();

            // Update position of vision collider
            UpdateVisionColliderPosition();

            pm_SetOriginNode.End();
        }

        /// <summary>
        /// Gets executed after this entity got added to Holder's inventory.
        /// </summary>
        public void AddToInventory(Entity newHolder)
        {
            // Remove last known position for everyone who sees it getting picked up
            foreach(Actor actor in World.GetAllActors())
            {
                if(IsVisibleBy(actor))
                {
                    RemoveLastSeenInformationFor(actor);
                }
            }

            // Set to be in the holders inventory
            Holder = newHolder;
            newHolder.Inventory.Add(this);

            LeaveWorld();

            // Hook
            Holder.OnEntityAddedToInventory(this);
        }

        /// <summary>
        /// Removes this entity from its holders inventory and places back into the world on the given node.
        /// </summary>
        public void DropFromInventory(BlockmapNode dropNode)
        {
            Entity prevHolder = Holder;

            // Remove references from inventory
            Holder.RemoveFromInventory(this);
            Holder = null;

            EnterWorld(dropNode);

            // Hook
            prevHolder.OnEntityRemovedFromInventory(this);
        }

        /// <summary>
        /// Takes this entity out of the world. It still exists, but nobody knows where it is and it doesn't see anything.
        /// </summary>
        public void TakeOutOfWorld()
        {
            if (PlacementType != EntityPlacementType.AttachedToNode) throw new System.Exception($"Can't take {LabelCap} out of the world because its placement type is not 'AttachedToNode'.");

            BlockmapNode previousNode = OriginNode;
            bool blockedVision = BlocksVision();

            // Nobody knows its last position anymore
            foreach (Actor actor in World.GetAllActors()) RemoveLastSeenInformationFor(actor);

            LeaveWorld();

            if (blockedVision) World.UpdateVisionOfNearbyEntitiesDelayed(previousNode.MeshCenterWorldPosition);
        }

        /// <summary>
        /// Places this entity on the given node after it was taken out of the world.
        /// </summary>
        public void PutIntoWorld(BlockmapNode node)
        {
            if (IsInWorld) throw new System.Exception($"Can't put {LabelCap} into the world because it already is.");
            if (IsInInventory) throw new System.Exception($"Can't put {LabelCap} into the world because it is in an inventory. Use DropFromInventory() instead.");

            EnterWorld(node);

            // Update vision
            UpdateVision();
            World.UpdateVisionOfNearbyEntitiesDelayed(node.MeshCenterWorldPosition, excludeActor: BlocksVision() ? null : Actor, callback: UpdateVisibility);
        }

        /// <summary>
        /// Removes everything that connects this entity to its position in the world. Used for everything that takes it out of the world.
        /// </summary>
        private void LeaveWorld()
        {
            PlacementType = EntityPlacementType.OutsideWorld;

            // Remove entity from all currently occupied nodes and chunks
            foreach (BlockmapNode t in OccupiedNodes)
            {
                t.RemoveEntity(this);
                t.Chunk.RemoveEntity(this);
            }

            // Remove own references to position in world
            OriginNode = null;
            OccupiedNodes = null;

            // Nobody sees it anymore and it doesn't see anything anymore
            SeenBy.Clear();
            UpdateVision();

            // Update visibility (has to be done here because updateWorldSystems will not consider this entity anymore since it's not part of any chunk)
            UpdateVisibility();
        }

        /// <summary>
        /// Attaches this entity to a node after it had no position in the world. Used for everything that brings it back into the world.
        /// </summary>
        private void EnterWorld(BlockmapNode node)
        {
            PlacementType = EntityPlacementType.AttachedToNode;
            SetOriginNode(node);
            ResetWorldPositonAndRotation();
            UpdateVisibility();
        }

        /// <summary>
        /// Removes the specified entity from this entity's inventory.
        /// </summary>
        public void RemoveFromInventory(Entity entityToRemove)
        {
            if (!Inventory.Contains(entityToRemove)) throw new System.Exception($"Can't remove {entityToRemove.LabelCap} from {LabelCap}'s inventory because it is not in it.");
            Inventory.Remove(entityToRemove);
        }

        /// <summary>
        /// Hook that gets called when an entity was added to this entity's inventory.
        /// </summary>
        protected virtual void OnEntityAddedToInventory(Entity entity) { }

        /// <summary>
        /// Hook that gets called when an entity was removed from this entity's inventory.
        /// </summary>
        protected virtual void OnEntityRemovedFromInventory(Entity entity) { }

        /// <summary>
        /// Updates the position of all vision colliders according to the current OriginNode and rotation of this entity.
        /// </summary>
        public void UpdateVisionColliderPosition()
        {
            VisionColliderObject.transform.position = BaseWorldPosition;
            if (States != null)
            {
                for (int i = 0; i < States.Props.States.Count; i++) VisionColliderObject.transform.GetChild(i).localPosition = States.GetOffset(i); // Can depend on the node
            }

            if (States == null && Dimensions.x == 1 && Dimensions.z == 1 && Def.VisionColliderType != VisionColliderType.MeshCollider) VisionColliderObject.transform.rotation = Quaternion.Euler(Vector3.zero);
            else VisionColliderObject.transform.rotation = BaseWorldRotation;
        }

        /// <summary>
        /// Sets the exact position the entity's transform is currently at.
        /// <br/> Only gets rendered there if actually visible.
        /// </summary>
        public void SetWorldPosition(Vector3 pos)
        {
            WorldPosition = pos;
        }
        /// <summary>
        /// Sets the exact rotation the entity's transform currently has.
        /// <br/> Only gets rendered in that rotation if actually visible.
        /// </summary>
        public void SetWorldRotation(Quaternion rotation)
        {
            WorldRotation = rotation;
        }
        /// <summary>
        /// Sets the rotation and updates the WorldRotation accordingly.
        /// <br/> Only gets rendered in that rotation there if actually visible.
        /// </summary>
        public void SetRotation(Direction rotation)
        {
            Rotation = rotation;
            WorldRotation = HelperFunctions.Get2dRotationByDirection(rotation);
        }

        /// <summary>
        /// Sets the WorldPosition and WorldRotation to the default position according to the current OriginNode, Rotation and state.
        /// </summary>
        public void ResetWorldPositonAndRotation()
        {
            WorldPosition = BaseWorldPosition;
            WorldRotation = BaseWorldRotation;

            if (States != null)
            {
                WorldPosition += BaseWorldRotation * States.GetOffset(StateIndex);
                WorldRotation *= States.GetRotation(StateIndex);
            }
        }

        /// <summary>
        /// Sets the "last seen information" to the entity's current state for all actors that see it right now.
        /// </summary>
        private void UpdateLastSeenInformation()
        {
            foreach (Actor actor in World.GetAllActors())
            {
                if (IsVisibleBy(actor)) UpdateLastSeenInformationFor(actor);
            }
        }

        /// <summary>
        /// Sets the "last seen information" for the given actor to the entity's current state.
        /// <br/>Does nothing if the entity is invisible for them, unless evenIfHidden is true.
        /// </summary>
        public void UpdateLastSeenInformationFor(Actor actor, bool evenIfHidden = false)
        {
            if (World.VisionMode == VisionMode.Off) return; // Nothing gets remembered
            if (ExploredBehaviour == ExploredBehaviour.None) return; // Don't save last known positions for entities that can't be explored (They are either visible or not)
            if (IsHiddenFrom(actor) && !evenIfHidden) return;

            LastSeenInfo[actor] = new LastSeenInfo(WorldPosition, WorldRotation, OriginNode, OccupiedNodes, StateIndex, Attachments, World.CurrentTick);
        }

        /// <summary>
        /// Removes all "last seen information" for the given actor about this entity.
        /// </summary>
        public void RemoveLastSeenInformationFor(Actor actor)
        {
            LastSeenInfo[actor] = null;
        }

        /// <summary>
        /// Removes the "last seen information" for the given actor if they now see the node where they last saw this entity, but not the entity itself.
        /// </summary>
        private void ForgetIfGone(Actor actor, HashSet<BlockmapNode> visibleNodes)
        {
            if (ExploredBehaviour != ExploredBehaviour.ExploredUntilNotSeenOnLastKnownPosition) return;
            if (LastSeenInfo[actor] == null || !visibleNodes.Contains(LastSeenInfo[actor].OriginNode)) return;
            if (IsVisibleBy(actor)) return;

            RemoveLastSeenInformationFor(actor);
        }

        #endregion

        #region Save / Load

        public virtual void ExposeDataForSaveAndLoad()
        {
            if (SaveLoadManager.IsLoading) World = SaveLoadManager.LoadingWorld;

            SaveLoadManager.SaveOrLoadPrimitive(ref id, "id");
            SaveLoadManager.SaveOrLoadDef(ref Def, "def");
            SaveLoadManager.SaveOrLoadPrimitive(ref PlacementType, "placementType");
            SaveLoadManager.SaveOrLoadReference(ref OriginNode, "originNode");
            SaveLoadManager.SaveOrLoadPrimitive(ref overrideHeight, "overrideHeight");
            SaveLoadManager.SaveOrLoadPrimitive(ref IsMirrored, "isMirrored");
            SaveLoadManager.SaveOrLoadPrimitive(ref Variant, "variant");
            SaveLoadManager.SaveOrLoadPrimitive(ref visibilityMode, "visibilityMode");
            SaveLoadManager.SaveOrLoadPrimitive(ref visionModeOverride, "visionModeOverride");
            SaveLoadManager.SaveOrLoadPrimitive(ref Rotation, "rotation");
            SaveLoadManager.SaveOrLoadReference(ref Actor, "owner");

            // Components
            if (SaveLoadManager.IsLoading) InitializeComps();
            foreach(EntityComp comp in Components) comp.ExposeDataForSaveAndLoad();
        }

        #endregion

    }
}
