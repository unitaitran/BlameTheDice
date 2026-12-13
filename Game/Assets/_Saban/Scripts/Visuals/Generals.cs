using UnityEngine;

namespace Saban.Visuals
{
    public enum GeneralHat { PithHelmet, SteelHelmet, Boonie, HardHat, SoftCap, ConicalHat, Beret, Headscarf, VisorCap, CaptainCap }
    public enum GeneralProp { Flag, Mortar, Binoculars, Shovel, Radio, Bamboo, Rifle, Pack, HobbyHorse, Spyglass }

    public readonly struct General
    {
        public readonly string Name, Role, Motto;
        public readonly GeneralHat Hat;
        public readonly GeneralProp Prop;
        public readonly Color32 Uniform, Trim, Skin, Hair;
        internal readonly int Coat, Scarf, Face, Locks, Sky;

        internal General(string name, string role, string motto, GeneralHat hat, GeneralProp prop,
            int skin, int hair, int coat, int scarf, int sky)
        {
            Name = name;
            Role = role;
            Motto = motto;
            Hat = hat;
            Prop = prop;
            Face = skin;
            Locks = hair;
            Coat = coat;
            Scarf = scarf;
            Sky = sky;
            Skin = ToyMesh.Ink(skin,255);
            Hair = ToyMesh.Ink(hair,255);
            Uniform = ToyMesh.Ink(coat,255);
            Trim = ToyMesh.Ink(scarf,255);
        }
    }

    // Order is the existing wire ID. All differences here are cosmetic.
    public static class Generals
    {
        public static readonly General[] All =
        {
            new General("Bộ binh", "Xung kích", "Tiến lên!", GeneralHat.PithHelmet, GeneralProp.Flag,
                0xffc18d, 0x3a2430, 0x268468, 0xf34437, 0xffd47c),
            new General("Pháo binh", "Hỏa lực", "Bắn trúng đích", GeneralHat.SteelHelmet, GeneralProp.Mortar,
                0xfbb079, 0x593027, 0x997142, 0xff9137, 0x90dfef),
            new General("Trinh sát", "Đi đầu", "Đi trước về sau", GeneralHat.Boonie, GeneralProp.Binoculars,
                0xd88b59, 0x342133, 0x347354, 0xffca39, 0xb1e492),
            new General("Công binh", "Kỹ thuật", "Mở đường", GeneralHat.HardHat, GeneralProp.Shovel,
                0xffc8a1, 0x513036, 0x3677c5, 0xf55d68, 0xfab5bf),
            new General("Thông tin", "Liên lạc", "Tin tới nơi", GeneralHat.SoftCap, GeneralProp.Radio,
                0xfcb77e, 0x723e2a, 0x178c83, 0xf65a39, 0xffdc87),
            new General("Du kích", "Bám rừng", "Rừng là nhà", GeneralHat.ConicalHat, GeneralProp.Bamboo,
                0xe89d69, 0x272339, 0x374d78, 0xe74f39, 0x9fdfd5),
            new General("Xạ thủ", "Bắn tỉa", "Một phát một", GeneralHat.Beret, GeneralProp.Rifle,
                0xffbd86, 0x342233, 0x436757, 0xf4a436, 0xa9c5fa),
            new General("Hậu cần", "Tiếp tế", "No bụng mới đánh", GeneralHat.Headscarf, GeneralProp.Pack,
                0xffc7a4, 0x673327, 0x399b85, 0xea394e, 0xffd9a0),
            new General("Kỵ binh", "Cơ động", "Nhanh như gió", GeneralHat.VisorCap, GeneralProp.HobbyHorse,
                0xf7a971, 0x52272a, 0xbc433a, 0xffbf2f, 0xabe6d4),
            new General("Hải quân", "Đô đốc", "Giữ vững dòng sông", GeneralHat.CaptainCap, GeneralProp.Spyglass,
                0xffbf91, 0x302331, 0x305898, 0xf33d42, 0x94dbfc)
        };

        public static int Count => All.Length;
        public static General Get(int index) => All[((index % All.Length) + All.Length) % All.Length];

        public static Color32 Darker(Color32 c, float factor) =>
            new Color32((byte)Mathf.Min(255,c.r*factor), (byte)Mathf.Min(255,c.g*factor), (byte)Mathf.Min(255,c.b*factor), c.a);

        public static void Place(Transform parent, int index, Vector3 position, Quaternion rotation, float scale, Color32 team)
        {
            var figure = new GeneralFigure(Get(index),parent,true);
            figure.Root.SetLocalPositionAndRotation(position,rotation);
            figure.Root.localScale = Vector3.one * scale;
            var disc = new ToyMesh(12);
            disc.Rod(ToyMesh.Rgb(team),Vector3.zero,Vector3.up*.13f,.61f);
            disc.Emit("Team disc",figure.Root);
        }
    }
}
