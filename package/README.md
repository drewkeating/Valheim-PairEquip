# PairEquip

Press one hotbar key to equip two items at once.

Set which hotbar slot each key also equips (keys 1 and 2 pair with each other by default). Pressing a paired key equips its own item and then the partner slot's item, so one press gives you:
- two one-handed weapons, with [Dual Wield](https://thunderstore.io/c/valheim/p/Smoothbrain/DualWield/) installed, or
- a one-handed weapon and a shield.

Pressing the key again unequips both.

## How it works
- The mod does not decide what can be combined. After the normal key press it tries to equip the other slot's item and lets the game (and Dual Wield) apply their own rules.
- If both items don't end up equipped (for example two weapons of different skills, or a weapon the game won't pair), it puts things back to what a normal key press would have done. Nothing is forced.
- Only one-handed weapons and shields are ever paired. Tools, food and two-handed weapons are never touched.
- With two weapons, the item in the lower slot goes in the right hand whichever key you press. A shield always goes in the left hand.
- Pairs are one-way. With `Pairs = 1:2, 2:3`, key 1 equips two weapons (slots 1 and 2), key 2 equips slot 2 plus the shield in slot 3, and key 3 acts like normal, so you can press 1 or 2 and then 3 to add or remove the shield.
- Dual Wield is optional. Weapon and shield works without it.

## Config (`scooby_drew902.valheim.pairequip.cfg`)
- `Enabled` (true): turn the pairing on or off.
- `Pairs` (`1:2, 2:1`): which slot each hotbar key also equips, as `key:partner` pairs separated by commas (slots 1-8). Each key has one partner, and a partner doesn't have to point back. A key with no pair acts like normal.

## Notes
- Client-side only. The server and other players do not need it.
- Hotbar rows other than the first are not used.

## License
GPL-3.0.
