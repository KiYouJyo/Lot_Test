using System.Text.Json;
using System.Text.Json.Serialization;
namespace LotTest.Core;
public static class ProjectStore {
    static readonly JsonSerializerOptions Options=new(){WriteIndented=true,Converters={new JsonStringEnumConverter()}};
    public static void Save(string path,Project project){string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";try{File.WriteAllText(tmp,JsonSerializer.Serialize(project,Options));File.Move(tmp,path,true);}finally{if(File.Exists(tmp))File.Delete(tmp);}}
    public static Project Load(string path){var p=JsonSerializer.Deserialize<Project>(File.ReadAllText(path),Options)??throw new FormatException("工程为空");if(p.SchemaVersion!=1||p.RuleVersion!="GB55038-2025-preview-1")throw new FormatException("工程或法规版本不支持；需要迁移");Geometry.Validate(p.Site);Rules.Validate(p.Constraints);var inset=Geometry.Inset(p.Site);if(p.Schemes.Any(s=>s.Buildings.Any(b=>!Rules.ValidBuilding(b))))throw new FormatException("工程楼栋数据无效");var schemes=p.Schemes.Select(s=>s with{Metrics=Rules.Measure(p.Site,s.Buildings),Checks=Rules.Evaluate(p.Site,p.Constraints,s.Buildings,inset),Sunlight=Sunlight.Estimate(p.Site,p.Constraints,s.Buildings)}).Where(s=>!s.Checks.Any(r=>r.Status==CheckStatus.Fail)&&(!p.Constraints.SunlightScreen||s.Sunlight is {FailingSamples:0})).ToArray();return p with{Schemes=schemes};}
}



