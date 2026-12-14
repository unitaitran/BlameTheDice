// Reference draft for a fictional Quảng Trị exhibition. No Unity dependencies.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BlameTheDice.Design.QuangTri
{
    public enum District { LanternStreet, BrickGardens, RiverWalk, ExhibitSquare }
    public enum NodeKind { Ordinary, Start, Archive, Exhibit }
    public enum Artifact { None, Photo, Sketch, Postcard }

    public struct Position
    {
        public readonly float X, Y, Z;
        public Position(float x, float y, float z) { X = x; Y = y; Z = z; }
    }

    public sealed class Node
    {
        public readonly int Id;
        public readonly District District;
        public readonly NodeKind Kind;
        public readonly Artifact Artifact;
        public readonly Position Center;

        internal Node(int id, District district, NodeKind kind, Artifact artifact, Position center)
        {
            Id = id; District = district; Kind = kind; Artifact = artifact; Center = center;
        }
    }

    public sealed class Link
    {
        public readonly int From, To;
        public readonly bool IsBranch, ClosesInRain;
        public const int PipCost = 1;

        internal Link(int from, int to, bool isBranch, bool closesInRain)
        {
            From = from; To = to; IsBranch = isBranch; ClosesInRain = closesInRain;
        }

        public bool IsOpen(bool raining) { return !ClosesInRain || !raining; }
    }

    public static class QuangTriBoardDraft
    {
        public const string MapId = "quang_tri_echoes";
        public const int NodeCount = 60;
        public const int RecommendedRoundCount = 8;
        public static readonly ReadOnlyCollection<int> Starts =
            Array.AsReadOnly(new[] { 0, 30, 15, 45, 40, 55 });

        // Loosely fictional world units. River path playable centers are already raised;
        // only the low shortcut approaches are closed during rain. Terrain is not inferred.
        private static readonly Position[] Centers = {
            new Position(49.7f, 2f, 0f), // 0
            new Position(51.7f, 2f, 4.4f), // 1
            new Position(52.5f, 2f, 9f), // 2
            new Position(51.3f, 2f, 13.5f), // 3
            new Position(48.2f, 2f, 17.3f), // 4
            new Position(43.8f, 2f, 20.4f), // 5
            new Position(38.9f, 2f, 22.8f), // 6
            new Position(34.5f, 2f, 25.1f), // 7
            new Position(30.8f, 2f, 27.6f), // 8
            new Position(27.3f, 2f, 30.3f), // 9
            new Position(23.6f, 2f, 33f), // 10
            new Position(19.4f, 2f, 35.1f), // 11
            new Position(14.6f, 2f, 36.1f), // 12
            new Position(9.5f, 2f, 36.2f), // 13
            new Position(4.7f, 2f, 35.7f), // 14
            new Position(0f, 2.6f, 35.4f), // 15
            new Position(-4.7f, 2.6f, 35.8f), // 16
            new Position(-9.7f, 2.6f, 36.8f), // 17
            new Position(-15.2f, 2.6f, 37.9f), // 18
            new Position(-21.1f, 3.2f, 38.2f), // 19
            new Position(-26.6f, 3.2f, 37.1f), // 20
            new Position(-31.1f, 3.2f, 34.6f), // 21
            new Position(-34.6f, 3.2f, 31f), // 22
            new Position(-37.3f, 3.2f, 27.1f), // 23
            new Position(-39.6f, 3.2f, 23.2f), // 24
            new Position(-42.2f, 3.2f, 19.7f), // 25
            new Position(-45f, 3.2f, 16.2f), // 26
            new Position(-47.5f, 3.2f, 12.4f), // 27
            new Position(-48.9f, 3.2f, 8.4f), // 28
            new Position(-48.7f, 3.2f, 4.1f), // 29
            new Position(-47f, 1.3f, 0f), // 30
            new Position(-44.5f, 1.3f, -3.8f), // 31
            new Position(-42.1f, 1.3f, -7.2f), // 32
            new Position(-40.7f, 1.3f, -10.7f), // 33
            new Position(-40.2f, 1.3f, -14.4f), // 34
            new Position(-40f, 1.3f, -18.6f), // 35
            new Position(-39.3f, 1.3f, -23f), // 36
            new Position(-37.3f, 1.3f, -27.1f), // 37
            new Position(-33.9f, 1.3f, -30.4f), // 38
            new Position(-29.5f, 1.3f, -32.8f), // 39
            new Position(-24.7f, 1.3f, -34.5f), // 40
            new Position(-20f, 1.3f, -36.2f), // 41
            new Position(-15.3f, 1.3f, -38f), // 42
            new Position(-10.6f, 1.3f, -40.1f), // 43
            new Position(-5.5f, 1.3f, -41.9f), // 44
            new Position(0f, 1.8f, -42.6f), // 45
            new Position(5.4f, 1.8f, -41.8f), // 46
            new Position(10.4f, 1.8f, -39.5f), // 47
            new Position(14.6f, 1.8f, -36.3f), // 48
            new Position(18.3f, 1.8f, -33.1f), // 49
            new Position(21.8f, 1.8f, -30.5f), // 50
            new Position(25.7f, 1.8f, -28.5f), // 51
            new Position(30.1f, 1.8f, -27f), // 52
            new Position(34.6f, 1.8f, -25.1f), // 53
            new Position(38.6f, 1.8f, -22.6f), // 54
            new Position(41.5f, 1.8f, -19.3f), // 55
            new Position(43.3f, 1.8f, -15.6f), // 56
            new Position(44.5f, 1.8f, -11.7f), // 57
            new Position(45.7f, 1.8f, -7.8f), // 58
            new Position(47.5f, 1.8f, -4f), // 59
        };

        private static readonly int[] Photo = { 2, 7, 11, 14 };
        private static readonly int[] Sketch = { 16, 21, 25, 29 };
        private static readonly int[] Postcard = { 32, 35, 39, 44 };
        private static readonly int[] Exhibit = { 46, 50, 53, 58 };

        public static readonly ReadOnlyCollection<Node> Nodes = Array.AsReadOnly(CreateNodes());
        public static readonly ReadOnlyCollection<Link> Links = Array.AsReadOnly(CreateLinks());

        public static bool IsRainRound(int round)
        {
            if (round <= 0) throw new ArgumentOutOfRangeException("round");
            return round % 3 == 0;
        }

        public static IEnumerable<Link> OpenExits(int from, bool raining)
        {
            if (from < 0 || from >= NodeCount) throw new ArgumentOutOfRangeException("from");
            return FindOpenExits(from, raining);
        }

        private static IEnumerable<Link> FindOpenExits(int from, bool raining)
        {
            foreach (Link link in Links)
                if (link.From == from && link.IsOpen(raining))
                    yield return link;
        }

        private static Node[] CreateNodes()
        {
            var result = new Node[NodeCount];
            for (int i = 0; i < result.Length; i++)
            {
                var art = Array.IndexOf(Photo, i) >= 0 ? Artifact.Photo :
                          Array.IndexOf(Sketch, i) >= 0 ? Artifact.Sketch :
                          Array.IndexOf(Postcard, i) >= 0 ? Artifact.Postcard : Artifact.None;
                var kind = Starts.Contains(i) ? NodeKind.Start :
                           Array.IndexOf(Exhibit, i) >= 0 ? NodeKind.Exhibit :
                           art != Artifact.None ? NodeKind.Archive : NodeKind.Ordinary;
                result[i] = new Node(i, (District)(i / 15), kind, art, Centers[i]);
            }
            return result;
        }

        private static Link[] CreateLinks()
        {
            var links = new Link[NodeCount + 6];
            for (int i = 0; i < NodeCount; i++)
                links[i] = new Link(i, (i + 1) % NodeCount, false, false);
            links[60] = new Link(4, 21, true, false);
            links[61] = new Link(12, 32, true, true);
            links[62] = new Link(24, 46, true, false);
            links[63] = new Link(34, 50, true, true);
            links[64] = new Link(42, 7, true, false);
            links[65] = new Link(54, 25, true, false);
            return links;
        }
    }
}
