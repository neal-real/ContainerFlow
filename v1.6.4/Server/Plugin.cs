using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using System.Globalization;
using System.IO;
using Path=System.IO.Path;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using System.Text.Json;
namespace ContainerFlow;
public record Metadata : IModMetadata {
    public string ModGuid {get;init;}="local.spt5.containerflow.editor";
    public string Name {get;init;}="ContainerFlow";
    public string Author {get;init;}="neal2137031142";
    public List<string> Contributors {get;init;}
    public SemanticVersioning.Version Version {get;init;}=new("1.6.4",false);
    public SemanticVersioning.Range SptVersion {get;init;}=new("~5.0.0",false);
    public bool HasPrepatcher {get;init;}
    public List<string> Incompatibilities {get;init;}=[];
    public Dictionary<string,SemanticVersioning.Range> ModDependencies {get;init;}
    public string Url {get;init;}
    public string License {get;init;}="MIT";
}
static class C {
 public static readonly string Dir=Path.GetDirectoryName(typeof(C).Assembly.Location)!;
 static readonly Dictionary<string,string> data=new();
 static C(){
  try{
   var folder=Path.GetFullPath(Path.Combine(Dir,"../../../../BepInEx/config"));
   var file=Path.Combine(folder,"ContainerFlow.settings.ini");
   if(!File.Exists(file))file=Path.Combine(folder,"local.spt5.containerflow.cfg");
   if(!File.Exists(file)){Log("First run: using two original custom boxes; open the stash editor and save.");return;}
   foreach(var line in File.ReadLines(file)){
    string l=line.Trim();int i=l.IndexOf('=');
    if(l.StartsWith('#')||l.StartsWith('[')||i<1)continue;
    data[l[..i].Trim()]=l[(i+1)..].Trim();
   }
  }catch(Exception e){Log(e.Message);data["启用插件"]="false";}
 }
 public static void Log(string s)=>Console.WriteLine("[ContainerFlow] "+s);
 public static bool Yes(string k)=>bool.TryParse(data.GetValueOrDefault(k),out var v)&&v;
 public static bool On=>!data.ContainsKey("启用插件")||Yes("启用插件");
 public static string Read(string k,string fallback="")=>data.GetValueOrDefault(k,fallback);
 public static int Num(string key,int max)=>int.TryParse(Read(key),out var n)&&n!=0?Math.Clamp(n,1,max):0;
 public static double Mult(string key)=>double.TryParse(Read(key),NumberStyles.Float,CultureInfo.InvariantCulture,out var n)&&n>=0.1&&n<=100?n:1;
 public static readonly string[] Parts=["Head","Chest","Stomach","LeftArm","RightArm","LeftLeg","RightLeg"];
 public static readonly string[] Labels=["头部","胸部","腹部","左臂","右臂","左腿","右腿"];
}
[Injectable(InjectionType.Singleton,200000)]
public class Plugin(TemplateTable table,GlobalTable globals,SeasonTable seasons,TradersTable traders):IOnLoad {
 public Task OnLoadAsync(CancellationToken token){
  if(!C.On){C.Log("OFF");return Task.CompletedTask;}
  foreach(Action a in new Action[]{Boxes,Body,Flea,Season})try{a();}catch(Exception e){C.Log(a.Method.Name+" ERROR "+e);}
  return Task.CompletedTask;
 }
 static readonly Dictionary<string,double> IndependentWeight=new();
 internal static void SnapshotBoxes(TemplateTable table,Dictionary<string,int> values){
  if(table==null || !C.On)return;
  var map=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(C.Dir,"boxes.json")));
  GearGrids.Extend(map);
  foreach(var (label,id) in map){
   if(!table.Items.TryGetValue(id,out var t))continue;
   int gridIndex=GearGrids.Index(label);
   var g=t.Properties?.Grids?.ElementAtOrDefault(gridIndex)?.Properties;
   if(g?.CellsH is not int w || g.CellsV is not int h || w<=0 || h<=0)continue;
   double kg=IndependentWeight.GetValueOrDefault(id,t.Properties.Weight);
   if(!double.IsFinite(kg)||kg<0)continue;
   bool custom=C.Read("自定义容器").Split('|').Any(row=>{
    var f=row.Split(' ',StringSplitOptions.RemoveEmptyEntries);
    return f.Length>=2&&f[0].Equals(id,StringComparison.OrdinalIgnoreCase)&&int.TryParse(f[1],out var index)&&index==gridIndex;
   });
   var actual=FormattableString.Invariant($"{w} {h} {kg:R}");
   values[$"BOX|{label}|{actual}|{C.Read(label)}"]=custom?1:0;
  }
 }
 void Boxes(){
  var map=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(C.Dir,"boxes.json")));
  GearGrids.Extend(map);
  int count=0,weights=0;
  void Apply(string s){
   try{
    var f=s.Split(' ',StringSplitOptions.RemoveEmptyEntries);
    if(f.Length!=5||f[0].Length!=24||!f[0].All(Uri.IsHexDigit))throw new FormatException();
    var p=table.Items[f[0]].Properties;
    var g=p.Grids.ElementAt(int.Parse(f[1])).Properties;
    int w=int.Parse(f[2]),h=int.Parse(f[3]);double kg=double.Parse(f[4],CultureInfo.InvariantCulture);
    if(w<1||h<1||w>100||h>100||kg<0||!double.IsFinite(kg))throw new FormatException();
    g.CellsH=w;g.CellsV=h;if(!GearGrids.ResizeOnly(f[1])&&LightWeight.CanChange(p.Weight))p.Weight=kg;count++;
   }catch(Exception){C.Log("Invalid box skipped: "+s);}
  }
  foreach(var (label,id) in map){
   string v=C.Read(label,label=="弹匣箱"?"12 12 0.94":label=="手榴弹箱"?"12 12 1":"");
   if(v!="")Apply(id+GearGrids.Token(label)+v);
  }
  foreach(var x in C.Read("自定义容器").Split('|',StringSplitOptions.RemoveEmptyEntries))Apply(x);
  if(C.Yes("物品统一为0.01公斤")){
   bool all=C.Yes("统一重量包括容器");
   if(all)foreach(var id in map.Values)if(table.Items.TryGetValue(id,out var box)&&box.Properties!=null)IndependentWeight[id]=box.Properties.Weight;
   foreach(var t in table.Items.Values)if(t.Type=="Item"&&t.Properties is {} p&&(all||p.Grids?.Any()!=true)){
    if(!LightWeight.CanChange(p.Weight))continue;
    p.Weight=LightWeight.GetKg(t,p);weights++;
   }
  }
  C.Log($"boxes={count} lightItems={weights}");
 }
 void Flea(){
  var f=globals.Configuration.RagFair;
  if(f==null)return;
  if(C.Yes("跳蚤买卖免等级")){
   f.MinUserLevel=1;
   foreach(var cat in table.Handbook?.Categories??[])if(cat.RagfairLevelToTrade>1)cat.RagfairLevelToTrade=1;
   foreach(var item in table.Items.Values)if(item.Properties?.RagfairLevelToTrade>1)item.Properties.RagfairLevelToTrade=1;
   C.Log("Flea minimum level 1; prohibited trades unchanged");
  }
  int cap=C.Num("同时上架上限",200);
  if(cap<=0)return;
  if(f.MaxActiveOfferCount is not {Count:>0}){C.Log("Missing reputation tiers, skipped offer limit");return;}
  foreach(var tier in f.MaxActiveOfferCount){
   tier.Count=cap;tier.CountForSpecialEditions=cap;
  }
  C.Log($"Flea limit {cap}, tiers={f.MaxActiveOfferCount.Count}");
 }
 void Body(){
  var config=globals.Configuration;
  var s=config.Stamina;
  float k=(float)C.Mult("负重阈值倍率");
  Vector3 Scale(Vector3 v)=>new(v.X*k,v.Y*k,v.Z*k);
  s.BaseOverweightLimits=Scale(s.BaseOverweightLimits);s.WalkOverweightLimits=Scale(s.WalkOverweightLimits);
  s.WalkSpeedOverweightLimits=Scale(s.WalkSpeedOverweightLimits);s.SprintOverweightLimits=Scale(s.SprintOverweightLimits);
  s.Capacity*=C.Mult("体力上限倍率");s.BaseRestorationRate*=C.Mult("体力恢复倍率");
  s.HandsCapacity*=C.Mult("手臂耐力上限倍率");s.HandsRestoration*=C.Mult("手臂耐力恢复倍率");
  C.Log($"carry x{k} stamina={s.Capacity} hands={s.HandsCapacity}");
 }
 void Season(){
  bool ui=C.Yes("开放赛季页面领取条件"),shop=C.Yes("解锁赛季交易");
  if(!shop&&!ui)return;
  int opened=0,offers=0;
  foreach(var entry in seasons.Active?.Season?.SeasonalRewards??[]){
   if(ui){entry.Conditions=[];opened++;}
   if(!shop)continue;
   foreach(var r in entry.Rewards??[]){
    if(r.Type!=RewardType.AssortmentUnlock)continue;
    try{
     string tid=r.TraderId?.ToString();
     if(tid?.Length!=24||r.Items?.Count is not >0){C.Log("Missing trader/items: "+entry.Id.ToString());continue;}
     var a=traders.GetTrader(tid)?.Assort;
     if(a?.Items==null||a.BarterScheme==null||a.LoyalLevelItems==null)continue;
     var items=r.Items.Select(i=>i with {}).ToList();var root=items[0];
     if(items.Any(x=>a.Items.Any(y=>y.Id==x.Id))||a.BarterScheme.ContainsKey(root.Id))continue;
     var price=seasons.BattlePassAssort?.GetValueOrDefault(r.Id)?.BarterScheme;
     if(price?.Count is not >0){
      double amount=table.Handbook?.Items?.FirstOrDefault(x=>x.Id==root.Template)?.Price??0;
      if(amount<=0){C.Log("Missing price "+root.Template.ToString());continue;}
      price=[[new BarterScheme{Template="5449016a4bdc2d6f028b456f",Count=amount}]];
     }
     root.ParentId=root.SlotId="hideout";root.Upd=root.Upd is null?new Upd():root.Upd with {};
     root.Upd.UnlimitedCount=true;root.Upd.StackObjectsCount=999;
     a.LoyalLevelItems[root.Id]=1;a.BarterScheme[root.Id]=price;a.Items.AddRange(items);offers++;
     C.Log($"trade {tid} {root.Template}");
    }catch(Exception e){C.Log("Season skipped: "+e.Message);}
   }
  }
  C.Log($"season conditions cleared={opened} added trades={offers}");
 }
}
[Injectable(InjectionType.Singleton,200000)]
public class ProfileSettings : SaveLoadRouter {
 internal static readonly Dictionary<SkillTypes,string> keys=new Dictionary<SkillTypes,string>{
    {SkillTypes.Endurance,"耐力"},
    {SkillTypes.Strength,"力量"},
    {SkillTypes.Vitality,"生命力"},
    {SkillTypes.Health,"健康"},
    {SkillTypes.StressResistance,"抗压能力"},
    {SkillTypes.Metabolism,"代谢"},
    {SkillTypes.Immunity,"免疫力"},
    {SkillTypes.Perception,"感知"},
    {SkillTypes.Intellect,"智力"},
    {SkillTypes.Attention,"专注"},
    {SkillTypes.Charisma,"魅力"},
    {SkillTypes.Memory,"记忆"},
    {SkillTypes.MagDrills,"弹匣训练"},
    {SkillTypes.Pistol,"手枪"},
    {SkillTypes.Revolver,"左轮手枪"},
    {SkillTypes.SMG,"冲锋枪"},
    {SkillTypes.Assault,"突击步枪"},
    {SkillTypes.Shotgun,"霰弹枪"},
    {SkillTypes.Sniper,"狙击步枪"},
    {SkillTypes.LMG,"轻机枪"},
    {SkillTypes.HMG,"重机枪"},
    {SkillTypes.Launcher,"发射器"},
    {SkillTypes.AttachedLauncher,"下挂发射器"},
    {SkillTypes.Throwing,"投掷"},
    {SkillTypes.Misc,"其他武器"},
    {SkillTypes.Melee,"近战"},
    {SkillTypes.DMR,"精确射手步枪"},
    {SkillTypes.DrawMaster,"快速拔枪"},
    {SkillTypes.AimMaster,"瞄准精通"},
    {SkillTypes.RecoilControl,"后坐力控制"},
    {SkillTypes.TroubleShooting,"故障排除"},
    {SkillTypes.Sniping,"狙击技巧"},
    {SkillTypes.CovertMovement,"隐蔽移动"},
    {SkillTypes.ProneMovement,"匍匐移动"},
    {SkillTypes.FirstAid,"急救"},
    {SkillTypes.FieldMedicine,"战地医疗"},
    {SkillTypes.Surgery,"外科手术"},
    {SkillTypes.LightVests,"轻型护甲"},
    {SkillTypes.HeavyVests,"重型护甲"},
    {SkillTypes.WeaponModding,"武器改装"},
    {SkillTypes.AdvancedModding,"高级改装"},
    {SkillTypes.NightOps,"夜间行动"},
    {SkillTypes.SilentOps,"静默行动"},
    {SkillTypes.Lockpicking,"开锁"},
    {SkillTypes.Search,"搜索"},
    {SkillTypes.WeaponTreatment,"武器维护"},
    {SkillTypes.Freetrading,"自由交易"},
    {SkillTypes.Auctions,"拍卖"},
    {SkillTypes.Cleanoperations,"清理行动"},
    {SkillTypes.Barter,"物物交换"},
    {SkillTypes.Shadowconnections,"地下关系"},
    {SkillTypes.Taskperformance,"任务执行"},
    {SkillTypes.BearAssaultoperations,"BEAR突击行动"},
    {SkillTypes.BearAuthority,"BEAR威望"},
    {SkillTypes.BearAksystems,"BEAR的AK系统"},
    {SkillTypes.BearHeavycaliber,"BEAR大口径"},
    {SkillTypes.BearRawpower,"BEAR蛮力"},
    {SkillTypes.UsecArsystems,"USEC的AR系统"},
    {SkillTypes.UsecDeepweaponmodding,"USEC深度改装"},
    {SkillTypes.UsecLongrangeoptics,"USEC远程瞄具"},
    {SkillTypes.UsecNegotiations,"USEC谈判"},
    {SkillTypes.UsecTactics,"USEC战术"},
    {SkillTypes.AimDrills,"瞄准训练"},
    {SkillTypes.HideoutManagement,"藏身处管理"},
    {SkillTypes.Crafting,"制作"},
   };
 protected override IEnumerable<HandledRoute> GetHandledRoutes()=>[new HandledRoute("containerflow-profile",false)];
 protected override SptProfile HandleLoadInternal(SptProfile profile){
  if(!C.On||profile?.CharacterData?.PmcData is not {} pmc)return profile;
  try{
   StandingEdit.Apply(pmc);
   int changes=0;
   foreach(var skill in pmc.Skills?.Common??[])if(keys.TryGetValue(skill.Id,out var label)){
    int min=100*C.Num(label,51);
    if(min>skill.Progress){skill.Progress=min;changes++;}
   }
   for(int i=0;i<C.Parts.Length;i++){
    int max=C.Num(C.Labels[i],9999);
    var h=pmc.Health?.BodyParts?.GetValueOrDefault(C.Parts[i])?.Health;
    if(max==0||h?.Maximum is not >0||h.Maximum==max||h.Current==null)continue;
    double fraction=h.Current.Value/h.Maximum.Value; h.Maximum=max;
    h.Current=fraction<=0?0:Math.Clamp(Math.Round(max*fraction),1,max);changes++;
   }
   if(changes>0)C.Log($"PMC changes={changes}");
  }catch(Exception e){C.Log("Profile: "+e.Message);}
  return profile;
 }
}
public class PanelRequest:SPTarkov.Server.Core.Models.Utils.IRequestData {}
[Injectable]
public class PanelRouter:StaticRouter {
 public PanelRouter(SPTarkov.Server.Core.Utils.JsonUtil json,SPTarkov.Server.Core.Helpers.Profile.ProfileHelper profiles,GlobalTable globals,TradersTable traders,TemplateTable templates):base(json,new RouteAction[]{
  new RouteAction<PanelRequest>("/containerflow/pmc/v1",(_,q,session,_,_)=>{
    try{return ValueTask.FromResult(Snapshot(profiles.GetPmcProfile(session),globals,traders,templates));}
    catch(Exception e){C.Log("Snapshot failed "+e.Message);return ValueTask.FromResult("{}");}
  })}){}
 public static string Snapshot(PmcData p,GlobalTable globals=null,TradersTable traders=null,TemplateTable templates=null){
  var values=new Dictionary<string,int>();
  foreach(var skill in p.Skills?.Common??[])
   if(ProfileSettings.keys.TryGetValue(skill.Id,out var name))values[name]=Math.Clamp((int)Math.Floor(skill.Progress/100d),0,51);
  for(int i=0;i<C.Parts.Length;i++)
   if(p.Health?.BodyParts?.GetValueOrDefault(C.Parts[i])?.Health?.Maximum is double hp)
     values[C.Labels[i]]=Math.Max(1,(int)Math.Round(hp));
  try{
   var info=p.RagfairInfo;
   if(info!=null){
    var now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    values["在售数量"]=info.Offers?.Count(o=>o!=null&&(!o.EndTime.HasValue||o.EndTime.Value>now))??0;
    var f=globals?.Configuration?.RagFair;
    if(f!=null){
     values["市场等级"]=(int)f.MinUserLevel;
     var rating=info.Rating??0;
     var rows=f.MaxActiveOfferCount;
     var tier=rows?.Where(x=>rating>=x.From&&rating<=x.To).OrderByDescending(x=>x.From).FirstOrDefault()
       ??rows?.Where(x=>rating>=x.From).OrderByDescending(x=>x.From).FirstOrDefault();
     if(tier!=null){
      values["普通名额"]=tier.Count;
      values["特殊名额"]=tier.CountForSpecialEditions>0?tier.CountForSpecialEditions:tier.Count;
     }
    }
   }
  }catch(Exception e){C.Log("Market status unavailable "+e.Message);}
  try{Plugin.SnapshotBoxes(templates,values);}catch(Exception e){C.Log("Box status unavailable "+e.Message);}
  StandingEdit.Snapshot(p,values);
  return JsonSerializer.Serialize(values);
 }
}
internal static class StandingEdit {
 static string Label(string id)=>id switch {
  "54cb50c76803fa8b248b4571"=>"Prapor · 毛商",
  "54cb57776803fa99248b456e"=>"Therapist · 大妈",
  "579dc571d53a0658a154fbec"=>"Fence · 黑商",
  "58330581ace78e27b8b10cee"=>"Skier · 滑雪者",
  "5935c25fb3acc3127c3d8cd9"=>"Peacekeeper · 美商",
  "5a7c2eca46aef81a7ca2145d"=>"Mechanic · 机械师",
  "5ac3b934156ae10c4430e83c"=>"Ragman · 服装商",
  "5c0647fdd443bc2504c2d371"=>"Jaeger · 耶格",
  "6617beeaa9cfa777ca915b7c"=>"Ref · 裁判",
  "638f541a29ffd1183d187f57"=>"Lightkeeper · 灯塔商人",
  "656f0f98d80a697f855d34b1"=>"BTR · 装甲车司机",
  _=>null
 };
 internal static void Snapshot(PmcData p,Dictionary<string,int> values){
  if(p.Id is not MongoId actor||p.TradersInfo==null)return;
  foreach(var (key,info) in p.TradersInfo){
   if(info?.Standing is not double value||!double.IsFinite(value))continue;
   string id=key.ToString();
   var label=Label(id);
   if(label==null)continue;
   values[$"TR|{actor}|{id}|{label}"]=(int)Math.Round(value*10000);
  }
 }
 internal static void Apply(PmcData p){
  if(p.Id is not MongoId actor||p.TradersInfo==null)return;
  var path=Path.GetFullPath(Path.Combine(C.Dir,"../../../../BepInEx/config","ContainerFlow.traders."+actor.ToString()+".json"));
  if(!File.Exists(path))return;
  try{
   var edits=JsonSerializer.Deserialize<Dictionary<string,int[]>>(File.ReadAllText(path));
   if(edits==null)return;
   var todo=new List<(TraderInfo info,double value)>();
   foreach(var (id,pair) in edits){
    if(Label(id)==null||pair?.Length!=2||pair[1] is < -999999 or >999999||
       !p.TradersInfo.TryGetValue(id,out var t)||t?.Standing is not double old||Math.Round(old*10000)!=pair[0]){
     C.Log("Trader edit skipped: stale or invalid "+id);continue;
    }
    todo.Add((t,pair[1]/10000d));
   }
   File.Move(path,path+".processed",true);
   foreach(var (info,value) in todo)info.Standing=value;
   C.Log($"Trader standings applied={todo.Count} skipped={edits.Count-todo.Count}");
  }catch(Exception ex){C.Log("Trader edit error "+ex.Message);}
 }
}
