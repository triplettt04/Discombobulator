# Changelog
## 0.4.0
### Changes
* **Cards:**
  * `Pull The Lever` buffed/reworked from a 1-cost Skill with "Siphon 1(2)" -> 1-cost Attack with "Deal 4 damage. Siphon 1(2)".
  * `Distribution Module` nerfed from "Transfers give to ALL eligible cards in your Hand" -> "Transfers give up to 6 damage and Block to ALL eligible cards in your Hand".
  * `Discombobulate` reworked from 3(2)-cost Attack with "Transfer damage from ALL Attacks in your Hand to this and deal damage multiplied by your number of Rerolls this combat. Exhaust." -> 3-cost Attack with "Transfer 3(4) damage from ALL Attacks in your Hand to this. Deal 0 damage for each of your Slotted relics".
  * `Jeer` buffed from "Draw 1 card. Apply 2(3) Vulnerable" -> "Draw 1(2) card. Apply 2 Vulnerable".
  * `Infused Shot` reduced rarity from Rare -> Uncommon.
  * `Overuse` buffed to be able to target Eternal cards.
  * `Magnetic Dice` nerfed from a 1-cost Power that gains Innate when upgraded -> 2(1)-cost Power.
  * `Rigged System` buffed from a 2(1)-cost Power -> 1-cost Power with Ethereal until upgraded. 
  * \[Multiplayer\] `Sap` buffed from "Give another player 2 Mushrooms. Gain 3(4) Strength" -> "Give another player 2 Mushrooms. Gain 4(6) Strength".
  * \[Multiplayer\] `Get You Hooked` buffed from 1(0)-cost Skill with "Choose a player to add Reroll: Rare Attack to a card in their Hand. Exhaust" -> 0-cost Skill with "Choose a player to add Reroll: Rare Attack to a playable card in their Hand. Exhaust" (upgrade performs the Reroll instead of just adding Reroll and can be applied to non-playable cards as well).
* **Relics:**
  * Upgrading `Happy Flower???`, `Pollinous Core`, and `Pendulum` nerfed to only reduce the turn count (aligned with `Happy Flower`).
  * Upgrading relics with On Pickup effects (like `Yummy Cookie`) nerfed to only perform half of the effect, rounded up.
  * Upgrading relics that gain energy every turn (like `Prismatic Gem`) now only give additional energy every other turn. Exceptions:
    * `Velvet Choker` goes from 6 -> 9 cards.
    * `Blessed Antler` goes from 3 -> 1 Dazed.
  * Upgrading `Whetstone` or `War Paint` give the full OnPickup effect rather than half.
  * `Tool Belt` changed from leftmost -> rightmost so that adding relic slots doesn't affect which Slotted relic it siphons.
