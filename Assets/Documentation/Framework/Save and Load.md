The whole [[World]] is saved as one XML file in `StreamingAssets/SaveData`.

- One method per class does both saving and loading: `ExposeDataForSaveAndLoad()`.
- Values are read in the order they were written. Adding or reordering values breaks old saves.
- Anything that can be recalculated is not saved, like [[Navmesh]], [[Wall Column|wall columns]] or [[Block Wall|block walls]].

Code: `SaveLoadManager.cs`
