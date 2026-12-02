# Meow's Fountain Scavenger

A 3D-scanned scavenger-hunt game set at **HKU’s Chong Yuet Ming Fountain (庄月明泉)**.  
You play as a little cat, explore the reconstructed landmark, and find hidden items within a time limit.

## Theme

- **Setting:** Hong Kong University — Chong Yuet Ming Fountain  
- **Gameplay:** Third-person cat exploration + timed scavenger hunt  
- **Fountain asset:** **Modeled in Blender** from the on-site scan (whitebox → UV → textures), then imported into Tuanjie  
- **Other scene assets:** Open / free third-party resources (see credits below)

## Tech Stack

| Area | Tools |
| --- | --- |
| Game engine | **Tuanjie** `1.10.1` (Unity `2022.3.62t13`) |
| Language | C# |
| Rendering | Built-in Render Pipeline |
| Fountain modeling | **Blender** (rebuild, UV, texturing; scan as scale / silhouette reference) |
| UI / audio | Unity UI (uGUI), TextMeshPro, in-engine audio |
| Version control | Git + GitHub |

> To open the **source project**, use matching **Tuanjie** (not a mismatched international Unity build). First open will regenerate `Library/`.

## Play the Game (Download Builds)

Build zips exceed GitHub’s **100 MB** git limit, so they are published as **[Release assets](https://github.com/AI140/3D_Game_of_HKU_Yuet_Ming_Fountain/releases)**.

**Download page:** https://github.com/AI140/3D_Game_of_HKU_Yuet_Ming_Fountain/releases/latest

| Platform | Download from Release | How to run |
| --- | --- | --- |
| **Windows** | `Meows-Fountain-Scavenger-Windows.zip` | Unzip, open the `windows_exe` folder, then run **`Meow's Fountain Scavenger.exe`** |
| **macOS** | `Meows-Fountain-Scavenger-macOS.zip` | Unzip, then open **`Meow's Fountain Scavenger.app`** |

Local copies (not in git): `Builds/Windows/Meows-Fountain-Scavenger-Windows.zip`, `Builds/macOS/Meows-Fountain-Scavenger-macOS.zip`

### Controls (quick)

| Key | Action |
| --- | --- |
| **WASD** | Move (relative to camera) |
| **Arrow keys** | Orbit camera |
| **Space** | Interact / find |

## Assets & Credits

**Chong Yuet Ming Fountain** was rebuilt by our team in **Blender**. Other scene / UI / audio assets use open or free resources:

| Asset | Source |
| --- | --- |
| Cat | [Cartoon Cats Pack 2 — CGTrader](https://www.cgtrader.com/3d-models/animal/mammal/cartoon-cats-pack-2) |
| Planter grass | [Blend Swap — blend/17526](https://blendswap.com/blend/17526) |
| Game UI panels & buttons | [Pastel Pop UI Kit — itch.io](https://nibstudio.itch.io/pastel-pop-ui-kit) |
| Mouse / UI SFX | [Tiny Pops & Sparkles — itch.io](https://candlelightgame.itch.io/tiny-pops-sparkles-80-free-game-sfx), [Mixkit Free Sound Effects](https://mixkit.co/free-sound-effects) |
| Skybox | [Kloppenheim 06 Pure Sky — Poly Haven](https://polyhaven.com/a/kloppenheim_06_puresky) |
| Tree | [Japanese Maple 6m1 — RenderHub / CGAxis](https://www.renderhub.com/cgaxis/japanese-maple-6m1) |

## Repository Notes

- Scene entry: `Assets/Scenes/SampleScene.scene`
- Group project for course coursework (HKU campus landmark reconstruction + game loop)
