"""Offline navigation regression checks. Uses the production C# planner and simulated tile collisions."""
from pathlib import Path
from tempfile import TemporaryDirectory
import subprocess

root = Path(__file__).resolve().parents[1]
nav = root / "Common" / "Navigation"
project = """<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>
<Nullable>enable</Nullable></PropertyGroup></Project>"""
test = """
global using Vector2 = System.Numerics.Vector2;
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using VeejaRobotAssistant.Common.Navigation;

namespace Microsoft.Xna.Framework
{
    public readonly record struct Point(int X, int Y){public static Point Zero=>default;}
}

namespace Terraria
{
    public static class WorldGen
    {
        public static bool InWorld(int x,int y,int pad) => x>=pad && y>=pad && x<80-pad && y<80-pad;
    }

    public class NPC
    {
        public Vector2 Center, velocity;
        public int width=32, height=30;
        public bool collideX, collideY;
        public Vector2 Bottom => Center + new Vector2(0,height/2);
    }

    public static class Collision
    {
        public static int Checks;
        public static readonly HashSet<Point> Wall = new();
        public static readonly HashSet<Point> Platforms = new();
        public static bool SolidCollision(Vector2 p, int w, int h, bool platforms=false)
        {
            Checks++;
            for(int x=(int)p.X/16; x<Math.Ceiling((p.X+w)/16); x++)
            for(int y=(int)p.Y/16; y<Math.Ceiling((p.Y+h)/16); y++)
                if(Wall.Contains(new Point(x,y)) || platforms && Platforms.Contains(new Point(x,y))) return true;
            return false;
        }
    }
}

class Miner {
    public int AccessStep, RetryAt=0, TravelRemaining=0;
    public (RobotSearch Search, Point Start, bool Blocked)? ReturnSearch;
    public List<Point>? AccessPath;
    public Stack<Point> Trail=new();
    public Point Position=new(10,12);
}
class Mine {
    Point Dock=new(10,12), Mouth=new(18,14);
    int tick=0;
    public bool Running=true;
    const int Interval=6, RopeSpacing=4, Reach=12;
    const int SideLimit=24, ShaftWidth=2, MainStandDepth=24;
    bool Repairing=>false;
    bool InMainGap(int depth)=>false;
    bool ShaftAt(int x,int depth)=>x%RopeSpacing==0;
    Dictionary<(int,int),int> progress=new();
    Dictionary<(int,int),HashSet<int>> stretches=new();
    class Route {public int Done=24;}
    List<Route> Routes=new(){new Route()};
    static bool ClearForMiner(int x,int y)=> !Collision.Wall.Contains(new(x,y));
    static bool Ground(Point q)=>true;
    static bool Ladder(Point q)=>false;
    bool CrossesRopeShaft(Point p)=>false;
    bool OpenLane(Point p)=>true;
    bool HasClimbingRope(Point p,int direction)=>p.X==22;
    NetworkText? AccessProblem(Point goal,List<Point> path)=>AccessRoute(Dock,goal,path);
    sealed record NetworkText(string Key);
    static NetworkText MiningMessage(string key)=>new(key);
    static class Main {public static void NewText(string s)=>throw new Exception(s);}
    void Trace(Miner m,string s){}
    bool Walk(Miner m,Point next){
        if(RobotSearch.Manhattan(m.Position,next)>1 || !ClearForMiner(next.X,next.Y))
            throw new Exception("invalid access step "+next);
        m.Position=next;
        return true;
    }
    // PRODUCTION_MINING
    public void Run(){
        Miner m=new();
        for(int i=0;i<50;i++){
            if(i==4)Collision.Wall.Add(new Point(14,12));
            if(FollowAccess(m,false)) break;
        }
        if(m.Position!=new Point(18,12) || m.AccessStep!=-1)throw new Exception("outbound");
        Collision.Wall.Clear();
        for(int i=0;i<50;i++){
            if(i==2)Collision.Wall.Add(new Point(16,12));
            if(FollowAccess(m,true)) break;
        }
        if(m.Position!=Dock || m.AccessPath!=null)throw new Exception("homeward");
        Collision.Wall.Clear();
        Point start=new(22,24);
        Collision.Wall.Add(new Point(20,24));
        if(PlanReturn(m,start,true)!=null || m.ReturnSearch==null)throw new Exception("budget pause");
        returnNodes=16384;
        if(PlanReturn(m,start,true)!=true || m.Trail.Count!=17)throw new Exception("mine return");
        Point last=start;
        foreach(Point p in m.Trail){
            if(RobotSearch.Manhattan(last,p)>1 || Collision.Wall.Contains(p))throw new Exception("trail");
            last=p;
        }
        if(last!=new Point(18,12) || PlanReturn(m,start,false)!=false) throw new Exception("trail order");
        Collision.Wall.Add(new Point(22,22));
        Collision.Wall.Add(new Point(22,26));
        Collision.Wall.Add(new Point(24,24));
        if(PlanReturn(m,start,true)!=false || m.Trail.Count!=17) throw new Exception("blocked fallback");
        Collision.Wall.Clear();
    }
}
class Test
{
    static void Check(bool ok,string name)
    {
        if(!ok) throw new Exception(name);
    }

    static void Weighted()
    {
        // Independent repeated relaxation over random maps, including disconnected ones.
        var rng=new Random(12);
        for(int n=0;n<250;n++)
        {
            var dist=new int[12,12];
            for(int x=0;x<12;x++)
            for(int y=0;y<12;y++) dist[x,y]=rng.Next(4)==0 ? -1 : 99999;
            dist[0,0]=0;
            dist[11,11]=99999;
            bool changed;
            do {
                changed=false;
                for(int x=0;x<12;x++)
                for(int y=0;y<12;y++)
                {
                    if(dist[x,y]<0) continue;
                    foreach(int sign in new[]{-1,1})
                    {
                        Relax(x+sign,y,25);
                        Relax(x,y+sign,32);
                    }
                    void Relax(int i,int j,int w)
                    {
                        if((uint)i>=12 || (uint)j>=12 || dist[i,j]<=dist[x,y]+w) return;
                        dist[i,j]=dist[x,y]+w;
                        changed=true;
                    }
                }
            }while(changed);
            Point goal=new(11,11);
            var path=new List<Point>();
            var search=new RobotSearch(new(0,0),144);
            bool ok=search.Grid(goal,(_,p)=>(uint)p.X<12 && (uint)p.Y<12 && dist[p.X,p.Y]>=0,path,25,32);
            Check(ok==(dist[11,11]<99999),"reachability");
            if(!ok) continue;
            Check(path[0]==goal && path[^1]==new Point(0,0),"reverse order");
            int cost=0;
            for(int i=1;i<path.Count;i++){
                Check(RobotSearch.Manhattan(path[i-1],path[i])==1,"adjacent");
                cost+=path[i-1].X==path[i].X?32:25;
            }
            Check(cost==dist[11,11] && search.Cost(goal)==cost,"minimum cost");
        }
        var tiny=new RobotSearch(new(0,0),5);
        Check(!tiny.Grid(new(30,0),(_,_)=>true,null) && tiny.Limited,"search budget");
        var graph=new RobotSearch(new(0,0),10);
        graph.Next(out _,out _);
        graph.Offer(new(0,0),new(2,0),100);
        graph.Offer(new(0,0),new(1,0),20);
        graph.Next(out var via,out int first);
        graph.Offer(via,new(2,0),first+20);
        Check(graph.Next(out var end,out int best) && best==40 && graph.Parent(end)==via &&
            !graph.Next(out _,out _),"Dijkstra stale entry");
    }

    static void Fly()
    {
        var wall=Collision.Wall;
        var nav=new FlightNavigator();
        var npc=new NPC{Center=new Vector2(16,20)*16};
        Vector2 goal=new Vector2(28,20)*16;
        Check(nav.TryStep(npc,goal,out var point) && point==goal,"straight");
        for(int y=14;y<25;y++)wall.Add(new Point(22,y));
        Check(nav.TryStep(npc,goal,out point) && point!=goal && nav.Detouring,"detour");
        wall.Add(new Point((int)point.X/16,(int)point.Y/16));
        for(int i=0;i<120 && npc.Center!=goal;i++){
            Check(nav.TryStep(npc,goal,out point),"dynamic route");
            var delta=point-npc.Center;
            npc.Center+=delta.Length()>6 ? Vector2.Normalize(delta)*6 : delta;
            Check(!Collision.SolidCollision(npc.Center-new Vector2(16,15),32,30),"body clearance");
        }
        Check(npc.Center==goal,"arrival");
        wall.Clear();
        npc.Center=new Vector2(16,20)*16;
        for(int y=0;y<80;y++) if(y!=20)wall.Add(new Point(22,y));
        Check(!nav.TryStep(npc,goal,out _),"one-tile gap");
        Collision.Checks=0;
        for(int i=0;i<12;i++)
            Check(!nav.TryStep(npc,goal+new Vector2(32*i,0),out _),"blocked retry");
        Check(Collision.Checks==12,"no repeated search during cooldown");
        wall.Remove(new Point(22,19));
        Check(nav.TryStep(npc,goal,out point) && point==goal,"reopen");
        wall.Clear();
    }

    static void Garden()
    {
        var wall=Collision.Wall;
        var npc=new NPC{Center=new Vector2(24,18)*16,width=28,height=30};
        var nav=new GardenNavigator();
        var top=new Vector2(24*16+8,18*16+8);
        var bottom=top+new Vector2(0,96);
        void Map()=>nav.Map(npc,new Point(24,21),12,5);
        void Travel(Vector2 target)
        {
            for(int i=0;i<700;i++)
            {
                if(GardenNavigator.InReach(npc.Center,target))return;
                if(i%45==0)Map();
                Check(nav.TryStand(target,out var goal),"reachable pot");
                Check(nav.Step(npc,goal,out var next),"connected route");
                var v=next-npc.Center;
                npc.Center+=v.Length()<=1.25f?v:Vector2.Normalize(v)*1.25f;
                Check(!Collision.SolidCollision(npc.Center-new Vector2(14,15),28,30),"body clearance");
            }
            throw new Exception("garden flight timed out");
        }
        wall.Clear();
        for(int x=0;x<80;x++)Collision.Platforms.Add(new Point(x,21));
        Check(Collision.SolidCollision(new Vector2(384,336),16,16,true),"platform present");
        Travel(bottom);
        Travel(top);
        Collision.Platforms.Clear();
        for(int x=0;x<80;x++)wall.Add(new Point(x,21));
        Map();
        Check(!nav.TryStand(bottom,out _) && !nav.Covers(24,24),"sealed floor");
        Check(!GardenNavigator.InReach(new Vector2(384,330),new Vector2(384,353)),"no harvesting through ceiling");
        wall.Remove(new Point(30,21));
        Map();Check(!nav.TryStand(bottom,out _),"one tile shaft");
        wall.Remove(new Point(31,21));
        Map();Check(nav.TryStand(bottom,out _) && nav.Covers(24,24),"shaft reopened");
        Travel(bottom);
        Travel(top);
        wall.Add(new Point(30,21));
        Map();
        Check(!nav.TryStand(bottom,out _),"shaft closed again");
        wall.Clear();
    }

    static void Walk()
    {
        var wall=Collision.Wall;
        for(int x=0;x<80;x++)wall.Add(new Point(x,25));
        var npc=new NPC{Center=new Vector2(320,385),width=28};
        var nav=new GroundNavigator();
        Vector2 goal=new(480,385);
        Check(nav.Direction(npc,goal,24,48,out bool jump)==1 && !jump,"level walk");
        wall.Add(new Point(21,24));
        Check(nav.Direction(npc,goal,24,48,out jump)==1 && jump,"new step");
        npc.velocity.Y=-5;
        Check(nav.Direction(npc,goal,24,48,out jump)==1 && !jump,"airborne");
        npc.velocity.Y=0;
        for(int y=0;y<25;y++)wall.Add(new Point(21,y));
        Check(nav.Direction(npc,goal,24,96,out _)==0,"impassable wall");
        wall.Clear();
        for(int x=0;x<80;x++) if(x<21 || x>31)wall.Add(new Point(x,25));
        nav=new GroundNavigator();
        Check(nav.Direction(npc,goal,24,48,out _)==0,"wide gap");
        wall.Clear();
    }

    static void Main(){
        new Mine().Run();
        Weighted();
        Fly();
        Garden();
        Walk();
        Console.WriteLine("PASS: mine return, access detours, 250 weighted maps, limits, cheaper paths, flight detours, terrain changes, clearance, ground steps and garden flights");
    }
}
"""

# Compile the actual mine route and traversal methods against a small simulated mine.
mine = root / "Content" / "Robots" / "Mining" / "Navigation"
def section(name, start, end):
    source = (mine / name).read_text(encoding="utf8")
    return source[source.index(start):source.index(end, source.index(start))]

test = test.replace("// PRODUCTION_MINING", "".join([
    section("MiningNavigation.cs", "private Point PassageCell", "private static bool HasClimbingRope"),
    section("MiningNavigation.cs", "private int returnNodes", "private IEnumerable<Route?> FindTransfer"),
    section("ShaftAccess.cs", "private static NetworkText? AccessRoute", "private bool ValidateMouth"),
    section("MiningDoors.cs", "private bool FollowAccess", "\n}"),
]))

with TemporaryDirectory(prefix="vjra-nav-") as temp:
    work = Path(temp)
    (work / "Check.csproj").write_text(project, encoding="utf8")
    (work / "Test.cs").write_text(test, encoding="utf8")
    for source in nav.glob("*.cs"):
        (work / source.name).write_bytes(source.read_bytes())
    subprocess.run(["dotnet", "run", "--project", str(work / "Check.csproj")], check=True, cwd=work)
