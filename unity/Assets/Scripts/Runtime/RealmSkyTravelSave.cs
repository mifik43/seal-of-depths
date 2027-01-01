using static SealUnity.RealmSkyTravelLayout;
namespace SealUnity {
 public static class RealmSkyTravelSave {
  public const int OriginalVersion=1,QaVersion=2;
  static readonly RealmSkyTravelLayout original=new RealmSkyTravelLayout(false),qa=new RealmSkyTravelLayout(true);
  public static int Version(RealmSkyTravelLayout layout)=>layout.QaRadii?QaVersion:OriginalVersion;
  public static bool Valid(int area,int version,float x,float y,float z){
   if(version==0)return x==0&&y==0&&z==0;
   if(!Applies(area))return false;
   var p=new Point(x,y,z);
   return version==OriginalVersion?original.Checkpoint(area,p):version==QaVersion&&qa.Checkpoint(area,p);
  }
  public static bool SameLayout(RealmSkyTravelLayout layout,int version)=>Version(layout)==version;
 }
}
