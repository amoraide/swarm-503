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

        private readonly Announcer announcer = new Announcer();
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
        private readonly RestartKeyGuard restartKeys = new RestartKeyGuard();
        private bool isPaused;
        private int lookCode;
        private Look look;
        private bool barShown;
        private bool barInRound;

        /// <summary>Prepares a round. Also used by the editor to render previews.</summary>
        public void Setup(Camera camera, Look look, int stressCount, uint seed)
        {
            view = camera;
            this.stressCount = stressCount;
            input = new PlayerInput();
            worldRenderer = new WorldRenderer();
            hud = new Hud();
            bestSeconds = PlayerPrefs.GetInt(BestKey, 0);
            GetComponent<MeshFilter>().sharedMesh = worldRenderer.Mesh;
            Apply(look);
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
            lookCode = BrowserPage.LookCode;
            Setup(view, Look.FromPage(lookCode), BrowserPage.StressCount(), NewSeed());
        }

        private void Update()
        {
            input.Read();

            // The tap that closes Settings also reaches the game, sometimes only after it closed.
            bool inSettings = look.SettingsOpen;
            UpdateLook();
            inSettings |= look.SettingsOpen;
            bool wasPaused = isPaused;
            if (!inSettings)
            {
                UpdatePause();
            }

            // Read every frame, so that a key released during the tap delay is seen as released.
            bool restartPressed = restartKeys.Step(PlayerInput.RestartKeyDown, PlayerInput.RestartKeyHeld);
            if (inSettings || isPaused || wasPaused || world.Phase == RoundPhase.Playing)
            {
                // The tap that closes the pause screen must not also pick a card.
                secondsStopped = 0f;
            }
            else
            {
                secondsStopped += Time.unscaledDeltaTime;
                if (secondsStopped >= TapDelaySeconds)
                {
                    HandleStopped(restartPressed);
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

            string said = announcer.Next(world);
            if (said != null)
            {
                BrowserPage.Announce(said);
            }

            ShowBar(isPaused || world.IsOver, isPaused);
            worldRenderer.MarkerArea = MarkerArea();
            Draw();
            hud.Update(world, bestSeconds);
        }

        private Rect MarkerArea()
        {
            var screen = new Vector2(Screen.width, Screen.height);
            Rect region = StatsLayout.SafeRegion();
            Rect button = StatsLayout.Button(region, screen.x, BrowserPage.PixelRatio, look.PageScale);
            Rect clear = StatsLayout.BelowHud(region, button, Mathf.Min(screen.x, screen.y), look.TextScale);
            return StatsLayout.InWorld(clear, screen, halfView);
        }

        private void OnGUI() => hud.Draw(world, isPaused);

        // Settings can change at any time: in the panel, in another tab or on the device.
        private void UpdateLook()
        {
            int code = BrowserPage.LookCode;
            if (code != lookCode)
            {
                lookCode = code;
                Apply(Look.FromPage(code));
            }
        }

        private void Apply(Look newLook)
        {
            look = newLook;
            var palette = new Palette(look);
            view.backgroundColor = palette.Paper;
            worldRenderer.Apply(palette, look.LessMotion);
            hud.Apply(palette, look.TextScale, look.PageScale);
        }

        private void ShowBar(bool shown, bool inRound)
        {
            if (shown != barShown || inRound != barInRound)
            {
                barShown = shown;
                barInRound = inRound;
                BrowserPage.ShowBar(shown, inRound);
            }
        }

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

            bool onButton = input.Tapped && StatsLayout.ButtonTarget(PauseButton()).Contains(TapPoint());
            if (!world.IsOver && (onButton || PlayerInput.PauseKey))
            {
                isPaused = true;
                hud.OpenStats(world);
            }
        }

        private Rect PauseButton() =>
            StatsLayout.Button(StatsLayout.SafeRegion(), Screen.width, BrowserPage.PixelRatio, look.PageScale);

        // Input counts from the bottom of the screen, and the GUI from the top.
        private Vector2 TapPoint() => new Vector2(input.TapPosition.x, Screen.height - input.TapPosition.y);

        // Needs a new tap, because the thumb is usually already down when a round stops.
        private void HandleStopped(bool restartPressed)
        {
            if (world.Phase == RoundPhase.Choosing)
            {
                world.Choose(input.Tapped
                    ? CardLayout.Fit(StatsLayout.SafeRegion(), look.TextScale, CardWords.Of(world.Upgrades), PauseButton())
                        .At(TapPoint(), world.Upgrades.OfferCount)
                    : PlayerInput.NumberKey());
            }
            else if (input.Tapped || restartPressed)
            {
                StartRound(NewSeed());
            }
        }

        private void RecordRound()
        {
            roundRecorded = true;
            restartKeys.Block(PlayerInput.RestartKeyHeld);
            if (stressCount == 0)
            {
                BrowserPage.RoundOver(world.Elapsed, world.Kills);
            }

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
