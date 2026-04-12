Brick Project Studio VR Setup (Apartment + Room)
=================================================

This project now includes a one-click material setup tool for URP VR.

Menu path:
Tools > Brick Project Studio > VR > Upgrade Apartment + Room Materials

What it does:
- Upgrades Brick Project Studio apartment/room materials to URP Lit
- Preserves base color, albedo, normal maps, metallic, smoothness, AO, and emission
- Detects and configures transparent glass-like materials
- Detects alpha-clipped materials
- Applies calmer interior smoothness values for cleaner VR visuals

Recommended next steps for your Jumanji-style VR world:
1) Open the apartment scene (Apartment Kit/Scenes/Scene_01 or Scene_02).
2) Run the menu command above once.
3) Bake lighting using mixed lighting and at least one reflection probe per room cluster.
4) Keep post-processing light for VR performance.

Notes:
- The tool only edits materials under Brick Project Studio apartment and room-related folders.
- You can rerun it safely after importing updates.
