using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Saban.Combat;
using Saban.Core;
using Saban.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Saban.Tests
{
    public sealed class FinalLayoutSource : CombatHudSource
    {
        public override bool Visible => true;
        public MatchPhase CurrentPhase = MatchPhase.FinalResults;
        public override MatchPhase Phase => CurrentPhase;
        public override int LocalSlot => 1;
        public override int Round => 6;
        public override double Remaining => 0;
        public override bool CanReturn => true;
        public override string FinalResult => "1,1,6000,1,0;2,2,5000,1,1;3,3,4000,1,2;4,4,3000,1,3;5,5,2000,1,4;6,6,1000,1,5";
        public override IReadOnlyDictionary<int,int> MeritMilli { get; } = new Dictionary<int,int> { [1]=6000,[2]=5000,[3]=4000,[4]=3000,[5]=2000,[6]=1000 };
        public override IReadOnlyList<ObjectiveState> Objectives => System.Array.Empty<ObjectiveState>();
        public override IReadOnlyList<CombatSquad> Selected => System.Array.Empty<CombatSquad>();
        public override OrderResult? LastReply => null;
        public override void Leave() { }
        public override void ReturnToLobby() { }
    }

    public sealed class FinalHudLayoutTests
    {
        static Rect Bounds(RectTransform rect)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x,corners[0].y,corners[2].x,corners[2].y);
        }

        [UnityTest]
        public IEnumerator SixPlayerFinalHasPositiveCardGapAndCompleteRowsAtBothDesktopResolutions()
        {
            // Isolated HUD fixture: do not leave a persistent NGO/bootstrap singleton for other tests.
            var font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Saban/Art/Fonts/DevNetwork Vietnamese.asset");
            var owner = new GameObject("Final layout regression");
            var source = owner.AddComponent<FinalLayoutSource>();
            var hud = owner.AddComponent<NetworkCombatHud>();
            hud.Configure(source,font);
            int originalWidth=Screen.width, originalHeight=Screen.height;
            try
            {
                foreach (int width in new[]{1280,2560})
                {
                    Screen.SetResolution(width,width*9/16,FullScreenMode.Windowed);
                    yield return new WaitForSecondsRealtime(.4f);
                    Canvas.ForceUpdateCanvases();
                    var root=(RectTransform)owner.transform.Find("Network combat HUD");
                    var board=(RectTransform)root.Find("Công trạng");
                    var final=(RectTransform)root.Find("Kết quả trận");
                    var boardBounds=Bounds(board); var finalBounds=Bounds(final);
                    Assert.That(boardBounds.yMin-finalBounds.yMax,Is.GreaterThan(0),$"{width}: card backgrounds require positive gap");
                    Assert.That(boardBounds.Overlaps(finalBounds),Is.False);
                    Assert.That(finalBounds.yMin,Is.GreaterThanOrEqualTo(0));
                    Assert.That(boardBounds.yMax,Is.LessThanOrEqualTo(Screen.height));
                    Assert.That(board.Cast<Transform>().Count(t=>t.name.StartsWith("Phe ") && t.gameObject.activeSelf),Is.EqualTo(6));
                    var text=final.Find("Final placements").GetComponent<TextMeshProUGUI>(); text.ForceMeshUpdate();
                    Assert.That(text.text.Split('\n').Length,Is.EqualTo(6));
                    Assert.That(text.isTextOverflowing,Is.False);
                    Assert.That(text.fontSize,Is.EqualTo(24));
                    text.fontSize = 26.4f; text.ForceMeshUpdate();
                    Assert.That(text.isTextOverflowing, Is.False, "Final placements at 110%");
                    text.fontSize = 24;
                    var actions=Bounds((RectTransform)root.Find("Room actions"));
                    Assert.That(finalBounds.Overlaps(actions),Is.False,"ranking must not cover room buttons");
                    foreach(var row in board.GetComponentsInChildren<TextMeshProUGUI>())
                    { row.ForceMeshUpdate(); Assert.That(row.isTextOverflowing,Is.False,row.text); }
                }
            }
            finally
            {
                Object.Destroy(owner);
                Screen.SetResolution(originalWidth,originalHeight,FullScreenMode.Windowed);
            }
        }
    }
}