* **Slotted Relics:**
  * `Booming Conch` nerfed from "Draw 2(3) cards. Gain 1(2) energy" -> "Draw 2 cards. Gain 1(2) energy".
  * `Diamond Diadem` buffed from Cooldown 2 with "Gain 10(12) Block. Gain 1(2) Blur" -> Cooldown 3 with "Gain 20 Block. Gain 1(2) Blur".
  * `Golden Compass` reworked from Cooldown 3 with "Give 1(2) Mushroom to ALL enemies" -> Cooldown 3 with "Deal 3 damage to a random enemy for each of your non-Slotted relics".
  * `Yummy Cookie` reworked from Cooldown 1(0) with "Upgrade ALL cards in your Hand" -> Cooldown 1 with "For the next 1(2) turn, your Upgraded cards cost 1 less energy". 
  * `Precise Scissors` nerfed from Cooldown 1 with "Deal 3(4) damage to a random enemy for each card in your Draw Pile" -> Cooldown 3 with "Deal 1(2) damage to a random enemy for each card in your Draw Pile".
    * It now hits multiple times instead of one large hit.
  * `Horn Cleat` buffed from "Gain 14(16) Block" -> "Gain 14(20) Block".
  * `Captain's Wheel` buffed from "Gain 18(20) Block" -> "Gain 18(27) Block".
  * `Screaming Flagon` buffed from "Deal 20(23) damage to ALL enemies" -> "Deal 20(30) damage to ALL enemies".
  * `Petrified Toad` buffed from "Deal 15(18) damage to a random enemy" -> "Deal 15(20) damage to a random enemy".
  * `Tanx's Whistle` buffed from "Deal 33(36) damage to a random enemy" -> "Deal 33(44) damage to a random enemy".
  * `Signet Ring` buffed from "Gain 88(93) Gold" -> "Gain 88(100) Gold".
  * `Orrery` buffed from Cooldown 8(7) -> Cooldown 8(6).
  * `Frozen Egg`, `Molten Egg`, and `Toxic Egg` upgrade added: Cooldown 0(Infinite) with "Upgrade ALL(a random) cards in your Hand (permanently)".
  * `Razor Tooth` upgrade added: Cooldown 0(Infinite) with "Upgrade ALL cards(a random Attack or Skill) in your Hand (permanently)".
  * `Ringing Triangle` upgrade added: "Retain your Hand for the next 1(2) turn(s)".
  * `Crossbow` nerfed from "Add a random Attack into your Hand. It is free to play this turn. Repeat this 0(1) times" -> "Add a random (Upgraded) Attack into your Hand. It is free to play this turn".
  * `Jeweled Mask` nerfed from "Play a random Power from your Draw Pile. Repeat this 0(1) times" -> "(Upgrade and) play a random Power from your Draw Pile".
  * `Lasting Candy` nerfed from "Add a random Power into your Hand. It is free to play this turn. Repeat this 0(1) times" -> "Add a random (Upgraded) Power into your Hand. It is free to play this turn".
  * `Big Mushroom` buffed from "Raise your Max HP by 2(3). Eat 1(2) Mushroom(s)" -> "Raise your Max HP by 2(3). Eat 1 Mushroom".
  * `Intimidating Helmet` buffed from "Gain 16(18) Block" -> "Gain 16(20) Block".
  * `Gremlin Horn` nerfed from Cooldown 1 with "Gain 1(2) energy and draw 1(2) cards for each living enemy" -> Cooldown 2 with "Gain 1 energy and draw 1(2) cards for each living enemy".
  * `Candelabra` nerfed from Cooldown 1 -> 2.
  * `Leafy Poultice` reworked from Cooldown 0 with "Transform 1(2) card in your Hand" -> Cooldown 1 with "Deal 12(15) damage to a random enemy".
  * `Happy Flower` nerfed from Cooldown 2 with "Gain 2(3) energy" -> Cooldown 2(1) with "Gain 2 energy".
    * `Happy Flower???` upgrade matches this change.
  * `Very Hot Cocoa` nerfed from Cooldown 2 -> 3.
  * `Art Of War` nerfed from Cooldown 1 -> 2.
  * `Chandelier` nerfed from Cooldown 2 -> 3.
  * `Lord's Parasol` buffed from "Add a random 0-cost Attack, Skill, and Power into your Hand" -> "Add a random Attack, Skill, and Power into your Hand. They're free to play this turn."
* **Events:**
  * Added `Tattered Schematics` event
  * Added `Relic Shrine` event
  * Added `High Vegetation` event
  * `Relic Fence` now offers an upgraded relic when the Slotted relic you would trade for it is upgraded.
  * `Relic Fence` only shows up once you have 3 Slotted relics and past Act 1.
  * `Echoes of Temptation` only shows up once you are past Act 1.
  * `The Mycologist` now shows up if you have `Overgrowth` as your only Mushroom card.
  * `The Lever`'s levers have adjusted weighting, and you now choose which card to add Reroll to rather than a random selection.
* Added SFX to attacks and effects (such as siphons). 

