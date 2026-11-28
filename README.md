# Reef Rescue

**Clean the ocean, bring the reef back to life.** Reef Rescue is a first-person 3D game made in Unity and Blender for SDG 14 (Life Below Water). Dive to collect ocean trash, bring it to the beach to sort and recycle it, earn money for better gear, plant coral, and watch each reef zone bloom from bleached grey back to full colour.

Computer Graphics ALP. Every 3D model, texture and animation in the game is made by the team in Blender.

## How to play

Dive, collect trash, surface, sort it into the right bin on the beach, earn money, buy upgrades, dive deeper, plant coral, heal the zone. Watch your oxygen and keep away from jellyfish and pufferfish. If you black out, a lifeguard brings you back, for a fee.

## Features

Status is updated with every feature pull request: Not started, In progress, Done.

| Feature | What it does | Status |
|---|---|---|
| Swimming and diving | Dive and surface in first person, with gloved hands that stroke and reach. | Done |
| Oxygen and health | An oxygen meter and a health bar; low oxygen darkens the screen with a heartbeat. | In progress |
| Rescue | Out of oxygen or health, Ivan, the head lifeguard, tows you to the beach and patches you up, for a fee; your trash spills where you blacked out and can be collected again. | Done |
| Trash and sorting | 15 trash types in 4 rarities, a bag with limited space, and 4 recycling bins (plastic, metal, glass, hazardous) with an ocean fact for every correct sort. | In progress |
| Money and shop | Money for every item, correct sort, healed zone and first discovery; a shop with bigger tanks, bigger bags, faster fins, a torch, a net cutter, armor and danger goggles. | In progress |
| Trash Log | Every trash type as a grey silhouette until you find it. | Not started |
| Reef zones | 3 zones (shallow lagoon, coral garden, deep drop-off), each with a health score raised by removing trash and planting coral. | In progress |
| Zone healing | At 100% the camera pans over the zone as a colour wave turns bleached coral healthy, fish swarm in and light shafts brighten. | In progress |
| Sea creatures | Reef fish, stinging jellyfish that thin out as a zone heals, pufferfish that puff up when you get close, and a sea turtle caught in a ghost net. | In progress |
| Story | You are a lifeguard in training at a beach town that will close if its reef dies, with Ivan as your mentor; the story unfolds as you heal each zone and find out where the trash comes from. | In progress |
| HUD and menus | Oxygen, health, money, bag and Beach Rating always on screen, a main menu, a pause menu and a dialogue box for the story. | Done |
| Story | You are a lifeguard in training at a beach town that will close if its reef dies, with Ivan as your mentor; the story unfolds as you heal each zone and find out where the trash comes from. | Not started |
| Choices and endings | Sort your trash or dump it for quick cash, free a trapped sea turtle, and decide at the town meeting whether to fix the source of the pollution; a Beach Rating and two endings show what your choices changed, closing with the SDG 14 message. | In progress |
| Story | You are a lifeguard in training at a beach town that will close if its reef dies, with Ivan as your mentor; the story unfolds as you heal each zone and find out where the trash comes from. | In progress |
| Choices and endings | Sort your trash or dump it for quick cash, free a trapped sea turtle, and decide at the town meeting whether to fix the source of the pollution; a Beach Rating and two endings show what your choices changed, closing with the SDG 14 message. | Not started |

## Progress so far

