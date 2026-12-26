[[World Generation]] inspired by [XCOM](https://www.youtube.com/watch?v=5jrq5rDI4dk).

1. The `ParcelWorldGenerator` splits the map into parcels (rectangular plots).
2. Each parcel gets a type (`ParcelGenDef`), with rules like size and how common it is.
3. The `ParcelGenerator` of that type fills the parcel.
4. **Gateways** define how neighbouring parcels are connected.

Example: `fy_pool_day`

Code: `MapGeneration/ParcelGeneration`
