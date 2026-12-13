using Saban.Visuals;
using UnityEngine;

namespace Saban.Ctf
{
    /// <summary>One of the three neutral flags. Placement and visibility follow the authoritative flag state.</summary>
    public sealed class CtfFlagModel : MonoBehaviour
    {
        private static readonly Color32 Pole = new Color32(196, 121, 66, 255);
        private static readonly Color32 Cloth = new Color32(255, 243, 206, 255);
        private static readonly Color32[] Stripes =
        {
            new Color32(243, 69, 54, 255), new Color32(255, 193, 49, 255), new Color32(23, 140, 131, 255)
        };

        [SerializeField] private Transform model;
        [SerializeField] private Transform cloth;

        public int Id { get; private set; }
        public CtfFlagState State { get; private set; }

        public void Bind(int id)
        {
            Id = id;
            name = $"Flag {id}";
            for (int i = model.childCount - 1; i >= 0; i--)
                if (model.GetChild(i) != cloth)
                    Destroy(model.GetChild(i).gameObject);
            for (int i = cloth.childCount - 1; i >= 0; i--)
                Destroy(cloth.GetChild(i).gameObject);

            var pole = new MeshBuilder();
            pole.Cylinder(Pole, Vector3.zero, .035f, 1.05f, 6);
            pole.Sphere(Stripes[(id - 1) % Stripes.Length], new Vector3(0, 1.07f, 0), .06f);
            pole.Emit("Pole", model);

            var fabric = new MeshBuilder();
            fabric.Box(Cloth, new Vector3(.25f, 0, 0), new Vector3(.46f, .3f, .025f));
            fabric.Box(Stripes[(id - 1) % Stripes.Length], new Vector3(.25f, 0, 0), new Vector3(.47f, .09f, .035f));
            fabric.Emit("Cloth", cloth);
        }

        public void Apply(CtfFlagView view, Transform carrier, float time)
        {
            State = view.State;
            bool visible = view.State != CtfFlagState.Respawning;
            if (model.gameObject.activeSelf != visible)
                model.gameObject.SetActive(visible);
            if (!visible)
                return;

            cloth.localRotation = Quaternion.Euler(0, Mathf.Sin(time * 5 + Id) * 14, 0);
            switch (view.State)
            {
                case CtfFlagState.Carried when carrier != null:
                    transform.SetPositionAndRotation(carrier.position, carrier.rotation * Quaternion.Euler(0, 0, -8));
                    model.localPosition = Vector3.zero;
                    model.localScale = Vector3.one * 1.25f;
                    break;
                case CtfFlagState.Dropped:
                    transform.SetLocalPositionAndRotation(new Vector3(view.Position.x, 0, view.Position.y),
                        Quaternion.Euler(0, Id * 70, 28));
                    model.localPosition = Vector3.zero;
                    model.localScale = Vector3.one * (1.4f + Mathf.Abs(Mathf.Sin(time * 6)) * .12f);
                    break;
                default:
                    transform.SetLocalPositionAndRotation(new Vector3(view.Position.x, 0, view.Position.y),
                        Quaternion.Euler(0, time * 40 + Id * 120, 0));
                    model.localPosition = new Vector3(0, .12f + Mathf.Sin(time * 2.4f + Id) * .05f, 0);
                    model.localScale = Vector3.one * 1.5f;
                    break;
            }
        }
    }
}
