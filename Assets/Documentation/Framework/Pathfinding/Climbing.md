[[Wall|Walls]], [[Block Wall|block walls]], [[Fence|fences]] and [[Ladder|ladders]] can be climbed (`IClimbable`).

- Each requires a skill: basic, intermediate or advanced. Some are unclimbable.
- Each has a cost per altitude, up and down. The climbing aptitude of the [[Moving Entity]] lowers it.
- A climb [[Transition]] is only created if there is something climbable along the full height.

Code: `IClimbable.cs`, `ClimbableExtensions.cs`
