# PairEquip

Press one hotbar key to equip two items at once.

Pick two hotbar slots (1 and 2 by default). Pressing either key equips the item in the other slot too, so one press gives you:
- two one-handed weapons, with [Dual Wield](https://thunderstore.io/c/valheim/p/Smoothbrain/DualWield/) installed, or
- a one-handed weapon and a shield.

Pressing either key again unequips both.

## How it works
- The mod does not decide what can be combined. After the normal key press it tries to equip the other slot's item and lets the game (and Dual Wield) apply their own rules.
- If both items don't end up equipped (for example two weapons of different skills, or a weapon the game won't pair), it puts things back to what a normal key press would have done. Nothing is forced.
- Only one-handed weapons and shields are ever paired. Tools, food and two-handed weapons are never touched.
- With two weapons, the item in the first slot goes in the right hand whichever key you press. A shield always goes in the left hand.
- Dual Wield is optional. Weapon and shield works without it.

## Config (`scooby_drew902.valheim.pairequip.cfg`)
- `Enabled` (true): turn the pairing on or off.
- `Slot A` (1), `Slot B` (2): the two hotbar slots (1-8) that form the pair.

## Notes
- Client-side only. The server and other players do not need it.
- Hotbar rows other than the first are not used.

## License
GPL-3.0.
