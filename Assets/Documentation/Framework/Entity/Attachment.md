---
aliases: [Attachments, Attachment Point]
---
A model that is attached to an [[Entity]] and moves with it, like a flag on the back of a character or the glasses on their head. Only a visual effect.

- The entity says **where**: its `EntityDef` lists attachment points with position, rotation and size. A human has the point `Carry` on the back, a dog in the mouth. Other points are `Feet` and `Head`.
- The attachment says **what**: a model and the name of the point.
- So each new model works for all entities that have the point, and each new entity works with all models.
- Entities out of sight keep the attachments they had when they were last seen (see [[Vision]]).

Code: `Attachment.cs`, `AttachmentPoint.cs`, `EntityRenderProperties.AttachmentPoints`, `Entity.SetAttachments()`
