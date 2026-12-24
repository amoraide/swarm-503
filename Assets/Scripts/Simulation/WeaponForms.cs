using System;

namespace Swarm.Simulation
{
    /// <summary>What a weapon can evolve into. A weapon has one form for the rest of the round.</summary>
    public enum WeaponForm : byte
    {
        /// <summary>Not evolved yet.</summary>
        Basic,

        /// <summary>Wide blades that hit very hard.</summary>
        Greatsword,

        /// <summary>Blades that reach far and turn slowly.</summary>
        Polearm,

        /// <summary>Short blades that spin very fast.</summary>
        Dagger,

        /// <summary>Large shots that explode.</summary>
        Meteor,

        /// <summary>Many small shots, very often.</summary>
        Scatterfire,

        /// <summary>A wide, strong wave.</summary>
        Nova,

        /// <summary>Small waves, very often.</summary>
        Pulse,

        /// <summary>Jumps between many bugs.</summary>
        Chain,

        /// <summary>A few heavy strikes on the healthiest bugs in range.</summary>
        Thunderbolt,

        /// <summary>Many small, fast drones.</summary>
        Swarmlings,

        /// <summary>A few large, heavy drones.</summary>
        Gunships,
    }

    /// <summary>The numbers of one weapon at one level. Those that a weapon does not use are zero.</summary>
    public struct WeaponStats
    {
        /// <summary>Damage of one hit. For the sword and drones, per second of contact.</summary>
        public float Damage { get; set; }

        /// <summary>Shots, blades or drones at once, or the most bugs that one lightning bolt hits.</summary>
        public int Hits { get; set; }

        /// <summary>Lightning bolts at once. Each hits as many bugs as <see cref="Hits"/>.</summary>
        public int Bolts { get; set; }

        /// <summary>Seconds between attacks.</summary>
        public float Seconds { get; set; }

        /// <summary>How far the weapon reaches from the player.</summary>
        public float Reach { get; set; }

        /// <summary>Radius of a shot or drone, or half the width of a blade.</summary>
        public float Size { get; set; }

        /// <summary>Speed of a shot, drone or wave. For the sword, radians per second.</summary>
        public float Speed { get; set; }

        /// <summary>How far a wave pushes bugs.</summary>
        public float Push { get; set; }

        /// <summary>Radius of the explosion of a shot.</summary>
        public float Splash { get; set; }
    }

    /// <summary>
    /// Balance numbers for every weapon. Levels never end, but only damage grows without a limit:
    /// more shots or drones would hurt the frame rate, and more reach would leave the screen.
    /// </summary>
    public static class WeaponForms
    {
        /// <summary>The level at which a weapon is ready to evolve.</summary>
        public const int LastBasicLevel = 5;

        public const int LastTier = 4;

        /// <summary>The most shots, blades, drones or hits of one lightning bolt that any form has.</summary>
        public const int MaxHits = 14;

        /// <summary>The most lightning bolts at once.</summary>
        public const int MaxBolts = 5;

        private const int ThirdTierLevel = 10;
        private const int FourthTierLevel = 14;

        // Each level of an evolved weapon adds this share of its first damage.
        private const float DamagePerLevel = 0.15f;
        private const float DamagePerTier = 0.25f;
        private const int LevelsPerBolt = 2;

        private static readonly WeaponForm[][] Choices =
        {
            new[] { WeaponForm.Meteor, WeaponForm.Scatterfire },
            new[] { WeaponForm.Greatsword, WeaponForm.Polearm, WeaponForm.Dagger },
            new[] { WeaponForm.Nova, WeaponForm.Pulse },
            new[] { WeaponForm.Chain, WeaponForm.Thunderbolt },
            new[] { WeaponForm.Swarmlings, WeaponForm.Gunships },
        };

        /// <summary>The forms that a weapon can evolve into.</summary>
        public static ReadOnlySpan<WeaponForm> For(UpgradeKind weapon) => Choices[(int)weapon];

        /// <summary>From 1, not evolved, to <see cref="LastTier"/>. Later levels only add damage.</summary>
        public static int Tier(WeaponForm form, int level) =>
            form == WeaponForm.Basic ? 1
            : level < ThirdTierLevel ? 2
            : level < FourthTierLevel ? 3
            : LastTier;

