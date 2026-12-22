using System;
using Swarm.Simulation;
using UnityEngine;

namespace Swarm.Game
{
    /// <summary>
    /// The only component in the scene. Each frame it reads input, runs the simulation in fixed
    /// steps, then draws.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class GameRunner : MonoBehaviour
    {
        private const float StepSeconds = 1f / 60f;

        // After a pause, such as a hidden tab, drop the lost time instead of rushing through it.
        private const float MaxFrameSeconds = 0.1f;

        // Ignores taps for a moment after the screen changes, so nothing is picked by accident.
        private const float TapDelaySeconds = 0.35f;
        private const float HalfShortSide = 7f;
        private const string BestKey = "best-seconds";

        [SerializeField]
        private Camera view;

        private PlayerInput input;
        private WorldRenderer worldRenderer;
        private Hud hud;
        private World world;
        private Vector2 halfView;
        private float unspentSeconds;
        private int stressCount;
        private int bestSeconds;
        private bool roundRecorded;
        private float secondsStopped;
        private bool isPaused;

        /// <summary>Prepares a round. Also used by the editor to render previews.</summary>
        public void Setup(Camera camera, Palette palette, int stressCount, uint seed)
        {
            view = camera;
            view.backgroundColor = palette.Paper;
            this.stressCount = stressCount;
            input = new PlayerInput();
            worldRenderer = new WorldRenderer(palette);
            hud = new Hud(palette);
            bestSeconds = PlayerPrefs.GetInt(BestKey, 0);
            GetComponent<MeshFilter>().sharedMesh = worldRenderer.Mesh;
            StartRound(seed);
        }

        /// <summary>Shows the same distance along the short side of every screen.</summary>
        public void FitView(int width, int height)
        {
            float aspect = Mathf.Max(1, width) / (float)Mathf.Max(1, height);
            halfView = aspect >= 1f
                ? new Vector2(HalfShortSide * aspect, HalfShortSide)
                : new Vector2(HalfShortSide, HalfShortSide / aspect);
            view.orthographicSize = halfView.y;
            world.SpawnRadius = halfView.magnitude + 1f;
        }

        /// <summary>Runs as many fixed steps as fit in the time given.</summary>
        public void Advance(float seconds, Vector2 move)
        {
            unspentSeconds += seconds;
            while (unspentSeconds >= StepSeconds && world.Phase == RoundPhase.Playing)
            {
                world.Step(StepSeconds, move.x, move.y);
                unspentSeconds -= StepSeconds;
            }

            if (world.Phase != RoundPhase.Playing)
            {
                unspentSeconds = 0f;
            }
        }

        public void Draw()
        {
            bool playing = world.Phase == RoundPhase.Playing;
            float blend = playing ? unspentSeconds / StepSeconds : 1f;
            worldRenderer.Draw(world, blend, halfView, playing && !isPaused ? input : null);
        }

        private static uint NewSeed() => (uint)Environment.TickCount;

        private void Awake()
        {
            Palette palette = BrowserPage.PrefersDark ? Palette.Dark : Palette.Light;
            Setup(view, palette, BrowserPage.StressCount(), NewSeed());
        }

        private void Update()
        {
            input.Read();
            bool wasPaused = isPaused;
            UpdatePause();
            if (isPaused || wasPaused || world.Phase == RoundPhase.Playing)
            {
                // The tap that closes the pause screen must not also pick a card.
                secondsStopped = 0f;
            }
            else
            {
                secondsStopped += Time.unscaledDeltaTime;
                if (secondsStopped >= TapDelaySeconds)
                {
                    HandleStopped();
                }
            }

            FitView(Screen.width, Screen.height);
            if (!isPaused)
            {
                Advance(Mathf.Min(Time.unscaledDeltaTime, MaxFrameSeconds), input.Move);
            }

            if (world.IsOver && !roundRecorded)
            {
                RecordRound();
            }

            Draw();
            hud.Update(world, bestSeconds, Time.unscaledDeltaTime);
        }

        private void OnGUI() => hud.Draw(world, isPaused);

        private void StartRound(uint seed)
        {
            world = new World(seed, stressCount);
            unspentSeconds = 0f;
            roundRecorded = false;
            secondsStopped = 0f;
        }

        private void UpdatePause()
        {
            if (isPaused)
            {
                isPaused = !input.Tapped && !PlayerInput.PauseKey;
                return;
            }

            // Input counts from the bottom of the screen, and the GUI from the top.
            var tap = new Vector2(input.TapPosition.x, Screen.height - input.TapPosition.y);
            bool onButton = input.Tapped && StatsLayout.Button(StatsLayout.SafeRegion()).Contains(tap);
            if (!world.IsOver && (onButton || PlayerInput.PauseKey))
            {
                isPaused = true;
                hud.OpenStats(world);
            }
        }

        // Needs a new tap, because the thumb is usually already down when a round stops.
        private void HandleStopped()
        {
            if (world.Phase == RoundPhase.Choosing)
            {
                world.Choose(input.Tapped
                    ? UpgradeCards.At(input.TapPosition, world.Upgrades.OfferCount, Screen.width, Screen.height)
                    : PlayerInput.NumberKey());
            }
            else if (input.Tapped)
            {
                StartRound(NewSeed());
            }
        }

        private void RecordRound()
        {
            roundRecorded = true;
            int seconds = (int)world.Elapsed;
            if (seconds > bestSeconds)
            {
                bestSeconds = seconds;
                PlayerPrefs.SetInt(BestKey, bestSeconds);

                // Browsers rarely tell a page that it is closing, so save now.
                PlayerPrefs.Save();
            }
        }
    }
}
