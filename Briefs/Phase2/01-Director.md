# 01 · Director · A map you can read in the rain

Implement Phase 2 in 01-Director on team/director. Read the shared Phase 2 brief and the original director contract. Leave the other three modules alone until integration is authorized.

## The map

Give Ziad a folded El Marsa street plan. Press M during on-foot play, the passenger handoff or driving. M or Escape closes it. Preserve prior cursor lock, pause state, time scale, audio, input focus and the exact vehicle camera. Suppress underlying prompts and gameplay. Never open it over dialogue cinematics, results or death. Pause the departure timer and ensure the key used to dismiss the map cannot fire a weapon or interact.

Draw a legible north-up plan in desaturated paper, dark blue printer ink and a worn red stamp. Use correctly joined Egyptian Arabic neighbourhood names and small English equivalents. Mark the rail line, crossing, actual roads, river, docks, market, mill, weigh station and customs yard. Include a restrained legend, north mark and scale. Keep spacing readable at 720p and 1080p and support wider screens. Use actual FilmLink anchors with an authored fallback for roads and blocks. Test landmark projection, aspect handling, corners and heading at 0/90/180/270 degrees. Use horizontal viewing direction for the small triangular tip touching the player dot. Keep projection stable in both vehicle views.

The only guidance is a player dot with its heading and a separate stationary target symbol. Show VanDoor until Hesham is freed, then Ferry. Retain the case as an optional discovery. No route line, turn prompts, compass destination, arrows pointing to targets, floating waypoints or off-screen pointers. Remove the directional distance hint from pause. Keep useful objective text. Add a brief first-use M hint. Provide a small period-style controls reference in pause explaining Q/F, V, E, X and M. State that the new V behaviour comes from Action until integrated.

## Presentation and graphics

Inspect the integrated opening, held items, driver transition and ferry. Keep all seven team rigs available and the four assigned performers in their roles. Keep Ziad the sole player. Protect dialogue timing, glass reflections, face visibility and the match into first-person. Improve framing and camera occlusion where supported by comparable captures. Keep sounds intelligible and leave recording slots intact.

Check PC_Renderer, which already contains ScreenSpaceAmbientOcclusion. Confirm what actually renders and tune contact shadows and SSAO cost using paired captures. Keep HDR and soft shadows scalable. Respect reduced camera motion and flashes. District repairs the missing grade in its own profile. Do not stack a second grade. If adding motion blur, make it opt-in, mild, vehicle-speed dependent and off during cuts, menus, map, foot combat and reduced motion. Skip it if it hurts clarity or cost. Leave high-cost reflection cameras and full-screen fog out of the default path.

## Proof

Exercise opening, skip, on-foot map, driving map, rescue, timer pause, checkpoint retry, both endings, menu and replay. Include projected marker tests, captures of both objectives and a timed performance comparison. Extend Director verification without assuming that unpublished changes exist. Update CONTINUE.md and commit only your files. Report any checks that require the other branches. Do not merge the other agents yet.
