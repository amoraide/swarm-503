using Swarm.Simulation;
using UnityEngine;

namespace Swarm.Game
{
    /// <summary>Turns the simulation into flat shapes. The player is always at the centre.</summary>
    public sealed class WorldRenderer
    {
        private const float GridSpacing = 2f;
        private const float GridHalfWidth = 0.02f;
        private const float HealthHalfWidth = 0.6f;
        private const float HealthHalfHeight = 0.07f;

        // The largest enemy radius and a little more, so shapes do not vanish at the edge.
        private const float EdgeMargin = 1.7f;

        private readonly ShapeBatch batch = new ShapeBatch();
        private Palette palette;
        private bool lessMotion;

        public Mesh Mesh => batch.Mesh;

        /// <summary>Changes the colours. Call it before drawing.</summary>
        /// <param name="newLessMotion">Leaves out flashes and growing shapes. The rules stay the same.</param>
        public void Apply(Palette newPalette, bool newLessMotion)
        {
            palette = newPalette;
            lessMotion = newLessMotion;
        }

        /// <param name="blend">How far to draw between the last two steps, from 0 to 1.</param>
        /// <param name="halfView">Half the size of the visible area, in world units.</param>
        /// <param name="input">Draws the joystick when pressed. May be null.</param>
        public void Draw(World world, float blend, Vector2 halfView, PlayerInput input)
        {
            var player = new Vector2(
                Mathf.Lerp(world.PreviousPlayerX, world.PlayerX, blend),
                Mathf.Lerp(world.PreviousPlayerY, world.PlayerY, blend));
            batch.Begin();
            DrawGrid(player, halfView);
            DrawBlast(world.Arsenal);
            for (int i = 0; i < world.Count; i++)
            {
                DrawEnemy(world, i, blend, player, halfView);
            }

            DrawBoss(world, blend, player);
            DrawWeapons(world);
            DrawServer(world.Health / World.MaxHealth, world.IsHurt);
            if (input != null && input.IsPressed)
            {
                DrawJoystick(input, halfView);
            }

            batch.End();
        }

        private void DrawGrid(Vector2 player, Vector2 halfView)
        {
            // Lines sliding across the whole screen can make people dizzy, so they fade.
            Color32 color = lessMotion ? WithAlpha(palette.Grid, 90) : palette.Grid;
            float firstX = Mathf.Ceil((player.x - halfView.x) / GridSpacing) * GridSpacing;
            for (float x = firstX; x < player.x + halfView.x; x += GridSpacing)
            {
                batch.AddRectangle(new Vector2(x - player.x, 0f), GridHalfWidth, halfView.y, color);
            }

            float firstY = Mathf.Ceil((player.y - halfView.y) / GridSpacing) * GridSpacing;
            for (float y = firstY; y < player.y + halfView.y; y += GridSpacing)
            {
                batch.AddRectangle(new Vector2(0f, y - player.y), halfView.x, GridHalfWidth, color);
            }
        }

        private void DrawBlast(Arsenal arsenal)
        {
            float radius = arsenal.BlastRadius;
            if (radius > 0f && lessMotion)
            {
                // One steady ring where the wave will end.
                AddRing(arsenal.BlastReach, 0.05f, WithAlpha(palette.Accent, 140));
            }
            else if (radius > 0f)
            {
                byte alpha = (byte)Mathf.Lerp(140f, 40f, radius / arsenal.BlastReach);
                batch.AddPolygon(Vector2.zero, radius, 40, 0f, WithAlpha(palette.Accent, alpha));
            }
        }

        private void AddRing(float radius, float halfWidth, Color32 color)
        {
            const int sides = 40;
            var from = new Vector2(radius, 0f);
            for (int i = 1; i <= sides; i++)
            {
                float angle = i * 2f * Mathf.PI / sides;
                var to = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
                batch.AddLine(from, to, halfWidth, color);
                from = to;
            }
        }

