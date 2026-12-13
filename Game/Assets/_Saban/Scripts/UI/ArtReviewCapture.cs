#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using Saban.Presentation;
using Saban.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Saban.UI
{
    internal sealed class ArtReviewCapture : MonoBehaviour
    {
        private const string ReviewFlag = "-saban-art-review";
        private const string PortFlag = "-saban-art-port";
        private const string MatchFlag = "-saban-art-match";
        private const string LogPrefix = "[Saban Art Review]";
        private const string NamePreference = "saban.displayName";
        private const int DefaultPort = 17857;

        private string output, port;
        private bool includeMatch;
        private DevNetworkPanel panel;
        private LanSessionSource session;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            string[] args = Environment.GetCommandLineArgs();
            int reviewArg = Array.IndexOf(args, ReviewFlag);
            if (reviewArg < 0)
                return;

            try
            {
                var path = Path.GetFullPath(OptionValue(args, reviewArg, ReviewFlag));
                int portArg = Array.IndexOf(args, PortFlag);
                int selectedPort = DefaultPort;
                if (portArg >= 0)
                    Require(int.TryParse(OptionValue(args, portArg, PortFlag), out selectedPort) &&
                        selectedPort >= 1024 && selectedPort <= ushort.MaxValue, "Use a port from 1024 to 65535.");
                Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "An active graphics device is required.");

                var capture = new GameObject("Art review capture").AddComponent<ArtReviewCapture>();
                capture.output = path;
                capture.port = selectedPort.ToString(CultureInfo.InvariantCulture);
                capture.includeMatch = args.Contains(MatchFlag);
                Application.runInBackground = true;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private static string OptionValue(string[] args, int index, string flag)
        {
            Require(index + 1 < args.Length && !string.IsNullOrWhiteSpace(args[index + 1]) &&
                !args[index + 1].StartsWith("-", StringComparison.Ordinal), $"Provide a value for {flag}.");
            return args[index + 1];
        }

        private IEnumerator Start()
        {
            IEnumerator review = RunReview();
            while (true)
            {
                object next;
                try
                {
                    if (!review.MoveNext())
                        break;
                    next = review.Current;
                }
                catch (Exception error)
                {
                    Fail(error);
                    break;
                }
                yield return next;
            }
        }

        private IEnumerator RunReview()
        {
            panel = FindAnyObjectByType<DevNetworkPanel>();
            session = FindAnyObjectByType<LanSessionSource>();
            var showcase = FindAnyObjectByType<GeneralShowcase>();
            Require(panel != null && session != null && showcase != null, "The DevNetwork UI is unavailable.");
            Directory.CreateDirectory(output);
            Debug.Log($"{LogPrefix} graphics={SystemInfo.graphicsDeviceType} port={port} match={includeMatch}");

            yield return WaitFor(() => showcase.PortraitsReady);
            Require(showcase.PortraitsReady, "Picker portraits were not rendered.");
            yield return new WaitForSecondsRealtime(0.75f);
            yield return new WaitForEndOfFrame();
            SaveScreen("00-home.png");
            Click(FindButton("Tìm phòng"));
            yield return new WaitForEndOfFrame();
            SaveScreen("00-find-room.png");
            Click(FindButton("Quay lại"));
            Click(FindButton("Cài đặt"));
            yield return new WaitForEndOfFrame();
            SaveScreen("00-settings.png");
            Click(FindButton("Đóng"));
            Click(FindButton("Tạo phòng"));
            var portField = panel.GetComponentsInChildren<TMP_InputField>()
                .SingleOrDefault(field => field.contentType == TMP_InputField.ContentType.IntegerNumber);
            Require(portField != null, "The Home port field is unavailable.");
            portField.SetTextWithoutNotify(port);
            yield return new WaitForEndOfFrame();
            SaveScreen("00-create-room.png");
            OpenRoom(FindButton("Mở phòng"));

            yield return WaitFor(() => session.Snapshot.CanToggleReady);
            Require(session.Snapshot.Status == LanSessionStatus.Host && session.Snapshot.LocalSlot == 1 &&
                session.Snapshot.CanToggleReady, $"Host did not enter the lobby ({session.Snapshot.Notice}).");

            // Walk all generals with the ▶ button on the host's own seat.
            for (int step = 0; step < Generals.Count; step++)
            {
                int current = session.Snapshot.Peers.First(peer => peer.IsLocal).Character;
                int general = (current + 1) % Generals.Count;
                General definition = Generals.Get(general);
                Click(FindButton("Next general"));
                yield return WaitFor(() => LocalGeneralIs(general));
                Require(LocalGeneralIs(general), $"The server did not confirm general {general}.");

                yield return new WaitForSecondsRealtime(0.68f);
                yield return new WaitForEndOfFrame();
                SaveScreen($"{general + 1:00}-lobby-{general:00}.png");
                Debug.Log($"{LogPrefix} general={general} name={definition.Name}");
            }

            if (includeMatch)
            {
                Debug.Log($"{LogPrefix} waiting for loopback guest");
                yield return WaitFor(() => session.Snapshot.Peers.Any(peer => !peer.IsHost && peer.Ready));
                Require(session.Snapshot.Peers.Any(peer => !peer.IsHost && peer.Ready), "The loopback guest did not ready up.");
                Click(FindButton("SẴN SÀNG"));
                yield return WaitFor(() => session.Snapshot.CanStartScene);
                Require(session.Snapshot.CanStartScene, "The server did not allow the host to start the match.");
                Click(FindButton("BẮT ĐẦU"));
                yield return WaitFor(() => session.Snapshot.InputEnabled);
                Require(session.Snapshot.MatchStarted && session.Snapshot.InputEnabled, "The match scene was not acknowledged.");
                yield return new WaitForSecondsRealtime(1f);
                yield return new WaitForEndOfFrame();
                SaveScreen("11-match.png");

                Click(FindButton("VỀ PHÒNG CHỜ"));
                yield return WaitFor(() => !session.Snapshot.MatchStarted && session.Snapshot.CanToggleReady);
                Require(!session.Snapshot.MatchStarted && session.Snapshot.CanToggleReady && !session.Snapshot.LocalReady,
                    "The host did not return unready to the lobby.");
                yield return new WaitForEndOfFrame();
                SaveScreen("12-returned-lobby.png");
                yield return WaitFor(() => session.Snapshot.PlayerCount == 1);
                Require(session.Snapshot.PlayerCount == 1, "The loopback guest did not leave.");
            }

            Click(FindButton("Rời phòng"));
            yield return WaitFor(() => session.Snapshot.Status == LanSessionStatus.Idle);
            Require(session.Snapshot.Status == LanSessionStatus.Idle, "The host did not leave the room.");
            Debug.Log($"{LogPrefix} PASS {Screen.width}x{Screen.height} {output}");
            Application.Quit(0);
        }

        private bool LocalGeneralIs(int general) => session.Snapshot.Peers.Any(peer => peer.IsLocal && peer.Character == general);

        private void OpenRoom(Button createRoom)
        {
            // Creating a room saves the name. Restore the previous preference because player instances share it.
            bool hadName = PlayerPrefs.HasKey(NamePreference);
            string oldName = PlayerPrefs.GetString(NamePreference);
            try
            {
                Click(createRoom);
            }
            finally
            {
                if (hadName)
                    PlayerPrefs.SetString(NamePreference, oldName);
                else
                    PlayerPrefs.DeleteKey(NamePreference);
                PlayerPrefs.Save();
            }
        }

        private Button FindButton(string objectName, string label = null)
        {
            Button[] buttons = panel.GetComponentsInChildren<Button>();
            Button found = Array.Find(buttons, button => SameText(button.name, objectName));
            if (found == null)
                found = Array.Find(buttons, button => button.GetComponentsInChildren<TMP_Text>()
                    .Any(text => SameText(text.text, label ?? objectName)));
            Require(found != null, $"The active UI has no '{objectName}' button.");
            return found;
        }

        private static bool SameText(string actual, string expected) =>
            string.Equals(actual.Trim(), expected, StringComparison.OrdinalIgnoreCase);

        private static void Click(Button button)
        {
            Require(button.isActiveAndEnabled && button.IsInteractable(), $"The '{button.name}' button is disabled.");
            button.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
        }

        private static WaitUntil WaitFor(Func<bool> ready)
        {
            float deadline = Time.realtimeSinceStartup + 25;
            return new WaitUntil(() => ready() || Time.realtimeSinceStartup >= deadline);
        }

        private void SaveScreen(string file) => SaveTexture(ScreenCapture.CaptureScreenshotAsTexture(), file);

        private void SaveStage(RenderTexture source, string file)
        {
            Require(source != null && source.IsCreated(), "The general stage texture is unavailable.");
            RenderTexture previous = RenderTexture.active;
            RenderTexture resolved = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            try
            {
                Graphics.Blit(source, resolved);
                RenderTexture.active = resolved;
                var image = new Texture2D(source.width, source.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
                SaveTexture(image, file);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(resolved);
            }
        }

        private void SaveTexture(Texture2D image, string file)
        {
            Require(image != null, $"The renderer returned no data for '{file}'.");
            try
            {
                File.WriteAllBytes(Path.Combine(output, file), image.EncodeToPNG());
            }
            finally
            {
                Destroy(image);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }

        private static void Fail(Exception error)
        {
            Debug.LogError($"{LogPrefix} FAIL {error}");
            Application.Quit(1);
        }
    }
}
#endif
