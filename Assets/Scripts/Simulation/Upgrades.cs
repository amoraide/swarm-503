using System;

namespace Swarm.Simulation
{
    /// <summary>What a power-up can improve. The first five are weapons.</summary>
    public enum UpgradeKind : byte
    {
        Fireball,
        Sword,
        Blast,
        Lightning,
        Drones,
        FireRate,
        MoveSpeed,
        MaxHealth,

        /// <summary>Every hit on the player takes less health.</summary>
        Armour,

        /// <summary>Rare. Restores all health once, so it has no level.</summary>
        FullHeal,
    }

    /// <summary>
    /// Upgrade levels and the choice of three. A choice comes after enough kill points or enough
    /// time, whichever is first, so a weak start still gets stronger. There is always a short
    /// time between two choices. Choices never run out,
    /// because weapons and health have no last level.
    /// </summary>
    public sealed class Upgrades
    {
        public const int KindCount = 10;
        public const int WeaponCount = 5;
        public const int MaxOffers = 3;
        public const float SecondsPerChoice = 10f;

        /// <summary>
        /// The shortest time between choices. A strong build kills enough for one every three
        /// seconds, which would interrupt too often and make it stronger still.
        /// </summary>
        public const float LeastSecondsPerChoice = 6f;

        /// <summary>Chance that a choice includes a full heal, when the player needs one.</summary>
        public const float FullHealChance = 0.1f;

        private const int FirstPointsNeeded = 20;
        private const int ExtraPointsPerChoice = 4;

        // Weapons in use are offered more often, or the later tiers would rarely be reached.
        private const float OwnedWeaponWeight = 2f;

        private readonly int[] levels = new int[KindCount];
        private readonly WeaponForm[] forms = new WeaponForm[WeaponCount];
        private readonly UpgradeKind[] offers = new UpgradeKind[MaxOffers];
        private readonly WeaponForm[] offeredForms = new WeaponForm[MaxOffers];

        public Upgrades()
        {
            levels[(int)UpgradeKind.Fireball] = 1;
        }

        /// <summary>Choices dealt so far.</summary>
        public int ChoicesDealt { get; private set; }

        /// <summary>Upgrades picked so far.</summary>
        public int ChoicesTaken { get; private set; }

        /// <summary>Kill points since the last choice.</summary>
        public int Points { get; private set; }

        public int PointsNeeded => FirstPointsNeeded + (ExtraPointsPerChoice * ChoicesDealt);

        public float SecondsSinceChoice { get; private set; }

        /// <summary>How close the next choice is, from 0 to 1.</summary>
        public float Progress =>
            Math.Min(1f, Math.Max(
                Math.Min(Points / (float)PointsNeeded, SecondsSinceChoice / LeastSecondsPerChoice),
                SecondsSinceChoice / SecondsPerChoice));

        /// <summary>How many choices are on offer. Zero while the round runs.</summary>
        public int OfferCount { get; private set; }

        /// <summary>True when the offers are the forms that one weapon can evolve into.</summary>
        public bool IsEvolving => OfferCount > 0 && offeredForms[0] != WeaponForm.Basic;

        public static bool IsWeapon(UpgradeKind kind) => (int)kind < WeaponCount;

        /// <summary>
        /// The last level of an upgrade. Speeds stop because faster could not be controlled or
        /// drawn, and armour stops at half the damage.
        /// </summary>
        public static int LastLevelOf(UpgradeKind kind) => kind switch
        {
            UpgradeKind.MoveSpeed => 5,
            UpgradeKind.FireRate => 20,
            UpgradeKind.Armour => 10,
            UpgradeKind.FullHeal => 0,
            _ => int.MaxValue,
        };

        /// <summary>Upgrade level, where 0 is not owned.</summary>
        public int LevelOf(UpgradeKind kind) => levels[(int)kind];

        public WeaponForm FormOf(UpgradeKind weapon) => forms[(int)weapon];

        /// <summary>From 1 to <see cref="WeaponForms.LastTier"/>. Higher tiers also look stronger.</summary>
        public int TierOf(UpgradeKind weapon) => WeaponForms.Tier(FormOf(weapon), LevelOf(weapon));

