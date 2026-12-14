// Fictional civilian exhibition. Coarse walk centers, not a real site's geometry.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BlameTheDice.Design.CuChi
{
    public enum District { Garden, Courtyard, GalleryEast, GalleryWest }
    public enum Kind { Floor, Start, Display, Curator }
    [Flags] public enum Card { None = 0, Garden = 1, Craft = 2, Everyday = 4 }

    public struct Point
    {
        public readonly float X, Y, Z;
        public Point(float x, float y, float z) { X = x; Y = y; Z = z; }
    }

    public sealed class Node
    {
        public readonly int Id;
        public readonly District District;
        public readonly Kind Kind;
        public readonly Card Collection;
        public readonly Point Center;

        internal Node(int id, District district, Kind kind, Card collection, Point center)
        { Id = id; District = district; Kind = kind; Collection = collection; Center = center; }
    }

    public sealed class Link
    {
        public readonly int From, To;
        public readonly bool IsOptional, IsLayerCrossing;
        public const int PipCost = 1;

        internal Link(int from, int to, bool optional, bool crossesLayer)
        { From = from; To = to; IsOptional = optional; IsLayerCrossing = crossesLayer; }
    }

    public static class CuChiBoardDraft
    {
        public const string MapId = "cu_chi_lamplight";
        public const int NodeCount = 60;
        public const int RecommendedRoundCount = 9;
        public const Card CompleteSet = Card.Garden | Card.Craft | Card.Everyday;
        public static readonly ReadOnlyCollection<int> Starts =
            Array.AsReadOnly(new[] { 0, 30, 15, 45, 10, 25 });

        private static readonly int[] Gardens = { 3, 7, 11, 14 };
        private static readonly int[] Crafts = { 16, 19, 23, 29 };
        private static readonly int[] Everyday = { 32, 35, 39, 43 };
        private static readonly int[] Curators = { 46, 49, 54, 58 };
        private static readonly Point[] Centers = {
            new Point(50.5f, -0.4f, 0.0f), // 0
            new Point(51.0f, 0f, 4.1f), // 1
            new Point(50.5f, 0f, 8.3f), // 2
            new Point(48.8f, 0f, 12.2f), // 3
            new Point(46.0f, 0f, 15.8f), // 4
            new Point(42.2f, 0f, 18.8f), // 5
            new Point(37.9f, 0f, 21.2f), // 6
            new Point(33.4f, 0f, 23.1f), // 7
            new Point(29.0f, 0f, 24.8f), // 8
            new Point(24.9f, 0f, 26.4f), // 9
            new Point(21.0f, 0f, 28.0f), // 10
            new Point(17.2f, 0f, 29.8f), // 11
            new Point(13.3f, 0f, 31.5f), // 12
            new Point(9.2f, 0f, 33.1f), // 13
            new Point(4.7f, 0f, 34.3f), // 14
            new Point(0.0f, 0f, 34.8f), // 15
            new Point(-4.7f, 0f, 34.7f), // 16
            new Point(-9.3f, 0f, 33.8f), // 17
            new Point(-13.7f, 0f, 32.5f), // 18
            new Point(-17.9f, 0f, 31.0f), // 19
            new Point(-22.0f, 0f, 29.3f), // 20
            new Point(-26.2f, 0f, 27.7f), // 21
            new Point(-30.5f, 0f, 26.1f), // 22
            new Point(-35.1f, 0f, 24.3f), // 23
            new Point(-39.7f, 0f, 22.2f), // 24
            new Point(-44.0f, 0f, 19.5f), // 25
            new Point(-47.6f, 0f, 16.3f), // 26
            new Point(-50.1f, 0f, 12.5f), // 27
            new Point(-51.4f, 0f, 8.4f), // 28
            new Point(-51.5f, -1f, 4.2f), // 29
            new Point(-50.5f, -2f, 0.0f), // 30
            new Point(-48.8f, -3f, -3.9f), // 31
            new Point(-46.8f, -3f, -7.6f), // 32
            new Point(-44.6f, -3f, -11.2f), // 33
            new Point(-42.5f, -3f, -14.6f), // 34
            new Point(-40.3f, -3f, -17.9f), // 35
            new Point(-37.9f, -3f, -21.2f), // 36
            new Point(-35.0f, -3f, -24.3f), // 37
            new Point(-31.6f, -3f, -27.0f), // 38
            new Point(-27.5f, -3f, -29.1f), // 39
            new Point(-22.9f, -3f, -30.5f), // 40
            new Point(-18.1f, -3f, -31.3f), // 41
            new Point(-13.3f, -3f, -31.5f), // 42
            new Point(-8.7f, -3f, -31.5f), // 43
            new Point(-4.3f, -3f, -31.4f), // 44
            new Point(-0.0f, -3f, -31.4f), // 45
            new Point(4.3f, -3f, -31.7f), // 46
            new Point(8.9f, -3f, -32.2f), // 47
            new Point(13.7f, -3f, -32.5f), // 48
            new Point(18.8f, -3f, -32.5f), // 49
            new Point(23.9f, -3f, -31.9f), // 50
            new Point(28.8f, -3f, -30.5f), // 51
            new Point(33.1f, -3f, -28.3f), // 52
            new Point(36.7f, -3f, -25.4f), // 53
            new Point(39.7f, -3f, -22.2f), // 54
            new Point(42.1f, -3f, -18.7f), // 55
            new Point(44.1f, -3f, -15.1f), // 56
            new Point(45.9f, -3f, -11.5f), // 57
            new Point(47.7f, -3f, -7.8f), // 58
            new Point(49.3f, -1.5f, -4.0f), // 59
        };

        public static readonly ReadOnlyCollection<Node> Nodes = Array.AsReadOnly(MakeNodes());
        public static readonly ReadOnlyCollection<Link> Links = Array.AsReadOnly(MakeLinks());

        public static Card SpotlightForRound(int round)
        {
            if (round <= 0) throw new ArgumentOutOfRangeException("round");
            switch ((round - 1) % 3)
            {
                case 0: return Card.Garden | Card.Craft;
                case 1: return Card.Craft | Card.Everyday;
                default: return Card.Everyday | Card.Garden;
            }
        }

        // Lighting is intentionally not an input to edges.
        public static IEnumerable<Link> GetExits(int id)
        {
            ValidateId(id);
            foreach (Link link in Links)
                if (link.From == id)
                    yield return link;
        }

        // Pure rules; callers must require final landing and one idempotent host token.
        public static Card EligibleNewCard(int id, Card spotlight, Card held)
        {
            ValidateId(id);
            var collection = Nodes[id].Collection;
            return collection & spotlight & ~held;
        }

        public static bool CanShowcase(int id, Card held)
        {
            ValidateId(id);
            return Nodes[id].Kind == Kind.Curator && (held & CompleteSet) == CompleteSet;
        }

        private static void ValidateId(int id)
        {
            if (id < 0 || id >= NodeCount) throw new ArgumentOutOfRangeException("id");
        }

        private static Node[] MakeNodes()
        {
            var result = new Node[NodeCount];
            for (int i = 0; i < result.Length; i++)
            {
                var category = Array.IndexOf(Gardens, i) >= 0 ? Card.Garden :
                               Array.IndexOf(Crafts, i) >= 0 ? Card.Craft :
                               Array.IndexOf(Everyday, i) >= 0 ? Card.Everyday : Card.None;
                var type = Starts.Contains(i) ? Kind.Start :
                           Array.IndexOf(Curators, i) >= 0 ? Kind.Curator :
                           category != Card.None ? Kind.Display : Kind.Floor;
                result[i] = new Node(i, (District)(i / 15), type, category, Centers[i]);
            }
            return result;
        }

        private static Link MakeLink(int from, int to, bool optional)
        { return new Link(from, to, optional, (from < 30) != (to < 30)); }

        private static Link[] MakeLinks()
        {
            var result = new Link[66];
            for (int i = 0; i < NodeCount; i++)
                result[i] = MakeLink(i, (i + 1) % NodeCount, false);
            result[60] = MakeLink(5, 19, true);
            result[61] = MakeLink(12, 35, true);
            result[62] = MakeLink(22, 11, true);
            result[63] = MakeLink(27, 46, true);
            result[64] = MakeLink(37, 54, true);
            result[65] = MakeLink(52, 7, true);
            return result;
        }
    }
}
