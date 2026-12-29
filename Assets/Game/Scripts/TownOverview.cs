using UnityEngine;

public partial class AfterTheRain
{
    Texture2D tinyTown,mapShade;

    // Use the actual models' alpha to cast a soft shadow on the painting.
    // Read only a small mip level before releasing the CPU copy of the atlas.
    static Texture2D ContactLayer(Texture2D source,int level)
    {
        int w=source.width>>level, h=source.height>>level;
        var pixels=source.GetPixels32(level);
        var plane=new int[pixels.Length];
        var temp=new int[plane.Length];
        for(int i=0;i<plane.Length;i++)plane[i]=pixels[i].a;
        for(int j=0;j<4;j++)
        {
            int stride=j%2==0 ? 1:w;
            for(int k=2*w;k<plane.Length-2*w;k++)
                temp[k]=(plane[k-2*stride]+plane[k-stride]*3+plane[k]*4+plane[k+stride]*3+plane[k+2*stride])/12;
            (temp,plane)=(plane,temp);
        }
        for(int k=0;k<plane.Length;k++)
            pixels[k]=new Color32(83,49,9,(byte)(plane[k]*.27f));
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
        tex.SetPixels32(pixels);
        tex.wrapMode=TextureWrapMode.Clamp;
        tex.Apply(false,true);
        return tex;
    }
    readonly Vector2[] pins = new Vector2[6];
    Vector2 pinsFor = Vector2.negativeInfinity;
    // Keep the return target on the canvas even near its corners.
    Vector2 ReturnPin
    {
        get
        {
            var p=MapPosition;
            p.x=Mathf.Clamp(p.x,50,Stage.W-50);
            p.y=Mathf.Clamp(p.y,p.x<385 || p.x>1380?171:54,Stage.H-50);
            return p;
        }
    }

    // The player always keeps priority. Solve once per stop in stable order
    // so that a portrait's tap area and drawing never disagree.
    Vector2 PinAt(int i)
    {
        var here=ReturnPin;
        if(here==pinsFor)return pins[i];
        pinsFor=here;
        for(int j=0;j<pins.Length;j++)
        {
            Vector2 origin=j<4 ? Town.Pins[j] : j==4 ? new Vector2(692,211) : new Vector2(1070,439);
            Vector2 pick=origin;
            for(int trial=0;trial<49;trial++)
            {
                if(trial>0)
                {
                    float a=(trial-1)*Mathf.PI/8;
                    pick=origin+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(57*(1+(trial-1)/16));
                }
                if(pick.y<64 || pick.y<179 && pick.x<390 || Near(pick,here,105))continue;
                bool taken=false;
                for(int k=0;k<j;k++)if(Near(pick,pins[k],118))taken=true;
                if(!taken)break;
            }
            pins[j]=pick;
        }
        return pins[i];
    }

    // Draw the miniature props once using the town's own material. A fixed
    // plan projection registers them to the original Little Town painting.
    void PhotographTown()
    {
        var pieces=town.Miniatures;
        if(!pieces)return;
        var go=new GameObject("Cartography");
        var cam=go.AddComponent<Camera>();
        var previous=RenderTexture.active;
        int multiplier=Application.isMobilePlatform || SystemInfo.maxTextureSize<3344 ? 1:2;
        int w=(int)Stage.W*multiplier,h=(int)Stage.H*multiplier;
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        try
        {
            pieces.SetActive(true);
            cam.enabled=false;
            cam.cullingMask=1<<pieces.layer;
            cam.orthographic=true;
            cam.orthographicSize=Stage.H*.5f;
            cam.nearClipPlane=1;
            cam.farClipPlane=5400;
            cam.allowHDR=false;
            cam.allowMSAA=false;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=Color.clear;
            const float ratio=5.6f/10.5f;
            cam.transform.rotation=Quaternion.Euler(Mathf.Asin(ratio)*Mathf.Rad2Deg,0,0);
            cam.transform.position=Town.XYZ(new Vector2(Stage.W*.5f,Stage.H*.5f/ratio))+cam.transform.rotation*Vector3.back*2600;
            cam.targetTexture=rt;
            cam.Render();
            RenderTexture.active=rt;
            tinyTown=new Texture2D(w,h,TextureFormat.RGBA32,true);
            tinyTown.ReadPixels(new Rect(0,0,w,h),0,0,false);
            tinyTown.wrapMode=TextureWrapMode.Clamp;
            tinyTown.Apply(true,false);
            mapShade=ContactLayer(tinyTown,multiplier);
            tinyTown.Apply(false,true);
        }
        finally
        {
            pieces.SetActive(false);
            cam.targetTexture=null;
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(rt);
            Destroy(go);
        }
    }

    static readonly string[] Calls={"Sheela","Chiku","Baagh","Kumira"};
    GUIStyle townTitle,townTrip;
    void MapGuide()
    {
        townTitle??=Style(29,TextAnchor.MiddleLeft,FontStyle.Bold);
        townTrip??=Style(22,TextAnchor.MiddleLeft,FontStyle.Normal);
        guidance=new Rect(32,28,291,88);
        Panel(guidance,Cream);
        Vector2 c=new(79,72);
        Dot(c,59,Forest);
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.PI/4;
            Dot(c+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*(i%2==0?18:14),i%2==0?9:7,Cream);
        }
        Dot(c,18,Gold);
        Text(new Rect(121,37,187,34),"Mayapur",townTitle,Forest);
        string where=SupperStop==0?"To the garden":SupperStop==1?"Visit Nani":"Visit "+Calls[(int)state.Next];
        Text(new Rect(121,71,159,30),where,townTrip,Ink);
        Line(new Vector2(285,65),new Vector2(292,72),4,Forest);
        Line(new Vector2(285,79),new Vector2(292,72),4,Forest);
    }

    void Cartouche(Vector2 p,int which,bool next)
    {
        float d=next?99:88;
        Dot(p+Vector2.up*6,d+7,new Color(.26f,.13f,.04f,.19f));
        Dot(p,d+6,Cream);
        if(which==5)Portrait(p,Nani,d,next?Gold:Cream);
        else if(which<4)Portrait(p,which,d,next?Gold:Cream);
        else
        {
            Dot(p,d,next?Gold:Cream);
            StopPicture(p,0,d-10);
        }
        if(next)
        {
            Vector2 star=p+new Vector2(34,-37);
            Dot(star,32,Cream);
            Dot(star,26,Gold);
            Spark(star,9,Color.white);
        }
    }
}
