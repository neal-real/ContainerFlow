using Mono.Cecil;using Mono.Cecil.Cil;using System;using System.Linq;using System.IO;
class Patch{
 static ModuleDefinition m;
 static TypeReference R(TypeReference t){
 switch(t.MetadataType){case MetadataType.Void:return m.TypeSystem.Void;case MetadataType.String:return m.TypeSystem.String;case MetadataType.Boolean:return m.TypeSystem.Boolean;case MetadataType.Int32:return m.TypeSystem.Int32;case MetadataType.Char:return m.TypeSystem.Char;case MetadataType.Object:return m.TypeSystem.Object;}
 return new TypeReference(t.Namespace,t.Name,m,m.TypeSystem.Object.Scope,t.IsValueType);}
 static void Main(string[] args){
 m=ModuleDefinition.ReadModule("base.dll");
 var src=ModuleDefinition.ReadModule("lang.dll",new ReaderParameters{ReadingMode=ReadingMode.Immediate});
 var l=src.GetType("FlowPanel.Language");
 foreach(var f in l.Methods){var dummy=f.Body.Instructions.Count;foreach(var p in f.Body.ExceptionHandlers)if(p.CatchType!=null)p.CatchType=R(p.CatchType);}
 src.Types.Remove(l);m.Types.Add(l);l.BaseType=m.TypeSystem.Object;
 foreach(var field in l.Fields)field.FieldType=R(field.FieldType);
 foreach(var f in l.Methods){
 f.ReturnType=R(f.ReturnType);foreach(var p in f.Parameters)p.ParameterType=R(p.ParameterType);
 foreach(var v in f.Body.Variables)v.VariableType=R(v.VariableType);
 foreach(var i in f.Body.Instructions){
 var mr=i.Operand as MethodReference;if(mr!=null&&mr.DeclaringType!=l){
 var b=new MethodReference(mr.Name,R(mr.ReturnType),R(mr.DeclaringType)){HasThis=mr.HasThis};foreach(var p in mr.Parameters)b.Parameters.Add(new ParameterDefinition(R(p.ParameterType)));i.Operand=b;}
 if(i.Operand is TypeReference)i.Operand=R((TypeReference)i.Operand);
 }}
 var e=m.GetType("FlowPanel.Entry");var w=m.GetType("FlowPanel.Window");
 var attr=e.CustomAttributes.Single(x=>x.AttributeType.Name=="BepInPlugin");attr.ConstructorArguments[2]=new CustomAttributeArgument(m.TypeSystem.String,"1.6.0");
 m.Assembly.Name.Version=new Version(1,6,0,0);m.Mvid=Guid.NewGuid();
 foreach(var v in m.Assembly.CustomAttributes.Where(x=>x.AttributeType.Name=="AssemblyFileVersionAttribute"||x.AttributeType.Name=="AssemblyInformationalVersionAttribute"))v.ConstructorArguments[0]=new CustomAttributeArgument(m.TypeSystem.String,"1.6.0.0");
 var load=e.Methods.Single(f=>f.Name=="Load").Body;
 var il=load.GetILProcessor();var start=load.Instructions.First(i=>i.OpCode==OpCodes.Stsfld).Next;
 il.InsertBefore(start,il.Create(OpCodes.Ldsfld,m.GetType("FlowPanel.Data").Fields.Single(x=>x.Name=="Folder")));
 il.InsertBefore(start,il.Create(OpCodes.Call,l.Methods.Single(f=>f.Name=="Init")));
 foreach(var i in load.Instructions.Where(x=>x.OpCode==OpCodes.Ldstr)){
 string s=i.Operand.ToString().Replace("1.5.2","1.6.0");if(s.StartsWith("仅允许"))s+=" / Enable the stash editor. Disabling it keeps saved changes.";if(s.StartsWith("按一次"))s+=" / Toggle the panel. F12, Escape and None fall back to F9.";i.Operand=s;}
 foreach(var f in w.Methods.Where(x=>x.Name=="Txt"||x.Name=="Btn")){
 il=f.Body.GetILProcessor();var msg=f.Body.Instructions.Single(i=>i.Operand==f.Parameters[3]);il.InsertAfter(msg,il.Create(OpCodes.Call,l.Methods.Single(a=>a.Name=="T")));}
 var draw=w.Methods.Single(f=>f.Name=="Draw").Body;il=draw.GetILProcessor();
 var at=draw.Instructions.Single(i=>i.OpCode==OpCodes.Ldc_R4&&(float)i.Operand==772).Previous;
 foreach(var ins in new[]{il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldc_R4,583f),il.Create(OpCodes.Ldc_R4,10f),il.Create(OpCodes.Ldc_R4,178f),il.Create(OpCodes.Ldstr,"中文 / English"),il.Create(OpCodes.Ldc_I4_0),il.Create(OpCodes.Ldc_R4,31f),il.Create(OpCodes.Call,w.Methods.Single(x=>x.Name=="Btn")),il.Create(OpCodes.Brfalse,at),il.Create(OpCodes.Call,l.Methods.Single(x=>x.Name=="Toggle")),il.Create(OpCodes.Brtrue,at),il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Ldstr,"语言偏好未保存，仅本次有效。"),il.Create(OpCodes.Stfld,w.Fields.Single(x=>x.Name=="status"))})il.InsertBefore(at,ins);
 m.Write(args[0]);}
}
