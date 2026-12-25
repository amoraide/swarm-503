using System.Text;
using Swarm.Simulation;

namespace Swarm.Game
{
    /// <summary>
    /// What a screen reader is told: the cards of each choice with their keys, and how a round
    /// ended. Each is said once, never every frame.
    /// </summary>
    public sealed class Announcer
    {
        private World saidFor;
        private RoundPhase saidPhase;
        private int saidChoice;
        private bool isSaying;

        /// <summary>Call once a frame.</summary>
        /// <returns>
        /// The new words, empty text to clear the old ones, or null when nothing has changed.
        /// </returns>
        public string Next(World world)
        {
            RoundPhase phase = world.Phase;
            if (phase == RoundPhase.Playing)
            {
                if (!isSaying)
                {
                    return null;
                }

                isSaying = false;
                saidFor = null;
                return string.Empty;
            }

            int choice = world.Upgrades.ChoicesDealt;
            if (world == saidFor && phase == saidPhase && choice == saidChoice)
            {
                return null;
            }

            saidFor = world;
            saidPhase = phase;
            saidChoice = choice;
            isSaying = true;
            return phase == RoundPhase.Dead
                ? $"{Hud.GameOver}. {Hud.ResultLine((int)world.Elapsed, world.Kills)}. {Hud.PlayAgain}."
                : Choice(world.Upgrades);
        }

        private static string Choice(Upgrades upgrades)
        {
            var words = new StringBuilder(UpgradeCards.Title(upgrades)).Append('.');
            for (int i = 0; i < upgrades.OfferCount; i++)
            {
                UpgradeKind kind = upgrades.Offer(i);
                WeaponForm form = UpgradeCards.Form(upgrades, i);
                words.Append($" Press {UpgradeCards.Key(i)} for {UpgradeCards.Name(kind, form)}:")
                    .Append($" {UpgradeCards.Description(kind, form)}. {UpgradeCards.Progress(upgrades, i)}.");
            }

            return words.ToString();
        }
    }
}
