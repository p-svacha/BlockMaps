Each project has one `GameLoop`:

- `Tick()`: 60 times per second. The whole simulation happens here.
- `HandleInputs()`, `OnFrame()`, `Render()`: once per frame, for input and drawing only.

[[World Update|World updates]] run separately in Unity's `FixedUpdate`.

Code: `GameLoop.cs`
