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
    }

    /// <summary>
    /// Upgrade levels and the choice of three. A choice comes after enough kill points or enough
    /// time, whichever is first, so a weak start still gets stronger.
    /// </summary>
    public sealed class Upgrades
    {
        public const int KindCount = 7;
        public const int MaxLevel = 5;
        public const int MaxOffers = 3;
        public const float SecondsPerChoice = 10f;
        private const int FirstPointsNeeded = 20;
        private const int ExtraPointsPerChoice = 4;

        private readonly int[] levels = new int[KindCount];
        private readonly UpgradeKind[] offers = new UpgradeKind[KindCount];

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
            Math.Min(1f, Math.Max(Points / (float)PointsNeeded, SecondsSinceChoice / SecondsPerChoice));

        /// <summary>How many choices are on offer. Zero when every upgrade is at its maximum.</summary>
        public int OfferCount { get; private set; }

        /// <summary>Upgrade level from 0 (not owned) to <see cref="MaxLevel"/>.</summary>
        public int LevelOf(UpgradeKind kind) => levels[(int)kind];

        /// <summary>Sets a level directly, for the stress mode and tests.</summary>
        public void SetLevel(UpgradeKind kind, int level) => levels[(int)kind] = Math.Clamp(level, 0, MaxLevel);

        public UpgradeKind Offer(int index) => offers[index];

        internal void AddPoints(int amount) => Points += amount;

        /// <summary>Deals up to three different random offers, if a choice is due.</summary>
        /// <returns>False when it is too early, or nothing is left to improve.</returns>
        internal bool TryDeal(float dt, ref RandomSource random)
        {
            SecondsSinceChoice += dt;
            if (Progress < 1f)
            {
                return false;
            }

            int available = 0;
            for (int i = 0; i < KindCount; i++)
            {
                if (levels[i] < MaxLevel)
                {
                    offers[available++] = (UpgradeKind)i;
                }
            }

            OfferCount = Math.Min(MaxOffers, available);
            for (int i = 0; i < OfferCount; i++)
            {
                int pick = i + (int)(random.Next() * (available - i));
                (offers[i], offers[pick]) = (offers[pick], offers[i]);
            }

            if (OfferCount == 0)
            {
                return false;
            }

            Points = 0;
            SecondsSinceChoice = 0f;
            ChoicesDealt++;
            return true;
        }

        internal void Take(int index)
        {
            levels[(int)offers[index]]++;
            ChoicesTaken++;
            OfferCount = 0;
        }
    }
}
