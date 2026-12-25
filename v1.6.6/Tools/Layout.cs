using System;using System.Linq;using Mono.Cecil;using Mono.Cecil.Cil;
class Layout{
 static void Patch(TypeDefinition win,string name,int[] pairs){
 var ops=win.Methods.Single(f=>f.Name==name).Body.Instructions;
 var seen=new bool[pairs.Length/2];
 foreach(var op in ops){
 if(op.OpCode!=OpCodes.Ldc_I4&&op.OpCode!=OpCodes.Ldc_R4)continue;
 for(int j=0;j<pairs.Length;j+=2)if(Convert.ToDouble(op.Operand)==pairs[j]){
 seen[j/2]=true;int n=pairs[j+1];if(op.OpCode==OpCodes.Ldc_I4)op.Operand=n;else op.Operand=(float)n;break;}}
 if(seen.Contains(false))throw new Exception(name);
 }
 static void Main(string[] a){
 var m=ModuleDefinition.ReadModule(a[0]);var win=m.Types.Single(t=>t.Name=="Window");var cc=win.Methods.Single(f=>f.Name==".cctor");
 if(a[2]=="test"){
 win.BaseType=m.TypeSystem.Object;win.Interfaces.Clear();
 foreach(var f in win.Fields.Where(f=>!f.IsStatic))f.FieldType=m.TypeSystem.Object;
 var data=m.Types.Single(t=>t.Name=="Data");data.Methods.Single(f=>f.Name==".cctor").Body.Instructions[0].Operand=data;
 }else{
Patch(win,"Styles",new int[]{888,1152});
Patch(win,"Prompt",new int[]{888,1152,209,341,239,371,454,586});
Patch(win,"GridValue",new int[]{285,373,277,365,185,250,188,276});
Patch(win,"Traders",new int[]{428,560,416,548,205,295,309,439,300,430,194,277,173,264});
Patch(win,"Market",new int[]{710,974,575,815,270,365,544,656,354,440});
Patch(win,"Draw",new int[]{888,1152,583,847,772,1036,94,124,90,120,832,1112,518,688,285,373,278,366,310,430,375,517,558,757,725,990,295,412,322,450,320,448,182,240,130,170,848,1112,342,435,338,470,430,562,491,623,752,1016,634,898});
 var attr=m.Types.Single(x=>x.Name=="Entry").CustomAttributes.Single(x=>x.AttributeType.Name=="BepInPlugin");
 attr.ConstructorArguments[2]=new CustomAttributeArgument(m.TypeSystem.String,"1.6.6");
 m.Assembly.Name.Version=new Version(1,6,6,0);
 foreach(var x in m.Assembly.CustomAttributes.Where(x=>x.AttributeType.Name=="AssemblyFileVersionAttribute"||x.AttributeType.Name=="AssemblyInformationalVersionAttribute"))x.ConstructorArguments[0]=new CustomAttributeArgument(m.TypeSystem.String,"1.6.6");
 foreach(var f in m.GetTypes().SelectMany(t=>t.Methods).Where(f=>f.HasBody))foreach(var i in f.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ldstr))i.Operand=((string)i.Operand).Replace("1.6.5","1.6.6");
 m.Mvid=Guid.NewGuid();}
 m.Write(a[1]);}}
