using LotTest.Core;
using LotTest.Export;
using Rhino;
using Rhino.FileIO;
using Rhino.Geometry;
void Assert(bool ok,string label){if(!ok)throw new Exception("FAIL "+label);Console.WriteLine("PASS "+label);}
var site=new Site([new(0,0),new(200,0),new(200,100),new(0,100)],new(12345,98765),1,[new(Setback:5),new(Setback:8),new(Setback:12),new(Setback:6)]);
var scheme=Solver.Generate(site,new Constraints()).Schemes[0];
var dir=args.Length>0?args[0]:Path.Combine(Path.GetTempPath(),"LotTest-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
try{
    var rhinoPath=Path.Combine(dir,"sample.3dm");RhinoExport.Write(rhinoPath,site,scheme);
    using var read=File3dm.Read(rhinoPath)??throw new IOException("3DM read failed");
    Assert(read.Settings.ModelUnitSystem==UnitSystem.Meters,"I02 3DM unit");
    Assert(read.Objects.Count==scheme.Buildings.Length+2,"I02 3DM object count");
    var models=read.Objects.Where(o=>o.Geometry is Extrusion).ToArray();
    Assert(models.Length==scheme.Buildings.Length,"I02 3DM extrusion count");
    foreach(var b in scheme.Buildings){
        var obj=models.Single(o=>o.Attributes.Name==b.Id);var x=(Extrusion)obj.Geometry;var box=x.GetBoundingBox(true);
        Assert(x.IsSolid&&Math.Abs((box.Max.Z-box.Min.Z)-b.Height)<.001,"I02 3DM solid "+b.Id);
    }
    Dxf.Write(Path.Combine(dir,"sample.dxf"),site,scheme);
    var dae=Path.Combine(dir,"sample.dae");ColladaExport.Write(dae,site,scheme);
    var xml=System.Xml.Linq.XDocument.Load(dae);System.Xml.Linq.XNamespace ns="http://www.collada.org/2005/11/COLLADASchema";
    Assert(xml.Descendants(ns+"triangles").Count()==scheme.Buildings.Length,"DAE building mesh count");
    Assert(xml.Descendants(ns+"triangles").All(t=>(string?)t.Attribute("count")=="12"),"DAE closed rectangular prisms");
    Assert(xml.Descendants(ns+"unit").Single().Attribute("meter")?.Value=="1","DAE meter units");
    File.WriteAllText(Path.Combine(dir,"expected.json"),System.Text.Json.JsonSerializer.Serialize(new{count=scheme.Buildings.Length,siteArea=site.Area,originX=site.Origin.X,originY=site.Origin.Y}));
    Console.WriteLine("DXF sample emitted for independent parser; SKP requires separately licensed runtime.");
    if(SketchUpExport.Available()){SketchUpExport.Write(Path.Combine(dir,"sample.skp"),site,scheme);Console.WriteLine("SKP emitted; independent readback pending");}
}finally{if(args.Length==0)Directory.Delete(dir,true);}

