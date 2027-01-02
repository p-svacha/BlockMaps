using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.Network
{
    /// <summary>
    /// Regularly compares a short summary of the match with the other clients, to recognize when their simulation is no longer the same.
    /// </summary>
    public class DesyncChecker
    {
        private const int CHECK_INTERVAL = 60; // Ticks

        private CtfMatch Match;
        private Dictionary<int, List<string>> OwnSummaries = new Dictionary<int, List<string>>(); // By tick, until compared

        /// <summary>
        /// Describes the first difference that was found, or null if everything is in sync.
        /// </summary>
        public string FirstDifference { get; private set; }

        public DesyncChecker(CtfMatch match)
        {
            Match = match;
        }

        public void Tick()
        {
            if (FirstDifference != null) return; // Everything after the first difference is not helpful
            if (Match.CurrentTick % CHECK_INTERVAL != 0) return;

            List<string> summary = GetSummary();
            OwnSummaries.Add(Match.CurrentTick, summary);
            NetworkClient.Instance.SendMessage(new NetworkMessage_MatchSummary(Match.CurrentTick, summary));
        }

        /// <summary>
        /// The own summary of that tick always exists already, because no client can be ahead of the tick at which a message gets handled.
        /// </summary>
        public void OnSummaryReceived(NetworkMessage_MatchSummary message)
        {
            if (message.IsSentBySelf || FirstDifference != null) return;

            List<string> ownSummary = OwnSummaries[message.SummaryTick];
            OwnSummaries.Remove(message.SummaryTick);

            for (int i = 0; i < Mathf.Max(ownSummary.Count, message.Summary.Length); i++)
            {
                string own = i < ownSummary.Count ? ownSummary[i] : "nothing";
                string other = i < message.Summary.Length ? message.Summary[i] : "nothing";
                if (own == other) continue;

                FirstDifference = $"Turn {Match.Turn}, tick {message.SummaryTick}\nHere: {own}\nOther: {other}";
                Debug.LogError($"[Desync] The games are no longer in sync. {FirstDifference}");
                Match.OnDesync();
                return;
            }
        }

        /// <summary>
        /// Returns everything that has to be the same for all clients, with one line for each thing.
        /// </summary>
        private List<string> GetSummary()
        {
            List<string> summary = new List<string>() { $"Turn {Match.Turn}, phase {Match.CurrentPhase}, ended by ({string.Join(", ", Match.Players.Where(p => p.TurnEnded).Select(p => p.Name))})" };

            foreach (CtfCharacter c in Match.Characters)
            {
                string modifiers = string.Join(", ", c.Modifiers.Select(m => $"{m.Def.DefName} {m.TurnsLeft}"));
                string cooldowns = string.Join(", ", c.Cooldowns.Select(a => $"{a.Key.DefName} {a.Value}"));
                string items = string.Join(", ", c.Inventory.Select(i => $"{i.Def.DefName} {i.Id}"));
                summary.Add($"{c.LabelCap} of {c.Owner.Name}: node {GetNodeText(c)}, AP {ToText(c.ActionPoints)}, energy {ToText(c.Energy)}, items ({items}), modifiers ({modifiers}), cooldowns ({cooldowns}), {(c.IsInAction ? "in action" : "idle")}");
            }

            foreach (Player p in Match.Players) summary.Add($"Flag of {p.Name}: placed in {(p.Flag.TurnsUntilPlaced == null ? "-" : p.Flag.TurnsUntilPlaced)} turns");
            foreach (Player p in Match.Players) summary.Add($"Flag zone of {p.Name}: {(p.FlagZone == null ? "none" : $"{p.FlagZone.MinX}/{p.FlagZone.MinY}, {p.FlagZone.WorldCoordinates.Count} tiles")}");

            foreach (Entity e in Match.World.GetAllEntities())
            {
                if (e.States != null) summary.Add($"{e.Def.DefName} {e.Id}: state {e.StateIndex}");
                if (e is CtfItem) summary.Add($"{e.Def.DefName} {e.Id}: node {GetNodeText(e)}");
                if (e.HasComponent<Comp_GrowsItems>()) summary.Add($"{e.Def.DefName} {e.Id}: items ({string.Join(", ", e.GetComponent<Comp_GrowsItems>().GrownItems.Select(i => i.VariantIndex))}), next in {e.GetComponent<Comp_GrowsItems>().TurnsUntilNextItem} turns");
                if (e.HasComponent<Comp_Placeable>()) summary.Add($"{e.Def.DefName} {e.Id}: node {GetNodeText(e)}, turns left {e.GetComponent<Comp_Placeable>().TurnsLeft}");
            }
            summary.Add($"Random values: {JsonUtility.ToJson(Match.RandomStream.State)}");
            summary.Add($"{Match.World.GetAllEntities().Count} entities, {Match.World.GetAllWalls().Count} walls");

            return summary;
        }

        private string GetNodeText(Entity e) => e.IsInWorld ? e.OriginNode.Id.ToString() : "none";
        private string ToText(float value) => value.ToString("F3", CultureInfo.InvariantCulture); // Computers can have different number formats
    }
}
