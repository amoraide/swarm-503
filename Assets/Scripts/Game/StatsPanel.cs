using System.Collections.Generic;
using System.Globalization;
using Swarm.Simulation;
using UnityEngine;

namespace Swarm.Game
{
    /// <summary>
    /// The pause screen: the player's numbers, and those of every bug met so far. The text is
    /// built once, when it opens, because nothing changes while the game is paused.
    /// </summary>
    public sealed class StatsPanel
    {
        /// <summary>The line at the bottom: how to go on.</summary>
        public const string Footer = "Press P or tap to keep playing";

        private const float RowHeight = 4.3f;
        private const float TextSize = 4f;
        private const float HeadingSize = 4.8f;

        // Where the number columns end, as a share of the table width.
        private const float HealthColumn = 0.58f;
        private const float SpeedColumn = 0.77f;

        // Indexed by EnemyKind.
        private static readonly string[] BugNames =
        {
            "Fast", "Tough", "Splitter", "Glitch", "Nest", "Laser", "Drone", "Armoured", "Exploder", "Miner", "Cannon", "Brute", "Boss",
        };

        private Palette palette;
        private float textScale = 1f;
        private readonly List<(string Name, string Value)> player = new List<(string, string)>();
        private readonly List<(string Name, string Health, string Speed, string Damage)> bugs =
            new List<(string, string, string, string)>();

        private GUIStyle style;

        /// <summary>Changes the colours and text size, also while the screen is open.</summary>
        public void Apply(Palette newPalette, float newTextScale)
        {
            palette = newPalette;
            textScale = newTextScale;
            style = null;
        }

        /// <summary>Reads the numbers. Call it when the game is paused.</summary>
        public void Open(World world)
        {
            player.Clear();
            player.Add(("Health", $"{Round(world.Health)} of {Round(world.MaxHealth)}"));
            player.Add(("Damage taken", $"{Round(world.DamageTaken * 100f)}%"));
            player.Add(("Move speed", OneDecimal(world.PlayerMoveSpeed)));
            player.Add(("Attack speed", $"{Round(world.FireRate * 100f)}%"));
            player.Add(("Weapon power", $"{Round(world.WeaponPower * 100f)}%"));
            for (UpgradeKind weapon = UpgradeKind.Fireball; weapon <= UpgradeKind.Drones; weapon++)
            {
                if (world.Upgrades.LevelOf(weapon) > 0)
                {
                    player.Add((UpgradeCards.Name(weapon, world.Upgrades.FormOf(weapon)), DamageText(world, weapon)));
                }
            }

            bugs.Clear();
            for (EnemyKind kind = EnemyKind.Fast; kind <= EnemyKind.Boss; kind++)
            {
                if (!world.HasMet(kind))
                {
                    continue;
                }

                AddBug(world, kind, BugNames[(int)kind], false);
                if (kind == EnemyKind.Armoured)
                {
                    AddBug(world, kind, "Armour broken", true);
                }
            }
        }

        /// <summary>Call from OnGUI, for repaint events only.</summary>
        /// <param name="region">The part of the screen that a notch does not cover, in GUI pixels.</param>
        public void Draw(Rect region)
        {
            style ??= new GUIStyle(GUI.skin.label)
            {
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                normal = { textColor = palette.Ink },
            };

            StatsLayout layout = StatsLayout.Fit(region, textScale);
            Label("Paused", layout.Title, 7f * layout.Line, TextAnchor.MiddleCenter);
            Label(Footer, layout.Footer, 4.5f * layout.Line, TextAnchor.MiddleCenter);
            DrawPlayer(layout.Player, layout.Line);
            DrawBugs(layout.Bugs, layout.Line);
        }

        private static string DamageText(World world, UpgradeKind weapon)
        {
            bool continuous = weapon == UpgradeKind.Sword || weapon == UpgradeKind.Drones;
            float damage = world.Arsenal.DamageOf(weapon) * (continuous ? world.FireRate : 1f);
            int hits = world.Arsenal.HitsOf(weapon);
            return $"{Round(damage)} damage{(continuous ? "/s" : string.Empty)}{(hits > 1 ? $" x {hits}" : string.Empty)}";
        }

        private static string Round(float value) => Mathf.CeilToInt(value - 0.001f).ToString(CultureInfo.InvariantCulture);

        private static string OneDecimal(float value) => value.ToString("0.0", CultureInfo.InvariantCulture);

        private static Rect Row(Rect table, int index, float unit) =>
            new Rect(table.x, table.y + (index * RowHeight * unit), table.width, RowHeight * unit);

        private void AddBug(World world, EnemyKind kind, string name, bool broken) =>
            bugs.Add((
                name,
                Round(world.HealthOf(kind, broken)),
                OneDecimal(world.SpeedOf(kind, broken)),
                Round(world.DamageOf(kind, broken))));

        private void DrawPlayer(Rect table, float unit)
        {
            Heading(table, "You", unit);
            for (int i = 0; i < player.Count; i++)
            {
                Rect row = Row(table, i + 1, unit);
                Label(player[i].Name, row, TextSize * unit, TextAnchor.MiddleLeft);
                Label(player[i].Value, row, TextSize * unit, TextAnchor.MiddleRight);
            }
        }

        private void DrawBugs(Rect table, float unit)
        {
            Heading(table, "Bugs", unit);
            BugNumbers(Row(table, 0, unit), "Health", "Speed", "Damage", 3.4f * unit);
            for (int i = 0; i < bugs.Count; i++)
            {
                Rect row = Row(table, i + 1, unit);
                Label(bugs[i].Name, row, TextSize * unit, TextAnchor.MiddleLeft);
                BugNumbers(row, bugs[i].Health, bugs[i].Speed, bugs[i].Damage, TextSize * unit);
            }
        }

        private void BugNumbers(Rect row, string health, string speed, string damage, float size)
        {
            Label(health, new Rect(row.x, row.y, row.width * HealthColumn, row.height), size, TextAnchor.MiddleRight);
            Label(speed, new Rect(row.x, row.y, row.width * SpeedColumn, row.height), size, TextAnchor.MiddleRight);
            Label(damage, row, size, TextAnchor.MiddleRight);
        }

        private void Heading(Rect table, string text, float unit)
        {
            Rect row = Row(table, 0, unit);
            Label(text, row, HeadingSize * unit, TextAnchor.MiddleLeft);
            var line = new Rect(row.x, row.yMax, row.width, Mathf.Max(1f, 0.3f * unit));
            GUI.DrawTexture(line, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, palette.Accent, 0f, 0f);
        }

        private void Label(string text, Rect area, float size, TextAnchor anchor)
        {
            style.alignment = anchor;
            style.fontSize = Mathf.RoundToInt(size);
            GUI.Label(area, text, style);
        }
    }
}
