How to get textures from old games such as CS 1.6 into `Assets/Resources/Textures/Retro`.

1. Download the .bsp map file of the game.
	- CS 1.6 & HL1 are GoldSrc games > GoldSrc bsp's
	- CS:S, HL2, CS:GO are Source Engine games > Source Engine bsp's
2. Use [Wintextract](https://developer.valvesoftware.com/wiki/Wintextract) to get a .wad file (containing all textures) from the .bsp.
3. Open the .wad to see and export single textures.
	- GoldSrc: [TexMex](https://valvedev.info/tools/texmex/)
	- Source Engine: [Wally](https://developer.valvesoftware.com/wiki/Wally)
4. Put them into the directory. They can now be used in a [[Surface]] or [[Wall]] material [[Def]].