- Project set up: a Unity 6 project with the Universal Render Pipeline, one folder per part of the world, text-based scenes and Git LFS for Blender files, textures and audio, and the team's branch and pull request workflow.
- Art direction set: a stylized, soft and colourful look where a bleached grey reef blooms back into colour, with a shared colour palette and two rounded, friendly fonts (Fredoka for titles and numbers, Nunito for labels).
- Shared game events ready: the parts of the game (trash, reef zones, creatures, player) tell each other when trash is removed, a zone's health changes or heals, all zones are healed, or the player blacks out and is rescued, without depending on each other's code. Covered by automated tests.
- Grey-box world ready: a rough beach with spots for the shop hut and the 4 bins, a dock over the water, the water surface, and a slope down to the shallow lagoon, built from simple blocks so the team can test in the real layout before the Blender models arrive.
- Oxygen and health: oxygen drains underwater and refills at the surface, health drops when you are hurt; low oxygen darkens the edges of the screen with a heartbeat that speeds up, and every hit flashes red. Running out of either is reported to the rest of the game for the rescue. Covered by automated tests.
- Story events ready: the game can now report correct and wrong sorting, quick dumps, the freed turtle, story chapters and the Beach Rating, so each part of the game can react to the player's choices.
- Swimming and diving: walk on the beach, then swim, dive and surface in first person, with the diver's wetsuit arms, five-finger gloves and wrist dive computer on screen doing a breaststroke while you swim and reaching out to grab. Covered by automated tests.
- Reef fish ready: a clownfish, a blue tang and a butterflyfish in bright reef colours, each made in Blender with its own looping swim animation and ready to place in the reef.
- Six common trash models ready to place in the reef: a plastic bottle, plastic bag, soda can, straw, cup and wrapper, with original label artwork.
- Jellyfish ready: a see-through, softly glowing jellyfish whose bell pulses while its tentacles and frilly arms trail behind, made in Blender and ready to place in the reef.
- Icons and map ready: an icon for every trash type and shop item, a map of the lagoon, and work-in-progress shots of the models.
- Townsfolk ready: Ivan the head lifeguard, Bu Sari, Pak Darto and Pak Hadi, modelled and textured in Blender.
- Beach models ready: the four recycling bins, a palm tree, the beach sand, the dock, the shop hut, Sari's shack, a cup deposit stand, a drain trash trap, a net drop-off bin and a scrap barge.
- Nine more trash models ready: a glass bottle, flip-flop, plastic crate, fishing line, ghost net, tyre, shopping trolley, rusty paint can and underwater camera, and the six common trash models refined.
- Pufferfish and sea turtle ready, modelled and textured in Blender, and the reef fish and jellyfish refined.
- Reef models ready: brain, branching, fan and table corals that each have a bleached and a healthy texture, a coral fragment for planting, kelp, sea grass, three reef rocks, the lagoon seabed and a storm drain pipe, plus caustics and light shaft textures for the water.
- Diver gear ready: a grabber, net cutter, torch, danger goggles, dive armor, dive bag, dive tank, fins and the rescue float, and the diver arms refined.
- Sea creatures move: reef fish swim in small schools that wander the reef together, and jellyfish drift slowly, lifting with each pulse of the bell. Every creature stays inside its reef zone, below the surface and away from the beach. Covered by automated tests.
- Jellyfish sting: swim too close to a jellyfish's tentacles and it zaps you, flashing bright and taking some health, then waits a moment before it can sting again. Covered by automated tests.
- Pufferfish ready: a small spotted pufferfish swims with its own loop and can puff up into a round, spiky ball in a moment, then slowly let the air out again. Covered by automated tests.
- Pufferfish spikes and armor: a pufferfish puffs up when you swim close and its spikes hurt if you touch it while it is puffed, then it calms down after you leave. Dive armor soaks up jellyfish stings and pufferfish spikes until it wears out and breaks, and can then be repaired or bought again. Covered by automated tests.
- Dialogue portraits and Trash Log silhouettes ready: speaker portraits of Ivan, Bu Sari, Pak Darto and Pak Hadi for the dialogue box, and a silhouette for each of the 15 trash types to show in the Trash Log before it is found, rendered in Blender.
- The diving gloves flex at the knuckles during swim strokes and grabs. Each glove has rounded fingertips, a reinforced back and a ribbed palm grip.
- Lagoon seabed and rocks ready to place: a rippled sand floor that covers the whole shallow lagoon and three mossy rocks the diver can bump into.
- Underwater fog and lighting ready: the water gets thicker, bluer and darker the deeper you dive, the lagoon has a cold bleached look and a warm healed look that can blend into each other, and the water surface ripples with light from above and below. Covered by automated tests.
- Living corals ready to place: brain, branching, fan and table corals that blend from bleached white to full colour as they get healthier, can be swept by a spreading wave of colour, and a fan coral that sways. Covered by automated tests.
- HUD, menus and dialogue: oxygen and health bars, money, bag space, the Beach Rating meter, a crosshair and interaction prompts on screen; a main menu and a pause menu that stop the game; and a dialogue box where the speaker's portrait appears and their words type out, with a click or E to continue and soft UI sounds. Covered by automated tests.
- Animated HUD and menus: the menus slide in over rising bubbles with an orange focused button, a low-oxygen warning slides in and pulses, the health card shakes when you get hurt, money and bag counts pop when they change, the interaction prompt shows its key, and the dialogue box slides up with a bouncing continue hint.
- HUD matched to the final GUI design: oxygen, health and the current objective on the left; money, bag space and the Beach Rating out of 100 on the right, with a dive armor card once you own armor. Money and the rating count up, the bag turns orange and shakes when it is full, the heart beats when health runs low, the low-oxygen warning drops in at the top centre, a new objective slides in and glows, and the HUD slides away behind the menus and back in when you play. Covered by automated tests.
- Two beach visitors have looping idle animations, and the lifeguard badge has a clasp for the award close-up.
- A raised lifeguard tower with stairs, a shaded watch platform and a rescue ring is ready for the beach scenes.
- Zone health and coral planting ready: every piece of trash taken out and every coral planted makes a reef zone healthier and its corals more colourful; glowing markers show where to plant, and only planting can bring a zone all the way back. Covered by automated tests.
- Zone healed animation ready: when the lagoon reaches full health the camera glides over the reef while a wave of colour turns the bleached corals bright, the water warms up and schools of reef fish swim in, then control returns to the player. Before that, corals only regain half their colour, so healing the zone is the big reveal. Covered by automated tests.
- Trash pickup and bag ready: look at a piece of trash and press E to put it in your dive bag; the bag holds six items, the HUD shows how full it is, and a full bag tells you to take it to the beach bins. Every piece picked up makes its reef zone healthier. Covered by automated tests.
- Beach, dock and shop hut ready to place: you can walk on the sand and out along the wooden dock, and the shop hut stands on the beach, each sized to fit the beach layout.
- Recycling bins, sorting and quick dump ready: four colour-coded bins on the beach, each with its icon and name, open a recycling station where you pick a bin for every item in your bag. The right bin pays the item's price plus a bonus and shows a short ocean fact with its source; the wrong bin still pays the price and kindly asks you to try the other bin. At the scrap barge you can dump the whole bag at once for half the money. Coins pop up with a chime, and your money shows on the HUD. Covered by automated tests.
- Trash spill and recovery ready: if you black out, the trash in your bag spills onto the seabed around the spot where it happened, and you can dive back to collect it again; a small card pops up each time you get an item back. Covered by automated tests.
- Lifeguard rescue ready: when you run out of air or health the screen fades, and in a short Timeline cutscene Ivan swims you back to shore on the rescue float. A "Back on shore" card shows the rescue fee (higher when Ivan has to patch you up), your emptied bag and how many spilled items you can still collect, while Ivan talks you through it; your very first rescue is a kind lesson about watching your air, not a scolding. A lifeguard whistle and a register chime play, your oxygen and health are full again, and you can dive back in. Covered by automated tests.
- Torch and net cutter ready: once you own them, the torch and the net cutter sit in the diver's hands. Press F to switch the torch on with a click and light up the dark water ahead. Look at a ghost net and hold E to cut it: the blades snip, the prompt counts up to 100%, the net sinks away with a happy chime, and the effort costs you a little air. Without a cutter, the prompt tells you to get one from the shop. Covered by automated tests.