        /// <summary>Sets a level directly, for the stress mode and tests. A weapon keeps no form.</summary>
        public void SetLevel(UpgradeKind kind, int level)
        {
            levels[(int)kind] = Math.Clamp(level, 0, LastLevelOf(kind));
            if (IsWeapon(kind))
            {
                forms[(int)kind] = WeaponForm.Basic;
                levels[(int)kind] = Math.Min(level, WeaponForms.LastBasicLevel);
            }
        }

        /// <summary>Evolves a weapon directly, for the stress mode, previews and tests.</summary>
        public void SetForm(UpgradeKind weapon, WeaponForm form, int level)
        {
            forms[(int)weapon] = form;
            levels[(int)weapon] = Math.Max(level, WeaponForms.LastBasicLevel + 1);
        }

        public UpgradeKind Offer(int index) => offers[index];

        /// <summary>The form on offer, or <see cref="WeaponForm.Basic"/> for a normal upgrade.</summary>
        public WeaponForm OfferedForm(int index) => offeredForms[index];

        internal void AddPoints(int amount) => Points += amount;

        /// <summary>
        /// Deals different offers, if a choice is due: the forms of a weapon that is ready to
        /// evolve, or else three random upgrades.
        /// </summary>
        /// <param name="needsHealing">Allows a full heal among the offers.</param>
        /// <returns>False when it is too early.</returns>
        internal bool TryDeal(float dt, bool needsHealing, ref RandomSource random)
        {
            SecondsSinceChoice += dt;
            if (Progress < 1f)
            {
                return false;
            }

            if (!DealForms())
            {
                DealUpgrades(needsHealing, ref random);
            }

            Points = 0;
            SecondsSinceChoice = 0f;
            ChoicesDealt++;
            return true;
        }

        internal void Take(int index)
        {
            int kind = (int)offers[index];
            if (offers[index] != UpgradeKind.FullHeal)
            {
                levels[kind]++;
            }

            if (offeredForms[index] != WeaponForm.Basic)
            {
                forms[kind] = offeredForms[index];
            }

            ChoicesTaken++;
            OfferCount = 0;
        }

        private bool DealForms()
        {
            for (int weapon = 0; weapon < WeaponCount; weapon++)
            {
                if (forms[weapon] != WeaponForm.Basic || levels[weapon] < WeaponForms.LastBasicLevel)
                {
                    continue;
                }

                ReadOnlySpan<WeaponForm> choices = WeaponForms.For((UpgradeKind)weapon);
                OfferCount = choices.Length;
                for (int i = 0; i < choices.Length; i++)
                {
                    offers[i] = (UpgradeKind)weapon;
                    offeredForms[i] = choices[i];
                }

                return true;
            }

            return false;
        }

        // Six upgrades have no last level, so there are always enough for three offers.
        private void DealUpgrades(bool needsHealing, ref RandomSource random)
        {
            OfferCount = 0;
            for (int i = 0; i < MaxOffers; i++)
            {
                offeredForms[i] = WeaponForm.Basic;
                float total = 0f;
                for (int kind = 0; kind < KindCount; kind++)
                {
                    total += WeightOf((UpgradeKind)kind);
                }

                float roll = random.Next() * total;
                UpgradeKind picked = UpgradeKind.Fireball;
                for (int kind = 0; kind < KindCount; kind++)
                {
                    float weight = WeightOf((UpgradeKind)kind);
                    if (weight <= 0f)
                    {
                        continue;
                    }

                    // Rounding can leave a little of the roll at the end, so keep the last one.
                    picked = (UpgradeKind)kind;
                    roll -= weight;
                    if (roll < 0f)
                    {
                        break;
                    }
                }

                offers[i] = picked;
                OfferCount++;
            }

            if (needsHealing && random.Next() < FullHealChance)
            {
                offers[(int)(random.Next() * MaxOffers)] = UpgradeKind.FullHeal;
            }
        }

        // Zero for what cannot be offered: finished, or already among the offers.
        private float WeightOf(UpgradeKind kind)
        {
            if (levels[(int)kind] >= LastLevelOf(kind) || Array.IndexOf(offers, kind, 0, OfferCount) >= 0)
            {
                return 0f;
            }

            return IsWeapon(kind) && levels[(int)kind] > 0 ? OwnedWeaponWeight : 1f;
        }
    }
}