        // Everything that belongs to the player has the accent colour, and no bug does.
        private void DrawWeapons(World world)
        {
            Arsenal arsenal = world.Arsenal;
            var player = new Vector2(world.PlayerX, world.PlayerY);
            for (int i = 0; i < arsenal.SwordCount; i++)
            {
                float angle = arsenal.SwordAngle + (i * 2f * Mathf.PI / arsenal.SwordCount);
                var along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                batch.AddLine(along * Arsenal.SwordInner, along * arsenal.SwordReach, Arsenal.SwordHalfWidth, palette.Accent);
                batch.AddPolygon(along * arsenal.SwordReach, Arsenal.SwordHalfWidth * 2f, 3, angle, palette.Accent);
            }

            for (int i = 0; i < arsenal.ShotCount; i++)
            {
                Vector2 shot = new Vector2(arsenal.ShotX[i], arsenal.ShotY[i]) - player;
                batch.AddPolygon(shot, Arsenal.ShotRadius * 1.8f, 10, 0f, WithAlpha(palette.Accent, 90));
                batch.AddPolygon(shot, Arsenal.ShotRadius, 10, 0f, palette.Accent);
            }

            for (int i = 0; i < arsenal.DroneCount; i++)
            {
                Vector2 drone = new Vector2(arsenal.DroneX[i], arsenal.DroneY[i]) - player;
                batch.AddRectangle(drone, Arsenal.DroneRadius * 1.6f, 0.05f, palette.Accent);
                batch.AddPolygon(drone, Arsenal.DroneRadius, 8, 0f, palette.Accent);
                batch.AddRectangle(drone, 0.06f, 0.06f, palette.Paper);
            }

            if (arsenal.LightningSecondsLeft > 0f)
            {
                Color32 color = lessMotion ? WithAlpha(palette.Accent, 140) : palette.Accent;
                for (int i = 1; i < arsenal.LightningPoints; i++)
                {
                    var from = new Vector2(arsenal.LightningX[i - 1], arsenal.LightningY[i - 1]);
                    var to = new Vector2(arsenal.LightningX[i], arsenal.LightningY[i]);
                    batch.AddLine(from - player, to - player, 0.06f, color);
                }
            }
        }

        private void DrawEnemy(World world, int enemy, float blend, Vector2 player, Vector2 halfView)
        {
            var position = new Vector2(
                Mathf.Lerp(world.PreviousX[enemy], world.X[enemy], blend) - player.x,
                Mathf.Lerp(world.PreviousY[enemy], world.Y[enemy], blend) - player.y);
            if (Mathf.Abs(position.x) > halfView.x + EdgeMargin || Mathf.Abs(position.y) > halfView.y + EdgeMargin)
            {
                return;
            }

            // Kinds differ in shape as well as colour, so colour vision is not needed.
            EnemyKind kind = world.Kinds[enemy];
            float radius = EnemyStats.Radius(kind);
            if (world.Powers.IsAiming(enemy))
            {
                DrawLaser(world.Powers, enemy, position);
            }

            bool flash = !lessMotion && world.EnemyFlash[enemy] > 0f;
            float facing = Mathf.Atan2(-position.y, -position.x);
            switch (kind)
            {
                case EnemyKind.Fast:
                    batch.AddPolygon(position, radius * 1.2f, 3, facing, flash ? palette.Ink : palette.Fast);
                    break;
                case EnemyKind.Tough:
                    batch.AddPolygon(position, radius, 6, facing, flash ? palette.Ink : palette.Tough);
                    break;
                case EnemyKind.Splitter:
                    batch.AddPolygon(position, radius * 1.1f, 4, facing, flash ? palette.Ink : palette.Splitter);
                    batch.AddRectangle(position, radius * 0.18f, radius * 0.18f, palette.Paper);
                    break;
                case EnemyKind.Glitch:
                    // Two halves that do not line up.
                    Color32 glitch = flash ? palette.Ink : palette.Special;
                    var shift = new Vector2(radius * 0.25f, radius * 0.5f);
                    batch.AddRectangle(position + shift, radius * 0.8f, radius * 0.42f, glitch);
                    batch.AddRectangle(position - shift, radius * 0.8f, radius * 0.42f, glitch);
                    break;
                case EnemyKind.Nest:
                    batch.AddPolygon(position, radius, 8, facing, flash ? palette.Ink : palette.Special);
                    batch.AddPolygon(position, radius * 0.5f, 3, facing, palette.Paper);
                    break;
                case EnemyKind.Laser:
                    batch.AddPolygon(position, radius, 5, facing, flash ? palette.Ink : palette.Special);
                    batch.AddPolygon(position, radius * 0.4f, 12, 0f, palette.Paper);
                    break;
                case EnemyKind.Armoured:
                    DrawArmoured(position, radius, facing, world.HasArmour(enemy), flash);
                    break;
                case EnemyKind.Drone:
                    batch.AddPolygon(position, radius * 1.3f, 3, facing, flash ? palette.Ink : palette.Special);
                    break;
            }
        }

        // The armour is a thick shell. Without it, the bug is a spiky star.
        private void DrawArmoured(Vector2 position, float radius, float facing, bool hasArmour, bool flash)
        {
            Color32 core = flash ? palette.Ink : palette.Special;
            if (hasArmour)
            {
                batch.AddPolygon(position, radius * 1.1f, 6, facing, flash ? palette.Special : palette.Ink);
                batch.AddPolygon(position, radius * 0.75f, 6, facing, palette.Paper);
                batch.AddPolygon(position, radius * 0.6f, 6, facing, core);
                return;
            }

            batch.AddPolygon(position, radius * 1.1f, 3, facing, core);
            batch.AddPolygon(position, radius * 1.1f, 3, facing + Mathf.PI, core);
            batch.AddPolygon(position, radius * 0.3f, 6, facing, palette.Paper);
        }

