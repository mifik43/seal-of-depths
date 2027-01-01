using System;
using System.Collections.Generic;
namespace SealUnity {
 // Pure metre data, no Unity dependencies. Private 0.59.6; old protocol unchanged.
 public sealed class RealmSkyTravelLayout {
 public const int LayoutVersion=1;
 public const float LandingOverlap=1.10f,StairMaxRise=.16f,StairMinTread=.29f,RainbowWidth=4.5f,RainbowHeight=6f,RainbowSegment=6f,LowerFlight=-4f,UpperFlight=68f,FallRecoveryY=-9f,GuardHeight=1.16f,GuardThickness=.13f,ArrivalWidth=4f,ArrivalOutward=4f,AreaHysteresis=2f,ActivationBuffer=180f;
 public readonly struct Point {
  public readonly float X,Y,Z;
  public Point(float x,float y,float z){X=x;Y=y;Z=z;}
  public static Point operator+(Point a,Point b)=>new Point(a.X+b.X,a.Y+b.Y,a.Z+b.Z);
  public static Point operator-(Point a,Point b)=>new Point(a.X-b.X,a.Y-b.Y,a.Z-b.Z);
  public static Point operator*(Point a,float k)=>new Point(a.X*k,a.Y*k,a.Z*k);
 }
 public readonly struct Node {
  public readonly int Id; public readonly Point Local;public readonly float Radius;
  public Node(int id,float x,float y,float z,float r){Id=id;Local=new Point(x,y,z);Radius=r;}
 }
 public readonly struct Link {public readonly int A,B;public readonly float Width;public Link(int a,int b,float w){A=a;B=b;Width=w;}}
 public sealed class City {
  public readonly int Index,Area,Arrival;public readonly float OriginX;
  public readonly IReadOnlyList<Node> Nodes;public readonly IReadOnlyList<Link> Links;
  public City(int i,int a,float x,int e,Node[] n,Link[] l){Index=i;Area=a;OriginX=x;Arrival=e;Nodes=Array.AsReadOnly(n);Links=Array.AsReadOnly(l);}
  public Node Get(int id){foreach(var n in Nodes)if(n.Id==id)return n;throw new ArgumentOutOfRangeException(nameof(id));}
  public Point World(Node n)=>n.Local+new Point(OriginX,0,0);
 }
 static City[] Data(bool qa)=>new City[]{
 new City(0,5,6000f,22,new Node[] {
 new Node(24,-117.00000f,0.00000f,-87.20000f,qa?9.00000f:9.00000f),
 new Node(21,-82.50000f,0.00000f,-82.40000f,qa?9.00000f:9.00000f),
 new Node(22,-48.00000f,0.00000f,-85.60000f,qa?14.00000f:14.00000f),
 new Node(9,-18.00000f,0.00000f,-80.80000f,qa?13.00000f:13.00000f),
 new Node(10,16.50000f,0.00000f,-84.00000f,qa?12.00000f:12.00000f),
 new Node(26,51.00000f,0.00000f,-87.20000f,qa?9.00000f:9.00000f),
 new Node(23,81.00000f,0.00000f,-82.40000f,qa?9.00000f:9.00000f),
 new Node(25,115.50000f,0.00000f,-85.60000f,qa?9.00000f:9.00000f),
 new Node(20,-130.50000f,8.00000f,-42.00000f,qa?9.00000f:9.00000f),
 new Node(19,-100.00000f,8.00000f,-45.20000f,qa?9.00000f:9.00000f),
 new Node(16,-74.00000f,8.00000f,-40.40000f,qa?9.00000f:9.00000f),
 new Node(11,-43.50000f,8.00000f,-43.60000f,qa?13.00000f:13.00000f),
 new Node(12,-13.00000f,8.00000f,-38.80000f,qa?11.00000f:11.00000f),
 new Node(13,13.00000f,8.00000f,-42.00000f,qa?11.00000f:11.00000f),
 new Node(14,43.50000f,8.00000f,-45.20000f,qa?9.00000f:9.00000f),
 new Node(15,74.00000f,8.00000f,-40.40000f,qa?9.00000f:9.00000f),
 new Node(17,100.00000f,8.00000f,-43.60000f,qa?9.00000f:9.00000f),
 new Node(18,130.50000f,8.00000f,-38.80000f,qa?9.00000f:9.00000f),
 new Node(38,-129.00000f,16.00000f,3.20000f,qa?9.00000f:9.00000f),
 new Node(36,-103.00000f,16.00000f,0.00000f,qa?9.00000f:9.00000f),
 new Node(35,-72.50000f,16.00000f,-3.20000f,qa?9.00000f:9.00000f),
 new Node(34,-42.00000f,16.00000f,1.60000f,qa?9.00000f:9.00000f),
 new Node(32,-16.00000f,16.00000f,-1.60000f,qa?9.00000f:9.00000f),
 new Node(33,14.50000f,16.00000f,3.20000f,qa?9.00000f:9.00000f),
 new Node(37,45.00000f,16.00000f,0.00000f,qa?9.00000f:9.00000f),
 new Node(39,71.00000f,16.00000f,-3.20000f,qa?9.00000f:9.00000f),
 new Node(40,101.50000f,16.00000f,1.60000f,qa?11.00000f:11.00000f),
 new Node(31,132.00000f,16.00000f,-1.60000f,qa?13.00000f:13.00000f),
 new Node(6,-106.50000f,24.00000f,40.40000f,qa?9.16000f:9.00000f),
 new Node(7,-75.00000f,24.00000f,45.20000f,qa?9.00000f:9.00000f),
 new Node(8,-43.50000f,24.00000f,42.00000f,qa?9.11000f:9.00000f),
 new Node(2,-16.50000f,24.00000f,38.80000f,qa?15.00000f:15.00000f),
 new Node(3,15.00000f,24.00000f,43.60000f,qa?9.00000f:9.00000f),
 new Node(28,46.50000f,24.00000f,40.40000f,qa?9.00000f:9.00000f),
 new Node(29,73.50000f,24.00000f,45.20000f,qa?9.00000f:9.00000f),
 new Node(30,105.00000f,24.00000f,42.00000f,qa?9.00000f:9.00000f),
 new Node(4,-44.00000f,36.00000f,91.60000f,qa?9.16000f:9.00000f),
 new Node(1,0.00000f,36.00000f,88.40000f,qa?21.00000f:21.00000f),
 new Node(5,44.00000f,36.00000f,93.20000f,qa?14.00000f:14.00000f),
 new Node(27,88.00000f,36.00000f,90.00000f,qa?10.00000f:10.00000f),
 },new Link[]{
 new Link(24,21,3.00000f),
 new Link(21,22,3.00000f),
 new Link(22,9,3.00000f),
 new Link(9,10,3.00000f),
 new Link(10,26,3.00000f),
 new Link(26,23,3.00000f),
 new Link(23,25,3.00000f),
 new Link(20,19,3.00000f),
 new Link(19,16,3.00000f),
 new Link(16,11,3.00000f),
 new Link(11,12,3.00000f),
 new Link(12,13,3.00000f),
 new Link(13,14,3.00000f),
 new Link(14,15,3.00000f),
 new Link(15,17,3.00000f),
 new Link(17,18,3.00000f),
 new Link(38,36,3.00000f),
 new Link(36,35,3.00000f),
 new Link(35,34,3.00000f),
 new Link(34,32,3.00000f),
 new Link(32,33,3.00000f),
 new Link(33,37,3.00000f),
 new Link(37,39,3.00000f),
 new Link(39,40,3.00000f),
 new Link(40,31,3.00000f),
 new Link(6,7,3.00000f),
 new Link(7,8,3.00000f),
 new Link(8,2,3.00000f),
 new Link(2,3,3.00000f),
 new Link(3,28,3.00000f),
 new Link(28,29,3.00000f),
 new Link(29,30,3.00000f),
 new Link(4,1,3.00000f),
 new Link(1,5,3.00000f),
 new Link(5,27,3.00000f),
 new Link(21,19,3.00000f),
 new Link(10,12,3.00000f),
 new Link(23,17,3.00000f),
 new Link(19,36,3.00000f),
 new Link(12,32,3.00000f),
 new Link(17,40,3.00000f),
 new Link(36,7,3.00000f),
 new Link(32,3,3.00000f),
 new Link(40,29,3.00000f),
 new Link(7,4,3.00000f),
 new Link(3,5,3.00000f),
 new Link(29,27,3.00000f),
 }),
 new City(1,19,5500f,41,new Node[] {
 new Node(41,-56.50000f,0.00000f,-37.20000f,qa?8.00000f:8.00000f),
 new Node(43,-33.00000f,0.00000f,-32.40000f,qa?6.60000f:6.50000f),
 new Node(50,-9.50000f,0.00000f,-35.60000f,qa?6.50000f:6.50000f),
 new Node(45,9.50000f,0.00000f,-30.80000f,qa?7.29000f:7.00000f),
 new Node(46,33.00000f,0.00000f,-34.00000f,qa?7.32000f:6.50000f),
 new Node(48,56.50000f,0.00000f,-37.20000f,qa?6.50000f:6.50000f),
 new Node(44,-55.00000f,5.00000f,0.00000f,qa?7.48000f:7.00000f),
 new Node(47,-31.50000f,5.00000f,-3.20000f,qa?6.80000f:6.50000f),
 new Node(51,-12.50000f,5.00000f,1.60000f,qa?6.50000f:6.50000f),
 new Node(53,11.00000f,5.00000f,-1.60000f,qa?6.73000f:6.50000f),
 new Node(52,34.50000f,5.00000f,3.20000f,qa?7.17000f:6.50000f),
 new Node(49,53.50000f,5.00000f,0.00000f,qa?8.00000f:8.00000f),
 new Node(58,-53.50000f,10.00000f,37.20000f,qa?7.00000f:7.00000f),
 new Node(57,-34.50000f,10.00000f,34.00000f,qa?7.00000f:7.00000f),
 new Node(42,-11.00000f,10.00000f,30.80000f,qa?7.37000f:6.50000f),
 new Node(54,12.50000f,10.00000f,35.60000f,qa?6.50000f:6.50000f),
 new Node(56,31.50000f,10.00000f,32.40000f,qa?6.50000f:6.50000f),
 new Node(55,55.00000f,10.00000f,37.20000f,qa?8.00000f:8.00000f),
 },new Link[]{
 new Link(41,43,2.50000f),
 new Link(43,50,2.50000f),
 new Link(50,45,2.50000f),
 new Link(45,46,2.50000f),
 new Link(46,48,2.50000f),
 new Link(44,47,2.50000f),
 new Link(47,51,2.50000f),
 new Link(51,53,2.50000f),
 new Link(53,52,2.50000f),
 new Link(52,49,2.50000f),
 new Link(58,57,2.50000f),
 new Link(57,42,2.50000f),
 new Link(42,54,2.50000f),
 new Link(54,56,2.50000f),
 new Link(56,55,2.50000f),
 new Link(43,47,2.50000f),
 new Link(50,51,2.50000f),
 new Link(46,52,2.50000f),
 new Link(47,57,2.50000f),
 new Link(51,42,2.50000f),
 new Link(52,56,2.50000f),
 }),
 new City(2,20,6500f,66,new Node[] {
 new Node(66,-56.50000f,0.00000f,-37.20000f,qa?6.50000f:6.50000f),
 new Node(68,-33.00000f,0.00000f,-32.40000f,qa?6.50000f:6.50000f),
 new Node(65,-9.50000f,0.00000f,-35.60000f,qa?8.00000f:8.00000f),
 new Node(64,9.50000f,0.00000f,-30.80000f,qa?6.50000f:6.50000f),
 new Node(61,33.00000f,0.00000f,-34.00000f,qa?6.50000f:6.50000f),
 new Node(62,56.50000f,0.00000f,-37.20000f,qa?6.50000f:6.50000f),
 new Node(63,-55.00000f,5.00000f,0.00000f,qa?6.50000f:6.50000f),
 new Node(72,-31.50000f,5.00000f,-3.20000f,qa?6.50000f:6.50000f),
 new Node(69,-12.50000f,5.00000f,1.60000f,qa?6.50000f:6.50000f),
 new Node(67,11.00000f,5.00000f,-1.60000f,qa?6.50000f:6.50000f),
 new Node(71,34.50000f,5.00000f,3.20000f,qa?6.50000f:6.50000f),
 new Node(73,53.50000f,5.00000f,0.00000f,qa?6.50000f:6.50000f),
 new Node(59,-53.50000f,10.00000f,37.20000f,qa?6.74000f:6.50000f),
 new Node(60,-34.50000f,10.00000f,34.00000f,qa?8.00000f:8.00000f),
 new Node(74,-11.00000f,10.00000f,30.80000f,qa?8.00000f:8.00000f),
 new Node(75,12.50000f,10.00000f,35.60000f,qa?7.00000f:7.00000f),
 new Node(70,31.50000f,10.00000f,32.40000f,qa?6.50000f:6.50000f),
 new Node(76,55.00000f,10.00000f,37.20000f,qa?8.00000f:8.00000f),
 },new Link[]{
 new Link(66,68,2.50000f),
 new Link(68,65,2.50000f),
 new Link(65,64,2.50000f),
 new Link(64,61,2.50000f),
 new Link(61,62,2.50000f),
 new Link(63,72,2.50000f),
 new Link(72,69,2.50000f),
 new Link(69,67,2.50000f),
 new Link(67,71,2.50000f),
 new Link(71,73,2.50000f),
 new Link(59,60,2.50000f),
 new Link(60,74,2.50000f),
 new Link(74,75,2.50000f),
 new Link(75,70,2.50000f),
 new Link(70,76,2.50000f),
 new Link(68,72,2.50000f),
 new Link(65,69,2.50000f),
 new Link(61,71,2.50000f),
 new Link(72,60,2.50000f),
 new Link(69,74,2.50000f),
 new Link(71,70,2.50000f),
 }), };
 public IReadOnlyList<City> Cities{get;}
 public IReadOnlyList<Path> CityPaths{get;}
 public IReadOnlyList<Path> IntercityPaths{get;}
 public IReadOnlyList<Path> ArrivalPaths{get;}
 public bool QaRadii{get;}
 public RealmSkyTravelLayout(bool qa){
  QaRadii=qa;Cities=Array.AsReadOnly(Data(qa));var links=new List<Path>();var arrivals=new List<Path>();
  foreach(var c in Cities){
   foreach(var e in c.Links)links.Add(LinkPath(c,c.Get(e.A),c,c.Get(e.B),e.Width,false));
   var n=c.Get(c.Arrival);var a=c.World(n);
   arrivals.Add(new Path(c.Index,c.Index,n.Id,n.Id,a+new Point(0,0,-n.Radius+LandingOverlap),a+new Point(0,0,-n.Radius-ArrivalOutward),ArrivalWidth,false,true));
  }
  CityPaths=links.AsReadOnly();ArrivalPaths=arrivals.AsReadOnly();
  IntercityPaths=Array.AsReadOnly(new[]{LinkPath(Cities[1],Cities[1].Get(48),Cities[0],Cities[0].Get(24),RainbowWidth,true),LinkPath(Cities[0],Cities[0].Get(25),Cities[2],Cities[2].Get(66),RainbowWidth,true)});
 }
 public static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
 static bool Finite(Point p)=>Finite(p.X)&&Finite(p.Y)&&Finite(p.Z);
 public static float Clamp(float v,float a,float b)=>Math.Max(a,Math.Min(b,v));
 public static float DistanceXZ(Point a,Point b){float dx=a.X-b.X,dz=a.Z-b.Z;return(float)Math.Sqrt(dx*dx+dz*dz);}
 public static int CityForArea(int a)=>a==5?0:a==19?1:a==20?2:-1;
 public static bool Applies(int a)=>CityForArea(a)>=0;
 public float OriginX(int a){int c=CityForArea(a);if(c<0)throw new ArgumentOutOfRangeException(nameof(a));return Cities[c].OriginX;}
 public static Point LegacyFallback(int area){if(!Applies(area))throw new ArgumentOutOfRangeException(nameof(area));return new Point(0,.12f,area==5?-10f:-14f);}
 public readonly struct Section{public readonly float Run,Height;public Section(float r,float h){Run=r;Height=h;}}
 public sealed class Path {
  public readonly int CityA,CityB,NodeA,NodeB;public readonly float Width,Length;
  public readonly Point Start,Direction,Side;public readonly bool Rainbow,Arrival;
  public readonly IReadOnlyList<Section> Profile;
  internal Path(int ca,int cb,int a,int b,Point start,Point end,float w,bool rainbow,bool arrival){
   CityA=ca;CityB=cb;NodeA=a;NodeB=b;Start=start;Width=w;Rainbow=rainbow;Arrival=arrival;Length=DistanceXZ(start,end);
   if(Length<=.1f||w<2f)throw new InvalidOperationException("Bad sky path");
   Direction=new Point((end.X-start.X)/Length,0,(end.Z-start.Z)/Length);Side=new Point(Direction.Z,0,-Direction.X);
   var p=new List<Section>();
   if(rainbow){int pieces=Math.Max(1,(int)Math.Ceiling(Length/RainbowSegment));for(int i=0;i<=pieces;i++){float t=(float)i/pieces;double wave=Math.Sin(Math.PI*t);p.Add(new Section(Length*t,start.Y+(end.Y-start.Y)*t+RainbowHeight*(float)(wave*wave)));}}
   else if(Math.Abs(end.Y-start.Y)<.001f){p.Add(new Section(0,start.Y));p.Add(new Section(Length,end.Y));}
   else{
    if(end.Y<start.Y)throw new InvalidOperationException("Stairs must ascend");
    float rise=end.Y-start.Y,runway=Length-2*LandingOverlap;int count=(int)Math.Ceiling(rise/StairMaxRise);float tread=runway/count,step=rise/count;
    if(tread<StairMinTread||step>StairMaxRise+.001f)throw new InvalidOperationException("Insufficient staircase run");
    p.Add(new Section(0,start.Y));p.Add(new Section(LandingOverlap,start.Y));
    for(int n=0;n<count;n++){float y=start.Y+(n+1)*step;p.Add(new Section(LandingOverlap+n*tread,y));p.Add(new Section(LandingOverlap+(n+1)*tread,y));}
    p.Add(new Section(Length,end.Y));
   }
   Profile=p.AsReadOnly();
  }
  public Point At(float run,float height,float lateral=0)=>new Point(Start.X,0,Start.Z)+Direction*run+Side*lateral+new Point(0,height,0);
  public Point End=>At(Length,Profile[Profile.Count-1].Height);
  public bool Project(float x,float z,out float run,out float lateral){float dx=x-Start.X,dz=z-Start.Z;run=dx*Direction.X+dz*Direction.Z;lateral=dx*Side.X+dz*Side.Z;return run>=-.001f&&run<=Length+.001f&&Math.Abs(lateral)<=Width*.5f+.001f;}
  public float FloorAt(float run){run=Clamp(run,0,Length);float y=Profile[0].Height;for(int i=1;i<Profile.Count;i++){var a=Profile[i-1];var b=Profile[i];if(run>=b.Run-.0001f){y=b.Height;continue;}if(b.Run>a.Run)return a.Height+(b.Height-a.Height)*(run-a.Run)/(b.Run-a.Run);}return y;}
 }
 static Path LinkPath(City ca,Node na,City cb,Node nb,float w,bool rainbow){
  var a=ca.World(na);var b=cb.World(nb);
  if(!rainbow&&a.Y>b.Y){var tc=ca;ca=cb;cb=tc;var tn=na;na=nb;nb=tn;var tp=a;a=b;b=tp;}
  var d=b-a;float distance=DistanceXZ(a,b);if(distance<=na.Radius+nb.Radius+3)throw new InvalidOperationException("Insufficient bridge gap");
  var dir=new Point(d.X/distance,0,d.Z/distance);
  return new Path(ca.Index,cb.Index,na.Id,nb.Id,a+dir*(na.Radius-LandingOverlap),b-dir*(nb.Radius-LandingOverlap),w,rainbow,false);
 }
 public Point Arrival(int area){int c=CityForArea(area);if(c<0)throw new ArgumentOutOfRangeException(nameof(area));var p=ArrivalPaths[c];return p.At(p.Length-2f,p.Start.Y+.12f);}
 public IEnumerable<Path> AllPaths(){foreach(var p in CityPaths)yield return p;foreach(var p in IntercityPaths)yield return p;foreach(var p in ArrivalPaths)yield return p;}
 public float WestSeam=>IntercityPaths[0].At(IntercityPaths[0].Length*.5f,0).X;
 public float EastSeam=>IntercityPaths[1].At(IntercityPaths[1].Length*.5f,0).X;
 public int AreaAt(Point p,int currentArea){
  if(!Finite(p)||!Applies(currentArea))return currentArea;
  if(currentArea==19&&p.X<WestSeam+AreaHysteresis)return 19;
  if(currentArea==20&&p.X>EastSeam-AreaHysteresis)return 20;
  if(currentArea==5&&p.X>=WestSeam-AreaHysteresis&&p.X<=EastSeam+AreaHysteresis)return 5;
  return p.X<WestSeam?19:p.X>EastSeam?20:5;
 }
 public static bool InAirspace(Point p)=>Finite(p)&&p.X>=5380&&p.X<=6620&&p.Z>=-180&&p.Z<=180&&p.Y>=FallRecoveryY&&p.Y<=UpperFlight+2;
 public int ResidentMask(Point p,int a){
  int c=CityForArea(a);if(c<0||!Finite(p))return 0;int mask=1<<c;
  foreach(var city in Cities){float best=float.MaxValue;foreach(var n in city.Nodes)best=Math.Min(best,DistanceXZ(p,city.World(n))-n.Radius);if(best<=ActivationBuffer)mask|=1<<city.Index;}
  return mask;
 }
 public bool TryFloorBelow(Point point,float upwardTolerance,out float height){
  height=float.MinValue;if(!Finite(point)||!Finite(upwardTolerance)||upwardTolerance<0||upwardTolerance>.4f)return false;
  foreach(var c in Cities)foreach(var n in c.Nodes){var w=c.World(n);if(w.Y<=point.Y+upwardTolerance&&DistanceXZ(point,w)<=n.Radius-.04f)height=Math.Max(height,w.Y);}
  foreach(var path in AllPaths())if(path.Project(point.X,point.Z,out float run,out _)){float y=path.FloorAt(run);if(y<=point.Y+upwardTolerance)height=Math.Max(height,y);}
  return height!=float.MinValue;
 }
 public bool Checkpoint(int area,Point p){
  if(!Applies(area)||!InAirspace(p)||AreaAt(p,area)!=area)return false;
  if(!TryFloorBelow(p,.1f,out var floor)||p.Y-floor<.04f||p.Y-floor>.32f)return false;
  foreach(var c in Cities)foreach(var n in c.Nodes){var w=c.World(n);if(Math.Abs(floor-w.Y)<.01f&&DistanceXZ(w,p)<=n.Radius-.65f)return true;}
  foreach(var path in AllPaths())if(path.Project(p.X,p.Z,out float run,out float lateral)&&Math.Abs(lateral)<=path.Width*.5f-.63f&&Math.Abs(path.FloorAt(run)-floor)<.02f)return true;
  return false;
 }
 public bool ValidNewPose(int area,int version,Point p)=>version==LayoutVersion&&Checkpoint(area,p);
 public Point Restore(int area,int version,Point proposed)=>ValidNewPose(area,version,proposed)?proposed:Arrival(area);
 }
}
