Each [[Entity]] can hold other entities, if their [[Def]] allows it. A held entity is not on the map: it has no [[Node]] and can't be seen. Dropping it places it on a node again.

Code: `Entity.AddToInventory()`, `Entity.DropFromInventory()`
