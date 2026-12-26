- **World coordinates**: 2D position (x, y). The y is Unity's z, so north.
- **Altitude**: whole number for the height, from 0 to 60. One step is 0.5 Unity units.
- **Cell**: one 3D position (x, altitude, y). [[Wall|Walls]] live in cells.
- **Direction**: sides are N / E / S / W, corners are NE / NW / SE / SW.
- **Parcel**: a rectangular 2D area.

New worlds start at (0, 0), but adding [[Chunk|chunks]] can extend them in any direction. Coordinates can therefore be negative and worlds don't have to be square.
