# Texturing and materials

Use named, reusable URP materials with restrained roughness and subtle texture detail. Prefer a shared palette, vertex color, atlases and modest base-color maps. Use alpha clipping with coverage-preserving mipmaps for foliage cards. Normals, emission and masks earn their cost when a close or gameplay view reveals the intended effect. Avoid baked sunlight and shadows in base-color maps.

| Family | Starting texture size |
|---|---:|
| Small props | 128–256 px |
| Rocks | 256–512 px |
| Foliage or building atlas, road surfaces | 512–1024 px |
| Signs or vehicle atlas | 1024–2048 px |

Author predictable UV seams, use texel density appropriate to screen size, and leave atlas borders wide enough for mips. Store editable source textures and shipping images separately when baking procedural materials. Use sRGB for color maps and linear sampling for normal or mask data. Use platform texture overrides after profiling. Keep texture links relative and verify they reopen in Blender.

FBX supplies geometry, UV channels, normals and slot names. Map slots to explicit URP materials, including alpha/clipping, roughness and base color. Use material or prefab variants for paint and seasonal families to share mesh memory. Use `M_<Family>_<Use>` and `T_<Family>_<Channel>` names.
