using LotTest.Core;
void Assert(bool value,string name){if(!value)throw new Exception("FAIL "+name);Console.WriteLine("PASS "+name);}
var site=new Site([new(0,0),new(200,0),new(200,100),new(0,100)],new(12345,98765),1,[new(Setback:5),new(Setback:8),new(Setback:12),new(Setback:6)]);
Assert(Math.Abs(site.Area-20000)<1e-6,"G01 area");
Assert(Math.Abs(Geometry.Area(Geometry.Inset(site))-15438)<1e-6,"G02 unequal setback");
Assert(Geometry.Inset(site with{Edges=Enumerable.Repeat(new EdgeCondition(Setback:100),4).ToArray()}).Length==0,"G03 empty inset");
Assert(Math.Abs(Geometry.Distance(Geometry.Rectangle(new(0,0),10,10,0),Geometry.Rectangle(new(15,0),10,10,0))-5)<1e-6,"G05 gap");
var b=Enumerable.Range(0,6).Select(i=>new Building("B"+i,"板式",new(0,0),40,20,0,10)).ToArray();
var m=Rules.Measure(site,b);Assert(Math.Abs(m.Far-2.4)<1e-6&&Math.Abs(m.Coverage-.24)<1e-6,"M01");
var c=new Constraints();var result=Solver.Generate(site,c);Assert(result.Schemes.Length>=2,"S03 multiple schemes");
Assert(result.Schemes.All(s=>s.Checks.All(r=>r.Status!=CheckStatus.Fail)),"S02 hard constraints");
Assert(result.Schemes.All(s=>s.Checks.Any(r=>r.Status==CheckStatus.NotImplemented)),"R01 incomplete rules");
Assert(result.Schemes.Select(s=>s.Metrics).SequenceEqual(Solver.Generate(site,c).Schemes.Select(s=>s.Metrics)),"S01 reproducible");
var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".dxf");
try {Dxf.Write(path,site,result.Schemes[0]);Assert(File.ReadAllText(path).Contains("LWPOLYLINE"),"I02 actual DXF");}finally{File.Delete(path);}
path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".lottest");
try{ProjectStore.Save(path,new(1,site,c,result.Schemes,result.Schemes[0].Id));var p=ProjectStore.Load(path);Assert(p.Site.Area==site.Area&&p.Schemes.Length==result.Schemes.Length,"project roundtrip");}finally{File.Delete(path);}
path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".dxf");
try{
    File.WriteAllText(path,string.Join("\n",new[]{"0","SECTION","2","HEADER","9","$INSUNITS","70","4","0","ENDSEC","0","SECTION","2","ENTITIES","0","LWPOLYLINE","90","4","70","1","10","10000","20","20000","10","210000","20","20000","10","210000","20","120000","10","10000","20","120000","0","ENDSEC","0","EOF"})+"\n");
    var read=Dxf.Read(path);Assert(Math.Abs(read.Area-20000)<1e-6&&read.Origin==new P(10,20),"I01 DXF millimeters");
}finally{File.Delete(path);}
Assert(Math.Abs(Rules.EffectiveSetback(new EdgeCondition(Adjacent.Road,RoadClass.Arterial,2,ReferenceLine.RoadRedline,1,true))-4)<1e-6,"R02 conservative road redline envelope");
Assert(BlockProfiles.Match("III",12)?.CoverageMax==.22,"R02 climate zone III");
Assert(BlockProfiles.Match("I",18)?.FarMax==2.8,"R02 climate zone I");
Assert(BlockProfiles.Match("VII",5,true)?.FarMax==1.5,"R02 dense profile");
Assert(BlockProfiles.Get("未选择").Length==0,"R01 unknown zone");
var screened=Solver.Generate(site,c with{Zone="III",ResidentialBlock=true});
Assert(screened.Schemes.Length>0&&screened.Schemes.All(s=>s.Checks.Any(r=>r.Id=="BLOCK_UPPER_SCREEN"&&r.Status==CheckStatus.Pass)),"S03 climate screening");
var trapezoid=Geometry.ValidateConvex(new[]{new P(0,0),new P(200,0),new P(170,100),new P(10,100)});
var trapSite=new Site(trapezoid,new(0,0),1,Enumerable.Repeat(new EdgeCondition(Setback:8),4).ToArray());
Assert(Geometry.Inset(trapSite).All(p=>Geometry.Contains(trapezoid,p))&&Geometry.Area(Geometry.Inset(trapSite))<trapSite.Area,"G04 trapezoid");
Assert(!Rules.ValidBuilding(new("bad","板式",new(0,0),-1,10,0,1)),"invalid footprint");
Assert(Sunlight.Standard("IV",true)?.RequiredHours==3,"R03 zone IV sunlight");
Assert(Sunlight.Standard("III",true)?.RequiredHours==2&&Sunlight.Standard("III",false)?.RequiredHours==3,"R03 population sunlight");
Assert(Sunlight.Standard("VI",true)?.RequiredHours==1,"R03 winter solstice");
var sun=Sunlight.SunVector(30,20,12,90);Assert(sun.Vertical>0&&sun.Horizontal.Y<0,"solar noon south");
var single=new Building("south","板式",new(100,25),30,10,0,8);
var northern=new Building("north","板式",new(100,40),30,10,0,8);
var sunlight=Sunlight.Estimate(site,c with{Zone="III",Latitude=30},[single,northern]);
Assert(sunlight!=null&&sunlight.Samples==6&&sunlight.WorstHours<sunlight.MeanHours,"internal solar occlusion");
Assert(screened.Schemes.All(s=>s.Sunlight!=null),"solar candidate estimates");
var filtered=Solver.Generate(site,c with{Zone="III",Latitude=30,SunlightScreen=true});Assert(filtered.Schemes.All(s=>s.Sunlight is {FailingSamples:0}),"solar shortlist filter");
Console.WriteLine("All smoke tests passed");





