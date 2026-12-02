# Changelog

## 1.2.0
- New `Pairs` setting replaces `Slot A` and `Slot B`. Each hotbar key can now have its own partner slot, and pairs are one-way. Example: `1:2, 2:3` makes key 1 equip two weapons (slots 1 and 2), key 2 equip the weapon in slot 2 plus the shield in slot 3, and key 3 act like normal.
- The default `1:2, 2:1` behaves like 1.1.0. Old `Slot A` / `Slot B` values are ignored; set `Pairs` instead.
- With two weapons the lower slot goes in the right hand.
- Pressing a paired key always ends with exactly that pair in your hands, even if you were already holding something else (for example a sword from slot 1 when you press key 2 for sword + shield).

## 1.1.0
- First release.
- Pressing either paired hotbar key equips both slots: two one-handed weapons (with Dual Wield) or a one-handed weapon and a shield.
- Tries the pair and goes back to the normal key press result if the game does not allow it.
- Dual Wield is an optional dependency.
