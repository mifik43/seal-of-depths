using UnityEngine;
namespace SealUnity
{
    // Original atlas ink/relief. The province elevation is sampled from the
    // exact runtime world; the realm view is a deliberately schematic diagram.
    public static class RealmAtlasRaster
    {
        public const int ProvinceWidth=832,ProvinceHeight=256,RealmWidth=720,RealmHeight=600,LocalSize=320;
        static Color Ink(float r,float g,float b)=>new Color(r,g,b,1);
        static Color32 Pixel(Color c)=>new Color32((byte)Mathf.RoundToInt(Mathf.Clamp01(c.r)*255),(byte)Mathf.RoundToInt(Mathf.Clamp01(c.g)*255),(byte)Mathf.RoundToInt(Mathf.Clamp01(c.b)*255),255);
        static Color Tone(Color c,float b)=>Ink(c.r*b,c.g*b,c.b*b);
        static float Grain(float x,float z)=>.5f+.5f*Mathf.Sin(x*.063f+Mathf.Sin(z*.041f))*Mathf.Cos(z*.092f-x*.035f);
        public static Color32 ProvincePixel(float x,float z)
        {
            float y=RealmOpenWorldLayout.Height(x,z),dx=RealmOpenWorldLayout.Height(x+4,z)-RealmOpenWorldLayout.Height(x-4,z),dz=RealmOpenWorldLayout.Height(x,z+4)-RealmOpenWorldLayout.Height(x,z-4);
            float high=Mathf.InverseLerp(-1,7,y),shade=Mathf.Clamp(1+.26f*(dx-dz),.63f,1.30f),grain=Grain(x,z);
            Color low=Color.Lerp(Ink(.27f,.40f,.25f),Ink(.47f,.56f,.31f),grain),rock=Color.Lerp(Ink(.60f,.52f,.30f),Ink(.80f,.72f,.49f),grain);
            Color color=Tone(Color.Lerp(low,rock,Mathf.SmoothStep(0,1,high)),shade);
            float contour=Mathf.Abs(Mathf.Repeat((y+1)*1.25f,1)-.5f);if(contour>.462f)color=Color.Lerp(color,Ink(.20f,.28f,.18f),.31f);
            // Actual road width and footprint, no fictional lakes/settlements.
            if(Mathf.Abs(z)<=RealmOpenWorldLayout.RoadHalf+1.5f)color=Ink(.38f,.31f,.19f);
            if(Mathf.Abs(z)<=RealmOpenWorldLayout.RoadHalf)color=Ink(.88f,.72f,.43f);
            foreach(var site in RealmOpenWorldLayout.Sites)if(site.Contains(x,z,2)){
                if(site.Area==DemoArea.EarthCapital){ // old province gateway marker, NOT a flat city
                    if(Mathf.Abs(x-site.X)<3&&Mathf.Abs(z+3)<3)color=Ink(.90f,.76f,.48f);
                    break;
                }
                bool inside=site.Contains(x,z);color=inside?Color.Lerp(Ink(.54f,.43f,.27f),Ink(.71f,.58f,.39f),grain):Ink(.30f,.27f,.18f);
                if(inside&&(Mathf.Abs(z)<RealmOpenWorldLayout.RoadHalf||Mathf.Abs(x-site.X)<3||RealmEarthMinorTownLayout.Applies(site.Area)&&RealmEarthMinorTownLayout.OnExtensionRoad(site.Area==DemoArea.SaltFord?0:1,x-site.X,z)))color=Ink(.90f,.76f,.48f);
                break;
            }
            // Border tick and phase are world coordinates: tile seams cannot
            // appear and panning does not shift the texture.
            return Pixel(color);
        }
        public static Color RealmTint(int realm)=>realm==1?Ink(.60f,.75f,.84f):realm==2?Ink(.20f,.57f,.66f):realm==3?Ink(.61f,.39f,.27f):Ink(.53f,.65f,.35f);
        public static Color32 RealmPixel(float x,float z,bool wide=false)
        {
            Color color=Tone(Ink(.125f,.22f,.26f),.92f+.12f*Grain(x,z));
            for(int i=0;i<4;i++){
                Vector2 c=RealmAtlasData.Island(i,wide);float u=(x-c.x)/247f,v=(z-c.y)/169f;
                float angle=Mathf.Atan2(v,u),radius=Mathf.Sqrt(u*u+v*v)+.075f*Mathf.Sin(5*angle+i*1.9f)+.04f*Mathf.Cos(9*angle);
                float elevation=(1-Mathf.Clamp01(radius))*(.45f+.55f*Grain(x+i*31,z));
                if(radius<1.035f){Color tint=RealmTint(i);if(radius>1.0f)return Pixel(Color.Lerp(color,tint,.32f));if(radius>.974f)return Pixel(Ink(.81f,.72f,.49f));
                    float shading=.73f+.51f*elevation+.10f*Mathf.Sin(u*5+v*3+Mathf.Sin(v*8));color=Tone(tint,shading);
                    if(Mathf.Abs(Mathf.Repeat(elevation*10,1)-.5f)>.45f)color=Tone(color,.79f);
                    return Pixel(color);
                }
            }
            // Recognizable parchment inset for the original legacy route;
            // it is not an invented physical landmass between the realms.
            if(z>=(wide?55:35)&&z<=(wide?205:175)&&x>(wide?96:48)&&x<(wide?2304:1152))color=Tone(Ink(.61f,.50f,.31f),.89f+.14f*Grain(x,z));
            return Pixel(color);
        }
        // The new city's map is derived from the exact layout, not the
        // old nine-metre avenue template. Both HUD and atlas share this.
        public static Color32 EarthCapitalPixel(float x,float z){
            Color c=Ink(.51f,.60f,.37f);
            if(Mathf.Abs(z)<RealmEarthCapitalLayout.RiverHalf)c=Ink(.28f,.58f,.72f);
            if(RealmEarthCapitalLayout.OnRoad(x,z))c=Ink(.82f,.72f,.52f);
            foreach(var p in RealmEarthCapitalLayout.Plots)if(p.Contains(x,z)){
                if(p.Kind=="garden")c=Ink(.34f,.58f,.29f);
                else if(p.Kind=="plaza"||p.Kind=="market")c=Ink(.79f,.69f,.49f);
                else if(p.Kind=="portal")c=Ink(.48f,.44f,.67f);
                else if(p.Kind=="landing")c=Ink(.60f,.73f,.78f);
                else if(p.Kind=="reserve"||p.Kind=="residential")c=Ink(.55f,.61f,.48f);
                // The not-yet-authored building plots are outlines, not
                // fictional completed buildings. Real colliders overlay.
                else if(Mathf.Min(Mathf.Abs(Mathf.Abs(x-p.X)-p.Width*.5f),Mathf.Abs(Mathf.Abs(z-p.Z)-p.Depth*.5f))<1.8f)c=Ink(.66f,.50f,.32f);
            }
            // Actual river/wet-dock surface wins over reservation outlines;
            // the four bridge decks and existing timber wharves stay road.
            if(RealmEarthCapitalLayout.WaterAt(x,z))c=Ink(.28f,.58f,.72f);
            else if(RealmEarthCapitalLayout.BridgeAt(x,z)||RealmEarthCapitalLayout.DockAt(x,z))c=Ink(.82f,.72f,.52f);
            if(Mathf.Abs(Mathf.Abs(x)-RealmEarthCapitalLayout.HalfX)<2.2f&&Mathf.Abs(z)<=RealmEarthCapitalLayout.HalfZ&&Mathf.Abs(z)>RealmEarthCapitalLayout.RiverHalf&&Mathf.Abs(z-RealmEarthCapitalLayout.LandGates[x<0?2:3].Z)>9||
                Mathf.Abs(Mathf.Abs(z)-RealmEarthCapitalLayout.HalfZ)<2.2f&&Mathf.Abs(x)<=RealmEarthCapitalLayout.HalfX&&Mathf.Abs(x-RealmEarthCapitalLayout.LandGates[0].X)>10)c=Ink(.29f,.30f,.26f);
            // Actual fountain locations, separate from the darker rift;
            // planned civic sites use small neutral non-interaction dots.
            var nf=RealmEarthCapitalLayout.NorthFountain;var sf=RealmEarthCapitalLayout.SouthFountain;
            if((x-nf.X)*(x-nf.X)+(z-nf.Z)*(z-nf.Z)<=36||(x-sf.X)*(x-sf.X)+(z-sf.Z)*(z-sf.Z)<=36)c=Ink(.28f,.61f,.76f);
            var rift=RealmEarthCapitalLayout.RegionPortals[0];if(Mathf.Abs(x-rift.X)+Mathf.Abs(z-rift.Z)<=8)c=Ink(.18f,.12f,.25f);
            foreach(var q in RealmEarthCapitalLayout.PlannedMarkers){
                float dx=x-q.X,dz=z-q.Z;
                if(q.Id.StartsWith("Кл",System.StringComparison.Ordinal)){if(dx*dx+dz*dz<=4)c=Ink(.28f,.58f,.72f);}
                else if(q.Id.StartsWith("ПЧ",System.StringComparison.Ordinal)){if(Mathf.Abs(dx)<=1.7f&&Mathf.Abs(dz)<=1.7f)c=Ink(.76f,.48f,.25f);}
                else if(dx*dx+dz*dz<=2.25f)c=Ink(.52f,.47f,.40f);
            }
            return Pixel(c);
        }
        public static Color32 LocalPixel(DemoArea area,Kingdom kingdom,float x,float z)
        {
            if(area==DemoArea.EarthCapital)return EarthCapitalPixel(x,z);
            Color c=Color.Lerp(RealmTint((int)kingdom),Ink(.64f,.60f,.44f),.36f);c=Tone(c,.87f+.18f*Grain(x*9,z*9));
            bool capital=(int)area>=(int)DemoArea.EarthCapital&&(int)area<=(int)DemoArea.UndergroundCapital;
            bool town=(int)area>=(int)DemoArea.SaltFord&&(int)area<=(int)DemoArea.HammerGarrison;
            bool region=(int)area>=(int)DemoArea.Crossroads&&(int)area<=(int)DemoArea.RootMines;
            // Existing city/field road widths; no new roads drawn in dungeons.
            bool road=capital&&(Mathf.Abs(x)<4.5f||Mathf.Abs(z)<3.5f)||town&&(Mathf.Abs(x)<3.2f||Mathf.Abs(z-1)<2)||region&&(Mathf.Abs(x)<3.5f||Mathf.Abs(z)<2.3f)||area==DemoArea.Town&&Mathf.Abs(x)<2.4f&&z>=-21&&z<=17||area==DemoArea.Forest&&Mathf.Abs(x)<1.7f&&Mathf.Abs(z)<17.5f;
            if(RealmEarthMinorTownLayout.Applies(area)){
                bool oldRoad=x<=RealmEarthMinorTownLayout.OldEast&&road;
                road=oldRoad||RealmEarthMinorTownLayout.OnExtensionRoad(area==DemoArea.SaltFord?0:1,x,z);
            }
            return Pixel(road?Ink(.82f,.72f,.52f):c);
        }
        public static Color32[] Bake(RealmAtlasMode mode,DemoArea area,Kingdom kingdom,out int width,out int height,bool wide=false)
        {
            Rect domain=mode==RealmAtlasMode.Province?RealmAtlasData.ProvinceDomain:mode==RealmAtlasMode.Realms?(wide?RealmAtlasData.WideRealmsDomain:RealmAtlasData.RealmsDomain):RealmAtlasData.LocalDomain(area);
            width=mode==RealmAtlasMode.Province?ProvinceWidth:mode==RealmAtlasMode.Realms?(wide?960:RealmWidth):LocalSize;height=mode==RealmAtlasMode.Province?ProvinceHeight:mode==RealmAtlasMode.Realms?(wide?320:RealmHeight):LocalSize;
            var pixels=new Color32[width*height];for(int y=0;y<height;y++)for(int x=0;x<width;x++){
                float wx=domain.xMin+(x+.5f)*domain.width/width,wz=domain.yMin+(y+.5f)*domain.height/height;
                pixels[y*width+x]=mode==RealmAtlasMode.Province?ProvincePixel(wx,wz):mode==RealmAtlasMode.Realms?RealmPixel(wx,wz,wide):LocalPixel(area,kingdom,wx,wz);
            }
            // Public landscape features: stamp tiny silhouettes at the exact
            // deterministic TreePositions used by the streamed world, never
            // invented resource/enemy locations or undiscovered loot.
            if(mode==RealmAtlasMode.Province)for(int ix=RealmOpenWorldLayout.MinX/RealmOpenWorldLayout.Cell;ix<RealmOpenWorldLayout.MaxX/RealmOpenWorldLayout.Cell;ix++)
                for(int iz=RealmOpenWorldLayout.MinZ/RealmOpenWorldLayout.Cell;iz<RealmOpenWorldLayout.MaxZ/RealmOpenWorldLayout.Cell;iz++)foreach(var point in RealmLandscapeArt.TreePositions(ix,iz)){
                    int px=Mathf.FloorToInt((point.x-domain.xMin)*width/domain.width),py=Mathf.FloorToInt((point.y-domain.yMin)*height/domain.height);
                    if(px<1||px>=width-1||py<1||py>=height-1)continue;
                    pixels[py*width+px]=Pixel(Ink(.13f,.26f,.19f));pixels[(py+1)*width+px]=Pixel(Ink(.24f,.40f,.25f));pixels[py*width+px+1]=Pixel(Ink(.17f,.31f,.20f));
                }
            return pixels;
        }
    }
}
