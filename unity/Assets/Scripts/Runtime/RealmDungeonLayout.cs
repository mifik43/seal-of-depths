using System;
using System.Collections.Generic;
using UnityEngine;

namespace SealUnity
{
    // Stable authored labyrinth graph. Geometry and encounters both use these
    // exact cells, so no wall or randomly rejected spawn can strand a quest.
    public sealed class RealmDungeonLayout
    {
        public const int Columns=5, Rows=8;
        public const float CellSize=8f, Width=40f, Depth=80f, EndOfMaze=24f;
        public static readonly Vector3 Spawn=new Vector3(0,.12f,-36f);
        public static readonly Vector3 Exit=new Vector3(0,0,-38.5f);
        public static readonly Vector3 Boss=new Vector3(0,0,31f);
        public static readonly Vector3 Relic=new Vector3(0,0,36.5f);
        public static readonly Vector3 BossLegacyId=new Vector3(0,0,10f);

        public readonly struct Guard
        {
            public readonly Vector3 Position;
            public readonly bool Elite;
            public readonly Vector3? LegacyIdPosition;
            public readonly int Ordinal;
            public Guard(Vector3 at,bool elite,Vector3? legacy,int ordinal)
            {Position=at;Elite=elite;LegacyIdPosition=legacy;Ordinal=ordinal;}
        }

        static readonly Vector2Int[] Steps={Vector2Int.right,Vector2Int.up,Vector2Int.left,Vector2Int.down};
        static readonly int[] PathA={2,1,0,5,10,11,12,7,8,9,14,19,18,17,16,21,20,25,26,27,28,33,34,39,38,37};
        static readonly int[] PathB={2,3,4,9,8,7,6,5,10,11,16,17,18,19,24,23,22,27,26,25,30,31,32,33,38,37};
        readonly HashSet<int> links=new HashSet<int>();
        readonly List<Vector2Int> mainPath=new List<Vector2Int>();
        readonly List<Vector2Int> branchCells=new List<Vector2Int>();
        readonly List<Guard> guards=new List<Guard>();
        readonly List<Vector3> airStations=new List<Vector3>(),restStations=new List<Vector3>();
        public IReadOnlyList<Vector2Int> MainPath=>mainPath;
        public IReadOnlyList<Vector2Int> BranchCells=>branchCells;
        public IReadOnlyList<Guard> Guards=>guards;
        public IReadOnlyList<Vector3> AirStations=>airStations;
        public IReadOnlyList<Vector3> RestStations=>restStations;

        static int Index(Vector2Int c)=>c.y*Columns+c.x;
        static Vector2Int Cell(int id)=>new Vector2Int(id%Columns,id/Columns);
        static bool Valid(Vector2Int c)=>c.x>=0&&c.x<Columns&&c.y>=0&&c.y<Rows;
        static int Key(Vector2Int a,Vector2Int b)
        {
            int u=Index(a),v=Index(b);
            return Math.Min(u,v)*(Columns*Rows)+Math.Max(u,v);
        }
        void Connect(Vector2Int a,Vector2Int b)
        {
            if(!Valid(a)||!Valid(b)||Math.Abs(a.x-b.x)+Math.Abs(a.y-b.y)!=1)
                throw new InvalidOperationException("Non-adjacent maze rooms.");
            links.Add(Key(a,b));
        }
        public bool IsOpen(Vector2Int a,Vector2Int b)=>Valid(a)&&Valid(b)&&
            Math.Abs(a.x-b.x)+Math.Abs(a.y-b.y)==1&&links.Contains(Key(a,b));
        public IEnumerable<Vector2Int> Neighbors(Vector2Int a)
        {foreach(var d in Steps){var b=a+d;if(IsOpen(a,b))yield return b;}}
        public static Vector3 Center(Vector2Int cell)=>new Vector3((cell.x-2)*CellSize,0,-36+cell.y*CellSize);
        public static Vector2Int NearestCell(float x,float z)=>new Vector2Int(
            Mathf.Clamp(Mathf.RoundToInt(x/CellSize)+2,0,Columns-1),
            Mathf.Clamp(Mathf.RoundToInt((z+36)/CellSize),0,Rows-1));
        public static Vector3 SafeGround(float x,float z,bool bossHallOpen)
        {
            if(z>=24&&bossHallOpen)return new Vector3(Mathf.Clamp(x,-2.4f,2.4f),0,Mathf.Clamp(z,26f,37f));
            return Center(NearestCell(x,Mathf.Min(z,20)));
        }

