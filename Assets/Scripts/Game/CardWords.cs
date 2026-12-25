using System;
using System.Collections.Generic;
using Swarm.Simulation;

namespace Swarm.Game
{
    /// <summary>What one upgrade choice says: its title and the three parts of each card.</summary>
    public sealed class CardWords
    {
        public CardWords(string title, string[] names, string[] descriptions, string[] progress)
        {
            Title = title;
            Names = names;
            Descriptions = descriptions;
            Progress = progress;
        }

        /// <summary>Every name, description and kind of last line that a card can have.</summary>
        public static CardWords Longest { get; } = EveryCard();

        public string Title { get; }

        public string[] Names { get; }

        public string[] Descriptions { get; }

        public string[] Progress { get; }

        /// <summary>The words of the choice now on offer.</summary>
        public static CardWords Of(Upgrades upgrades)
        {
            var names = new string[upgrades.OfferCount];
            var descriptions = new string[upgrades.OfferCount];
            var progress = new string[upgrades.OfferCount];
            for (int i = 0; i < upgrades.OfferCount; i++)
            {
                UpgradeKind kind = upgrades.Offer(i);
                WeaponForm form = UpgradeCards.Form(upgrades, i);
                names[i] = UpgradeCards.Name(kind, form);
                descriptions[i] = UpgradeCards.Description(kind, form);
                progress[i] = UpgradeCards.Progress(upgrades, i);
            }

            return new CardWords(UpgradeCards.Title(upgrades), names, descriptions, progress);
        }

        private static CardWords EveryCard()
        {
            var names = new List<string>();
            var descriptions = new List<string>();
            for (int kind = 0; kind < Upgrades.KindCount; kind++)
            {
                names.Add(UpgradeCards.Name((UpgradeKind)kind));
                descriptions.Add(UpgradeCards.Description((UpgradeKind)kind));
            }

            foreach (WeaponForm form in (WeaponForm[])Enum.GetValues(typeof(WeaponForm)))
            {
                if (form != WeaponForm.Basic)
                {
                    names.Add(UpgradeCards.Name(UpgradeKind.Sword, form));
                    descriptions.Add(UpgradeCards.Description(UpgradeKind.Sword, form));
                }
            }

            string[] progress =
            {
                "One blade again. More come with levels", "Stays for the whole round", "Level 4 to 5, then it evolves",
            };
            return new CardWords("Lightning: pick its new form", names.ToArray(), descriptions.ToArray(), progress);
        }
    }
}
