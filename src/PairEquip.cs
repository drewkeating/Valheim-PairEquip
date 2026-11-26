using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace PairEquip
{
    // Pressing the hotbar key of either paired slot also tries to equip the other slot's item
    // (two one-handed weapons with Dual Wield, or a one-handed weapon and a shield). Nothing is forced:
    // the game's own equip rules decide, and if the pair doesn't end up both equipped, the result is
    // put back to what a normal key press would have done. Pressing again unequips both. Client-side only.
    [BepInPlugin(PluginGuid, "Pair Equip", "1.1.0")]
    [BepInDependency("org.bepinex.plugins.dualwield", BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "scooby_drew902.valheim.pairequip";
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<int> SlotA;
        internal static ConfigEntry<int> SlotB;
        private Harmony _harmony;

        private void Awake()
        {
            Enabled = Config.Bind("General", "Enabled", true, "Pressing either paired hotbar key also tries to equip the other one.");
            SlotA = Config.Bind("General", "Slot A", 1, new ConfigDescription("First hotbar slot of the pair (1-8).", new AcceptableValueRange<int>(1, 8)));
            SlotB = Config.Bind("General", "Slot B", 2, new ConfigDescription("Second hotbar slot of the pair (1-8).", new AcceptableValueRange<int>(1, 8)));
            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll(typeof(Patches));
            Logger.LogInfo("Pair Equip 1.1.0 loaded.");
        }

        private void OnDestroy()
        {
            if (_harmony != null) _harmony.UnpatchSelf();
        }
    }

    internal struct State
    {
        public bool Active;
        public ItemDrop.ItemData Pressed, Partner;
        public bool PressedWasEquipped, BothWeapons, PressedIsB;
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
        private static void Prefix(Player __instance, int index, out State __state)
        {
            __state = default(State);
            if (!Plugin.Enabled.Value || __instance != Player.m_localPlayer) return;
            int a = Plugin.SlotA.Value, b = Plugin.SlotB.Value;
            if (a == b || (index != a && index != b)) return;
            var inv = __instance.GetInventory();
            var itemA = inv.GetItemAt(a - 1, 0);
            var itemB = inv.GetItemAt(b - 1, 0);
            if (!Candidates(itemA, itemB)) return;
            __state.Active = true;
            __state.PressedIsB = index == b;
            __state.Pressed = index == a ? itemA : itemB;
            __state.Partner = index == a ? itemB : itemA;
            __state.PressedWasEquipped = __state.Pressed.m_equipped;
            __state.BothWeapons = IsWeapon(itemA) && IsWeapon(itemB);
        }

        [HarmonyPatch(typeof(Player), nameof(Player.UseHotbarItem))]
        [HarmonyPostfix]
        private static void Postfix(Player __instance, State __state)
        {
            if (!__state.Active) return;
            var pressed = __state.Pressed;
            var partner = __state.Partner;
            if (__state.PressedWasEquipped)
            {
                // Toggled off: take the partner off too.
                if (!pressed.m_equipped && partner.m_equipped) __instance.UnequipItem(partner, true);
                return;
            }
            if (!pressed.m_equipped || partner.m_equipped) return; // blocked, or partner already worn

            // Two weapons: the key press put the pressed one in the right hand. If that was slot B,
            // redo in order so slot A ends up in the right hand.
            var right = Traverse.Create(__instance).Field("m_rightItem").GetValue<ItemDrop.ItemData>();
            if (__state.BothWeapons && __state.PressedIsB && pressed == right)
            {
                __instance.UnequipItem(pressed, false);
                __instance.EquipItem(partner, true);
                __instance.EquipItem(pressed, true);
            }
            else
            {
                __instance.EquipItem(partner, true);
            }

            // Not a valid pair (the game swapped one out, or refused): go back to the normal key press result.
            if (!(pressed.m_equipped && partner.m_equipped))
            {
                if (partner.m_equipped) __instance.UnequipItem(partner, false);
                if (!pressed.m_equipped) __instance.EquipItem(pressed, false);
            }
        }
    }
}
