using UnityEngine;

namespace Saban.Visuals
{
    public static class SupplyFigures
    {
        private static readonly int[] Looks={7,5,4,2,0,8};
        public static readonly string[] PorterNames={"Khăn đỏ","Nón lá","Mũ mềm","Mũ vải","Mũ cối","Mũ lưỡi trai"};
        public static Transform Create(Transform parent,int i,Color32 tint)=>CreateSkin(parent,new[]{0,1,2,3,0,1}[i],tint);
        public static Transform CreateSkin(Transform parent,int skin,Color32 tint)
        {
            var original=Generals.Get(Looks[Mathf.Clamp(skin,0,Looks.Length-1)]);
            int rgb=(tint.r<<16)|(tint.g<<8)|tint.b;
            var model=new General("Dân công","Tiếp tế","",original.Hat,GeneralProp.Pack,
                original.Face,original.Locks,rgb,0xe1bd83,original.Sky);
            return new GeneralFigure(model,parent,true,boardRig:true).Root;
        }
    }
}

