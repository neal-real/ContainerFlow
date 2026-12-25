using System;using System.IO;using System.Linq;using Mono.Cecil;using Mono.Cecil.Cil;
class GearBuild {
 static ModuleDefinition m;static TypeDefinition helper;
 static MethodDefinition H(string name){return helper.Methods.Single(x=>x.Name==name);}
 static Instruction I(MethodDefinition f,int o){return f.Body.Instructions.Single(x=>x.Offset==o);}
 static Instruction O(OpCode op){return Instruction.Create(op);}
 static Instruction Call(string name){return Instruction.Create(OpCodes.Call,H(name));}
 static void Before(MethodDefinition f,Instruction at,params Instruction[] arr){foreach(var op in arr)f.Body.GetILProcessor().InsertBefore(at,op);}
 static void Num(Instruction i,int n){i.OpCode=OpCodes.Ldc_I4;i.Operand=n;}
 static void Add(string name){
 var lib=ModuleDefinition.ReadModule("Gear.dll");var src=lib.Types.Single(x=>x.Name==name);
 helper=new TypeDefinition(src.Namespace,src.Name,src.Attributes,m.TypeSystem.Object);m.Types.Add(helper);
 foreach(var f in src.Methods){
 var nf=new MethodDefinition(f.Name,f.Attributes,m.ImportReference(f.ReturnType));helper.Methods.Add(nf);
 foreach(var a in f.Parameters)nf.Parameters.Add(new ParameterDefinition(a.Name,a.Attributes,m.ImportReference(a.ParameterType)));
 nf.Body.InitLocals=true;
 foreach(var v in f.Body.Variables)nf.Body.Variables.Add(new VariableDefinition(m.ImportReference(v.VariableType)));
 foreach(var ins in f.Body.Instructions){
 if(ins.Operand is MethodReference)ins.Operand=m.ImportReference((MethodReference)ins.Operand);
 if(ins.Operand is TypeReference)ins.Operand=m.ImportReference((TypeReference)ins.Operand);
 if(ins.Operand is VariableDefinition)ins.Operand=nf.Body.Variables[((VariableDefinition)ins.Operand).Index];
 nf.Body.Instructions.Add(ins);}
 }}
 static void Server(){
 Add("GearGrids");var plugin=m.Types.Single(x=>x.Name=="Plugin");
 var snap=plugin.Methods.Single(x=>x.Name=="SnapshotBoxes");var boxes=plugin.Methods.Single(x=>x.Name=="Boxes");
 var apply=plugin.Methods.Single(x=>x.Name.Contains("g__Apply"));
 Before(snap,I(snap,0x2b),O(OpCodes.Dup),Call("Extend"));
 Before(boxes,I(boxes,0x22),O(OpCodes.Dup),Call("Extend"));
 var token=I(boxes,0xad);token.OpCode=OpCodes.Ldloc_S;token.Operand=boxes.Body.Variables[4];Before(boxes,token.Next,Call("Token"));
 var closure=plugin.NestedTypes.Single(x=>x.Methods.Any(y=>y.Name.Contains("SnapshotBoxes")));
 var idx=new FieldDefinition("gridIndex",FieldAttributes.Public,m.TypeSystem.Int32);closure.Fields.Add(idx);
 Before(snap,I(snap,0x5a),O(OpCodes.Ldloc_1),O(OpCodes.Ldloc_2),Call("Index"),Instruction.Create(OpCodes.Stfld,idx));
 var any=closure.Methods.Single(x=>x.Name.Contains("SnapshotBoxes"));var zero=I(any,0x2e);zero.OpCode=OpCodes.Ldarg_0;zero.Operand=null;Before(any,zero.Next,Instruction.Create(OpCodes.Ldfld,idx));
 var elt=(GenericInstanceMethod)I(apply,0x7e).Operand;
 var def=elt.ElementMethod;def.Name="ElementAtOrDefault";
 var source=I(snap,0x91);source.OpCode=OpCodes.Ldloc_1;source.Operand=null;Before(snap,source.Next,Instruction.Create(OpCodes.Ldfld,idx),Instruction.Create(OpCodes.Call,elt));
 Before(apply,I(apply,0xfd),O(OpCodes.Ldloc_0),O(OpCodes.Ldc_I4_1),O(OpCodes.Ldelem_Ref),Call("ResizeOnly"),Instruction.Create(OpCodes.Brtrue,I(apply,0x10d)));
 }
 static void ArrayItem(MethodDefinition f,Instruction at,int n,string key){
 Before(f,at,O(OpCodes.Dup),Instruction.Create(OpCodes.Ldc_I4,n),Instruction.Create(OpCodes.Ldstr,key),O(OpCodes.Stelem_Ref));}
 static void Client(string path){
 Add("GearUi");var keys=File.ReadAllLines(path).Select(x=>x.Split('\t')[0]).ToArray();if(keys.Length!=90)throw new Exception();
 var win=m.Types.Single(x=>x.Name=="Window");var data=m.Types.Single(x=>x.Name=="Data");
 var attr=m.Types.Single(x=>x.Name=="Entry").CustomAttributes.Single(a=>a.AttributeType.Name=="BepInPlugin");
 attr.ConstructorArguments[2]=new CustomAttributeArgument(m.TypeSystem.String,"1.6.5");
 var vals=m.Types.Single(x=>x.Name=="Values").Methods.Single(x=>x.Name==".cctor");
 foreach(var ins in vals.Body.Instructions.ToArray()){
 if(ins.Offset<0x888&&ins.OpCode==OpCodes.Ldc_I4_S&&(sbyte)ins.Operand>=61){
 int n=(sbyte)ins.Operand;
 if(n==61)for(int j=0;j<90;j++)ArrayItem(vals,ins.Previous,j+61,ins.Offset<0x444?keys[j]:"");
 Num(ins,n+90);}
 if(ins.OpCode==OpCodes.Ldtoken){
 var fd=(FieldDefinition)ins.Operand;var bytes=fd.InitialValue;
 if(bytes.Length!=260)throw new Exception();
 for(int i=0;i<bytes.Length;i+=4){int n=BitConverter.ToInt32(bytes,i);if(n>=62)BitConverter.GetBytes(n+90).CopyTo(bytes,i);}
 fd.InitialValue=bytes;}}
 foreach(var f in data.Methods.Concat(win.Methods).Where(x=>new[]{"BindBoxes","Save","Get","Commit","Market"}.Contains(x.Name)&&x.HasBody))
 foreach(var ins in f.Body.Instructions.Where(x=>x.OpCode==OpCodes.Ldc_I4_S)){
 int n=(sbyte)ins.Operand;if(new[]{60,61,62,119,120}.Contains(n))Num(ins,n+90);}
 var wc=win.Methods.Single(x=>x.Name==".cctor");
 foreach(var i in wc.Body.Instructions.Where(x=>x.OpCode==OpCodes.Ldc_I4_7&&x.Next.OpCode==OpCodes.Newarr&&((TypeReference)x.Next.Operand).FullName=="System.String").ToArray())Num(i,9);
 var tabs=I(wc,0x44);ArrayItem(wc,tabs,7,"安全箱");ArrayItem(wc,tabs,8,"背包");
 var hints=wc.Body.Instructions.Single(x=>x.OpCode==OpCodes.Stsfld&&((FieldReference)x.Operand).Name=="hints");
 ArrayItem(wc,hints,7,"安全箱按分区修改。编号后是原始尺寸，末尾是当前尺寸。缩小前请清空对应分区。");
 ArrayItem(wc,hints,8,"警告：同款 AI 背包也会同步修改！分区独立，缩小前请清空对应分区。");
 var lang=m.Types.Single(x=>x.Name=="Language").Methods.Single(x=>x.Name=="T");
 Before(lang,I(lang,0x13),Call("English"),Instruction.Create(OpCodes.Starg,lang.Parameters[0]),O(OpCodes.Ldarg_0));
 var draw=win.Methods.Single(x=>x.Name=="Draw");
 Num(I(draw,0x198),94);I(draw,0x1a2).Operand=90f;
 var tab=win.Fields.Single(x=>x.Name=="tab");
 Action<int,string> swap=(offset,name)=>{var at=I(draw,offset);at.OpCode=OpCodes.Ldarg_0;at.Operand=null;Before(draw,at.Next,Instruction.Create(OpCodes.Ldfld,tab),Call(name));};
 swap(0x4b1,"Pages");swap(0x558,"Start");swap(0x6ca,"Count");swap(0x6ab,"Columns");swap(0x536,"Kg");
 Before(draw,I(draw,0x4d8),O(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,tab),Call("Title"));
 }
 static void Main(string[] args){
 m=ModuleDefinition.ReadModule(args[0]);if(m.Name=="ContainerFlow.dll")Server();else Client(args[2]);
 foreach(var f in m.GetTypes().SelectMany(x=>x.Methods).Where(x=>x.HasBody)){
 foreach(var op in f.Body.Instructions){
 if(op.OpCode.OperandType==OperandType.ShortInlineBrTarget)op.OpCode=(OpCode)typeof(OpCodes).GetField(op.OpCode.Code.ToString().Replace("_S","")).GetValue(null);
 if(op.OpCode==OpCodes.Ldstr)op.Operand=((string)op.Operand).Replace("1.6.3","1.6.5").Replace("1.6.2","1.6.5").Replace("Quick settings","Quick").Replace("Load & stamina","Stamina").Replace("Flea market","Flea");
 }}
 m.Assembly.Name.Version=new Version(1,6,5,0);
 foreach(var a in m.Assembly.CustomAttributes.Where(x=>x.AttributeType.Name=="AssemblyFileVersionAttribute"||x.AttributeType.Name=="AssemblyInformationalVersionAttribute"))a.ConstructorArguments[0]=new CustomAttributeArgument(m.TypeSystem.String,"1.6.5");
 m.Mvid=Guid.NewGuid();m.Write(args[1]);
 }}
