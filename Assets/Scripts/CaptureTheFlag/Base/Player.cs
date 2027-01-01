using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    public class Player
    {
        private ClientInfo ClientInfo;

        public string Name => ClientInfo.DisplayName;
        public CtfMatch Match;
        public Actor Actor;
        public CtfFlag Flag;
        public List<CtfCharacter> Characters;
        public Zone Territory;
        public Zone MapHalf; // Territory and half of the neutral zone
        public Zone FlagZone; // Null from when the opponent took the flag until it has a new place
        public Player Opponent;

        // Multiplayer
        public string ClientId => ClientInfo.ClientId;
        public bool TurnEnded; // Only the current phase of it, if the turn has several

        public Player(ClientInfo info)
        {
            ClientInfo = info;
            Debug.Log($"Adding player with Name {Name} and ClientId {ClientId}.");
        }
        public void InitializePlayer(Actor actor, Zone territory, Zone flagZone, Zone mapHalf)
        {
            Actor = actor;

            Characters = new List<CtfCharacter>();
            foreach (Entity e in actor.Entities)
            {
                if (e is CtfFlag flag) Flag = flag;
                if (e is CtfCharacter c) Characters.Add(c);
            }

            Territory = territory;
            FlagZone = flagZone;
            MapHalf = mapHalf;
        }

        public virtual void OnMatchReady(CtfMatch match)
        {
            Match = match;

            // Inform characters about match ready
            foreach (CtfCharacter c in Characters) c.OnMatchReady(Match, this, Opponent);
        }

        /// <summary>
        /// Gets called when a character of this player has completed their action.
        /// </summary>
        public virtual void OnActionDone(CharacterAction action) { }

        public virtual void OnStartTurn()
        {
            // End effects can give modifiers to other characters, so count down all of them first
            Dictionary<CtfCharacter, List<Modifier>> endedModifiers = Characters.ToDictionary(c => c, c => c.CountDownModifiers());
            foreach (CtfCharacter c in Characters)
            {
                foreach (Modifier modifier in endedModifiers[c]) modifier.Def.EndEffect?.Invoke(c);
            }

            foreach (Entity e in Actor.Entities.Where(e => e.HasComponent<Comp_Placeable>()).ToList())
            {
                if (e.GetComponent<Comp_Placeable>().CountDown()) Match.DestroyObject(e);
            }

            if (Flag.CountDown()) Match.PlaceOwnFlagAutomatically(this);

            foreach (CtfCharacter c in Characters) c.OnStartTurn();
        }

        public virtual void OnCharacterGotSentToJail(CtfCharacter c) { }

        public virtual void OnCharacterGotReleasedFromJail(CtfCharacter c)
        {
            // Explore the nodes they can respawn on, so that the player can choose one
            List<BlockmapNode> respawnNodes = GetRespawnNodes(c);
            foreach (BlockmapNode node in respawnNodes) node.AddExploredBy(Actor);
            foreach (Chunk chunk in respawnNodes.Select(n => n.Chunk).Distinct()) World.OnVisibilityChanged(chunk, Actor);

            if (this == Match.LocalPlayer) Match.AddNotification(NotificationDefOf.ReleasedFromJail, c, UiColors.GetColoredName(c));
        }

        #region Getters

        public World World => Actor.World;
        public bool IsInWest => Territory.MinX == World.MinX;

        /// <summary>
        /// Returns all nodes in the backmost row of the map that the given character can respawn on after jail.
        /// <br/>If there are none, it's the next row that has some.
        /// </summary>
        public List<BlockmapNode> GetRespawnNodes(CtfCharacter c)
        {
            for (int i = 0; i <= Territory.MaxX - Territory.MinX; i++)
            {
                int x = IsInWest ? Territory.MinX + i : Territory.MaxX - i;
                List<BlockmapNode> nodes = Territory.Nodes.Where(n => n.WorldCoordinates.x == x && c.CanBePutOn(n)).ToList();
                if (nodes.Count > 0) return nodes;
            }

            throw new System.Exception($"There is no node in the territory of {Name} where {c.LabelCap} can respawn.");
        }

        /// <summary>
        /// If the characters of this player may act right now.
        /// </summary>
        public virtual bool IsOurTurn => (Match.State == MatchState.PlayerTurn || Match.State == MatchState.WaitingForOtherPlayerTurn) && !TurnEnded;

        /// <summary>
        /// Gets called when dev mode gets activated or deactivated.
        /// </summary>
        public void OnSetDevMode(bool active)
        {
            foreach (CtfCharacter c in Characters) c.RefreshLabelText();
        }

        #endregion
    }
}
