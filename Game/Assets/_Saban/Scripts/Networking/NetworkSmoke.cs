using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using Saban.Core;
using Saban.Presentation;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Saban.Networking
{
    /// <summary>
    /// Headless player diagnostics. Usage: -saban-smoke host PORT PLAYERS | client PORT [IP] | leaver PORT [IP] |
    /// reject PORT [IP] NOTICE. Optional: -saban-name, -saban-identity GUID, -saban-try-start,
    /// -saban-sample-checks, -saban-allow-full, -saban-hold SECONDS, -saban-ctf-checks (with -saban-ctf-seconds on
    /// every process; see <see cref="CtfSmokeScript"/>).
    /// </summary>
    public sealed class NetworkSmoke : MonoBehaviour
    {
        [SerializeField] private NetworkBootstrap source;
        private const float Timeout = 150;
        private string[] args;
        private bool failed;
        private System.Collections.Generic.List<float> qaFrameMs;
        private string qaOutput;
        private float qaWait;
        private Unity.Profiling.ProfilerRecorder qaGc;
        private long qaMaxGc;
        private int qaGcFrames;

        private void Update()
        {
            if (qaFrameMs == null || source.Combat?.Field?.Running != true ||
                source.Snapshot.Phase != MatchPhase.Battle)
            {
                qaWait = 0;
                return;
            }
            qaWait += Time.unscaledDeltaTime;
            if (qaWait < 2 || qaFrameMs.Count >= 30000) return;
            float value = Time.unscaledDeltaTime * 1000f;
            if (float.IsFinite(value) && value > 0) qaFrameMs.Add(value);
            if (qaGc.Valid)
            {
                long allocated = qaGc.LastValue;
                if (allocated > 0) qaGcFrames++;
                qaMaxGc = Math.Max(qaMaxGc, allocated);
            }
        }

        private void OnDestroy()
        {
            if (qaFrameMs == null) return;
            try
            {
                qaFrameMs.Sort();
                if (qaFrameMs.Count == 0) return;
                float Percentile(float p) => qaFrameMs[Mathf.Clamp(Mathf.CeilToInt(p * qaFrameMs.Count) - 1, 0, qaFrameMs.Count - 1)];
                string values = string.Format(CultureInfo.InvariantCulture,
                    "frames,p50_ms,p95_ms,p99_ms,mean_ms,max_gc_bytes_in_frame,frames_with_gc_alloc,width,height,gpu\n" +
                    "{0},{1:F3},{2:F3},{3:F3},{4:F3},{5},{6},{7},{8},\"{9}\"\n",
                    qaFrameMs.Count, Percentile(.5f), Percentile(.95f), Percentile(.99f), qaFrameMs.Average(),
                    qaGc.Valid ? qaMaxGc : -1, qaGc.Valid ? qaGcFrames : -1, Screen.width, Screen.height,
                    SystemInfo.graphicsDeviceName.Replace("\"", "\"\""));
                File.WriteAllText(qaOutput, values);
            }
            catch (Exception ex) { Debug.LogWarning("[Saban QA] cannot save frame metrics: " + ex.Message); }
            finally { qaGc.Dispose(); }
        }

        public void Configure(NetworkBootstrap session) => source = session;

        private IEnumerator Start()
        {
            args = Environment.GetCommandLineArgs();
            int modeArg = Array.IndexOf(args, "-saban-smoke");
            if (modeArg < 0)
                yield break;

            string mode = modeArg + 1 < args.Length ? args[modeArg + 1] : string.Empty;
            qaOutput = Debug.isDebugBuild && mode == "host" &&
                SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null
                ? Option("-saban-qa-frame-log") : null;
            if (!string.IsNullOrEmpty(qaOutput))
            {
                qaFrameMs = new System.Collections.Generic.List<float>(30000);
                qaGc = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory,
                    "GC Allocated In Frame", 1);
            }
            if (modeArg + 2 >= args.Length || !new[] { "host", "client", "leaver", "reject" }.Contains(mode))
            {
                Fail("supply -saban-smoke host|client|leaver|reject PORT ...");
                yield break;
            }

            string captures = Option("-saban-capture");
            if (captures != null)
                StartCoroutine(CaptureCtf(captures));

            string port = args[modeArg + 2];
            if (args.Contains("-saban-rejoin-smoke"))
            {
                yield return RunReconnect(mode == "host", port);
                yield break;
            }
            if (args.Contains("-saban-full-match"))
            {
                yield return new FullMatchSmoke(source, Fail, Pass).Run(mode == "host", port,
                    mode == "host" && modeArg + 3 < args.Length && int.TryParse(args[modeArg + 3], out int count) ? count : 2,
                    Option("-saban-full-capture"));
                yield break;
            }
            string third = modeArg + 3 < args.Length && !args[modeArg + 3].StartsWith("-") ? args[modeArg + 3] : null;
            string fourth = modeArg + 4 < args.Length && !args[modeArg + 4].StartsWith("-") ? args[modeArg + 4] : null;
            string name = Option("-saban-name");
            if (name != null)
                source.DisplayName = name;
            if (Guid.TryParse(Option("-saban-identity"), out Guid identity))
                source.Identity = identity;

            switch (mode)
            {
                case "host":
                    yield return RunHost(port, int.TryParse(third, out int players) ? players : 2);
                    break;
                case "client":
                    yield return RunClient(port, third ?? LanEndpoint.Loopback);
                    break;
                case "leaver":
                    yield return RunLeaver(port, third ?? LanEndpoint.Loopback);
                    break;
                default:
                    if (!Enum.TryParse(fourth ?? third, out LanNotice expected))
                    {
                        Fail("reject mode needs an expected LanNotice");
                        yield break;
                    }

                    yield return RunReject(port, fourth != null ? third : LanEndpoint.Loopback, expected);
                    break;
            }
        }

        private IEnumerator RunReconnect(bool host, string port)
        {
            if (host) source.Host(port); else source.Join("127.0.0.1", port);
            yield return WaitFor(() => source.Snapshot.LocalSlot > 0 && source.Snapshot.HasReconnectToken, "initial stable seat and credential");
            if (failed) yield break;
            int slot = source.Snapshot.LocalSlot;
            source.SetReady(true);
            if (host)
            {
                yield return WaitFor(() => source.Snapshot.CanStartScene && source.Snapshot.PlayerCount == 2, "rejoin demo both ready");
                if (failed) yield break;
                source.StartScene();
            }
            yield return WaitFor(() => source.Snapshot.MatchStarted && source.Snapshot.Round == 1, "rejoin demo match");
            if (failed) yield break;
            string match = source.MatchIdText;
            if (!host)
            {
                for (int i = 1; i <= 3; i++)
                {
                    int count = i;
                    yield return WaitFor(() => source.RejoinedForSmoke >= count, $"resume {i} observed");
                    if (failed) yield break;
                    if (source.Snapshot.LocalSlot != slot || source.MatchIdText != match || !source.MatchInputReady)
                    { Fail($"resume {i} did not keep its slot, match and scene gate"); yield break; }
                    Debug.Log($"[Saban Rejoin Smoke] client resume={i}, slot={slot}, phase={source.Snapshot.Phase}");
                }
                yield return WaitFor(() => source.Snapshot.Status == LanSessionStatus.Idle &&
                    (source.Snapshot.Notice == LanNotice.HostLeft || source.Snapshot.Notice == LanNotice.ReconnectExpired),
                    "client returns to menu after host stop");
                if (!failed) Pass("client three reconnects, same seat, host-left cleanup");
                yield break;
            }
            yield return WaitFor(() => source.Draft.Army != null, "initial authoritative army");
            if (failed) yield break;
            Recruitment army = source.Draft.Army;
            foreach (MatchPhase phase in new[] { MatchPhase.CaptureTheFlag, MatchPhase.Draft, MatchPhase.Battle })
            {
                yield return WaitFor(() => source.Snapshot.Phase == phase &&
                    (phase != MatchPhase.CaptureTheFlag || source.Snapshot.InputEnabled), "rejoin phase " + phase);
                if (failed) yield break;
                if (!source.InterruptPeerForSmoke(2)) { Fail("test guest missing before interruption"); yield break; }
                yield return WaitFor(() => source.Snapshot.Peers.Any(p => p.Slot == 2 && p.State == LobbyPeerState.AwaitingReconnect),
                    "original guest seat reserved");
                if (failed) yield break;
                yield return WaitFor(() => source.Snapshot.Peers.Any(p => p.Slot == 2 && p.State == LobbyPeerState.Connected),
                    "guest reconnected " + phase);
                if (failed) yield break;
                if (source.Snapshot.PlayerCount != 2 || source.MatchIdText != match ||
                    !ReferenceEquals(army, source.Draft.Army))
                { Fail("rejoin changed locked roster or recruitment state"); yield break; }
                Debug.Log($"[Saban Rejoin Smoke] host interrupted={phase}, resumed={source.Snapshot.Phase}, slot=2, roster=2");
            }
            yield return new WaitForSecondsRealtime(2);
            source.Leave();
            yield return WaitFor(() => source.Snapshot.Status == LanSessionStatus.Idle, "host shutdown after reconnect");
            if (!failed) Pass("host reconnects across CTF, Draft and Battle");
        }

        private IEnumerator RunHost(string port, int players)
        {
            source.Host(port);
            yield return WaitFor(() => source.Snapshot.Status == LanSessionStatus.Host && source.Snapshot.LocalSlot == 1,
                "host owns slot 1");
            if (failed)
                yield break;

            yield return WaitFor(() => source.Snapshot.PlayerCount >= 2, "second player");
            if (failed)
                yield break;

            source.StartScene();
            yield return WaitFor(() => source.Snapshot.Notice == LanNotice.StartRejected, "start refused before ready");
            if (failed || source.Snapshot.MatchStarted)
            {
                Fail("match started before everyone was ready");
                yield break;
            }

            source.SetReady(true);
            yield return WaitFor(() => source.Snapshot.CanStartScene && source.Snapshot.PlayerCount == players,
                $"{players} ready players");
            if (failed)
                yield break;

            LogRoster("host lobby");
            if (source.Snapshot.Peers.Select(peer => peer.DisplayName).Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count() != players)
            {
                Fail("display names are not unique");
                yield break;
            }

            yield return new WaitForSecondsRealtime(1);
            source.StartScene();
            if (source.Snapshot.InputEnabled)
            {
                Fail("input activated before load acknowledgement");
                yield break;
            }

            yield return WaitFor(() => source.Snapshot.InputEnabled, "host scene acknowledgement");
            if (failed || !CheckMatch("host", players))
                yield break;

            if (args.Contains("-saban-ctf-checks"))
            {
                yield return NewCtfScript().RunMatch();
                if (failed)
                    yield break;
                // Let every client observe the final results phase before the match closes.
                yield return new WaitForSecondsRealtime(2);
            }
            else if (args.Contains("-saban-combat-checks"))
            {
                yield return new CombatSmokeScript(source, Fail, Option("-saban-combat-capture")).Run();
                if (failed) yield break;
                yield return new WaitForSecondsRealtime(2);
            }
            else
            {
                // Returning mid-run also exercises unloading the arena before the match scene.
                yield return new WaitForSecondsRealtime(float.TryParse(Option("-saban-hold"), NumberStyles.Float,
                    CultureInfo.InvariantCulture, out float hold) ? hold : 2);
            }
            // Returning is refused while an arena is loading, as the button is; wait for it like a player would.
            yield return WaitFor(() => source.Snapshot.CanReturnToLobby, "return to lobby allowed");
            if (failed)
                yield break;
            source.ReturnToLobby();
            yield return WaitFor(() => source.Snapshot.Phase == MatchPhase.Lobby && !source.Snapshot.MatchStarted &&
                source.Snapshot.Peers.All(peer => !peer.Ready) && source.Snapshot.CanToggleReady, "return to lobby");
            if (failed)
                yield break;

            LogRoster("host returned");
            yield return WaitFor(() => source.Snapshot.PlayerCount == 1, "clients leave");
            if (failed)
                yield break;

            source.Leave();
            yield return WaitFor(() => source.Snapshot.Status == LanSessionStatus.Idle, "host shutdown");
            if (failed)
                yield break;

            source.Host(port);
            yield return WaitFor(() => source.Snapshot.Status == LanSessionStatus.Host &&
                source.Snapshot.LocalSlot == 1, "host again on same port");
            if (failed)
                yield break;

            if (FindObjectsByType<NetworkManager>().Length != 1 ||
                source.Snapshot.PlayerCount != 1 || source.Snapshot.Phase != MatchPhase.Lobby ||
                source.Snapshot.MatchStarted || source.Snapshot.LocalReady ||
                SceneManager.GetSceneByName(NetworkBootstrap.MatchScene).isLoaded ||
                SceneManager.GetSceneByName(NetworkBootstrap.ArenaScene).isLoaded || source.Ctf.Running)
            {
                Fail("restart retained network managers or old state");
                yield break;
            }

            source.Leave();
            yield return WaitFor(() => source.Snapshot.Status == LanSessionStatus.Idle, "restarted host shutdown");
            if (!failed)
                Pass("Host lobby, start, return and restart");
        }

        private IEnumerator RunClient(string port, string address)
        {
            source.Join(address, port);
            yield return WaitFor(() => (source.Snapshot.Status == LanSessionStatus.Client && source.Snapshot.LocalSlot > 0)
                || source.Snapshot.Status == LanSessionStatus.Idle, "client assigned slot");
            if (failed)
                yield break;

            if (source.Snapshot.Status == LanSessionStatus.Idle)
            {
                if (args.Contains("-saban-allow-full") && source.Snapshot.Notice == LanNotice.RoomFull)
                    Pass("Concurrent join refused: room full");
                else
                    Fail($"join refused: {source.Snapshot.Notice}");
                yield break;
            }

            yield return WaitFor(() => source.Snapshot.HasReconnectToken, "reconnect token delivery");
            if (failed)
                yield break;

            int own = source.Snapshot.LocalSlot;
            LobbyPeerView self = source.Snapshot.Peers.FirstOrDefault(peer => peer.IsLocal);
            Debug.Log($"[Saban Smoke] client slot={own} name={self.DisplayName} token=received");
            if (args.Contains("-saban-sample-checks"))
            {
                source.SendDiagnosticSample(own, 100, 1);
                yield return WaitFor(() => source.Snapshot.Notice == LanNotice.RequestRejected, "lobby sample rejected");
                if (failed)
                    yield break;
            }

            if (args.Contains("-saban-try-start"))
            {
                source.SendStartRequest();
                yield return WaitFor(() => source.Snapshot.Notice == LanNotice.StartRejected, "client start rejected");
                if (failed)
                    yield break;
            }

            if (args.Contains("-saban-sample-checks"))
            {
                // General 0 is the host's: duplicates are allowed, so the server must accept it.
                source.SelectCharacter(0);
                yield return WaitFor(() => source.Snapshot.Peers.Any(peer => peer.IsLocal && peer.Character == 0),
                    "shared general accepted");
                if (failed)
                    yield break;
                Debug.Log("[Saban Smoke] general shared=accepted");
            }

            source.SetReady(true);
            yield return WaitFor(() => source.Snapshot.LocalReady, "ready acknowledged");
            if (failed)
                yield break;

            yield return WaitFor(() => source.Snapshot.MatchStarted && source.Snapshot.InputEnabled, "match start");
            if (failed || !CheckMatch("client", source.Snapshot.PlayerCount))
                yield break;

            // Step 06 replaces the step 03 sample command in the match with real CTF intents.
            if (args.Contains("-saban-ctf-checks"))
            {
                CtfSmokeScript script = NewCtfScript();
                yield return script.RunMatch();
                if (failed)
                    yield break;
                if (script.LeftMatch)
                {
                    Pass("CTF client scored, then left the match carrying a flag");
                    yield break;
                }
            }

            if (args.Contains("-saban-combat-checks"))
            {
                yield return new CombatSmokeScript(source, Fail, Option("-saban-combat-capture")).Run();
                if (failed) yield break;
            }

            yield return WaitFor(() => source.Snapshot.Phase == MatchPhase.Lobby && !source.Snapshot.MatchStarted &&
                !source.Snapshot.LocalReady && source.Snapshot.CanToggleReady, "client back in lobby, not ready");
            if (failed)
                yield break;

            Debug.Log($"[Saban Smoke] client slot={own} back in lobby ready=False");
            source.Leave();
            yield return WaitFor(() => source.Snapshot.Status == LanSessionStatus.Idle, "client shutdown");
            if (!failed)
                Pass("Client lobby, ready, match and return");
        }

        private IEnumerator RunLeaver(string port, string address)
        {
            source.Join(address, port);
            yield return WaitFor(() => source.Snapshot.Status == LanSessionStatus.Client && source.Snapshot.LocalSlot > 0,
                "leaver assigned slot");
            if (failed)
                yield break;

            Debug.Log($"[Saban Smoke] leaver slot={source.Snapshot.LocalSlot}");
            source.Leave();
            yield return WaitFor(() => source.Snapshot.Status == LanSessionStatus.Idle, "leaver shutdown");
            if (!failed)
                Pass("Leaver freed its lobby slot");
        }

        private IEnumerator RunReject(string port, string address, LanNotice expected)
        {
            source.Join(address, port);
            yield return WaitFor(() => source.Snapshot.Status == LanSessionStatus.Idle ||
                source.Snapshot.LocalSlot > 0, "join outcome");
            if (failed)
                yield break;

            if (source.Snapshot.LocalSlot > 0 || source.Snapshot.Notice != expected)
                Fail($"expected refusal {expected}, got slot={source.Snapshot.LocalSlot} notice={source.Snapshot.Notice}");
            else
                Pass($"Join refused with {expected}");
        }

        /// <summary>Windowed review runs: screenshots of the first CTF run, its results and the final phase.</summary>
        private IEnumerator CaptureCtf(string folder)
        {
            Directory.CreateDirectory(folder);
            yield return new WaitUntil(() => source.Snapshot.Phase == MatchPhase.CaptureTheFlag &&
                source.Snapshot.Round == 1 && source.Snapshot.InputEnabled);
            double start = source.Snapshot.PhaseEndServerTime - CtfSeconds();
            string prefix = Path.Combine(folder, $"slot{source.Snapshot.LocalSlot}-");
            foreach ((double at, string name) in new[] { (.5, "run1-start"), (4.65, "run1-contest"), (5.1, "run1-tag"),
                         (7.5, "run1-live") })
            {
                yield return new WaitUntil(() => source.ServerTime >= start + at);
                ScreenCapture.CaptureScreenshot(prefix + name + ".png");
            }
            yield return new WaitUntil(() => source.Ctf.Latest.Finished);
            yield return new WaitForSecondsRealtime(.8f);
            ScreenCapture.CaptureScreenshot(prefix + "run1-results.png");
            yield return new WaitUntil(() => source.Snapshot.Phase == MatchPhase.Draft && source.Draft.Latest.Active);
            yield return new WaitForSecondsRealtime(1.5f);
            ScreenCapture.CaptureScreenshot(prefix + "draft1-open.png");
            yield return new WaitUntil(() => source.Draft.Latest.Turn >= 3 || source.Snapshot.Phase != MatchPhase.Draft);
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(prefix + "draft1-mid.png");
            yield return new WaitUntil(() => source.Snapshot.Phase == MatchPhase.CaptureTheFlag && source.Snapshot.Round == 2 &&
                source.Snapshot.InputEnabled);
            yield return new WaitForSecondsRealtime(.3f);
            ScreenCapture.CaptureScreenshot(prefix + "run2-start.png");
            yield return new WaitUntil(() => source.Snapshot.Phase == MatchPhase.FinalResults);
            yield return new WaitForSecondsRealtime(.5f);
            ScreenCapture.CaptureScreenshot(prefix + "final.png");
        }

        private double CtfSeconds() =>
            double.TryParse(Option("-saban-ctf-seconds"), NumberStyles.Float, CultureInfo.InvariantCulture,
                out double seconds) && seconds > 0 ? seconds : MatchRules.Mvp.PhaseSeconds(MatchPhase.CaptureTheFlag).Value;

        private CtfSmokeScript NewCtfScript() => new CtfSmokeScript(source, Fail, CtfSeconds());

        private bool CheckMatch(string role, int players)
        {
            LanSessionSnapshot snapshot = source.Snapshot;
            int[] spawns = snapshot.Peers.Select(peer => peer.SpawnPoint).OrderBy(point => point).ToArray();
            int[] pattern = SpawnLayout.Pattern(players).ToArray();
            bool balanced = Enumerable.Range(0, 6).Any(rotation =>
                pattern.Select(point => (point + rotation) % 6).OrderBy(point => point).SequenceEqual(spawns));
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[Saban Smoke] {0} match={1} seed={2} phase={3} round={4} phase-end={5:F6} server-now={6:F6} players={7} roster={8}",
                role, source.MatchIdText, snapshot.MatchSeed, snapshot.Phase, snapshot.Round,
                snapshot.PhaseEndServerTime, source.ServerTime, snapshot.PlayerCount,
                string.Join(",", snapshot.Peers.Select(peer => $"{peer.Slot}:{peer.DisplayName}@{peer.SpawnPoint}"))));
            if (snapshot.PlayerCount != players || !balanced || snapshot.MatchCode.Length != 8)
            {
                Fail("roster, spawn set or match id is wrong");
                return false;
            }

            return true;
        }

        private void LogRoster(string label)
        {
            Debug.Log($"[Saban Smoke] {label} roster=" + string.Join(",", source.Snapshot.Peers.Select(peer =>
                $"{peer.Slot}:{peer.DisplayName}:{(peer.Ready ? "ready" : "waiting")}")));
        }

        private string Option(string name)
        {
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }

        private IEnumerator WaitFor(Func<bool> predicate, string label)
        {
            float end = Time.realtimeSinceStartup + Timeout;
            while (!predicate() && Time.realtimeSinceStartup < end)
                yield return null;

            if (!predicate())
                Fail(label);
        }

        private static void Pass(string message)
        {
            Debug.Log("[Saban Smoke] PASS " + message);
            Application.Quit(0);
        }

        private void Fail(string message)
        {
            failed = true;
            Debug.LogError("[Saban Smoke] FAIL " + message);
            Application.Quit(1);
        }
    }
}