### Visual Changes
* Removed the "No potions to Reroll" thinking bubble when `Shake And Stir` is played with no potions.
* Upgraded relics with one-time effects now show the effect in the hovertip in the top bar.
* Slotted relics now have different glow colors for Siphons (gold) and Cooldown (magenta).
* Selecting a Slotted relic to change its Cooldown now previews its new Cooldown in green.
* Slotted relics now show their glow for the entire duration of the effect (ex. while you're in a card selection prompt).
* Slotted relics that let you choose 2 of 3 cards now show all the cards at once.
* The peek button is now at the top left in combat so it doesn't cover your Slotted relics.
* \[Multiplayer\] Combat positioning improved so you're centered against Kaiser Crab and your relic slots don't overlap with enemies.

### Bug Fixes
* `Hit and Hide` now applies any attack powers (ex. `Vigor`) to every hit, not only the first hit.
* `Distribution Module` now properly distributes Transfers from `Discombobulate`, Slotted `Flywheel`, and `Purging Strike`.
* `Scrappy Strike` and `Fluid Movement` are now properly Common rarity (from Uncommon).
* `Rigged System` now properly upgrades to reduce cost by 1.
* `Mushroom Strike` upgraded value properly shows in card text.
* `Layered Defense` now counts Block cards correctly.
* `Lubricant` played at a rest site after using up an option will no longer allow you to select another rest site option.
* `Lord's Parasol` now purchases the added relic slot, relic upgrade, and slotted relic upgrade.
* Slotted relics that increase/reduce Cooldown and/or Siphon can no longer target themselves.
* Cards that have been transferred from/to now handle downgrading properly.
* Various localization fixes.
* Cards with natural Reroll do not show the Reroll text when Reroll is removed.
* \[Multiplayer\] Fixed a desync issue when playing `Cash Out` on a card with natural Reroll.

## 0.3.1
### Visual Changes
* Upgraded relics and Slotted relics now show a green "+" on their icon.
* The Merchant's relic upgrade screens has a new layout with improved usability and green preview text.
* Relic upgrade previews now show the upgrade's one-time effect, if applicable.
* The card selection prompt for Transferring to/from a single card is now visually distinct from when you must choose two.
* A relic's normal and Slotted descriptions are now combined into a single hovertip.
* Relics in your inventory now show their Slotted description during combat.
* "Repeat X times" on Slotted relics now appears below the calculated value it repeats.
* Added character dialogue with The Architect.
* Slotted relics inside the contraption in combat now match the order of the orb slots.
* `Toss Scraps` now shows the number of cards you'll draw.

### Bug Fixes
* Relic hovertips now include permanent changes to their Slotted variant (ex. from `Relic Fence`).
* `Rusted Workbench` now shows the added "Repeat 1 time" to the Slotted relic in the Overclock option.
* Keyboard/Controller can no longer move around the relic grid behind the Merchant's relic upgrade preview.
* Upgrading a Slotted relic no longer triggers the normal relic's upgrade instantly (it now only triggers once you unslot the relic).
* Upgrading `Fur Coat` now properly marks additional combats ahead of you.
* Upgrading `Dusty Tome` now properly upgrades one of your Ancient cards.
* Upgrading `Silken Tress` now properly enchants your next card reward with Glam.
* `Purging Blast` now properly highlights its upgrade text in previews.
* `Tremor` now highlights the correct Slotted relics when held .
* Cards with no base damage or Block value of their own (ex. `Fisticuffs`) no longer count as having 0 base damage or Block.
* Fixed the hovertip of the `Art of War` Slotted relic.
* `Yummy Cookie` shows the correct character's icon.
* Card previews in the `Lopsided Scale` and `High Stakes` events are now centered.

## 0.3.0
### Changes
* Reduced the cost of Merchant services (new relic slot, upgrade relic, upgrade slotted relic) by 25.
* Removed `Pen Nib`, `Rage`, and `Double Damage` powers from the Herb buff pool for enemies, as they had no effect.
* **Cards:**
  * `Infused Shot` buffed from "Deal 20(25) damage. Siphon 2." -> "Deal 20 damage. Siphon 2(3)."
  * `Tinkerer Form` buffed from Siphon 1 -> Siphon 2.
  * `Overconfident` buffed from "Siphon ALL your Slotted relics. Give 2(1) Herbs to ALL enemies." -> "Siphon ALL your Slotted relics (twice). Give 1 Herb to ALL enemies."
  * `Addiction` buffed to be able to target Eternal cards (and `Bottled Dice`, `Driftwood`, and `Meat Cleaver` updated to explicitly indicate non-Eternal cards).
* **Events:**
  * `The Lever`'s Right Lever buffed from 40/60 initial chance between relic and Clumsy -> 50/50.
* **Potions:**
  * `Lubricant` can now be thrown at an ally out of combat in multiplayer.
* **Relics:**
  * Customized relic upgrades to ensure every relic has an upgrade (or explicitly does not have an upgraded form).
* **Slotted relics:**
  * `Sword of Stone` added a slotted variant: Cooldown 0 with "Increase max Cooldown by 1. If the max Cooldown is 2 or greater, gain 3(5) Strength."
  * `Mr Struggles` buffed to do 3 more damage.
  * `The Boot` buffed from 1 turn -> 2 turns.
  * `Game Piece` buffed from drawing 1 card -> 2 cards.
  * `Ornamental Fan` buffed from 4 Block -> 6 Block.
  * `Fairy Spores` buffed from 1 Mushroom -> 2 Mushrooms.
  * `Music Box` buffed to set the Ethereal copy's cost to 0 this turn until played.
  * `Unceasing Top` reworked from Cooldown 0 with "Draw 1(2) card(s)" -> Cooldown 0 with "Discard ALL cards in your Hand and then draw that many (+1)."
  * `Gnarled Hammer` buffed/reworked from Cooldown 0 with "Transfer 3(4) damage" -> Cooldown 1 with "Deal 6(9) damage to a random enemy for each Attack in your Hand".
  * `Sand Castle` buffed/reworked from Cooldown 1(0) with "Upgrade ALL cards in your Hand" -> Cooldown 1 with "Deal 6(9) damage to a random enemy for each Upgraded card in your Hand".
  * `Prayer Wheel` buffed/reworked from Cooldown 8(7) with "Gain an additional card reward after this combat" -> Cooldown 3(2) with "Deal damage equal to the number of cards in your Deck to a random enemy".
  * `Lead Paperweight` nerfed the upgrade from 2 cards -> -1 Cooldown.
  * `Bag of Marbles` buffed from Cooldown 3 -> 1.
  * `Bag of Preparation` buffed from Cooldown 3 -> 1.
  * `Bronze Scales` buffed from Cooldown 3 with "Gain 3(4) Thorns" -> Cooldown 2 with "Gain 3(5) Thorns".
  * `Lantern` buffed from 1 Energy -> 2.
  * `Gorget` buffed from Cooldown 3 with "Gain 4(5) Plating" -> Cooldown 2 with "Gain 4(6) Plating".
  * `Booming Conch` buffed from Cooldown 3 -> 2.
  * `Art of War` buffed from 2 Energy -> 3.
  * `Pael's Tears` buffed from Cooldown 1 with "Gain 2(3) Energy next turn" -> Cooldown 0 with "Gain 3(4) Energy next turn"
  * `Happy Flower` buffed from Cooldown 1 with "Gain 1(2) Energy" to Cooldown 2 with "Gain 2(3) Energy".
  * `Candelabra` buffed from Cooldown 3 -> 1.
  * `Very Hot Cocoa` buffed from 3 Energy -> 4.
  * `Chandelier` buffed from Cooldown 5 -> 2.
  * `Happy Flower???` buffed from Cooldown 4 with "50% chance to gain 1(2) Energy" -> Cooldown 2 with "50% chance to gain 2(3) Energy".
  * `Gremlin Horn` buffed from Cooldown 4 with "Gain 1(2) Energy and draw 1(2) card" -> Cooldown 1 with "Gain 1(2) Energy and draw 1(2) card for each living enemy."
  * `Venerable Tea Set` buffed from 1 Energy -> 2.
  * `Venerable Tea Set???` buffed from 1 Energy -> 2.
  * `Ice Cream` buffed from Cooldown 3 with "Gain 2(3) energy" -> Cooldown 2 with "Gain energy next turn equal to your current energy (+1)".
  * `Red Mask` buffed from Cooldown 3 -> 1.
  * `Hand Drill` buffed from Cooldown 2 -> 1.
  * `Oddly Smooth Stone` buffed from Cooldown 3 -> 2.
  * `Kunai` buffed from Cooldown 3 -> 1.
  * `Rainbow Ring` buffed from Cooldown 4 -> 2.
  * `Belt Buckle` buffed from Cooldown 3 -> 2.
  * `Vajra` buffed from Cooldown 3 -> 2.
  * `Sword of Jade` buffed from Cooldown 2 with "Gain 3(4) Strength" -> Cooldown 0 with "Gain 3(5) Strength".
  * `Toasty Mittens` buffed from 1 Strength -> 2.
  * `Reptile Trinket` buffed from Cooldown 1 -> 0.
  * `Shuriken` buffed from Cooldown 2 -> 1.
  * `Mighty Wings` reworked from Cooldown 4 with "Gain 2(3) Strength" -> Cooldown 4(3) with "Deal 30 damage to a random enemy."
  * `Thumbscrew` buffed from Cooldown 2 with "Gain 1(2) Strength" -> Cooldown 1 with "Gain 2(3) Strength".
  * `Petrified Toad` buffed from Cooldown 2 -> 1.
  * `Gambling Chip` buffed from Cooldown 3 -> 1.
  * `Snecko Eye` reworked from Cooldown 1(0) with "Randomize the costs of the cards in your Hand this turn" -> Cooldown 1(0) with "The highest cost card in your Hand is free to play this turn until played."
  * `Fake Snecko Eye` reworked from Cooldown 1(0) with "Randomize the cost of a random card in your Hand this combat" -> Cooldown 2(1) with "The lowest cost card in your Hand is free to play this turn until played"
  * `Pael's Blood` buffed from Draw 1 -> 2 cards.
  * `Fiddle` buffed to make the card free to play this turn until played.
  * `Pocketwatch` buffed from Cooldown 3 -> 1.
  * `Pendulum` buffed from Draw 1 -> 2 cards.
  * `Pollinous Core` buffed from Draw 3 -> 4 cards.
  * `Joss Paper` buffed from Cooldown 3 with "Draw 1(2) card" -> Cooldown 2(1) with "Draw 1 card for every 2 cards in your Exhaust Pile".
  * `Game Piece` bufed from Cooldown 1 -> 0.
  * `The Abacus` reworked from Cooldown 2 with "Gain 6(8) Block" -> Cooldown 3(2) with "Gain 1 Block for each card in your Exhaust Pile".
  * `Iron Club` buffed from Cooldown 0 with "Draw 1(2) card" -> Cooldown 1 with "Draw 4(5) cards".
  * `Dowsing Rod` nerfed from putting the `Abundance` in your Draw Pile -> Discard Pile.
  * `Precarious Shears` reworked from Cooldown 1(0) with "Exhaust a card in your Draw Pile" -> Cooldown 4 with "Deal 16(20) damage to a random enemy".
  * `Precise Scissors` reworked from Cooldown 1(0) with "Exhaust a card in your Draw Pile" -> Cooldown 3 with "Deal 3(4) damage to a random enemy for each card in your Draw Pile."
  * `Electric Shrymp` buffed from Cooldown 3 -> 1.
  * `Pael's Horn` buffed from Cooldown 3 -> 1.
  * `Vexing Puzzlebox` buffed from Cooldown 3 -> 2.
  * `Toolbox` buffed from Cooldown 3 -> 1.
  * `Radiant Pearl` buffed from Cooldown 3 -> 1.
  * `Choices Paradox` buffed from Cooldown 3 -> 0.
  * `Pael's Tooth` reworked from Cooldown 2(1) with "Exhaust a card in your Hand. Upgrade ALL cards in your Hand" -> Cooldown 2 with "Gain 5(7) Block for each Upgraded card in your Hand".
  * `Mercury Hourglass` buffed from 3 damage -> 6.
  * `Biiig Hug` reworked from Cooldown 0 with "Exhaust any number of cards in your Hand (+1). Add a Soot into your Hand." ->  Cooldown 1 with "Exhaust any number of cards in your Hand and draw an equal amount (+1). Exhaust a random Soot."
  * `Arcane Scroll` buffed from Cooldown 3 -> 1.
  * `Hefty Tablet` buffed from "Add a random Rare card to your Hand" -> "Choose 1 of 3 Rare cards to add to your Hand".
  * `Neow's Bones` reworked from Cooldown 2 with "Exhaust a Curse or Status in your Hand (twice)" -> Cooldown 1 with "Exhaust a random Curse or Status card (twice)".
  * `Neow's Torment` buffed from 1 card -> 2.
  * `Jewelry Box` buffed from Cooldown 3 -> 2.
  * `Glass Eye` buffed from Cooldown 3 -> 2.
  * `Sea Glass` buffed from Cooldown 3 -> 2.
  * `Nutritious Soup` adjusted upgrade from 4 damage -> -1 Cooldown.
  * `Distinguished Cape` buffed from adding the `Apparition` to your Discard Pile -> Draw Pile.
  * `Sere Talon` buffed from adding the `Wish` to your Discard Pile -> Draw Pile.
  * `White Star` buffed from Cooldown 3 -> 1.
  * `Black Star` buffed from reducing the Cooldown of ALL Slotted relics by 1 -> 2.
  * `Silver Crucible` buffed from Cooldown 3 -> 2.
  * `Strike Dummy` buffed from Cooldown 4 -> 3.
  * `Strike Dummy???` buffed from Cooldown 2 -> 1.
  * `Miniature Cannon` buffed from Cooldown 4 -> 3.
  * `Sai` buffed from 7 Block -> 10.
  * `Orichalcum` buffed from Cooldown 0 with "Gain 6 Block" to Cooldown 1 with "Gain 8 Block".
  * `Orichalcum???` buffed from Cooldown 0 with "50% chance to gain 6 Block" to Cooldown 1 with "50% chance to gain 8 Block".
  * `Ripple Basin` buffed from 4 Block -> 6 Block.
  * `Cloak Clasp` buffed from Cooldown 0 with "Gain 1(2) Block for each card in your Hand" -> Cooldown 1 with "Gain 2(3) Block for each card in your Hand".
  * `Ornamental Fan` buffed/reworked from Cooldown 0 with "Gain 6 Block" -> Cooldown 1 with "Gain 4 Block for each Attack in your Hand".
  * `Tuning Fork` buffed from 7 Block -> 10.
  * `Intimidating Helmet` buffed from Cooldown 0 with "Gain 4 Block" -> Cooldown 2 with "Gain 16 Block".
  * `Kifuda` reworked from "Transfer 3 Block" -> "Gain 3 Block for each Skill in your Hand".
  * `Sturdy Clamp` reworked from "Gain 10 Block" -> "Gain 2 Blur".
  * `Obsidian Vice` buffed from Cooldown 0 with "Deal 1(2) damage to a random enemy for each card in your Hand" -> Cooldown 1 with "Deal 3(5) damage to a random enemy for each card in your Hand".
  * `Stone Calendar` buffed from Cooldown 3 with "Deal 13(16) damage to ALL enemies" -> Cooldown 5 with "Deal 26(30) damage to ALL enemies".
  * `Kusarigama` buffed from 6 damage -> 12.
  * `Letter Opener` buffed from Cooldown 1 with "Deal 5(8) damage to ALL enemies" -> Cooldown 3 with "Deal 15(18) damage to ALL enemies".
  * `Lost Wisp` buffed from 8 damage -> 10.
  * `Tanx's Whistle` buffed from Cooldown 2 with "Deal 11(14) damage to a random enemy" -> Cooldown 1 with "Deal 33(36) damage to a random enemy".
  * `Juzu Bracelet` buffed from 1 damage -> 2.
  * `Loaded Dice` buffed from the next card -> 2 cards.
  * `Counterweight` reworked from Cooldown 2 with "Transfer 4(5) damage" -> Cooldown 4 with "Transfers get 2(3) additional damage or Block".
  * `Fluctuating Module` buffed from Cooldown 2 -> 1.
  * `Flywheel` buffed from Cooldown 3 -> 2.

### Visual Changes
* "Siphon ALL your Slotted relics" now displays as simply "Siphon ALL" for brevity and consistency (Siphon 1, Siphon 2, etc.)
* Rest site animation starts at a random point, so multiple Discombobulators aren't animating in unison.

### Bug Fixes
* Multiple Siphons that display a card selection screen no longer nest incorrectly.
* Fixed localization errors in `Storybook`, `Art of War`, and `Stone Humidifier` Slotted relics.
* `Lubricant` potion can now be used at rest sites.
* `Trash Disposal` now flashes when it stops a `Scrap` from being created.
* `Relic Circle` now has a counter to track the number of siphons remaining this turn that will not affect the cooldown.
* Keyboard/Controller now functions correctly with the potion Reroll flow.
* \[Multiplayer\] Fixed an issue where one player killing an enemy while another is Siphoning would softlock their game.
* \[Multiplayer\] Fixed Herb buffs doubling twice when applied on enemies.
* \[Multiplayer\] Fixed `Fresh Oil` and `Music Box` powers applying to other players when playing cards.

## 0.2.1
### Changes
* Added base analytics (opt-in) for Discombobulator balance tuning and future improvements. Currently only store locally, so you can see your own stats.

### Bug Fixes
* Slotted relics with infinite cooldown now display correctly for the Cooldown hovertip.
* `Burning Passion` now shows the number of hits in combat.

### Visual Changes
* Added 20 relic icons: `Side Pouch`, `Relic-Shaped Pebble`, `Relic-Shaped Bark`, `Tinkerer's Pouch`, `Tool Belt`, `Expansion Module`, `Counterweight`, `Fluctuating Module`, `Flywheel`, `Loaded Dice`, `Mycelium Network`, `Fairy Harvest`, `Fairy Spores`, `Grease Can`, `Pruning Shears`, `Reinforced Barrel`, `Spore Culture`, `Spore Pouch`, `Tempting Mirage`, `Trash Disposal`.
* Added `Yummy Cookie` icon.
* Added rest site visual.
* Added Merchant visual.
* Added transition screen visual.
* Coloured card trail when cards fly across the screen.
* Added counter to the Slotted relics icon in the top bar: \[\# of slotted relics\] / \[\# of relic slots\]
* Changed "Upgraded" -> "+" on Slotted relic hovertips for brevity.
* Slotted relics that upgrade cards outside of your Hand now explicitly show the card(s).

## 0.2.0
### Changes
* **Cards:**
  * Removed `Imitating Allure`, `Imitating Arrogance`, `Imitating Compliance`, `Imitating Logic`, `Imitating Persistence`, and `Imitating Vengeance`, and `Primed`.
  * Added `Burning Passion`: 2-cost Rare Attack with "Deal 7(9) damage for each card in your Exhaust Pile with 0 base damage or Block."
  * Added `Salvage`: 2-cost Rare Power with "At the end of your turn, gain 1(2) Scrap, play it against a random enemy, and then Exhaust it."
  * Added `Purging Blast`: 1-cost Uncommon Attack with "1(2) random card in your Draw Pile Transfers ALL damage and Block to this, then Exhausts. Deal 0 damage. Gain 0 Block."
  * Added `New Idea`: 1-cost Uncommon Skill with "Gain 2(3) energy. Always Rerolls as a Skill. Reroll: Uncommon Skill."
  * Added `Relic Slam`: 5-cost Uncommon Attack with "Deal 13(18) damage. Costs 1 less energy for each of your Slotted relics. Always Rerolls as an Attack. Reroll: Uncommon Attack."
  * Added `Nibble`: 2(1)-cost Uncommon Power with "Whenever you give any Mushrooms, eat 1 Herb."
  * Added `Tremor`: 1-cost Uncommon Attack with "Deal 10(13) damage. Gain 0 Block twice. Increase the Cooldown of ALL Slotted relics by 1."
  * `Scrap Of All Scraps` reworked from "Deal 5(7) damage. Gain 5(7) Block. Transfer 5(7) damage to ALL cards with 0 base damage. Transfer 5(7) damage to ALL cards with 0 base Block. Exhaust." -> "Deal 0 damage. Gain 0 Block. Your cards with 0 base damage or Block have 5 more. Exhaust." and the upgrade removes Exhaust.
  * `Toss Scraps` buffed to draw a card for each card exhausted.
  * `Reuse` nerfed from 5(8) -> 4(6) damage/block.
  * `Gardening Gloves` buffed to reduce its cost from 2(1) -> 1(0).
  * `Stepping` buffed from 2(4) -> 4(6) Transfer.
  * `Swinging` buffed from 2(4) -> 4(6) Transfer.
  * `Preparing Shot` buffed from 4(6) damage and 2(3) Transfer -> 6(8) damage and 3(4) Transfer.
  * `Fluid Movement` adjusted from "Gain 7(9) Block. Increase this card's Block by 1(2). Transfer 2 Block." -> "Gain 6(8) Block. Increase this card's Block by 2. Transfer 4(5) Block."
  * `Scrappy Strike` buffed from 12(15) damage -> 15(18) damage.
  * `Efficiency Module` adjusted the upgrade from reducing the card's cost by 1 -> increasing the Cooldown reduction by 1.
  * `Overcharge Module` reduced rarity from Rare -> Uncommon.
  * `Poke And Load` buffed from 5(6) damage -> 5(8) damage.
  * `Lift And Load` buffed from 4(5) block -> 4(7) block.
  * `Oil Change` nerfed from the first 4 cards -> first 3 cards.
  * `Efficiency Module` buffed from 1(2) -> 2(3) Cooldown.
* **Relics:**
  * `Tempting Mirage` now uses the entire character's card pool and adds Reroll: Common Attack to the card.
* **Slotted Relics:**
  * `Tungsten Rod` buffed from 1 -> 3 damage reduced this turn.
  * `Centennial Puzzle` buffed from 1 -> 3 cards drawn.
  * `The Boot` reworked from Cooldown 0 with "Deal 5 damage to a random enemy" -> Cooldown 1 with "Round your attack damage up to the nearest 5 for this turn".
* **Events:**
  * `The Lever` now has three levers with low/med/high risk and rewards.
* **General:**
  * Effects that Reroll for you can now target unplayable cards, including Curse and Status cards (ex. `Addiction`). Effects that add Reroll to a card can still only target playable cards (ex. `Get You Hooked`).

### Bug Fixes
* Updated to support 0.115.0.
* In multiplayer, a slotted relic directly above the character now has its full click target
* Fixed hovertips in Crazed Tinkerer event
* Potions discarded during a Siphon will now be discarded before the Siphon effect (ie. if you procure a potion during the Siphon, it will replace the discarded potion)
* `Reduce` card now functions as written.
* `Fresh Oil` power now displays the counter correctly.
* `Tinkerer's Pouch` relic shows the correct hovertips.
* `The Lopsided Scale` event's card selection prompt now shows the correct number of cards you must select.

### Visual Changes
* Added icons for 6 powers: `Magnetic Dice`, `Nibble`, `Noxious Aura`, `Reduce`, `Salvage`, and `The Boot`. 
* Adjusted Reroll text from gold -> blue to better differentiate from other text.
* Removed "Upgraded" text from upgraded Reroll cards to reduce visual clutter.
* Slotted relics with dynamic values show the current value (ex. Girya will show the amount of Strength you'll gain when Siphoned).
* Added a flash to the slot relic button in the top bar when you add a new relic slot. 

## 0.1.1
### Bug Fixes
* Slotted relics with infinite cooldown: 
  * Display correctly outside of combat
  * Aren't affected by Cooldown effects
* `Tempting Mirage` gets the right pool of Reroll cards
* `Driftwood`'s slotted variant now Rerolls a card instead of only adding Reroll to a card