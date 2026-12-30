using System;

namespace SealUnity
{
    // Deterministic two-channel 3D cumulus density atlas. R/G are two
    // independent original shapes; B/A hold precomputed sun-side light.
    // All volumes share one small linear texture.
    // No environmental simulation, gameplay state or per-frame CPU noise.
    public static class RealmCloudField
    {
        public const int Width=48,Height=24,Depth=24;
        public const float HalfX=9.0f,HalfY=4.1f,HalfZ=4.5f;
        public const int Bytes=Width*Height*Depth*4;
        public static int Steps(int quality)=>quality<=0?6:quality==1?9:12;
        public static int Count(int quality)=>quality<=0?2:quality==1?3:5;
        // Conservative bound in full-screen texture lookup equivalents.
        // One cloud may fill the frame in flight, but the other clouds lose
        // samples or are omitted instead of multiplying fill rate.
        public static float Budget(int quality)=>quality<=0?6:quality==1?8:10;
        public static int Affordable(int quality,float area,float remaining){
            if(area<=.00001f||area>1||remaining<=0)return 0;
            int steps=Math.Min(Steps(quality),(int)Math.Floor(Math.Max(0,remaining)/area+.000001f));
            return steps>=6?steps:0;
        }
        public static float Fade(float distance)=>1-Smooth(76,106,distance);
        static float Clamp(float x)=>x<0?0:x>1?1:x;
        static float Smooth(float a,float b,float x){float q=Clamp((x-a)/(b-a));return q*q*(3-2*q);}
        static float Lerp(float a,float b,float t)=>a+(b-a)*t;
        static float Union(float a,float b){const float k=.22f;float h=Math.Max(k-Math.Abs(a-b),0)/k;return Math.Max(a,b)+h*h*k*.25f;}
        static float Lobe(float x,float y,float z,float cx,float cy,float cz,float rx,float ry,float rz){
            float a=(x-cx)/rx,b=(y-cy)/ry,c=(z-cz)/rz;
            return 1-(float)Math.Sqrt(a*a+b*b+c*c);
        }
        static float Hash(int x,int y,int z,int seed){
            unchecked {
                uint h=(uint)(x*73856093^y*19349663^z*83492791^seed*297121507);
                h^=h>>16;h*=0x7feb352du;h^=h>>15;h*=0x846ca68bu;h^=h>>16;
                return (h&0xffffffu)/16777215f;
            }
        }
        static float Noise(float x,float y,float z,int seed){
            int a=(int)Math.Floor(x),b=(int)Math.Floor(y),c=(int)Math.Floor(z);
            float u=x-a,v=y-b,w=z-c;u=u*u*(3-2*u);v=v*v*(3-2*v);w=w*w*(3-2*w);
            float low=Lerp(Lerp(Hash(a,b,c,seed),Hash(a+1,b,c,seed),u),Lerp(Hash(a,b+1,c,seed),Hash(a+1,b+1,c,seed),u),v);
            float high=Lerp(Lerp(Hash(a,b,c+1,seed),Hash(a+1,b,c+1,seed),u),Lerp(Hash(a,b+1,c+1,seed),Hash(a+1,b+1,c+1,seed),u),v);
            return Lerp(low,high,w);
        }
        // Coordinates in [-1,1]; zero at every boundary, softly eroded
        // cauliflower towers and a broad gently flatter lower cloud base.
        public static float Density(float x,float y,float z,int variant){
            if(Math.Abs(x)>=1||Math.Abs(y)>=1||Math.Abs(z)>=1)return 0;
            int k=variant==0?0:1;float s=k==0?1:-1;
            float d=Lobe(x,y,z,0,-.27f,0,.68f,.40f,.60f);
            d=Union(d,Lobe(x,y,z,-.48f*s,-.03f,.05f,.31f,.42f,.46f));
            d=Union(d,Lobe(x,y,z,-.24f*s,.32f,-.13f,.29f,.49f,.43f));
            d=Union(d,Lobe(x,y,z,.06f*s,.49f,.08f,.27f,.43f,.38f));
            d=Union(d,Lobe(x,y,z,.41f*s,.18f,-.08f,.30f,.50f,.43f));
            d=Union(d,Lobe(x,y,z,.68f*s,-.10f,.08f,.24f,.32f,.32f));
            d=Union(d,Lobe(x,y,z,-.04f*s,-.07f,.47f,.34f,.33f,.29f));
            d=Union(d,Lobe(x,y,z,-.16f*s,.08f,-.45f,.33f,.40f,.31f));
            d=Union(d,Lobe(x,y,z,.23f*s,.26f,.37f,.23f,.27f,.24f));
            d=Union(d,Lobe(x,y,z,-.64f*s,-.20f,-.14f,.22f,.26f,.29f));
            // Broad base plus small, lacy edge holes rather than a solid
            // corrugated egg. Two octaves, fixed seeds, no external texture.
            float large=Noise(x*4.3f+7,y*3.7f-4,z*4.1f+2,37+k*110);
            float detail=Noise(x*9.1f-3,y*8.4f+5,z*8.8f+9,93+k*21);
            float erosion=(large-.51f)*.32f+(detail-.50f)*.19f;
            float baseLimit=(y+.66f)*2.1f+.10f*(large-.5f);
            float shape=Math.Min(d+erosion,baseLimit);
            float outer=1-Math.Max(Math.Abs(x),Math.Max(Math.Abs(y),Math.Abs(z)));
            return Smooth(-.08f,.20f,shape)*Smooth(0,.13f,outer);
        }
        public static byte[] Build(){
            var rgba=new byte[Bytes];
            for(int z=0;z<Depth;z++)for(int y=0;y<Height;y++)for(int x=0;x<Width;x++){
                int i=((z*Height+y)*Width+x)*4;
                // Endpoint zero means clamp-filtering never exposes a hard box.
                float px=2f*x/(Width-1)-1,py=2f*y/(Height-1)-1,pz=2f*z/(Depth-1)-1;
                rgba[i]=(byte)(255*Density(px,py,pz,0)+.5f);
                rgba[i+1]=(byte)(255*Density(px,py,pz,1)+.5f);
            }
            // Pre-integrate approximate sun-side transmittance in two spare
            // channels. The runtime reads density AND self-shading with the
            // same single trilinear texture lookup per step.
            for(int z=0;z<Depth;z++)for(int y=0;y<Height;y++)for(int x=0;x<Width;x++){
                int i=((z*Height+y)*Width+x)*4;
                for(int c=0;c<2;c++){
                    float optical=0;
                    for(int step=1;step<=6;step++){
                        int sx=x-step/2,sy=y+step,sz=z-step/2;
                        if(sx<0||sy>=Height||sz<0)break;
                        optical+=rgba[((sz*Height+sy)*Width+sx)*4+c]/255f;
                    }
                    rgba[i+c+2]=(byte)(255*Math.Exp(-optical*.42f)+.5);
                }
            }
            return rgba;
        }
    }
}