        public RealmDungeonLayout(Kingdom realm)
        {
            int rk=(int)realm;if(rk<0||rk>3)throw new ArgumentOutOfRangeException(nameof(realm));
            var authored=rk<2?PathA:PathB;
            var visited=new HashSet<int>();
            foreach(int id in authored){
                var c=Cell(id);
                if((rk&1)!=0)c.x=Columns-1-c.x;
                if(!visited.Add(Index(c)))throw new InvalidOperationException("Repeated main maze room.");
                if(mainPath.Count>0)Connect(mainPath[mainPath.Count-1],c);
                mainPath.Add(c);
            }
            // Stable seeded tree branches, with no shortcut through the
            // authored 25-edge pilgrimage to the northern boss gateway.
            uint randomState=(uint)(61157+rk*1009);
            while(visited.Count<Columns*Rows){
                var frontier=new List<(Vector2Int from,Vector2Int to)>();
                for(int id=0;id<Columns*Rows;id++)if(visited.Contains(id)){
                    var u=Cell(id);
                    foreach(var step in Steps){var v=u+step;if(Valid(v)&&!visited.Contains(Index(v)))frontier.Add((u,v));}
                }
                if(frontier.Count==0)throw new InvalidOperationException("Disconnected dungeon layout.");
                randomState=unchecked(randomState*1664525u+1013904223u);
                var next=frontier[(int)(randomState%(uint)frontier.Count)];
                Connect(next.from,next.to);visited.Add(Index(next.to));branchCells.Add(next.to);
            }
            int[] pathGuards={2,4,6,8,10,12,14,16,18,20,22,24};
            int ordinal=0;
            foreach(int step in pathGuards){
                Vector3? legacy=ordinal==0?new Vector3(-1.6f,0,-9f):ordinal==1?new Vector3(2f,0,0):(Vector3?)null;
                guards.Add(new Guard(Center(mainPath[step]),step==8||step==16||step==24,legacy,ordinal++));
            }
            // Four encounters in reachable side branches, encouraging
            // exploration. Exact positions/IDs are stable per realm.
            for(int i=0;i<4;i++){
                int at=i*(branchCells.Count-1)/3;var c=branchCells[at];
                guards.Add(new Guard(Center(c),i==3,null,ordinal++));
            }
            // Rest sanctuaries and air pockets are never placed on a guard's
            // spawn or on an intersection boundary. All air paths remain
            // traversable even when the player must walk on the sea floor.
            for(int i=0;i<mainPath.Count;i+=2)
                airStations.Add(Center(mainPath[i])+new Vector3(2.5f,0,2.4f));
            foreach(var cell in branchCells){
                int nearest=int.MaxValue;foreach(var path in mainPath)nearest=Math.Min(nearest,Distance(this,cell,path));
                if(nearest>1)airStations.Add(Center(cell)+new Vector3(2.5f,0,2.4f));
            }
            airStations.Add(new Vector3(3.2f,0,26.8f));airStations.Add(new Vector3(-3.2f,0,35f));
            foreach(int i in new[]{0,7,13,19,25})
                restStations.Add(Center(mainPath[i])+new Vector3(-2.5f,0,-2.4f));
        }

