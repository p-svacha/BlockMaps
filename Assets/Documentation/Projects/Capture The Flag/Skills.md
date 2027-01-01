Each character in [[Capture The Flag]] has 0 to 3 stars in every skill. 0 means unable, 3 is the maximum.

- **General**: vision, endurance (how fast energy regenerates), interaction (which items and [[Ability|abilities]] can be used, how far items can be thrown, and with 3 stars using items and doors costs half).
- **Movement**: speed (walking), swimming, [[Climbing]], hiking (see below).

**Hiking** decides how steep [[Slope|slopes]] and stairs can be, and how much rough ground slows down. That is every [[Surface]] below 100% speed (except water) and things like shrubs. The slower the ground, the more it helps, but it never gets faster than 100%. With a character selected, the hover info shows their speed on the [[Node]], in green if hiking helps.

Hovering water or a slope that the selected character can't walk on shows which skill they need.

Hopping is the same for all characters: 2 up, 4 down.

The stars decide the attributes of the [[Moving Entity]], like how steep it can walk.

Code: `Defs/SkillValues.cs` (what each star does), `Defs/EntityDefs.cs` (stars of each character)