        public static WeaponStats Stats(UpgradeKind weapon, WeaponForm form, int level)
        {
            if (form == WeaponForm.Basic)
            {
                return Basic(weapon, level);
            }

            WeaponStats stats = Evolved(form);
            int extraLevels = level - LastBasicLevel - 1;
            stats.Damage *= (1f + (DamagePerLevel * extraLevels)) * (1f + (DamagePerTier * (Tier(form, level) - 2)));
            (int levelsPerHit, int mostHits) = HitGrowth(form);
            stats.Hits = Math.Min(mostHits, stats.Hits + (extraLevels / levelsPerHit));
            if (stats.Bolts > 0)
            {
                stats.Bolts = Math.Min(MaxBolts, stats.Bolts + (extraLevels / LevelsPerBolt));
            }

            return stats;
        }

        private static WeaponStats Basic(UpgradeKind weapon, int level) => weapon switch
        {
            UpgradeKind.Fireball => new WeaponStats
            {
                Damage = 8f + (2f * level),
                Hits = 1 + (level / 2),
                Seconds = 0.55f,
                Reach = 9f,
                Size = 0.14f,
                Speed = 12f,
            },
            UpgradeKind.Sword => new WeaponStats
            {
                Damage = 90f + (25f * level),
                Hits = (level + 1) / 2,
                Reach = 1.9f + (0.15f * level),
                Size = 0.12f,
                Speed = 4.5f,
            },
            UpgradeKind.Blast => new WeaponStats
            {
                Damage = 8f + (4f * level),
                Hits = 1,
                Seconds = 3f,
                Reach = 2.8f + (0.4f * level),
                Speed = 9f,
                Push = 0.7f,
            },
            UpgradeKind.Lightning => new WeaponStats
            {
                Damage = 12f + (5f * level),
                Hits = level + 2,
                Bolts = (level + 1) / 2,
                Seconds = 1.2f,
                Reach = 6f,
            },
            UpgradeKind.Drones => new WeaponStats
            {
                Damage = 30f + (8f * level),
                Hits = level,
                Reach = 7f,
                Size = 0.22f,
                Speed = 6.5f,
            },
            _ => default,
        };

        // At the first evolved level. The sword starts again with one blade, which is a short
        // setback: it beats the last basic level again after a few more levels.
        private static WeaponStats Evolved(WeaponForm form) => form switch
        {
            WeaponForm.Greatsword => new WeaponStats { Damage = 400f, Hits = 1, Reach = 2.9f, Size = 0.28f, Speed = 4f },
            WeaponForm.Polearm => new WeaponStats { Damage = 360f, Hits = 1, Reach = 4.2f, Size = 0.14f, Speed = 3f },
            WeaponForm.Dagger => new WeaponStats { Damage = 650f, Hits = 1, Reach = 2f, Size = 0.12f, Speed = 11f },
            WeaponForm.Meteor => new WeaponStats { Damage = 140f, Hits = 1, Seconds = 0.75f, Reach = 9f, Size = 0.3f, Speed = 10f, Splash = 2.2f },
            WeaponForm.Scatterfire => new WeaponStats { Damage = 16f, Hits = 4, Seconds = 0.35f, Reach = 9f, Size = 0.12f, Speed = 13f },
            WeaponForm.Nova => new WeaponStats { Damage = 155f, Hits = 1, Seconds = 3f, Reach = 6f, Speed = 9f, Push = 1.2f },
            WeaponForm.Pulse => new WeaponStats { Damage = 38f, Hits = 1, Seconds = 1.2f, Reach = 4.2f, Speed = 14f, Push = 0.3f },
            WeaponForm.Chain => new WeaponStats { Damage = 75f, Hits = 6, Bolts = 3, Seconds = 1f, Reach = 7f },
            WeaponForm.Thunderbolt => new WeaponStats { Damage = 380f, Hits = 2, Bolts = 3, Seconds = 0.7f, Reach = 8f },
            WeaponForm.Swarmlings => new WeaponStats { Damage = 125f, Hits = 7, Reach = 7f, Size = 0.17f, Speed = 9f },
            WeaponForm.Gunships => new WeaponStats { Damage = 420f, Hits = 3, Reach = 7f, Size = 0.5f, Speed = 8f },
            _ => default,
        };

        // How many levels add one more shot, blade, drone or hit, and the most there can be.
        private static (int LevelsPerHit, int MostHits) HitGrowth(WeaponForm form) => form switch
        {
            WeaponForm.Greatsword => (2, 5),
            WeaponForm.Polearm => (2, 5),
            WeaponForm.Dagger => (2, 5),
            WeaponForm.Meteor => (3, 4),
            WeaponForm.Scatterfire => (4, 6),
            WeaponForm.Chain => (2, 10),
            WeaponForm.Thunderbolt => (4, 4),
            WeaponForm.Swarmlings => (2, 11),
            WeaponForm.Gunships => (4, 5),
            _ => (1, 1),
        };
    }
}
