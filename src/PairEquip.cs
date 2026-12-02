using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace PairEquip
{
    // Pressing a hotbar key can also try to equip another slot's item (two one-handed weapons with
    // Dual Wield, or a one-handed weapon and a shield). The pairs are directional and set in the config:
    // "1:2, 2:3" means key 1 also equips slot 2, key 2 also equips slot 3, and key 3 stays vanilla.
    // Nothing is forced: the game's own equip rules decide, and if the pair doesn't end up both equipped,
    // the result is put back to what a normal key press would have done. Pressing the key again
    // unequips both. Client-side only.
    [BepInPlugin(PluginGuid, "Pair Equip", "1.2.0")]
    [BepInDependency("org.bepinex.plugins.dualwield", BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "scooby_drew902.valheim.pairequip";
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<string> Pairs;
        private static string _parsedFrom;
        private static readonly Dictionary<int, int> Map = new Dictionary<int, int>();
        private Harmony _harmony;

        private void Awake()
        {
            Enabled = Config.Bind("General", "Enabled", true, "Pressing a paired hotbar key also tries to equip its partner slot.");
            Pairs = Config.Bind("General", "Pairs", "1:2, 2:1", new ConfigDescription(
                "Which slot each hotbar key also equips, as key:partner pairs separated by commas (slots 1-8). " +
                "Pressing the key equips its own item and then tries the partner slot's item; pressing it again unequips both. " +
                "Each key can have one partner, and a partner doesn't have to point back. " +
                "Example: 1:2, 2:3 means key 1 equips slots 1 and 2 (two weapons), key 2 equips slots 2 and 3 (weapon and shield), and key 3 acts like normal."));
            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll(typeof(Patches));
            Logger.LogInfo("Pair Equip 1.2.0 loaded.");
        }

        private void OnDestroy()
        {
            if (_harmony != null) _harmony.UnpatchSelf();
        }

        // Partner slot (1-8) for a pressed key, or 0 for none. The config is re-read when its text changes.
        internal static int PartnerOf(int key)
        {
            string text = Pairs.Value ?? "";
            if (text != _parsedFrom)
            {
                _parsedFrom = text;
                Map.Clear();
                foreach (string part in text.Split(','))
                {
                    string[] kv = part.Split(':');
                    int k, p;
                    if (kv.Length == 2 && int.TryParse(kv[0].Trim(), out k) && int.TryParse(kv[1].Trim(), out p)
                        && k >= 1 && k <= 8 && p >= 1 && p <= 8 && k != p)
                        Map[k] = p;
                }
            }
            int partner;
            return Map.TryGetValue(key, out partner) ? partner : 0;
        }
    }

    internal struct State
    {
        public bool Active;
        public ItemDrop.ItemData Pressed, Partner;
    }

    internal static class Patches
    {
        private static bool IsWeapon(ItemDrop.ItemData i) { return i.m_shared.m_itemType == ItemDrop.ItemData.ItemType.OneHandedWeapon; }
        private static bool IsShield(ItemDrop.ItemData i) { return i.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield; }

        // Only a light filter so tools, food and two-handers are never touched: a one-handed weapon with
        // a one-handed weapon or a shield. Whether the pair is actually allowed is left to the game.
        private static bool Candidates(ItemDrop.ItemData a, ItemDrop.ItemData b)
        {
            if (a == null || b == null || a == b) return false;
            if (!(IsWeapon(a) || IsShield(a)) || !(IsWeapon(b) || IsShield(b))) return false;
            return !(IsShield(a) && IsShield(b));
        }

        [HarmonyPatch(typeof(Player), nameof(Player.UseHotbarItem))]
        [HarmonyPrefix]
        private static bool Prefix(Player __instance, int index, out State __state)
        {
            __state = default(State);
            if (!Plugin.Enabled.Value || __instance != Player.m_localPlayer) return true;
            int partnerSlot = Plugin.PartnerOf(index);
            if (partnerSlot == 0) return true;
            var inv = __instance.GetInventory();
            var pressed = inv.GetItemAt(index - 1, 0);
            var partner = inv.GetItemAt(partnerSlot - 1, 0);
            if (!Candidates(pressed, partner)) return true;

            if (pressed.m_equipped && partner.m_equipped)
            {
                // Both worn: the normal key press takes the pressed one off, the postfix takes the partner off.
                __state.Active = true;
                __state.Pressed = pressed;
                __state.Partner = partner;
                return true;
            }
            if (__instance.InAttack()) return true;

            // Anything else: end up holding exactly this pair, whatever is in the hands now.
            Establish(__instance, pressed, partner, index, partnerSlot, pressed.m_equipped);
            return false; // the normal key press is not needed
        }

        [HarmonyPatch(typeof(Player), nameof(Player.UseHotbarItem))]
        [HarmonyPostfix]
        private static void Postfix(Player __instance, State __state)
        {
            if (!__state.Active) return;
            if (!__state.Pressed.m_equipped && __state.Partner.m_equipped)
                __instance.UnequipItem(__state.Partner, true);
        }

        private static void Establish(Player player, ItemDrop.ItemData pressed, ItemDrop.ItemData partner, int pressedSlot, int partnerSlot, bool pressedWasEquipped)
        {
            var t = Traverse.Create(player);
            var right = t.Field("m_rightItem").GetValue<ItemDrop.ItemData>();
            var left = t.Field("m_leftItem").GetValue<ItemDrop.ItemData>();
            if (right != null) player.UnequipItem(right, false);
            if (left != null && left != right) player.UnequipItem(left, false);

            // Order matters: the weapon (or the lower slot, for two weapons) goes in first so it ends up in the right hand.
            var first = pressed;
            var second = partner;
            if (IsWeapon(pressed) && IsWeapon(partner)) { if (pressedSlot > partnerSlot) { first = partner; second = pressed; } }
            else if (IsShield(pressed)) { first = partner; second = pressed; }
            player.EquipItem(first, true);
            player.EquipItem(second, true);

            // Not a valid pair (the game swapped one out, or refused): behave like a normal key press for the pressed item.
            if (!(first.m_equipped && second.m_equipped))
            {
                if (partner.m_equipped) player.UnequipItem(partner, false);
                bool want = !pressedWasEquipped;
                if (want && !pressed.m_equipped) player.EquipItem(pressed, false);
                if (!want && pressed.m_equipped) player.UnequipItem(pressed, false);
            }
        }
    }
}
