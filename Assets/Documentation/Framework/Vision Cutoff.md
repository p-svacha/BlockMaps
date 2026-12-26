Hides upper storeys so you can look into buildings. Only changes what is drawn, not the [[Vision]].

- **Absolute**: nothing above the chosen altitude is drawn.
- **Room perspective**: also hides the [[Wall|walls]] between camera and character, based on the [[Room]].

A [[Solid Body]] reaching above the cutoff is cut flat at that height, also hills. The cut gets closed with a face in the cliff material.

Code: `WorldDisplaySettings.cs`
