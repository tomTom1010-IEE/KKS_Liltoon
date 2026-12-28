using System.Collections;
using UnityEngine;

public sealed partial class Series
{
    IEnumerator Queues()
    {
        // KK's SetRenderQueue_Custom uses 2801..03 (foreground) or 2901..03
        // (regular) and the base bo_hair_f_00 front materials use 2850.
        var panel=Panel("eye writer",new Vector3(-.96f,0,1.1f),1.92f,4);
        var writer=Plate(gradient,2801);
        F(writer,"_StencilRef",2);F(writer,"_StencilPass",2);F(writer,"_StencilComp",8);
        panel.sharedMaterial=writer;
        var hair=MaterialFor(Front);
        tests.WriteLine("DATA\tfront preset "+hair.renderQueue);
#if UNITY_2019_1_OR_NEWER
        Expect(hair.renderQueue==2475,"KKS front queue");
#else
        Expect(hair.renderQueue==2850,"KK front queue");
#endif
        Expect(library["lilToonKKSHair"].renderQueue==2475,"ordinary hair queue");
        T(hair,"_MainTex",Texture2D.whiteTexture);
        foreach(int queue in new[]{2475,2850,2950}){
            hair.renderQueue=queue;
            foreach(int eyes in new[]{2801,2901}){
                writer.renderQueue=eyes;
                string id="q"+queue+"eyes"+eyes;
                bool shouldMix=queue>eyes;
                F(hair,"_KKSFrontHairOpacity",0);
                var zero=Snap(hair,id+"_zero",empty,true);
                F(hair,"_KKSFrontHairOpacity",1);
                var one=Snap(hair,id+"_one",zero,shouldMix);
                F(hair,"_KKSFrontHairOpacity",.35f);
                var mid=Snap(hair,id+"_mid",one,shouldMix);
                float left=Delta(one,zero,0,126),right=Delta(one,zero,130,N);
                float half=Delta(mid,zero,0,126);
                Expect(right<.0001f && (shouldMix?left>.005f && half>.001f && half<.94f*left:left<.0001f && half<.0001f),
                    id+" L/R/mix "+left+" "+right+" "+half);
            }
            yield return null;
        }
        Drop(hair);Destroy(panel.gameObject);Destroy(writer);
    }
}