        // Drawn after the other bugs, so that the crowd never hides it.
        private void DrawBoss(World world, float blend, Vector2 player)
        {
            for (int i = 0; i < world.Count; i++)
            {
                if (world.Kinds[i] != EnemyKind.Boss)
                {
                    continue;
                }

                var position = new Vector2(
                    Mathf.Lerp(world.PreviousX[i], world.X[i], blend) - player.x,
                    Mathf.Lerp(world.PreviousY[i], world.Y[i], blend) - player.y);
                float radius = EnemyStats.Radius(EnemyKind.Boss);
                float facing = Mathf.Atan2(-position.y, -position.x);
                Color32 shell = !lessMotion && world.EnemyFlash[i] > 0f ? palette.Ink : palette.Tough;
                batch.AddPolygon(position, radius * 1.15f, 4, facing, shell);
                batch.AddPolygon(position, radius * 1.15f, 4, facing + (Mathf.PI / 4f), shell);
                batch.AddPolygon(position, radius * 0.65f, 8, facing, palette.Paper);
                batch.AddPolygon(position, radius * 0.45f, 3, facing, palette.Tough);

                float share = Mathf.Max(0f, world.EnemyHealth[i] / world.EnemyMaxHealth[i]);
                var bar = new Vector2(position.x, position.y + radius + 0.45f);
                const float halfWidth = 1.3f;
                batch.AddRectangle(bar, halfWidth + 0.05f, 0.17f, palette.Ink);
                batch.AddRectangle(bar, halfWidth, 0.12f, palette.Paper);
                batch.AddRectangle(new Vector2(bar.x - (halfWidth * (1f - share)), bar.y), halfWidth * share, 0.12f, palette.Tough);
            }
        }

        // A thin line while aiming, then the full beam.
        private void DrawLaser(EnemyPowers powers, int enemy, Vector2 position)
        {
            powers.Aim(enemy, out float x, out float y);
            Vector2 end = position + (new Vector2(x, y) * EnemyPowers.LaserLength);
            bool firing = powers.IsFiring(enemy);
            Color32 color = firing ? palette.Special : WithAlpha(palette.Special, 120);
            batch.AddLine(position, end, firing ? EnemyPowers.LaserHalfWidth : 0.03f, color);
        }

        // The player: a rack with three slots and lights, and a health bar above it.
        private void DrawServer(float health, bool isHurt)
        {
            if (isHurt)
            {
                // A frame, because no colour stands out from every accent.
                batch.AddRectangle(Vector2.zero, 0.62f, 0.75f, palette.Ink);
                batch.AddRectangle(Vector2.zero, 0.52f, 0.65f, palette.Paper);
            }

            batch.AddRectangle(Vector2.zero, 0.42f, 0.55f, palette.Accent);
            for (int slot = -1; slot <= 1; slot++)
            {
                float y = slot * 0.32f;
                batch.AddRectangle(new Vector2(-0.06f, y), 0.24f, 0.05f, palette.Paper);
                batch.AddRectangle(new Vector2(0.28f, y), 0.05f, 0.05f, palette.Paper);
            }

            const float barY = 0.95f;
            float filled = HealthHalfWidth * health;
            batch.AddRectangle(new Vector2(0f, barY), HealthHalfWidth + 0.04f, HealthHalfHeight + 0.04f, palette.Ink);
            batch.AddRectangle(new Vector2(0f, barY), HealthHalfWidth, HealthHalfHeight, palette.Paper);
            batch.AddRectangle(new Vector2(filled - HealthHalfWidth, barY), filled, HealthHalfHeight, palette.Accent);
        }

        private void DrawJoystick(PlayerInput input, Vector2 halfView)
        {
            float unitsPerPixel = 2f * halfView.y / Screen.height;
            var middle = new Vector2(Screen.width / 2f, Screen.height / 2f);
            float radius = PlayerInput.Reach * unitsPerPixel;
            batch.AddPolygon((input.Centre - middle) * unitsPerPixel, radius, 32, 0f, WithAlpha(palette.Accent, 40));
            batch.AddPolygon((input.Thumb - middle) * unitsPerPixel, radius * 0.4f, 24, 0f, WithAlpha(palette.Accent, 110));
        }

        private static Color32 WithAlpha(Color32 color, byte alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
