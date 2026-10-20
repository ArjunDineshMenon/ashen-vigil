# Gatekeeper skull source

Original mesh authored for Ashen Vigil. `GatekeeperSkull.blend` contains the carved cranium, separate mandible and fangs, recessed eye embers, UVs and packed cavity bake. It does not reference an external game model.

Regenerate with Blender:

```powershell
& 'C:\Program Files\Blender Foundation\Blender 5.2\blender.exe' --background --python scripts/sculpt-gatekeeper.py -- artifacts/gatekeeper-sculpt
```

The generator writes the editable blend, FBX and a 1024×1024 cavity map. Runtime copies live in `unity/AshenVigil/Assets/Resources/Characters/Gatekeeper`. Keep the existing Unity `.meta` files when replacing them. The cavity map is linear data, not sRGB color. `VigilGatekeeper.shader` supplies surface lighting, burial detail, emissive veins and death dissolution; `GatekeeperView` articulates the jaw, rib cage and tentacles.

The skull has approximately 42,600 mesh polygons across all components. Body articulation is procedural; this is an editable game model, not a motion-captured creature asset.
