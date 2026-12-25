using System;using System.Linq;using Mono.Cecil;using Mono.Cecil.Cil;
class ClientUpdate{
static void Main(string[] args){
var m=ModuleDefinition.ReadModule(args[1]);
var attr=m.Types.Single(x=>x.Name=="Entry").CustomAttributes.Single(a=>a.AttributeType.Name=="BepInPlugin");
attr.ConstructorArguments[2]=new CustomAttributeArgument(m.TypeSystem.String,"1.6.3");
foreach(var a in m.Types.SelectMany(x=>x.Methods).Where(x=>x.HasBody).SelectMany(x=>x.Body.Instructions).Where(x=>x.OpCode==OpCodes.Ldstr))
 a.Operand=((string)a.Operand).Replace("显示服务端尺寸或已保存待生效值。只保存改动的箱子，缩小前务必清空。","名称旁为服务端当前尺寸，! 表示与右侧不同。缩容前请清空对应容器。").Replace("Shows server or pending values. Only edited cases are saved. Empty cases before shrinking them.","! = live size differs from the fields. Empty the case before shrinking it.").Replace("1.6.0","1.6.3").Replace("关闭统一重量后，恢复普通物品原重，保留容器设置。","零重物品保持不变。开启统一重量后，现金为零，普通物品每件或每满堆 0.01 公斤。").Replace("Turn off the weight override to restore item weights. Container settings stay in effect.","Zero weights stay zero. Override: cash 0 kg, other items 0.01 kg per item or full stack.");
var library=ModuleDefinition.ReadModule("CaseView.dll");
var src=library.Types.Single(x=>x.Name=="CaseView");
var dst=new TypeDefinition(src.Namespace,src.Name,src.Attributes,m.TypeSystem.Object);m.Types.Add(dst);
foreach(var f in src.Methods){
 var nf=new MethodDefinition(f.Name,f.Attributes,m.TypeSystem.String);dst.Methods.Add(nf);
 foreach(var a in f.Parameters)nf.Parameters.Add(new ParameterDefinition(a.Name,a.Attributes,m.ImportReference(a.ParameterType)));
 nf.Body.InitLocals=true;
 foreach(var v in f.Body.Variables)nf.Body.Variables.Add(new VariableDefinition(m.ImportReference(v.VariableType)));
 foreach(var inst in f.Body.Instructions){
 if(inst.Operand is MethodReference)inst.Operand=m.ImportReference((MethodReference)inst.Operand);
 if(inst.Operand is TypeReference)inst.Operand=m.ImportReference((TypeReference)inst.Operand);
 if(inst.Operand is VariableDefinition)inst.Operand=nf.Body.Variables[((VariableDefinition)inst.Operand).Index];
 nf.Body.Instructions.Add(inst);}
}
var order="武器箱 THICC武器箱 手枪箱 弹药箱 弹匣箱 手榴弹箱 插板箱 螺栓盒 物品箱 THICC物品箱 垃圾箱 医疗箱 注射器盒 食品箱 狗牌盒 海报筒 钥匙箱 钥匙串 钥匙卡盒 文件包 SICC包 钱箱 钱包 WZ钱包 Loui钱包 SheefGG钱箱 姜饼钥匙串 HotRod食品箱 Twitch狗牌盒 Discord工具箱 主播箱 开发版垃圾箱 候选武器箱 候选医疗箱 候选文件包 候选旅行箱".Split(' ');
var names=m.Types.Single(x=>x.Name=="Values").Methods.Single(x=>x.Name==".cctor").Body.Instructions.Where(x=>x.OpCode==OpCodes.Ldstr).Skip(25).Take(36).ToArray();
if(!names.Select(x=>(string)x.Operand).OrderBy(x=>x).SequenceEqual(order.OrderBy(x=>x)))throw new Exception("Key mismatch");
for(int j=0;j<36;j++)names[j].Operand=order[j];
var win=m.Types.Single(x=>x.Name=="Window");
var draw=win.Methods.Single(x=>x.HasBody&&x.Body.Instructions.Any(z=>z.Operand as string=="容器")).Body;
var head=draw.Instructions.Single(x=>x.Operand as string=="容器");
var translate=m.Types.Single(x=>x.Name=="Language").Methods.Single(x=>x.Name=="T");
var g=draw.GetILProcessor();var at=head.Next;
g.InsertBefore(at,g.Create(OpCodes.Call,translate));
g.InsertBefore(at,g.Create(OpCodes.Ldarg_0));
g.InsertBefore(at,g.Create(OpCodes.Ldfld,win.Fields.Single(x=>x.Name=="page")));
g.InsertBefore(at,g.Create(OpCodes.Call,dst.Methods.Single(x=>x.Name=="Section")));
var row=draw.Instructions.First(x=>x.Offset==0x52e);
if(row.OpCode!=OpCodes.Ldelem_Ref)throw new Exception("Layout");
at=row.Next;
g.InsertBefore(at,g.Create(OpCodes.Dup));
g.InsertBefore(at,g.Create(OpCodes.Call,translate));
g.InsertBefore(at,g.Create(OpCodes.Ldarg_0));
g.InsertBefore(at,g.Create(OpCodes.Ldfld,win.Fields.Single(x=>x.Name=="live")));
g.InsertBefore(at,g.Create(OpCodes.Ldarg_0));
g.InsertBefore(at,g.Create(OpCodes.Ldfld,win.Fields.Single(x=>x.Name=="a")));
g.InsertBefore(at,g.Create(OpCodes.Ldloc_S,draw.Variables[15]));
g.InsertBefore(at,g.Create(OpCodes.Ldfld,(FieldReference)row.Previous.Operand));
g.InsertBefore(at,g.Create(OpCodes.Ldelem_Ref));
g.InsertBefore(at,g.Create(OpCodes.Call,dst.Methods.Single(x=>x.Name=="Caption")));
at.Next.Operand=win.Fields.Single(x=>x.Name=="small");
foreach(var op in draw.Instructions.Where(x=>x.OpCode.OperandType==OperandType.ShortInlineBrTarget)){
 var longName=op.OpCode.Code.ToString().Replace("_S","");
 op.OpCode=(OpCode)typeof(OpCodes).GetField(longName).GetValue(null);
}

var body=m.Types.Single(x=>x.Name=="Language").Methods.Single(x=>x.Name=="T").Body;
var ins=body.Instructions.Single(x=>x.Operand as string=="Lightkeeper · 灯塔商人");
var il=body.GetILProcessor();var branch=ins.Next.Next;var next=(Instruction)branch.Operand;
var start=il.Create(OpCodes.Ldarg_0);branch.Operand=start;
il.InsertBefore(next,start);il.InsertBefore(next,il.Create(OpCodes.Ldstr,"BTR · 装甲车司机"));il.InsertBefore(next,il.Create(OpCodes.Call,(MethodReference)ins.Next.Operand));il.InsertBefore(next,il.Create(OpCodes.Brfalse,next));il.InsertBefore(next,il.Create(OpCodes.Ldstr,"BTR Driver"));il.InsertBefore(next,il.Create(OpCodes.Ret));
m.Assembly.Name.Version=new Version(1,6,3,0);
foreach(var a in m.Assembly.CustomAttributes.Where(x=>x.AttributeType.Name=="AssemblyFileVersionAttribute"||x.AttributeType.Name=="AssemblyInformationalVersionAttribute"))a.ConstructorArguments[0]=new CustomAttributeArgument(m.TypeSystem.String,"1.6.3");
m.Mvid=Guid.NewGuid();m.Write(args[0]);}}