## Getting started

1. Install **Unity Hub** and the editor version **6000.6.10f1** (Unity 6.6). Other versions will reimport and change project files.
2. Install **Git** and **Git LFS**, then run `git lfs install` once.
3. Clone the repository and open the folder from Unity Hub (Add > select the folder). The first open takes a few minutes while Unity imports everything.
4. Install **Blender** (4.x or newer) for the models.
5. Optional, for smoother scene merges, tell Git where Unity's merge tool is:
   ```bash
   git config merge.unityyamlmerge.name "Unity SmartMerge"
   git config merge.unityyamlmerge.driver "'<path to UnityYAMLMerge>' merge -p %O %B %A %A"
   ```
   UnityYAMLMerge ships with the editor (`Editor/Data/Tools/UnityYAMLMerge.exe` on Windows).

## Built with

Unity 6.6 (URP, Input System, Shader Graph, Timeline), Blender, C#. Sound and font credits are in [CREDITS.md](CREDITS.md).

## Contributors

| Contributor | What they built |
|---|---|
| **Elifele Fredrik Imanuel Jelifta** ([@E-Fredrik](https://github.com/E-Fredrik)), maintainer | Project setup and team workflow: the Unity project with the Universal Render Pipeline, the folder layout, and Git LFS for Blender files and media; the art direction, colour palette and game fonts; the shared game events every part of the game uses to talk to each other; the grey-box beach, dock and shallow lagoon layout; first-person controls to walk on the beach and swim, dive and surface with the mouse and keyboard; oxygen and health with the low-oxygen vignette, heartbeat and damage flash; the story events; the diver arms, modelled, textured, rigged and animated in Blender: a two-tone wetsuit with piping, five-finger neoprene gloves with shaped knuckles, webbing between the fingers, strapped cuffs and a wrist dive computer, with idle, swim stroke and grab animations; the trash and shop item icons, the lagoon map and the work-in-progress shots, rendered in Blender; the townsfolk in Blender: Ivan the head lifeguard, Bu Sari, Pak Darto and Pak Hadi; the beach models in Blender: four recycling bins, a palm tree, beach sand, the dock, the shop hut, Sari's shack, a cup deposit stand, a drain trash trap, a net drop-off bin and a scrap barge; nine more trash models in Blender: a glass bottle, flip-flop, plastic crate, fishing line, ghost net, tyre, shopping trolley, rusty paint can and underwater camera; the pufferfish and sea turtle modelled and textured in Blender, and refinements to the reef fish and jellyfish; the reef models in Blender: four corals with bleached and healthy textures, a coral fragment, kelp, sea grass, three reef rocks, the lagoon seabed, a storm drain pipe and the water caustics and light shafts; the diver gear in Blender: grabber, net cutter, torch, danger goggles, dive armor, dive bag, dive tank, fins and the rescue float; dialogue portraits of Ivan, Bu Sari, Pak Darto and Pak Hadi and Trash Log silhouettes for all 15 trash types, rendered in Blender; the on-screen HUD with oxygen, health, money, bag, Beach Rating, crosshair and interaction prompt; the main menu and pause menu; the dialogue box with the speaker's portrait, typed-out text and soft UI sounds; HUD, menu and dialogue animations with a low-oxygen warning, damage shake and rising menu bubbles; the HUD rebuilt to the final GUI design with an objective card, a money, bag and Beach Rating card, a dive armor card, counting numbers, a full-bag warning and a low-health heartbeat; Ivan's lifeguard rescue with a Timeline tow cutscene, the rescue fee and the back-on-shore card.; the torch and net cutter in the diver's hands, with the torchlight and cutting ghost nets. |
| **Rei Soemanto** (@rei-soemanto) | Reef fish: a clownfish, a blue tang and a butterflyfish modelled, painted, rigged and given a looping swim cycle in Blender, set up in Unity as ready-to-place fish. Jellyfish: a see-through bell, trailing tentacles and frilly arms modelled, painted and rigged in Blender with a looping pulse, given a transparent glowing material in Unity. Creature movement: reef fish that swim in schools and jellyfish that drift with each pulse, all kept inside their reef zone and away from the beach. Jellyfish sting: touching the tentacles zaps the player for damage, with a bright flash and a short cooldown. Pufferfish: set up in Unity with its swim loop and an inflate control that puffs it up fast and deflates it slowly through its shape key. Pufferfish spikes and armor: the pufferfish puffs up when the player swims near and its spikes deal damage, and dive armor blocks all creature damage until its durability runs out, then breaks until repaired or bought again. |
| **Kenneth Jonathan Halim** (@Kiyono-kouji) | Common trash: a plastic bottle, plastic bag, soda can, straw, cup and wrapper modelled and textured in Blender and set up as ready-to-place Unity prefabs; trash pickup with E and a dive bag with limited space that warns you when it is full; the walkable beach, dock and shop hut set up as Unity prefabs; the recycling station with four labelled bins, sorting for money with ocean facts, the wallet, and the quick dump at the scrap barge; spilled trash on the seabed after a blackout that you can collect again. |
| **Dave Tristian Nurcahyo** ([@Dave03062006](https://github.com/Dave03062006)) | Seabed and rocks: the lagoon seabed and three mossy rocks set up in Unity with a shared reef material and collisions, with the seabed tiles joined into one floor that covers the whole lagoon. Underwater look: fog, light and colour that change with depth, the bleached and healed looks of the lagoon, and a rippling water surface with a bright window of light when you look up. Corals: the bleached-to-healthy colour blend and the spreading colour wave in Shader Graph, set up on the brain, branching, fan and table corals as ready-to-place Unity corals, with the fan coral swaying. Zone health and coral planting: a lagoon reef whose corals regain colour as its health rises, and glowing planting spots where the player plants coral fragments that grow in. Zone healed animation: a Timeline cutscene where the camera pans over the healed lagoon, a colour wave spreads through the corals, the water turns warm and reef fish swim in. |
