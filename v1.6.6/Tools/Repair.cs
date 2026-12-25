using System;using System.Linq;using Mono.Cecil;using Mono.Cecil.Cil;
class Repair{
 static void Main(string[] a){
 var m=ModuleDefinition.ReadModule(a[0]);var win=m.Types.Single(t=>t.Name=="Window");var cc=win.Methods.Single(f=>f.Name==".cctor");
 if(a[2]=="test"){
 win.BaseType=m.TypeSystem.Object;win.Interfaces.Clear();
 foreach(var f in win.Fields.Where(f=>!f.IsStatic))f.FieldType=m.TypeSystem.Object;
 var data=m.Types.Single(t=>t.Name=="Data");data.Methods.Single(f=>f.Name==".cctor").Body.Instructions[0].Operand=data;
 }else{
 var store=cc.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stsfld&&((FieldReference)i.Operand).Name=="body");
 var tok=store.Previous.Previous;var size=tok.Previous.Previous.Previous;
 if(((FieldDefinition)tok.Operand).InitialValue.Length!=28||size.OpCode!=OpCodes.Ldc_I4||(int)size.Operand!=9)throw new Exception();
 size.Operand=7;
 var attr=m.Types.Single(x=>x.Name=="Entry").CustomAttributes.Single(x=>x.AttributeType.Name=="BepInPlugin");
 attr.ConstructorArguments[2]=new CustomAttributeArgument(m.TypeSystem.String,"1.6.5");
 m.Assembly.Name.Version=new Version(1,6,5,0);
 foreach(var x in m.Assembly.CustomAttributes.Where(x=>x.AttributeType.Name=="AssemblyFileVersionAttribute"||x.AttributeType.Name=="AssemblyInformationalVersionAttribute"))x.ConstructorArguments[0]=new CustomAttributeArgument(m.TypeSystem.String,"1.6.5");
 foreach(var f in m.GetTypes().SelectMany(t=>t.Methods).Where(f=>f.HasBody))foreach(var i in f.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ldstr))i.Operand=((string)i.Operand).Replace("1.6.4","1.6.5");
 m.Mvid=Guid.NewGuid();}
 m.Write(a[1]);}}
