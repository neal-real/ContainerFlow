using System;using System.Linq;using Mono.Cecil;using Mono.Cecil.Cil;
class Build{
 static void Main(string[] args){
 var m=ModuleDefinition.ReadModule(args[1]);
 var w=ModuleDefinition.ReadModule("weight.dll");var t=w.Types.Single(x=>x.Name=="LightWeight");var f=t.Methods.Single(x=>x.Name=="GetKg");
 var core=m.AssemblyReferences.Single(x=>x.Name=="System.Runtime");
 foreach(var tr in w.GetTypeReferences())tr.Scope=core;
 var nt=new TypeDefinition(t.Namespace,t.Name,t.Attributes,m.TypeSystem.Object);m.Types.Add(nt);
 var nf=new MethodDefinition(f.Name,f.Attributes,m.TypeSystem.Double);nt.Methods.Add(nf);
 foreach(var a in f.Parameters)nf.Parameters.Add(new ParameterDefinition(a.Name,a.Attributes,m.TypeSystem.Object));
 nf.Body.InitLocals=true;
 foreach(var v in f.Body.Variables)nf.Body.Variables.Add(new VariableDefinition(m.ImportReference(v.VariableType)));
 foreach(var ins in f.Body.Instructions){
 if(ins.Operand is MethodReference)ins.Operand=m.ImportReference((MethodReference)ins.Operand);
 if(ins.Operand is VariableDefinition)ins.Operand=nf.Body.Variables[((VariableDefinition)ins.Operand).Index];
 nf.Body.Instructions.Add(ins);}
 var b=m.Types.Single(x=>x.Name=="Plugin").Methods.Single(x=>x.Name=="Boxes").Body;
 var kg=b.Instructions.Single(x=>x.OpCode==OpCodes.Ldc_R8&&(double)x.Operand==0.01);
 var il=b.GetILProcessor();kg.OpCode=OpCodes.Ldloc_S;kg.Operand=b.Variables[18];
 il.InsertAfter(kg,il.Create(OpCodes.Call,nf));il.InsertAfter(kg,il.Create(OpCodes.Ldloc_S,b.Variables[19]));
 var guard=new MethodDefinition("CanChange",f.Attributes,m.TypeSystem.Boolean);
 guard.Parameters.Add(new ParameterDefinition(m.TypeSystem.Double));nt.Methods.Add(guard);
 var gi=guard.Body.GetILProcessor();gi.Emit(OpCodes.Ldarg_0);gi.Emit(OpCodes.Ldc_R8,0.0);gi.Emit(OpCodes.Cgt);gi.Emit(OpCodes.Ret);
 var get=(MethodReference)b.Instructions.First(x=>x.Operand is MethodReference&&((MethodReference)x.Operand).Name=="get_Weight").Operand;
 int sites=0;
 foreach(var method in m.GetTypes().SelectMany(x=>x.Methods).Where(x=>x.HasBody)){
  var body=method.Body;
  var set=body.Instructions.SingleOrDefault(x=>x.Operand is MethodReference&&((MethodReference)x.Operand).Name=="set_Weight");
  if(set==null)continue;
  sites++;
  var begin=body==b?kg:set.Previous;
  var skip=body==b?set.Next.Next.Next.Next.Next:set.Next;
  var gen=body.GetILProcessor();
  gen.InsertBefore(begin,gen.Create(OpCodes.Dup));
  gen.InsertBefore(begin,gen.Create(OpCodes.Callvirt,get));
  gen.InsertBefore(begin,gen.Create(OpCodes.Call,guard));
  gen.InsertBefore(begin,gen.Create(OpCodes.Brtrue,begin));
  gen.InsertBefore(begin,gen.Create(OpCodes.Pop));
  gen.InsertBefore(begin,gen.Create(OpCodes.Br,skip));
  foreach(var op in body.Instructions.Where(x=>x.OpCode.OperandType==OperandType.ShortInlineBrTarget)){
   var longName=op.OpCode.Code.ToString().Replace("_S","");
   op.OpCode=(OpCode)typeof(OpCodes).GetField(longName).GetValue(null);
  }
 }
 if(sites!=2)throw new Exception("Expected exactly two weight setters");
 var l=m.Types.Single(x=>x.Name=="StandingEdit").Methods.Single(x=>x.Name=="Label").Body;
 var first=l.Instructions.First();il=l.GetILProcessor();
 var eq=(MethodReference)l.Instructions.First(x=>x.Operand is MethodReference&&((MethodReference)x.Operand).Name=="op_Equality").Operand;
 il.InsertBefore(first,il.Create(OpCodes.Ldarg_0));il.InsertBefore(first,il.Create(OpCodes.Ldstr,"656f0f98d80a697f855d34b1"));il.InsertBefore(first,il.Create(OpCodes.Call,eq));il.InsertBefore(first,il.Create(OpCodes.Brfalse,first));il.InsertBefore(first,il.Create(OpCodes.Ldstr,"BTR · 装甲车司机"));il.InsertBefore(first,il.Create(OpCodes.Ret));
 foreach(var a in m.Types.SelectMany(x=>x.Methods).Where(x=>x.HasBody).SelectMany(x=>x.Body.Instructions))if(a.Operand as string=="1.6.0")a.Operand="1.6.2";
 m.Assembly.Name.Version=new Version(1,6,2,0);
 foreach(var a in m.Assembly.CustomAttributes.Where(x=>x.AttributeType.Name=="AssemblyFileVersionAttribute"||x.AttributeType.Name=="AssemblyInformationalVersionAttribute"))a.ConstructorArguments[0]=new CustomAttributeArgument(m.TypeSystem.String,"1.6.2");
 m.Mvid=Guid.NewGuid();m.Write(args[0]);
 Console.WriteLine(string.Join(",",m.AssemblyReferences.Select(x=>x.Name)));
 }}
