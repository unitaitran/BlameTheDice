using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Saban.Visuals
{
    public sealed class GeneralShowcase : MonoBehaviour
    {
        private readonly RenderTexture[] portraits = new RenderTexture[Generals.Count];
        private readonly GeneralFigure[] figures = new GeneralFigure[Generals.Count];
        private Transform stage, turntable, portraitSeat, disc;
        private Camera stageCamera, portraitCamera;
        private int shownGeneral = -1, shownSlot = -1;
        private float lastPick;
        private static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);

        public RenderTexture Stage { get; private set; }
        public bool PortraitsReady { get; private set; }
        public RenderTexture Portrait(int general) => portraits[((general % portraits.Length) + portraits.Length) % portraits.Length];
        public bool Visible { get => stageCamera.enabled; set => stageCamera.enabled = value; }

        public static GeneralShowcase Create()
        {
            var root = new GameObject("General showcase");
            root.transform.position = V(400,0,0);
            var showcase = root.AddComponent<GeneralShowcase>();
            showcase.Build();
            return showcase;
        }

        private Transform Seat(string title, float x)
        {
            var seat = new GameObject(title).transform;
            seat.SetParent(transform,false);
            seat.localPosition = V(x,0,0);
            seat.localRotation = Quaternion.Euler(0,180,0);
            return seat;
        }

        public void Show(int general, int slot)
        {
            if (general == shownGeneral && slot == shownSlot) return;
            if (shownGeneral >= 0) figures[shownGeneral].Root.gameObject.SetActive(false);
            shownGeneral = general;
            lastPick = Time.unscaledTime;
            var figure = figures[general] ??= new GeneralFigure(Generals.Get(general),turntable,false);
            figure.Root.gameObject.SetActive(true);
            if (shownSlot == slot && disc != null) return;
            shownSlot = slot;
            if (disc != null) Destroy(disc.gameObject);
            var trim = new ToyMesh(32);
            int color = Factions.IsValid(slot) ? ToyMesh.Rgb(Factions.Tint(slot)) : 0x1e9285;
            trim.Rod(color,V(0,-.082f,0),V(0,.036f,0),.853f);
            trim.Star(0xffdb6b,0,-.024f,.855f,.046f);
            disc = trim.Emit("Team ribbon",stage);
        }

        private static RenderTexture Target(string name, int size) =>
            new RenderTexture(size,size,24,RenderTextureFormat.ARGB32)
            { name=name, useMipMap=true, autoGenerateMips=true, filterMode=FilterMode.Trilinear };

        private void Build()
        {
            Stage = Target("General stage",1536);
            stage = Seat("Diorama",0);
            turntable = Seat("Podium",0);
            portraitSeat = Seat("Portrait pose",10);
            for (int i=0;i<portraits.Length;i++) portraits[i] = Target("Portrait "+i,512);
            Backdrop();
            stageCamera = CameraAt("Display camera",Stage,0,1.255f,1.616f,6);
            portraitCamera = CameraAt("Portrait camera",portraits[0],10,1.704f,.984f,3);
            Show(0,0);
            StartCoroutine(TakePortraits());
        }

        private Camera CameraAt(string title,RenderTexture target,float x,float y,float size,float pitch)
        {
            var camera = new GameObject(title).AddComponent<Camera>();
            camera.transform.SetParent(transform,false);
            var r = Quaternion.Euler(pitch,0,0);
            camera.transform.localRotation = r;
            camera.transform.localPosition = V(x,y,0) - r*Vector3.forward*7;
            camera.orthographic = true;
            camera.orthographicSize = size;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.white;
            camera.targetTexture = target;
            camera.nearClipPlane = .2f;
            camera.farClipPlane = 14;
            camera.depth = -10;
            camera.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            return camera;
        }

        private void Backdrop()
        {
            var m = new ToyMesh(24);
            m.Background(0xfff6c4,0x53c7ed,-4);
            void Cloud(float x,float y,float scale)
            {
                m.Puff(0xfffce4,x,y,-3.5f,.52f*scale,.078f*scale,.08f,gloss:0);
                m.Puff(0xfffce4,x-.144f*scale,y+.056f*scale,-3.5f,.183f*scale,.168f*scale,.09f,gloss:0);
                m.Puff(0xfffce4,x+.09f*scale,y+.022f*scale,-3.5f,.176f*scale,.137f*scale,.09f,gloss:0);
            }
            Cloud(-1.226f,1.74f,1.1f);
            Cloud(1.24f,2.059f,.82f);
            Cloud(1.52f,1.16f,.9f);
            m.Puff(0x72c9ad,-1.3f,.014f,-3,.98f,.903f,.25f,gloss:0);
            m.Puff(0x64bd9e,1.124f,-.16f,-2.8f,1.346f,.93f,.26f,gloss:0);
            m.Puff(0xace072,-1.12f,-.327f,-2.32f,1.33f,.89f,.286f,gloss:0);
            m.Puff(0x8ed46a,1.27f,-.422f,-2,1.565f,1.018f,.24f,gloss:0);
            for (int i=-10;i<=10;i++)
            {
                float x = i*.187f;
                float h = .242f+.123f*Mathf.Sin(i*2.14f);
                m.Puff(i%2==0?0x60bc74:0x53b986,x,-.102f,-1.4f,.212f,h,.12f,gloss:0);
                if (i%3!=0) m.Dot(0xfff1a7,x,.048f+.073f*Mathf.Sin(i),-1.06f,.033f,0);
            }
            m.Puff(0x89cf71,0,-.399f,-.1f,3,.359f,3,gloss:0);
            for (int i=0;i<6;i++)
            {
                float x = (i%2==0 ? 1 : -1)*(1.036f+.203f*(i/2));
                float y = -.102f+.043f*Mathf.Sin(i*4.6f), z = .296f+i*.123f;
                m.Curl(0x499d5d,V(x,y,z),V(x-.097f,y+.06f,z),V(x-.124f,y+.142f,z),.039f,.022f);
                m.Curl(0x56b454,V(x,y,z),V(x+.033f,y+.093f,z),V(x+.133f,y+.089f,z),.033f,.027f);
                if (i==0 || i==3 || i==4)
                {
                    for(int j=0;j<5;j++)
                    {
                        float a = 2*Mathf.PI*j/5;
                        m.Dot(0xfff8dc,x+.044f*Mathf.Cos(a),y+.12f+.044f*Mathf.Sin(a),z+.023f,.034f);
                    }
                    m.Dot(0xffb633,x,y+.119f,z+.049f,.034f);
                }
            }
            m.Puff(0x51a871,0,-.085f,.015f,1.208f,.056f,1.19f,gloss:0);
            m.Star(0xfff9c3,-1.125f,2.29f,-1,.114f,4);
            m.Star(0xffffff,-.952f,2.15f,-1,.046f,4);
            m.Star(0xfffecc,1.201f,1.328f,-1,.088f,4);
            m.Star(0xfff9c3,-1.272f,1.11f,-1,.068f,4);
            m.Rod(0x864629,V(0,-.148f,0),V(0,-.064f,0),.881f);
            m.Rod(0xffb23b,V(0,-.097f,0),V(0,-.065f,0),.874f);
            m.Rod(0xffbf5e,V(0,.011f,0),V(0,.06f,0),.871f);
            m.Rod(0xffe4a3,V(0,.051f,0),V(0,.089f,0),.821f);
            m.Puff(0xd49a58,0,.09f,.039f,.551f,.008f,.362f,gloss:0);
            m.Emit("Clouds and foothills",stage);
        }

        private IEnumerator TakePortraits()
        {
            // A separate seat keeps the thumbnail pass from changing the selected model
            // when a host enters immediately. Reuse each pose on later selections.
            var end = new WaitForEndOfFrame();
            for (int i=0;i<portraits.Length;i++)
            {
                General general = Generals.Get(i);
                var figure = new GeneralFigure(general,portraitSeat,false);
                figure.Pose(0,1,true);
                portraitSeat.localRotation = Quaternion.Euler(0,180+(i%2==0?-7:7),0);
                portraitCamera.backgroundColor = ((Color)ToyMesh.Ink(general.Sky,255)).linear;
                portraitCamera.targetTexture = portraits[i];
                yield return end;
                if (figures[i] != null)
                    Destroy(figure.Root.gameObject);
                else
                {
                    figures[i] = figure;
                    figure.Root.SetParent(turntable,false);
                    figure.Root.gameObject.SetActive(false);
                }
            }
            portraitCamera.enabled = false;
            PortraitsReady = true;
        }

        private void Update()
        {
            if (!Visible || shownGeneral < 0) return;
            float t = Time.unscaledTime;
            turntable.localRotation = Quaternion.Euler(0,180+Mathf.Sin(t*.63f)*16,0);
            figures[shownGeneral].Pose(t,t-lastPick,false);
        }

        private void OnDestroy()
        {
            if (stageCamera != null) stageCamera.targetTexture = null;
            if (portraitCamera != null) portraitCamera.targetTexture = null;
            if (Stage != null) Destroy(Stage);
            foreach (var portrait in portraits) if (portrait != null) Destroy(portrait);
        }
    }
}
