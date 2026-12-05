using System.Text.Json;
using System.Text.Json.Serialization;
namespace LotTest.Core;
public static class ProjectStore {
    static readonly JsonSerializerOptions Options=new(){WriteIndented=true,Converters={new JsonStringEnumConverter()}};
    public static void Save(string path,Project project){string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";try{File.WriteAllText(tmp,JsonSerializer.Serialize(project,Options));File.Move(tmp,path,true);}finally{if(File.Exists(tmp))File.Delete(tmp);}}
    public static Project Load(string path){var p=JsonSerializer.Deserialize<Project>(File.ReadAllText(path),Options)??throw new FormatException("工程为空");if(p.SchemaVersion!=1)throw new FormatException("不支持该工程版本");Geometry.Validate(p.Site);Rules.Validate(p.Constraints);return p;}
}
