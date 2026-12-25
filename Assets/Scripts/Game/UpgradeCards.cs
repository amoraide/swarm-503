using System.Globalization;
using Swarm.Simulation;

namespace Swarm.Game
{
    /// <summary>Wording of the cards shown at each upgrade choice.</summary>
    public static class UpgradeCards
    {
        // Indexed by UpgradeKind.
        private static readonly string[] Names =
        {
            "Fireball", "Sword", "Blast", "Lightning", "Drones", "Attack speed", "Move speed", "More health", "Armour", "Full heal",
        };

        private static readonly string[] Descriptions =
        {
            "Shoots the nearest bug",
            "Swings around you",
            "A wave that hits and pushes back",
            "Bolts that jump from bug to bug",
            "Hunt bugs on their own",
            "Every weapon works 15% faster",
            "You move 8% faster",
            "20 more health, filled at once",
            "Hits take 5% less, down to half",
            "Back to full health",
        };

        // Indexed by WeaponForm.
        private static readonly string[] FormNames =
        {
            string.Empty, "Greatsword", "Polearm", "Dagger", "Meteor", "Scatterfire", "Nova", "Pulse", "Chain lightning",
            "Thunderbolt", "Swarmlings", "Gunships",
        };

        private static readonly string[] FormDescriptions =
        {
            string.Empty,
            "Wide and very strong",
            "Long reach, but slow",
            "Short, but very fast",
            "Large shots that explode",
            "Many small shots, very often",
            "A wide and strong wave",
            "Small waves, very often",
            "Many bolts that jump on and on",
            "Heavy strikes on the toughest bugs",
            "Many small, fast drones",
            "A few large, heavy drones",
        };

        /// <summary>The name of an upgrade, or of the form that a weapon has.</summary>
        public static string Name(UpgradeKind kind, WeaponForm form = WeaponForm.Basic) =>
            form == WeaponForm.Basic ? Names[(int)kind] : FormNames[(int)form];

        public static string Description(UpgradeKind kind, WeaponForm form = WeaponForm.Basic) =>
            form == WeaponForm.Basic ? Descriptions[(int)kind] : FormDescriptions[(int)form];

        /// <summary>The form that a card is about: the one offered, or the one the weapon has.</summary>
        public static WeaponForm Form(Upgrades upgrades, int offer)
        {
            UpgradeKind kind = upgrades.Offer(offer);
            if (upgrades.IsEvolving)
            {
                return upgrades.OfferedForm(offer);
            }

            return Upgrades.IsWeapon(kind) ? upgrades.FormOf(kind) : WeaponForm.Basic;
        }

        /// <summary>The number key that picks a card.</summary>
        public static string Key(int offer) => (offer + 1).ToString(CultureInfo.InvariantCulture);

        /// <summary>The title above the cards.</summary>
        public static string Title(Upgrades upgrades) =>
            upgrades.IsEvolving ? $"{Name(upgrades.Offer(0))}: pick its new form" : "Pick a power-up";

        /// <summary>The last line of a card: what taking it changes.</summary>
        public static string Progress(Upgrades upgrades, int offer)
        {
            UpgradeKind kind = upgrades.Offer(offer);
            int level = upgrades.LevelOf(kind);
            if (upgrades.IsEvolving)
            {
                return kind == UpgradeKind.Sword ? "One blade again. More come with levels" : "Stays for the whole round";
            }

            if (kind == UpgradeKind.FullHeal)
            {
                return "Rare";
            }

            if (level == 0)
            {
                return "New";
            }

            string next = $"Level {level} to {level + 1}";
            if (!Upgrades.IsWeapon(kind))
            {
                return level + 1 == Upgrades.LastLevelOf(kind) ? $"{next}, the last" : next;
            }

            if (level + 1 == WeaponForms.LastBasicLevel)
            {
                return $"{next}, then it evolves";
            }

            int tier = WeaponForms.Tier(upgrades.FormOf(kind), level + 1);
            return tier > upgrades.TierOf(kind) ? $"{next}, tier {tier}!" : next;
        }
    }
}
