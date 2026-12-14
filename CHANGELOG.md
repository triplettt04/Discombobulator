# Changelog
## 0.2.2
### Changes
* Removed `Pen Nib`, `Rage`, and `Double Damage` powers from the Herb buff pool for enemies, as they had no effect.

### Bug Fixes
* `Lubricant` potion can now be used at rest sites.
* `Trash Disposal` now flashes when it stops a `Scrap` from being created.
* `Relic Circle` now has a counter to track the number of siphons remaining this turn that will not affect the cooldown.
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