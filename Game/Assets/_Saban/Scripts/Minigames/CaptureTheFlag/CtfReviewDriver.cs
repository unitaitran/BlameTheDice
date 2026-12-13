using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Saban.Ctf
{
    /// <summary>
    /// Development check for DevCTF builds, inactive unless started with <c>-saban-ctf-review &lt;folder&gt;</c>.
    /// Feeds scripted directions and button presses through <see cref="LocalCtfSession.Inject(int, Vector2)"/>, the
    /// same validation as the keyboard, captures screenshots and logs PASS or FAIL. It is a test harness, not a bot.
    /// </summary>
    public sealed class CtfReviewDriver : MonoBehaviour
    {
        public const string Argument = "-saban-ctf-review";
        private const float StageTimeout = 15;

        [SerializeField] private LocalCtfSession session;
        private string folder;
        private readonly List<string> failures = new List<string>();
        private readonly List<(int tagger, int carrier, int flag)> tags = new List<(int, int, int)>();
        private readonly List<(int flag, int slot)> deliveries = new List<(int, int)>();

        public void Configure(LocalCtfSession session) => this.session = session;

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, Argument);
            if (index < 0 || index + 1 >= args.Length || session == null)
                return;
            folder = Path.GetFullPath(args[index + 1]);
            session.KeyboardEnabled = false;
            Directory.CreateDirectory(folder);
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            Log($"start: {session.PlayerCount} players, {Screen.width}x{Screen.height}, folder {folder}");
            if (session.PlayerCount < 6)
                Fail("review needs -saban-ctf-players 6");
            yield return Frames(30);
            Watch();
            yield return Capture("01-start");

            // Slots 4 and 5 run simple deliveries in parallel; slots 2 and 3 play out a tag.
            StartCoroutine(Deliver(4, 2, new[] { V(1.4f, 4.2f), V(1.2f, 1.0f), V(.5f, .7f) }, new[] { V(1.4f, 1.0f), V(1.4f, 4.2f) }));
            StartCoroutine(Deliver(5, 1, new[] { V(-5.4f, 1.3f), V(-2.9f, .8f) }, new[] { V(-5.4f, 1.3f) }));

            StartCoroutine(GoTo(3, V(5.7f, 1.2f)));
            yield return GoTo(2, V(5.4f, -1.3f));
            yield return GoTo(2, V(2.6f, -.85f));
            yield return Pickup(2);
            yield return Capture("02-carrying");

            Coroutine carrierHome = StartCoroutine(Walk(2, V(5.4f, -1.3f), Home(2)));
            yield return Chase(3, 2);
            if (carrierHome != null) StopCoroutine(carrierHome);
            session.Inject(2, Vector2.zero);
            yield return Capture("03-tagged");

            CtfFlagView dropped = FlagOf(3);
            if (dropped.State != CtfFlagState.Dropped || PlayerOf(2).CarriedFlag != 0 || !PlayerOf(2).Stunned)
                Fail($"tag did not drop flag 3 and stun slot 2 ({dropped.State})");
            if (session.Inject(2, CtfAction.Pickup))
                Fail("stunned former carrier regrabbed inside one second");

            yield return GoTo(3, dropped.Position, .6f);
            yield return Pickup(3);
            yield return Walk(3, V(5.5f, -1.0f), V(5.6f, 1.5f), Home(3));
            yield return Until(() => deliveries.Any(d => d.slot == 3), "slot 3 delivery");
            yield return Capture("04-delivered");

            // Slot 6 grabs the first flag that is back on its spawn and is still holding it when time runs out.
            yield return Until(() => session.Snapshot.Flags.Any(f => f.State == CtfFlagState.AtSpawn), "a flag back at spawn");
            CtfFlagView spare = session.Snapshot.Flags.First(f => f.State == CtfFlagState.AtSpawn);
            yield return Walk(6, V(-5.3f, -1.4f), V(spare.Position.x - .3f, spare.Position.y - .9f));
            yield return Pickup(6);
            yield return GoTo(6, V(-1.5f, -1.6f));

            Log("waiting for the 60 s round to end");
            yield return Until(() => session.Round.Finished, "round end", 70);
            yield return Frames(5);
            yield return Capture("05-results");
            CheckResult();

            session.Restart();
            yield return Frames(10);
            yield return Capture("06-restarted");
            CtfSnapshot clean = session.Snapshot;
            if (clean.Finished || session.RoundsStarted != 2 ||
                clean.Players.Any(p => p.Score != 0 || p.CarriedFlag != 0) ||
                clean.Flags.Any(f => f.State != CtfFlagState.AtSpawn || f.Carrier != 0))
                Fail("restart did not produce a clean round");

            Log(failures.Count == 0 ? "PASS" : "FAIL: " + string.Join("; ", failures));
            yield return Frames(5);
            Application.Quit(failures.Count == 0 ? 0 : 1);
        }

        private void Watch()
        {
            CtfRound round = session.Round;
            round.Tagged += (tagger, carrier, flag) => tags.Add((tagger, carrier, flag));
            round.Delivered += (flag, slot) => deliveries.Add((flag, slot));
        }

        private void CheckResult()
        {
            var scores = session.Round.Result.ToDictionary(pair => pair.Key.Value, pair => pair.Value);
            var expected = new Dictionary<int, int> { [1] = 0, [2] = 0, [3] = 1, [4] = 1, [5] = 1, [6] = 0 };
            foreach (KeyValuePair<int, int> pair in expected)
                if (!scores.TryGetValue(pair.Key, out int score) || score != pair.Value)
                    Fail($"slot {pair.Key} final {score}, expected {pair.Value}");
            if (PlayerOf(6).CarriedFlag == 0)
                Fail("slot 6 was not carrying at the end");
            int[] ranks = session.Snapshot.Players.Where(p => p.Score == 1).Select(p => p.Rank).Distinct().ToArray();
            if (ranks.Length != 1 || ranks[0] != 1)
                Fail("players with equal flags do not share rank 1");
            if (session.Inject(6, Vector2.right) || session.Inject(1, CtfAction.Pickup))
                Fail("input accepted after the round ended");
            if (tags.Count != 1 || deliveries.Count != 3)
                Fail($"expected 1 tag and 3 deliveries, saw {tags.Count} and {deliveries.Count}");
            Log("final " + string.Join(", ", scores.OrderBy(p => p.Key).Select(p => $"{p.Key}={p.Value}")));
        }

        private IEnumerator Deliver(int slot, int flag, Vector2[] outbound, Vector2[] inbound)
        {
            yield return Walk(slot, outbound);
            yield return Pickup(slot);
            if (PlayerOf(slot).CarriedFlag != flag)
                Fail($"slot {slot} picked flag {PlayerOf(slot).CarriedFlag}, expected {flag}");
            yield return Walk(slot, inbound.Append(Home(slot)).ToArray());
        }

        private IEnumerator Walk(int slot, params Vector2[] points)
        {
            foreach (Vector2 point in points)
                yield return GoTo(slot, point);
        }

        private IEnumerator GoTo(int slot, Vector2 target, float tolerance = .2f)
        {
            float deadline = Time.realtimeSinceStartup + StageTimeout;
            while ((PlayerOf(slot).Position - target).magnitude > tolerance)
            {
                if (Time.realtimeSinceStartup > deadline || session.Round.Finished)
                {
                    Fail($"slot {slot} did not reach {target} from {PlayerOf(slot).Position}");
                    break;
                }
                session.Inject(slot, (target - PlayerOf(slot).Position).normalized);
                yield return null;
            }
            session.Inject(slot, Vector2.zero);
        }

        private IEnumerator Pickup(int slot)
        {
            float deadline = Time.realtimeSinceStartup + 3;
            while (!session.Inject(slot, CtfAction.Pickup))
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    Fail($"slot {slot} could not pick up at {PlayerOf(slot).Position}");
                    yield break;
                }
                yield return null;
            }
            Log($"slot {slot} carries flag {PlayerOf(slot).CarriedFlag}");
        }

        private IEnumerator Chase(int tagger, int carrier)
        {
            float deadline = Time.realtimeSinceStartup + StageTimeout;
            while (tags.Count == 0)
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    Fail($"slot {tagger} could not tag slot {carrier}");
                    yield break;
                }
                Vector2 gap = PlayerOf(carrier).Position - PlayerOf(tagger).Position;
                session.Inject(tagger, gap.normalized);
                if (gap.magnitude < 1.05f)
                    session.Inject(tagger, CtfAction.Tag);
                yield return null;
            }
            session.Inject(tagger, Vector2.zero);
        }

        private IEnumerator Until(Func<bool> condition, string what, float seconds = StageTimeout)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    Fail("timed out waiting for " + what);
                    yield break;
                }
                yield return null;
            }
        }

        private IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return Frames(2);
            Log("captured " + name);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
                yield return null;
        }

        private CtfPlayerView PlayerOf(int slot) => session.Snapshot.Players.First(p => p.Slot == slot);
        private CtfFlagView FlagOf(int id) => session.Snapshot.Flags.First(f => f.Id == id);
        private static Vector2 Home(int slot) => CtfArena.Home(slot);
        private static Vector2 V(float x, float y) => new Vector2(x, y);

        private void Fail(string message)
        {
            failures.Add(message);
            Log("problem: " + message);
        }

        private static void Log(string message) => Debug.Log("[Saban CTF Review] " + message);
    }
}
