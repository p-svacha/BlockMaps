---
aliases: [Attachments, Attachment Point]
---
A model that is attached to an [[Entity]] and moves with it, like a flag on the back of a character or the glasses on their head. Only a visual effect.

- The entity says **where**: its `EntityDef` lists attachment points with position, rotation and size. A human has the point `Carry` on the back, a dog in the mouth. Other points are `Feet`, `Head` and `Fruit`. There can be several points with the same name, like one for each berry of a [[Mysberry Bush]].
- The attachment says **what**: a model, the name of the point and a color, like the one of a player or a berry.
- So each new model works for all entities that have the point, and each new entity works with all models.
- Instead of one model at a point, it can also scatter many small ones over the whole body, like paint or slime. This works with every entity and needs no points. Each entity has its own pattern that never changes.
- Entities out of sight keep the attachments they had when they were last seen (see [[Vision]]).

Code: `Attachment.cs`, `ScatterMeshGenerator.cs`, `AttachmentPoint.cs`, `EntityRenderProperties.AttachmentPoints`, `Entity.SetAttachments()`
