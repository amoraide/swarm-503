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
        // Evolved weapons have their own shapes. From these tiers on they also glow and burn.
        private const int GlowTier = 3;
        private const int FlameTier = 4;

        private Palette palette;
        private bool lessMotion;

        public Mesh Mesh => batch.Mesh;

        /// <summary>
        /// Where boss markers may go, in world units around the player, so that neither the clock nor
        /// a notch hides them. When empty, the whole view.
        /// </summary>
        public Rect MarkerArea { get; set; }

        // The hot middle of a strong weapon: still the accent colour, but much lighter.
        private Color32 Hot => Color32.Lerp(palette.Accent, new Color32(255, 255, 255, 255), 0.65f);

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
            DrawBlast(world);
            DrawMines(world.Hazards, player);
            for (int i = 0; i < world.Count; i++)
            {
                DrawEnemy(world, i, blend, player, halfView);
            }

            DrawBoss(world, blend, player);
            DrawWeapons(world);
            DrawShots(world.Hazards, player);
            DrawServer(world.Health / world.MaxHealth, world.IsHurt);
            DrawBossMarkers(world, blend, player, halfView);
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

        private void DrawBlast(World world)
        {
            Arsenal arsenal = world.Arsenal;
            float radius = arsenal.BlastRadius;
            if (radius <= 0f)
            {
                return;
            }

            float reach = arsenal.BlastReach;
            int tier = world.Upgrades.TierOf(UpgradeKind.Blast);
            if (lessMotion)
            {
                // One steady ring where the wave will end.
                AddRing(reach, 0.03f + (0.02f * tier), WithAlpha(palette.Accent, 140));
                return;
            }

            byte alpha = (byte)Mathf.Lerp(140f, 40f, radius / reach);
            batch.AddPolygon(Vector2.zero, radius, 40, 0f, WithAlpha(palette.Accent, alpha));
            if (tier > 1)
            {
                AddRing(radius, 0.04f * tier, palette.Accent);
            }

            if (tier >= GlowTier)
            {
                AddRing(radius * 0.8f, 0.04f * tier, WithAlpha(Hot, alpha));
            }

            if (tier >= FlameTier)
            {
                for (int i = 0; i < 20; i++)
                {
                    float angle = i * 2f * Mathf.PI / 20f;
                    batch.AddPolygon(Direction(angle) * radius, 0.35f, 3, angle, palette.Accent);
                }
            }
        }

        private void AddRing(float radius, float halfWidth, Color32 color) => AddRing(Vector2.zero, radius, halfWidth, color);

        private void AddRing(Vector2 centre, float radius, float halfWidth, Color32 color)
        {
            const int sides = 40;
            Vector2 from = centre + new Vector2(radius, 0f);
            for (int i = 1; i <= sides; i++)
            {
                Vector2 to = centre + (Direction(i * 2f * Mathf.PI / sides) * radius);
                batch.AddLine(from, to, halfWidth, color);
                from = to;
            }
        }

        // Everything that belongs to the player has the accent colour, and no bug does.
        private void DrawWeapons(World world)
        {
            var player = new Vector2(world.PlayerX, world.PlayerY);
            DrawSwords(world);
            DrawFireballs(world, player);
            DrawDrones(world, player);
            DrawLightning(world, player);
        }

        private void DrawSwords(World world)
        {
            Arsenal arsenal = world.Arsenal;
            int count = arsenal.SwordCount;
            if (count == 0)
            {
                return;
            }

            WeaponForm form = world.Upgrades.FormOf(UpgradeKind.Sword);
            int tier = world.Upgrades.TierOf(UpgradeKind.Sword);
            float halfWidth = arsenal.StatsOf(UpgradeKind.Sword).Size;
            float reach = arsenal.SwordReach;
            for (int i = 0; i < count; i++)
            {
                float angle = arsenal.SwordAngle + (i * 2f * Mathf.PI / count);
                Vector2 along = Direction(angle);
                if (tier >= GlowTier)
                {
                    batch.AddLine(along * Arsenal.SwordInner, along * (reach + 0.15f), halfWidth * 2.2f, WithAlpha(palette.Accent, 70));
                }

                if (tier >= FlameTier)
                {
                    AddFlames(along, reach, halfWidth, world.Elapsed + i);
                }

                DrawBlade(form, along, angle, reach, halfWidth);
                if (tier >= GlowTier)
                {
                    batch.AddLine(along * (Arsenal.SwordInner + 0.2f), along * (reach - 0.1f), halfWidth * 0.35f, Hot);
                }
            }
        }

        private void DrawBlade(WeaponForm form, Vector2 along, float angle, float reach, float halfWidth)
        {
            Vector2 side = Vector2.Perpendicular(along);
            switch (form)
            {
                case WeaponForm.Greatsword:
                    // A cross guard and a broad blade.
                    batch.AddLine(along * Arsenal.SwordInner, along * (reach - 0.2f), halfWidth, palette.Accent);
                    batch.AddPolygon(along * (reach - 0.2f), halfWidth * 1.15f, 3, angle, palette.Accent);
                    batch.AddLine((along * 0.85f) - (side * 0.5f), (along * 0.85f) + (side * 0.5f), 0.08f, palette.Accent);
                    break;
                case WeaponForm.Polearm:
                    // A thin shaft with a large head.
                    batch.AddLine(along * Arsenal.SwordInner, along * (reach - 0.5f), halfWidth * 0.5f, palette.Accent);
                    batch.AddPolygon(along * (reach - 0.4f), 0.42f, 3, angle, palette.Accent);
                    batch.AddLine((along * (reach - 0.75f)) - (side * 0.32f), (along * (reach - 0.75f)) + (side * 0.32f), 0.07f, palette.Accent);
                    break;
                case WeaponForm.Dagger:
                    // Two faint copies behind it show the speed.
                    if (!lessMotion)
                    {
                        for (int i = 1; i <= 2; i++)
                        {
                            Vector2 behind = Direction(angle - (i * 0.28f));
                            batch.AddLine(behind * Arsenal.SwordInner, behind * reach, halfWidth, WithAlpha(palette.Accent, (byte)(110 / i)));
                        }
                    }

                    batch.AddLine(along * Arsenal.SwordInner, along * (reach - 0.15f), halfWidth, palette.Accent);
                    batch.AddPolygon(along * (reach - 0.15f), halfWidth * 1.6f, 3, angle, palette.Accent);
                    break;
                default:
                    batch.AddLine(along * Arsenal.SwordInner, along * reach, halfWidth, palette.Accent);
                    batch.AddPolygon(along * reach, halfWidth * 2f, 3, angle, palette.Accent);
                    break;
            }
        }

        // Small triangles that lick away from the blade. They stand still with less motion.
        private void AddFlames(Vector2 along, float reach, float halfWidth, float seconds)
        {
            Vector2 side = Vector2.Perpendicular(along);
            const int flames = 5;
            for (int i = 0; i < flames; i++)
            {
                float flicker = lessMotion ? 0.5f : 0.5f + (0.5f * Mathf.Sin((seconds * 13f) + (i * 2.1f)));
                float distance = Mathf.Lerp(Arsenal.SwordInner + 0.3f, reach, i / (float)(flames - 1));
                Vector2 root = (along * distance) - (side * (halfWidth + 0.1f + (0.15f * flicker)));
                Color32 color = i % 2 == 0 ? palette.Accent : Hot;
                batch.AddPolygon(root, 0.14f + (0.12f * flicker), 3, Mathf.Atan2(-side.y, -side.x), WithAlpha(color, 200));
            }
        }

        private void DrawFireballs(World world, Vector2 player)
        {
            Arsenal arsenal = world.Arsenal;
            int tier = world.Upgrades.TierOf(UpgradeKind.Fireball);
            float radius = arsenal.StatsOf(UpgradeKind.Fireball).Size;
            float halo = 1.6f + (0.2f * tier);
            for (int i = 0; i < arsenal.ShotCount; i++)
            {
                Vector2 shot = new Vector2(arsenal.ShotX[i], arsenal.ShotY[i]) - player;
                if (tier >= FlameTier)
                {
                    // A tail, away from the player.
                    float away = Mathf.Atan2(-shot.y, -shot.x);
                    batch.AddPolygon(shot + (Direction(away) * radius * 1.6f), radius * 1.6f, 3, away, WithAlpha(palette.Accent, 150));
                }

                batch.AddPolygon(shot, radius * halo, 10, 0f, WithAlpha(palette.Accent, 90));
                batch.AddPolygon(shot, radius, 10, 0f, palette.Accent);
                if (tier >= GlowTier)
                {
                    batch.AddPolygon(shot, radius * 0.55f, 8, 0f, Hot);
                }
            }

            float splash = arsenal.StatsOf(UpgradeKind.Fireball).Splash;
            for (int i = 0; i < Arsenal.MaxBursts; i++)
            {
                float left = arsenal.BurstSecondsLeft[i] / Arsenal.BurstShowSeconds;
                if (left > 0f)
                {
                    Vector2 burst = new Vector2(arsenal.BurstX[i], arsenal.BurstY[i]) - player;
                    DrawExplosion(burst, splash, left, palette.Accent);
                }
            }
        }

        /// <param name="left">Share of the time that it still shows, from 1 down to 0.</param>
        private void DrawExplosion(Vector2 centre, float radius, float left, Color32 color)
        {
            if (lessMotion)
            {
                AddRing(centre, radius, 0.05f, WithAlpha(color, 140));
                return;
            }

            batch.AddPolygon(centre, radius * (1f - (0.4f * left)), 20, 0f, WithAlpha(color, (byte)(130f * left)));
            AddRing(centre, radius, 0.05f, WithAlpha(color, (byte)(220f * left)));
        }

        private void DrawDrones(World world, Vector2 player)
        {
            Arsenal arsenal = world.Arsenal;
            WeaponForm form = world.Upgrades.FormOf(UpgradeKind.Drones);
            int tier = world.Upgrades.TierOf(UpgradeKind.Drones);
            float radius = arsenal.StatsOf(UpgradeKind.Drones).Size;
            for (int i = 0; i < arsenal.DroneCount; i++)
            {
                Vector2 drone = new Vector2(arsenal.DroneX[i], arsenal.DroneY[i]) - player;
                if (tier >= GlowTier)
                {
                    batch.AddPolygon(drone, radius * 1.9f, 12, 0f, WithAlpha(palette.Accent, 70));
                }

                if (tier >= FlameTier)
                {
                    float flicker = lessMotion ? 0.5f : 0.5f + (0.5f * Mathf.Sin((world.Elapsed * 17f) + i));
                    batch.AddPolygon(drone - new Vector2(0f, radius * 1.2f), radius * (0.6f + (0.4f * flicker)), 3, -Mathf.PI / 2f, Hot);
                }

                batch.AddRectangle(drone, radius * 1.6f, radius * 0.23f, palette.Accent);
                if (form == WeaponForm.Gunships)
                {
                    // A second pair of wings.
                    batch.AddRectangle(drone, radius * 0.23f, radius * 1.4f, palette.Accent);
                }

                batch.AddPolygon(drone, radius, form == WeaponForm.Gunships ? 6 : 8, 0f, palette.Accent);
                batch.AddRectangle(drone, radius * 0.27f, radius * 0.27f, tier >= GlowTier ? Hot : palette.Paper);
            }
        }

        private void DrawLightning(World world, Vector2 player)
        {
            Arsenal arsenal = world.Arsenal;
            if (arsenal.LightningSecondsLeft <= 0f)
            {
                return;
            }

            int tier = world.Upgrades.TierOf(UpgradeKind.Lightning);
            bool heavy = world.Upgrades.FormOf(UpgradeKind.Lightning) == WeaponForm.Thunderbolt;
            float halfWidth = heavy ? 0.06f + (0.03f * tier) : 0.03f + (0.02f * tier);
            Color32 color = lessMotion ? WithAlpha(palette.Accent, 140) : palette.Accent;
            for (int i = 1; i < arsenal.LightningPoints; i++)
            {
                int start = arsenal.LightningFrom[i];
                Vector2 from = new Vector2(arsenal.LightningX[start], arsenal.LightningY[start]) - player;
                Vector2 to = new Vector2(arsenal.LightningX[i], arsenal.LightningY[i]) - player;
                if (tier >= GlowTier)
                {
                    batch.AddLine(from, to, halfWidth * 2.5f, WithAlpha(palette.Accent, 70));
                }

                batch.AddLine(from, to, halfWidth, color);
                if (tier >= GlowTier && !lessMotion)
                {
                    batch.AddLine(from, to, halfWidth * 0.4f, Hot);
                }

                if (tier >= FlameTier)
                {
                    batch.AddPolygon(to, 0.35f, 4, i, WithAlpha(palette.Accent, 150));
                }
            }
        }

        // Mines have spikes and shots have a dark ring, so neither looks like a bug or a weapon.
        // A mine that cannot hurt yet is hollow: a faint colour would be hard to see.
        private void DrawMines(EnemyHazards hazards, Vector2 player)
        {
            for (int i = 0; i < hazards.MineCount; i++)
            {
                Vector2 mine = new Vector2(hazards.MineX[i], hazards.MineY[i]) - player;
                DrawStar(mine, EnemyHazards.MineRadius * 1.35f, palette.Special);
                if (hazards.IsArmed(i))
                {
                    batch.AddPolygon(mine, EnemyHazards.MineRadius * 0.45f, 8, 0f, palette.Ink);
                }
                else
                {
                    DrawStar(mine, EnemyHazards.MineRadius * 0.8f, palette.Paper);
                }
            }

            for (int i = 0; i < EnemyHazards.MaxBlasts; i++)
            {
                float left = hazards.BlastSecondsLeft[i] / EnemyHazards.BlastShowSeconds;
                if (left > 0f)
                {
                    Vector2 blast = new Vector2(hazards.BlastX[i], hazards.BlastY[i]) - player;
                    DrawExplosion(blast, EnemyHazards.BlastRadius, left, palette.Special);
                }
            }
        }

        private void DrawStar(Vector2 centre, float radius, Color32 color)
        {
            batch.AddPolygon(centre, radius, 4, 0f, color);
            batch.AddPolygon(centre, radius, 4, Mathf.PI / 4f, color);
        }

        private void DrawShots(EnemyHazards hazards, Vector2 player)
        {
            for (int i = 0; i < hazards.ShotCount; i++)
            {
                Vector2 shot = new Vector2(hazards.ShotX[i], hazards.ShotY[i]) - player;
                batch.AddPolygon(shot, EnemyHazards.ShotRadius * 1.15f, 14, 0f, palette.Ink);
                batch.AddPolygon(shot, EnemyHazards.ShotRadius * 0.8f, 14, 0f, palette.Special);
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
                case EnemyKind.Exploder:
                    DrawExploder(world.Powers.IsFuseLit(enemy), position, radius, facing, flash);
                    break;
                case EnemyKind.Miner:
                    // Wide jaws around a mine.
                    batch.AddRectangle(position, radius * 1.1f, radius * 0.35f, flash ? palette.Ink : palette.Special);
                    batch.AddRectangle(position, radius * 0.35f, radius * 1.1f, flash ? palette.Ink : palette.Special);
                    batch.AddPolygon(position, radius * 0.4f, 4, 0f, palette.Paper);
                    break;
                case EnemyKind.Cannon:
                    batch.AddLine(position, position + (Direction(facing) * radius * 1.6f), radius * 0.35f, palette.Ink);
                    batch.AddPolygon(position, radius, 10, facing, flash ? palette.Ink : palette.Special);
                    batch.AddPolygon(position, radius * 0.4f, 10, 0f, palette.Ink);
                    break;
                case EnemyKind.Brute:
                    DrawBrute(position, radius, facing, flash, world.EnemyHealth[enemy] / world.EnemyMaxHealth[enemy]);
                    break;
                case EnemyKind.Drone:
                    batch.AddPolygon(position, radius * 1.3f, 3, facing, flash ? palette.Ink : palette.Special);
                    break;
            }
        }

        // With the fuse lit, a ring shows exactly how far the explosion will reach.
        private void DrawExploder(bool isLit, Vector2 position, float radius, float facing, bool flash)
        {
            if (isLit)
            {
                batch.AddPolygon(position, EnemyHazards.BlastRadius, 32, 0f, WithAlpha(palette.Special, 50));
                AddRing(position, EnemyHazards.BlastRadius, 0.05f, palette.Special);
            }

            batch.AddPolygon(position, radius, 12, 0f, flash ? palette.Ink : palette.Special);
            batch.AddPolygon(position, radius * 0.6f, 12, 0f, isLit ? palette.Ink : palette.Paper);
            batch.AddPolygon(position, radius * 0.35f, 3, facing, palette.Special);
        }

        // A square block that wears down: its hollow middle grows as it loses health.
        private void DrawBrute(Vector2 position, float radius, float facing, bool flash, float health)
        {
            batch.AddPolygon(position, radius * 1.35f, 4, facing + (Mathf.PI / 4f), palette.Ink);
            batch.AddPolygon(position, radius * 1.15f, 4, facing + (Mathf.PI / 4f), flash ? palette.Ink : palette.Tough);
            batch.AddPolygon(position, radius * Mathf.Lerp(0.95f, 0.25f, health), 4, facing + (Mathf.PI / 4f), palette.Paper);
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

        // Points at the edge of the screen: hollow where a boss is about to arrive, filled for one
        // that is there but out of view.
        private void DrawBossMarkers(World world, float blend, Vector2 player, Vector2 halfView)
        {
            for (int i = 0; i < world.BossesComing; i++)
            {
                AddMarker(Direction(world.BossBearing(i)), halfView, coming: true);
            }

            float radius = EnemyStats.Radius(EnemyKind.Boss);
            for (int i = 0; i < world.Count; i++)
            {
                if (world.Kinds[i] != EnemyKind.Boss)
                {
                    continue;
                }

                var position = new Vector2(
                    Mathf.Lerp(world.PreviousX[i], world.X[i], blend) - player.x,
                    Mathf.Lerp(world.PreviousY[i], world.Y[i], blend) - player.y);
                if (Mathf.Abs(position.x) > halfView.x + radius || Mathf.Abs(position.y) > halfView.y + radius)
                {
                    AddMarker(position.normalized, halfView, coming: false);
                }
            }
        }

        private void AddMarker(Vector2 direction, Vector2 halfView, bool coming)
        {
            const float size = 0.55f;
            const float inset = 0.8f;
            Rect area = MarkerArea.width > 0f ? MarkerArea : new Rect(-halfView, halfView * 2f);
            float reach = Mathf.Min(
                ((direction.x > 0f ? area.xMax : -area.xMin) - inset) / Mathf.Max(Mathf.Abs(direction.x), 1e-4f),
                ((direction.y > 0f ? area.yMax : -area.yMin) - inset) / Mathf.Max(Mathf.Abs(direction.y), 1e-4f));
            Vector2 position = direction * reach;
            float facing = Mathf.Atan2(direction.y, direction.x);
            batch.AddPolygon(position, size + 0.12f, 3, facing, palette.Ink);
            batch.AddPolygon(position, size, 3, facing, palette.Tough);
            if (coming)
            {
                batch.AddPolygon(position, size * 0.5f, 3, facing, palette.Paper);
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

        private static Vector2 Direction(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

        private static Color32 WithAlpha(Color32 color, byte alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
