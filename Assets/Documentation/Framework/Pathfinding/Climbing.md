[[Wall|Walls]], [[Block Wall|block walls]] and [[Entity|entities]] can be climbed (`IClimbable`).

- Each requires a skill: basic, intermediate or advanced. Some are unclimbable.
- Each has a cost per altitude, up and down. The climbing aptitude of the [[Moving Entity]] lowers it.
- Entities can be climbed on every side that they block ([[Entity Shape]]), if their [[Def]] has `ClimbProperties`. For example [[Fence|fences]], [[Ladder|ladders]] and crates.
- A climb [[Transition]] is only created if there is something climbable along the full height.

Code: `IClimbable.cs`, `EntityClimbProperties.cs`, `ClimbableExtensions.cs`
