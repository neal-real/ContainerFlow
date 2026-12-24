// ContainerFlow 1.6.0 Forge package. This supersedes the client-only upgrade
// instructions for the earlier test build. Install both DLLs. Keep boxes.json.
// Build the original projects according to README.md first. The original test
// server is 1.5.2. For a fresh build set -p:Version=1.6.0 on the server build.
// In a working folder with both input DLLs and Mono.Cecil 0.11.1, run:
// mcs -r:Mono.Cecil.dll ReleaseMetadata.cs
// mkdir -p release/BepInEx/plugins/ContainerFlow release/SPT_Runtime/user/mods/ContainerFlow
// mono ReleaseMetadata.exe ContainerFlowMenu.dll release/BepInEx/plugins/ContainerFlow/ContainerFlowMenu.dll
// mono ReleaseMetadata.exe ContainerFlow.dll release/SPT_Runtime/user/mods/ContainerFlow/ContainerFlow.dll
// Copy boxes.json to the server folder and LICENSE to both folders.
// The Forge username neal_21370_31142 is normalized to alphanumeric characters.
// No gameplay logic or configuration keys change in this step.
using Mono.Cecil;
using Mono.Cecil.Cil;
using System;
using System.Linq;
class ReleaseMetadata {
 const string Version="1.6.0", Owner="neal2137031142", Guid="local.spt5.containerflow.editor";
 static void Main(string[] args) {
  using(var m=ModuleDefinition.ReadModule(args[0])) {
   bool server=m.Name=="ContainerFlow.dll";
   if(server){
    var ctor=m.GetType("ContainerFlow.Metadata").Methods.Single(f=>f.IsConstructor&&!f.IsStatic&&f.Parameters.Count==0);
    foreach(var i in ctor.Body.Instructions.Where(x=>x.OpCode==OpCodes.Ldstr)){
     switch((string)i.Operand){
      case "local.containerflow":i.Operand=Guid;break;
      case "一个临时玩游戏的玩家":i.Operand=Owner;break;
      case "1.5.2":i.Operand=Version;break;
     }
    }
   }else{
    var a=m.GetType("FlowPanel.Entry").CustomAttributes.Single(x=>x.AttributeType.Name=="BepInPlugin");
    a.ConstructorArguments[1]=new CustomAttributeArgument(m.TypeSystem.String,Owner+"-ContainerFlow");
   }
   m.Assembly.Name.Version=new Version(1,6,0,0);
   foreach(var v in m.Assembly.CustomAttributes.Where(x=>x.AttributeType.Name=="AssemblyFileVersionAttribute"||x.AttributeType.Name=="AssemblyInformationalVersionAttribute"))v.ConstructorArguments[0]=new CustomAttributeArgument(m.TypeSystem.String,"1.6.0.0");
   m.Mvid=System.Guid.NewGuid();
   m.Write(args[1]);
  }
  using(var check=ModuleDefinition.ReadModule(args[1])) {
   var t=check.GetType("ContainerFlow.Metadata");
   var fields=t==null?check.GetType("FlowPanel.Entry").CustomAttributes.Single(x=>x.AttributeType.Name=="BepInPlugin").ConstructorArguments.Select(x=>x.Value.ToString()).ToArray():t.Methods.SelectMany(x=>x.Body.Instructions).Where(i=>i.OpCode==OpCodes.Ldstr).Select(i=>i.Operand.ToString()).ToArray();
   Console.WriteLine(string.Join(" | ",fields));
   if(!fields.Contains(Version)||!fields.Contains(Guid)||!fields.Contains(t==null?Owner+"-ContainerFlow":Owner))throw new Exception();
  }
 }
}
