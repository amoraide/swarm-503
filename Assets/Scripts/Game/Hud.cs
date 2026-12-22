using Swarm.Simulation;
using UnityEngine;

namespace Swarm.Game
{
    /// <summary>
    /// Text on top of the game. Uses IMGUI because a few labels do not justify downloading a UI
    /// package. Strings are rebuilt once a second, since building them every frame feeds the
    /// garbage collector.
    /// </summary>
    public sealed class Hud
    {
        // Indexed by the level owned now, so nothing is built while drawing.
        private static readonly string[] LevelText =
        {
            "New", "Level 1 to 2", "Level 2 to 3", "Level 3 to 4", "Level 4 to 5",
        };

        private readonly Palette palette;
        private readonly StatsPanel stats;
        private GUIStyle style;
        private string score = string.Empty;
        private string result = string.Empty;
        private string frameRate = string.Empty;
        private int shownSecond = -1;
        private int shownBest = -1;
        private int frames;
        private float frameSeconds;

        public Hud(Palette palette)
        {
            this.palette = palette;
            stats = new StatsPanel(palette);
        }

        /// <summary>Call once a frame.</summary>
        public void Update(World world, int bestSeconds, float deltaTime)
        {
            frames++;
            frameSeconds += deltaTime;
            if (frameSeconds >= 1f)
            {
                frameRate = $"{Mathf.RoundToInt(frames / frameSeconds)} fps, {world.Count} bugs";
                frames = 0;
                frameSeconds = 0f;
            }

            int second = (int)world.Elapsed;
            if (second != shownSecond || bestSeconds != shownBest)
            {
                shownBest = bestSeconds;
                shownSecond = second;
                score = $"{Clock(second)}   best {Clock(bestSeconds)}";
                result = $"You lasted {Clock(second)} and squashed {world.Kills} bugs";
            }
        }

        /// <summary>Call when the game is paused, before drawing it.</summary>
        public void OpenStats(World world) => stats.Open(world);

        /// <summary>Call from OnGUI.</summary>
        public void Draw(World world, bool isPaused)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            style ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperCenter,
                normal = { textColor = palette.Ink },
            };
            float unit = Mathf.Min(Screen.width, Screen.height) / 100f;
            float top = Screen.height - Screen.safeArea.yMax + (3f * unit);
            Fill(new Rect(0f, 0f, Screen.width * world.Upgrades.Progress, unit), palette.Accent);
            if (isPaused || world.Phase != RoundPhase.Playing)
            {
                Color32 veil = palette.Paper;
                veil.a = 215;
                Fill(new Rect(0f, 0f, Screen.width, Screen.height), veil);
            }

            Rect region = StatsLayout.SafeRegion();
            if (!world.IsOver)
            {
                DrawPauseButton(StatsLayout.Button(region));
            }

            if (isPaused)
            {
                stats.Draw(region);
                return;
            }

            if (world.Phase == RoundPhase.Choosing)
            {
                // Replaces the clock, because a wide window has no room for both above the cards.
                DrawChoice(world.Upgrades, unit);
                return;
            }

            Label(score, top, 5.5f * unit);
            Label(frameRate, top + (8f * unit), 3.5f * unit);
            if (world.IsOver)
            {
                float middle = Screen.height * 0.35f;
                Label("Game over", middle, 11f * unit);
                Label(result, middle + (16f * unit), 5f * unit);
                Label("Tap to play again", middle + (28f * unit), 6f * unit);
            }
        }

        // Two bars, drawn as rectangles so that no icon has to be downloaded.
        private void DrawPauseButton(Rect button)
        {
            Fill(button, palette.Line);
            float unit = button.width / 10f;
            Fill(new Rect(button.x + (3f * unit), button.y + (2.5f * unit), 1.4f * unit, 5f * unit), palette.Ink);
            Fill(new Rect(button.x + (5.6f * unit), button.y + (2.5f * unit), 1.4f * unit, 5f * unit), palette.Ink);
        }

        private void DrawChoice(Upgrades upgrades, float unit)
        {
            Label("Pick a power-up", UpgradeCards.Area(0, Screen.width, Screen.height).y - (13f * unit), 7.5f * unit);
            for (int i = 0; i < upgrades.OfferCount; i++)
            {
                UpgradeKind kind = upgrades.Offer(i);
                Rect card = UpgradeCards.Area(i, Screen.width, Screen.height);
                Fill(card, palette.Line);
                Fill(new Rect(card.x, card.y, 1.2f * unit, card.height), palette.Accent);
                Label(UpgradeCards.Name(kind), card.y + (2f * unit), 6.5f * unit);
                Label(UpgradeCards.Description(kind), card.y + (9.5f * unit), 4f * unit);
                Label(LevelText[upgrades.LevelOf(kind)], card.y + (14.5f * unit), 3.6f * unit);
            }
        }

        private static void Fill(Rect area, Color color) =>
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);

        private static string Clock(int seconds) => $"{seconds / 60}:{seconds % 60:00}";

        private void Label(string text, float top, float size)
        {
            style.fontSize = Mathf.RoundToInt(size);
            GUI.Label(new Rect(0f, top, Screen.width, size * 3f), text, style);
        }
    }
}