        public static int Distance(RealmDungeonLayout layout,Vector2Int start,Vector2Int destination)
        {
            var queue=new Queue<(Vector2Int cell,int steps)>();
            var seen=new HashSet<Vector2Int>{start};queue.Enqueue((start,0));
            while(queue.Count>0){
                var entry=queue.Dequeue();if(entry.cell==destination)return entry.steps;
                foreach(var next in layout.Neighbors(entry.cell))if(seen.Add(next))queue.Enqueue((next,entry.steps+1));
            }
            return -1;
        }
        public Vector3 PursuitWaypoint(Vector3 from,Vector3 target)
        {
            if(from.z>=EndOfMaze||target.z>=EndOfMaze)return target;
            var start=NearestCell(from.x,from.z);var goal=NearestCell(target.x,target.z);
            if(start==goal)return target;
            var queue=new Queue<Vector2Int>();var parent=new Dictionary<Vector2Int,Vector2Int>();
            parent[start]=start;queue.Enqueue(start);
            while(queue.Count>0){
                var current=queue.Dequeue();if(current==goal)break;
                foreach(var next in Neighbors(current))if(!parent.ContainsKey(next)){parent[next]=current;queue.Enqueue(next);}
            }
            if(!parent.ContainsKey(goal))return Center(start);
            var step=goal;while(parent[step]!=start)step=parent[step];
            return Center(step);
        }
        public static bool GateReady(bool bossExists,int remaining)=>bossExists&&remaining==0;

        // Pure invariant checks run from editor CI, independently of textures
        // and the physical player's user data.
        public static void VerifyGeneration()
        {
            for(int realm=0;realm<4;realm++){
                var a=new RealmDungeonLayout((Kingdom)realm);var b=new RealmDungeonLayout((Kingdom)realm);
                var start=new Vector2Int(2,0);var end=new Vector2Int(2,Rows-1);
                if(a.MainPath.Count!=26||Distance(a,start,end)!=25||a.BranchCells.Count!=14)
                    throw new InvalidOperationException("Dungeon depth/branch invariant failed.");
                var occupied=new HashSet<Vector2Int>();int elite=0,legacy=0;
                foreach(var g in a.Guards){
                    var cell=NearestCell(g.Position.x,g.Position.z);
                    if(!occupied.Add(cell)||Distance(a,start,cell)<0||Center(cell)!=g.Position)
                        throw new InvalidOperationException("Dungeon guard not in a unique reachable room.");
                    if(g.Elite)elite++;
                    if(g.LegacyIdPosition.HasValue)legacy++;
                    var h=b.Guards[g.Ordinal];
                    if(h.Position!=g.Position||h.LegacyIdPosition!=g.LegacyIdPosition||h.Elite!=g.Elite)
                        throw new InvalidOperationException("Dungeon save IDs are not deterministic.");
                }
                if(a.Guards.Count!=16||elite!=4||legacy!=2||a.Guards[0].LegacyIdPosition!=new Vector3(-1.6f,0,-9f)||
                    a.Guards[1].LegacyIdPosition!=new Vector3(2f,0,0)||BossLegacyId!=new Vector3(0,0,10f))
                    throw new InvalidOperationException("Dungeon guard/legacy ID invariant failed.");
                if(Distance(a,start,NearestCell(Exit.x,Exit.z))!=0||
                    Boss.z<=EndOfMaze||Relic.z<=Boss.z||Relic.z>=Depth/2)
                    throw new InvalidOperationException("Dungeon exit or boss arena out of bounds.");
                for(int y=0;y<Rows;y++)for(int x=0;x<Columns;x++){
                    var c=new Vector2Int(x,y);
                    if(Distance(a,start,c)<0)throw new InvalidOperationException("Unreachable dungeon room.");
                    int nearest=int.MaxValue;
                    foreach(var air in a.AirStations)nearest=Math.Min(nearest,Distance(a,c,NearestCell(air.x,air.z)));
                    if(nearest>2)throw new InvalidOperationException("Dungeon air station too far from a room.");
                }
            }
            if(GateReady(false,0)||GateReady(true,1)||!GateReady(true,0))
                throw new InvalidOperationException("Dungeon boss gate policy failed.");
        }
    }
}
