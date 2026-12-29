Hides upper storeys so you can look into buildings. Only changes what is drawn, not the [[Vision]].

- **Absolute**: nothing above the chosen altitude is drawn.
- **Room perspective**: also hides the [[Wall|walls]] between camera and character, based on the [[Room]].

A [[Solid Body]] reaching above the cutoff is cut flat at that height, also hills. The cut gets closed with a face in the cliff material. [[Water]] above it is hidden.

In the [[Block Editor]], Alt + scroll turns on the absolute cutoff and changes its height.

In [[Capture The Flag]] it turns on by itself while the selected character is below a roof, and follows their height. The player can also turn it on anytime and change the height with the arrow buttons or Alt + scroll.

Code: `WorldDisplaySettings.cs`
