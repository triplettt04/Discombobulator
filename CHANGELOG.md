# Changelog
## TBD
### Changes
* Cards:
  * `Scrap Of All Scraps` reworked from "Deal 5(7) damage. Gain 5(7) Block. Transfer 5(7) damage to ALL cards with 0 base damage. Transfer 5(7) damage to ALL cards with 0 base Block. Exhaust." -> "Deal 0 damage. Gain 0 Block. Your cards with 0 base damage or Block have 5 more. Exhaust." and the upgrade removes Exhaust.
  * `Toss Scraps` buffed to draw a card for each card exhausted.
  * `Reuse` nerfed from 5(8) -> 4(6) damage/block.
* Relics:
  * `Tempting Mirage` now uses the entire character's card pool and adds Reroll: Common Attack to the card.
* Slotted Relics:
  * `Tungsten Rod` buffed from 1 -> 3 damage reduced this turn.
  * `Centennial Puzzle` buffed from 1 -> 3 cards drawn.
  * `The Boot` reworked/buffed from "Deal 5 damage to a random enemy" to "Round your attack damage to the nearest 5 for this turn".
* Events:
  * `The Lever` now has three levers with low/med/high risk and rewards.

### Bug Fixes
* In multiplayer, a slotted relic directly above the character now has its full click target
* Fixed hovertips in Crazed Tinkerer event
* Potions discarded during a Siphon will now be discarded before the Siphon effect (ie. if you procure a potion during the Siphon, it will replace the discarded potion)
* `Reduce` card now functions as written.
* `Fresh Oil` power now displays the counter correctly.
* `Tinkerer's Pouch` relic shows the correct hovertips.
* `The Lopsided Scale` event's card selection prompt now shows the correct number of cards you must select.

### Visual Changes
* Removed gold text from Reroll type (ie. Attack/Skill) and rarity (ie. Common/Uncommon/Rare) to reduce visual clutter

## 0.1.1
### Bug Fixes
* Slotted relics with infinite cooldown: 
  * Display correctly outside of combat
  * Aren't affected by Cooldown effects
* `Tempting Mirage` gets the right pool of Reroll cards
* `Driftwood`'s slotted variant now Rerolls a card instead of only adding Reroll to a card