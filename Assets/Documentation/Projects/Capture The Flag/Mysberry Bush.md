A thick bush that grows [[Mysberry|Mysberries]]. Blocks movement and [[Vision]], but is low enough that humans can look over it and only dogs can hide behind it.

- Grows a berry every 3 to 10 turns, up to 3. Starts with 0 to 2.
- Characters next to it can pick a berry (needs an empty carry slot) or eat it directly. Both take the oldest one and cost 2.
- Hovering the bush shows how many berries there are. Out of sight, it shows the ones that were last seen.
- When it gets destroyed, its berries are gone too.
- Around 2 on a standard forest map, more on bigger ones, but it's random.

Code: `GrowingItems/Comp_GrowsItems.cs` (works for any plant and item), `Defs/PlantDefs.cs`, `CtfMapGenerator.AddMysberryBushes()`
