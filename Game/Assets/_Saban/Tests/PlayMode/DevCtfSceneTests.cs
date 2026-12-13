using System.Collections;
using System.Linq;
using NUnit.Framework;
using Saban.Ctf;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Saban.Tests
{
    /// <summary>Loads the generated DevCTF scene and drives it with a virtual keyboard through its input actions.</summary>
    public sealed class DevCtfSceneTests : InputTestFixture
    {
        [UnityTest]
        public IEnumerator KeyboardDrivesTheLocalStudentAndRestartLeavesACleanRound()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("DevCTF", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var session = Object.FindAnyObjectByType<LocalCtfSession>();
            var arena = Object.FindAnyObjectByType<CtfArenaView>();
            Assert.That(session, Is.Not.Null);
            Assert.That(arena, Is.Not.Null);
            Assert.That(session.Controls, Is.Not.Null);
            Assert.That(Object.FindObjectsByType<Camera>().Single().GetComponent<CtfCameraRig>(),
                Is.Not.Null);
            Assert.That(GameObject.Find("Cướp cờ HUD"), Is.Not.Null, "HUD canvas");
            Assert.That(arena.Avatars.Count, Is.EqualTo(session.PlayerCount));
            Assert.That(arena.Flags.Count, Is.EqualTo(CtfArena.FlagCount));
            Assert.That(session.Snapshot.LocalSlot, Is.EqualTo(1));

            Vector2 start = Local(session).Position;
            Press(keyboard.dKey);
            yield return new WaitForSeconds(.5f);
            Release(keyboard.dKey);
            yield return null;
            Vector2 moved = Local(session).Position;
            Assert.That(moved.x - start.x, Is.GreaterThan(1.2f), "D moves right");
            Assert.That(Mathf.Abs(moved.y - start.y), Is.LessThan(.05f));
            yield return null;
            Vector3 avatar = arena.Avatars[1].transform.position;
            Assert.That(Vector2.Distance(new Vector2(avatar.x, avatar.z), Local(session).Position), Is.LessThan(.2f),
                "the view follows the authoritative position");

            PressAndRelease(keyboard.tabKey);
            yield return null;
            Assert.That(session.Controlled, Is.EqualTo(2));
            Assert.That(session.Snapshot.LocalSlot, Is.EqualTo(2));

            session.Restart();
            yield return null;
            yield return null;
            Assert.That(session.RoundsStarted, Is.EqualTo(2));
            Assert.That(session.Controlled, Is.EqualTo(1));
            Assert.That(session.Snapshot.Finished, Is.False);
            foreach (CtfPlayerView player in session.Snapshot.Players)
            {
                Assert.That(player.Position, Is.EqualTo(CtfArena.Home(player.Slot)));
                Assert.That(player.Score, Is.Zero);
                Assert.That(player.CarriedFlag, Is.Zero);
            }
            Assert.That(session.Snapshot.Flags.All(flag => flag.State == CtfFlagState.AtSpawn), Is.True);
            Assert.That(arena.Avatars.Count, Is.EqualTo(session.PlayerCount));
            Assert.That(arena.Flags.Count, Is.EqualTo(CtfArena.FlagCount));
        }

        private static CtfPlayerView Local(LocalCtfSession session) =>
            session.Snapshot.Players.Single(player => player.Slot == session.Snapshot.LocalSlot);
    }
}
