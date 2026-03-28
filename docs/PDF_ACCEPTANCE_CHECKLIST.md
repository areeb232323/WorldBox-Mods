# PDF Acceptance Checklist

These are the quickest manual checks for the roadmap/design-document gaps addressed in this pass.

## WorldForge

### W1: Field Extraction + Preview
- Launch a world and open the `WorldForge` window.
- Click `Recompute Fields`.
- Switch preview modes between `Biomes`, `Temp`, `Moisture`, and `Elevation`.
- Confirm the preview source changes to `Current world fields`.
- Confirm temperature bands look warm near the equator and cooler toward the poles.
- Confirm moisture separates coasts/interiors instead of showing a flat gradient.

### W2: Transform Generator + Undo
- In an existing vanilla world, click `Recompute Fields`.
- Click `Apply Transform`.
- Confirm land biomes visibly repaint while water remains water.
- Confirm the status text reports a changed-tile count.
- Click `Undo`.
- Confirm the previous land surface is restored.

### Share Codes
- Change a few sliders.
- Click `Copy`.
- Paste the code back with `Paste`.
- Confirm the same settings are restored.

## OceanBox

### Tile Mutation Refresh
- Use any terrain/ocean-changing action near a coast.
- Hover nearby ocean cells in the OceanBox overlay.
- Confirm depth/coastal status updates without requiring a world reload.

### Storm Oxygen Recovery
- Open `OceanBox Hub`, hover an ocean tile, and spawn a storm.
- Enable the oxygen overlay.
- Confirm affected cells trend upward in oxygen after the storm passes through.

### Tsunami Coastal Impact
- Hover a coastal ocean tile and trigger a tsunami.
- Confirm shallow-water conversion and coastal damage happen on impact.

### Whirlpool Avoidance
- Spawn a whirlpool across a busy sea lane.
- Wait for ships to recalculate routes.
- Confirm they prefer paths around the whirlpool when alternatives exist.

### Save / Load Sidecars
- Save a world with active trade routes, storms, or whirlpools.
- Exit to menu and reload the same world.
- Confirm OceanBox state restores and the sidecar file uses the `WorldBox_<worldId>_...json.gz` naming format.

## Validation Harness

- Run `dotnet run --project Validation\\Validation.csproj`.
- Confirm all checks pass:
  - world generation deterministic hash
  - NPZD stress/dead-zone tendency
  - route metrics and hazard premium
  - tsunami propagation monotonicity
