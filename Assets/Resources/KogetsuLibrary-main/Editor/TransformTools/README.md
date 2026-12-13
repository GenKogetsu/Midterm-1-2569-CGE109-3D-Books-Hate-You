# 3D Transform tools

Select one scene GameObject (or a hierarchy root) and focus **Scene View**.

| Input | Action |
| --- | --- |
| Hold **D**, drag the position handle | Preview a new real pivot while geometry stays still |
| **D + V**, point near a mesh vertex and click/drag | Snap the pivot to a vertex on the hovered static mesh, including other objects |
| **D + X** or **D + Ctrl/Cmd**, drag | Snap to world grid multiples of Unity's Move snap increments |
| Release left mouse / release **D** | Commit the preview |
| **Escape** / focus or selection change | Cancel the current uncommitted preview |
| **Ctrl/Cmd + Alt + F** | Freeze local Position and Rotation to zero, Scale to one |
| **Ctrl/Cmd + Z** | Undo a committed pivot move or Freeze |

Menu: **Tools > Kogetsu Library > 3D Transform**. D editing is enabled by default
and can be disabled here. Freeze is also available from this menu and can be
rebound through **Edit > Shortcuts > Kogetsu Library/3D Transform/Freeze Transform**.
D only activates in an idle, focused Scene View, so right mouse + WASD navigation
and text entry remain available. A committed pivot edit switches Unity's handle
mode to Pivot so subsequent rotations use the new origin. Vertex picking has a 32 GUI-point radius and
uses the hovered rendered object; it does not require colliders. For a vertex
behind another surface, orbit the camera until that mesh is visible.

## Data and compatibility

- Editor-only, Unity 6000.6+. No runtime component or package dependency is added.
- Changes the selected Transform's actual origin, compensates its own static
  mesh/colliders, and preserves direct children's transforms in world space.
- Freeze bakes the selected object's **local** TRS into its mesh and child
  transforms. It preserves the world geometry, not the selected Transform origin.
- Each operation creates separate persistent mesh assets under
  `Assets/KogetsuGenerated/TransformTools`. FBX/source/shared meshes and sibling
  instances are untouched. Generated assets must be included in version control.
  Undo/Redo restores mesh assignments and transforms; it deliberately retains
  generated asset files so Redo and scene reload remain safe. Remove unused
  generated meshes manually only when they are no longer referenced.
- Imported static meshes with Read/Write disabled are supported using Editor mesh
  snapshots. Vertex streams, UVs, colors, submeshes, normals and tangents are
  retained; reflected transforms correct triangle winding and tangent handedness.
- Rigged/animated hierarchies, blend shapes, zero scales and child shear are
  rejected before changing the scene. No rig binding or animation curve is rewritten.
- Root MeshColliders are baked together with geometry. Primitive colliders are
  supported when their shape can be preserved exactly: translated pivots,
  axis-aligned boxes, uniformly scaled spheres, and axis-aligned capsules with
  equal radial scaling. Unsupported combinations are rejected; put colliders
  on children or use a MeshCollider when an arbitrary root rotation must be frozen.
- Other built-in root components (Rigidbody, joints, lights, terrain, particles,
  etc.) are rejected because changing their local coordinate system can change
  their behaviour. Select a containing parent instead. Custom MonoBehaviours
  remain attached; any script data expressed relative to the original origin
  must be adjusted by the author.
- Prefab instances retain overrides. Source prefab/model assets are not edited
  directly; scene and Prefab Mode changes follow the normal save workflow.

No source scene is automatically saved. Save your scene after making edits.
