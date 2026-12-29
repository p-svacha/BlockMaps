How to make a new [[Entity]] model. Use `log_2x1_blend.blend` as reference.

## In Blender
- 1 Blender unit = 1 [[Node]] in Unity
- In top view (Numpad 7), the bottom left corner is the SW (0/0) corner of the entity in default (N) rotation
- Origin point needs to be at 0/0/0 (Shift+S > Cursor to World Origin)
- Center the model in x/y, it goes upwards in z (except if it should clip through the ground)
- Create materials and assign the faces
	- Add textures to the materials and map the UV correctly
	- All textures need to be in the Unity project directory!

Before saving:
- [ ] Remove the camera and light in the scene
- [ ] Merge all objects into one mesh ("a" to select all, Ctrl+J to merge)
- [ ] Select object > Ctrl+A > All Transforms

Save as `X_blend.blend` for future edits, export as `X_fbx.fbx` for Unity.

> [!warning] Check "Apply Transform" when exporting!

## In Unity
1. Go to your saved path in `Resources/Entities/Models/BlenderImport/...`
2. Select the _fbx file, check "Read/Write" in the "Model" tab and apply. Otherwise the mouse does not detect the entity in a built game
3. Go to "Materials" and "Extract Materials..." into the same folder
4. Change the shader of the extracted materials to EntityShader
5. Set the color similar to the texture (just pick with the pipette), or check "Only Flat Shading" if the entity only supports that
