using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Saban.UI
{
    public sealed partial class SupplyBoardScreen
    {
        private IEnumerator MeasureCutawayPerformance()
        {
            if(boardWorld==null||session.View.Players.Length!=6)yield break;
            int originalFps=Application.targetFrameRate,originalSync=QualitySettings.vSyncCount;
            int originalQuality=QualitySettings.GetQualityLevel();
            var qualityNames=QualitySettings.names;
            int medium=System.Array.FindIndex(qualityNames,n=>n.ToLowerInvariant()=="medium");
            var points=new[]{1,29,31,45,59,14};
            var samples=new List<float>(18000);
            try{
                if(medium>=0)QualitySettings.SetQualityLevel(medium,true);
                QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
                boardWorld.ProofBoardView(points[0],session.View.Round);
                yield return new WaitForSecondsRealtime(7);
                double start=Time.realtimeSinceStartupAsDouble,previous=start;
                int previousPoint=0;
                while(Time.realtimeSinceStartupAsDouble-start<120){
                    yield return null;
                    double now=Time.realtimeSinceStartupAsDouble;
                    float ms=(float)((now-previous)*1000);
                    if(ms>0&&!float.IsNaN(ms)&&!float.IsInfinity(ms))samples.Add(ms);
                    previous=now;
                    int point=Mathf.Min(points.Length-1,(int)((now-start)/20));
                    if(point!=previousPoint){
                        boardWorld.ProofBoardView(points[point],session.View.Round);
                        previousPoint=point;
                    }
                }
                if(samples.Count<2)yield break;
                samples.Sort();
                float med=samples[samples.Count/2],p95=samples[Mathf.Clamp(Mathf.CeilToInt(.95f*samples.Count)-1,0,samples.Count-1)];
                string quality=qualityNames.Length>0?qualityNames[QualitySettings.GetQualityLevel()]:"default";
                Debug.Log($"[Cutaway PERF] {Screen.width}x{Screen.height} {quality} 6 seats frames={samples.Count} median={med:F2}ms p95={p95:F2}ms target={p95<=16.7f} GPU={SystemInfo.graphicsDeviceName}");
            }finally{
                if(medium>=0)QualitySettings.SetQualityLevel(originalQuality,true);
                QualitySettings.vSyncCount=originalSync;Application.targetFrameRate=originalFps;
            }
        }
    }
}
