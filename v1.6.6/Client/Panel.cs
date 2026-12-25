using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text.Json;
using HarmonyLib;
using EFT.InputSystem;
using System.IO;
using System.Globalization;
using System.Reflection;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using EFT.UI;
using EFT.UI.Screens;
using UnityEngine;
using UnityEngine.UI;
using static FlowPanel.Values;
using Il2CppInterop.Runtime.InteropTypes;
namespace FlowPanel;
[BepInPlugin("local.spt5.containerflow.editor","ContainerFlow","1.6.6")]
public sealed class Entry:BasePlugin {
 internal static ConfigEntry<bool> Enabled;
 internal static ConfigEntry<KeyCode> Hotkey;
 internal static BepInEx.Logging.ManualLogSource L;
 public static bool Escape(ECommand __0,ref InputNode.ETranslateResult __result){
  if(__0!=ECommand.Escape||!Window.BlockEscape())return true;
  __result=InputNode.ETranslateResult.Block;return false;
 }
 public override void Load(){
  L=Log;
  Language.Init(Data.Folder);
  Enabled=Config.Bind("仓库面板","启用修改功能",true,"仅允许在个人仓库打开修改面板。关闭立即收起，保留已保存的数值。 / Enable the stash editor. Disabling it keeps saved changes.");
  Hotkey=Config.Bind("仓库面板","面板快捷键",KeyCode.F9,"按一次打开，再按关闭。避免使用游戏已有按键。F12、Escape 和 None 自动回退至 F9。 / Toggle the panel. F12, Escape and None fall back to F9.");
  AddComponent<Window>();
  try{new Harmony("local.spt5.containerflow.escape").Patch(
   AccessTools.Method(typeof(InventoryScreen),"TranslateCommand",new[]{typeof(ECommand)}),
   prefix:new HarmonyMethod(typeof(Entry),nameof(Escape)));
  }catch(Exception e){L.LogError(e);}
  Log.LogInfo("ContainerFlow 1.6.6 | stash only");
 }
}
internal static class Gate {
 static object settings;
 static PropertyInfo displaying;
 internal static bool SettingsVisible(){
  try{
   if(settings==null){
    foreach(var p in IL2CPPChainloader.Instance.Plugins.Values){
     var instance=p.Instance;
     if(instance==null||!instance.GetType().Name.Contains("ConfigurationManager",StringComparison.OrdinalIgnoreCase))continue;
     var prop=instance.GetType().GetProperty("DisplayingWindow",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
     if(prop?.PropertyType!=typeof(bool))continue;
     settings=instance;displaying=prop;break;
    }
   }
   return settings!=null&&(bool)displaying.GetValue(settings);
  }catch{return true;}
 }
 internal static bool Allows(){
  if(!Entry.Enabled.Value||!Application.isFocused)return false;
  var m=EftScreenManager._instance;
  var top=m?.CurrentScreenController;
  if(top==null||top.ScreenType!=EEftScreenType.Inventory)return false;
  var root=m.RootScreenType;
  if(root!=EEftScreenType.MainMenu&&root!=EEftScreenType.Inventory)return false;
  var ctl=((IIl2CppObjectBase)top).TryCast<InventoryScreen.InventoryScreenController>();
  if(ctl==null||ctl.InRaid)return false;
  var ui=ItemUiContext.Instance;
  if(!ui||ui.ContextType!=EItemUiContextType.InventoryScreen)return false;
  var common=CommonUI.Instance;
  if(!common)return false;
  var s=common.InventoryScreen;
  if(!s||!s.gameObject.activeInHierarchy||s.CurrentTab!=EInventoryTab.Gear)return false;
  var p=s._simpleStashPanel;
  if(!p||!p.gameObject.activeInHierarchy)p=s.GetComponentInChildren<SimpleStashPanel>();
  if(!p||!p.gameObject.activeInHierarchy)return false;
  var sort=p._gridSortPanel;
  var id=(p._item??sort?._item)?.Id;
  var inv=s._inventoryController;
  return !string.IsNullOrEmpty(id)&&inv?.Inventory?.Stash?.Id==id&&
     (p._inventoryController??sort?._controller??inv)?.Inventory?.Stash?.Id==id;
 }
}
internal static class Data {
 internal static readonly string Folder=Path.GetFullPath(Path.Combine(Path.GetDirectoryName(typeof(Entry).Assembly.Location),"../../config"));
 static readonly string FileName=Path.Combine(Folder,"ContainerFlow.settings.ini");
 static readonly string Old=Path.Combine(Folder,"local.spt5.containerflow.cfg");
 internal static string[] Read(){
  var a=(string[])defaults.Clone();var f=File.Exists(FileName)?FileName:Old;
  if(File.Exists(f))foreach(var line in File.ReadLines(f)){
    int p=line.IndexOf('=');if(p<1)continue;
    int k=Array.IndexOf(names,line[..p].Trim());if(k>=0)a[k]=line[(p+1)..].Trim();
  }
  for(int i=8;i<=22;i++)if(a[i]=="0")a[i]="";
  for(int i=3;i<=7;i++)if(string.IsNullOrEmpty(a[i]))a[i]="1";
  return a;
 }
 internal static void Save(string[] a,string[] saved,string[] original){
  var edits=Enumerable.Range(0,names.Length).Where(i=>a[i]!=saved[i]).ToArray();
  if(edits.Length==0)return;
  Directory.CreateDirectory(Folder);
  var f=File.Exists(FileName)?FileName:Old;
  var lines=File.Exists(f)?File.ReadAllLines(f).ToList():new List<string>();
  var disk=Read();
  foreach(int i in edits){
   if(i>=25&&i<=150 && (disk[i]!=original[i]||disk[151]!=original[151]))
    throw new InvalidOperationException("容器配置已变化，请重新打开面板。");
   int pos=lines.FindLastIndex(l=>l.IndexOf('=') is int n && n>0 && l[..n].Trim()==names[i]);
   var entry=names[i]+" = "+a[i];
   if(pos<0)lines.Add(entry);else lines[pos]=entry;
  }
  var tmp=FileName+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.WriteAllLines(tmp,lines);
   if(File.Exists(FileName)){
    var dir=Path.Combine(Folder,"ContainerFlow.Backups");Directory.CreateDirectory(dir);
    var backup=Path.Combine(dir,DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff")+".ini");
    File.Replace(tmp,FileName,backup);
   }else File.Move(tmp,FileName);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
  foreach(int i in edits)original[i]=a[i];
 }
 internal static void BindBoxes(Dictionary<string,int> live,string[] original,string[] a,string[] saved,HashSet<int> ready){
  ready.Clear();
  foreach(var pair in live){
   if(!pair.Key.StartsWith("BOX|"))continue;
   var parts=pair.Key.Split('|');if(parts.Length!=4)continue;
   int i=Array.IndexOf(names,parts[1]);if(i<25||i>150)continue;
   string value=original[i]!=""&&original[i]!=parts[3]&&pair.Value==0?original[i]:parts[2];
   var v=value.Split(' ',StringSplitOptions.RemoveEmptyEntries);
   if(v.Length!=3||!int.TryParse(v[0],out var x)||x<1||x>100||!int.TryParse(v[1],out var y)||y<1||y>100||
    !double.TryParse(v[2],NumberStyles.Float,CultureInfo.InvariantCulture,out var kg)||!double.IsFinite(kg)||kg<0)continue;
   if(a[i]==saved[i])a[i]=saved[i]=value;
   if(pair.Value==0)ready.Add(i);
  }
 }
 internal static string Number(string raw,int max){
  if(string.IsNullOrWhiteSpace(raw))return "";
  return decimal.TryParse(raw,NumberStyles.Integer,CultureInfo.InvariantCulture,out var v)
    ?Math.Clamp(v,1,max).ToString(CultureInfo.InvariantCulture):"";
 }
 internal static async Task<Dictionary<string,int>> Fetch(){
  try{
   var t=AppDomain.CurrentDomain.GetAssemblies().Select(x=>x.GetType("SPTushonka.Common.Http.RequestHandler")).First(x=>x!=null);
   var send=t.GetMethod("PostJsonAsync",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static,null,[typeof(string),typeof(string)],null).CreateDelegate<Func<string,string,Task<string>>>();
   string result=await send("/containerflow/pmc/v1","{}").WaitAsync(TimeSpan.FromSeconds(7)).ConfigureAwait(false);
   return JsonSerializer.Deserialize<Dictionary<string,int>>(result)??new();
  }catch(Exception e){Entry.L?.LogError("CF snapshot: "+e.Message);return new();}
 }
}
public sealed class Window:MonoBehaviour {
 public Window(IntPtr p):base(p){}
 static Window current;static int escFrame=-1;
 GameObject shield;
 bool open,confirm,reported,pending,unfocus;
 bool fallback,replace;
 void BasicKeys(){
  if(edit<0)return;
  if(Input.GetKeyDown((KeyCode)13)||Input.GetKeyDown((KeyCode)271)){Commit();return;}
  if(Input.GetKeyDown((KeyCode)8)){input=input.Length==0?"":input[..^1];replace=false;return;}
  if(Input.GetKeyDown((KeyCode)127)){input="";replace=false;return;}
  for(int n=0;n<=9;n++)if(Input.GetKeyDown((KeyCode)(48+n))||Input.GetKeyDown((KeyCode)(256+n))){
   if(replace)input="";replace=false;if(input.Length<12)input+=n;return;
  }
  if(edit>=names.Length&&(Input.GetKeyDown((KeyCode)45)||Input.GetKeyDown((KeyCode)269))){
   input=replace?"-":input.StartsWith("-")?input[1..]:"-"+input;replace=false;return;
  }
  if(Input.GetKeyDown((KeyCode)46)||Input.GetKeyDown((KeyCode)266)){
   if(replace)input="";replace=false;if(!input.Contains('.'))input+=".";
  }
 }
 void Fallback(Exception e){fallback=true;Entry.L.LogError("CF basic input: "+e.Message);}
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 static GUIStyle NativeStyle(float f)=>new GUIStyle(GUI.skin.textField){fontSize=(int)(16*f),alignment=TextAnchor.MiddleCenter};
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 static void ClearFocus()=>GUI.FocusControl(null);
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 static string Focused()=>GUI.GetNameOfFocusedControl();
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 string Native(string id,float l,float t,float w,string old){
  GUI.SetNextControlName(id);
  return GUI.TextField(R(l,t,w,29),old,field);
 }
 string[] a,saved,original;
 readonly HashSet<int> ready=new();
 int tab,page,edit=-1,col;
 string input="",status="";
 float scale,x,y;
 GUIStyle label,button,small,title,field;
 Task<Dictionary<string,int>> loading;
 Dictionary<string,int> live=new();
 const int unlock=209,cap=210;
 static readonly string[] tabs={"特殊一键设置","负重与耐力","角色技能","身体血量","容器设置","跳蚤市场","商人好感","安全箱","背包"};
 static readonly int[] first={0,1,2,23,24};
 static readonly string[] hints={"零重物品保持不变。开启统一重量后，现金为零，普通物品每件或每满堆 0.01 公斤。","输入 0.1 至 100 倍。1 为原始数值。","技能下限 1–51 级。未设置时显示当前等级，清空可取消设置。","血量上限至少为 1。未设置时显示当前上限，清空可取消设置。","名称旁为服务端当前尺寸，! 表示与右侧不同。缩容前请清空对应容器。","免等级仅调整买卖门槛，禁售和手续费规则不变。上限按在售条目计算。","只对当前 PMC 修改一次，支持负数和小数。商人等级仍受角色等级和交易额限制。","安全箱按分区修改。编号后是原始尺寸，末尾是当前尺寸。缩小前请清空对应分区。","警告：同款 AI 背包也会同步修改！分区独立，缩小前请清空对应分区。"};
 void Protect(){
  if(!shield){
   shield=new GameObject("ContainerFlow.Block");
   var c=shield.AddComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=32000;
   shield.AddComponent<GraphicRaycaster>();
   var child=new GameObject("ContainerFlow.Mask");child.transform.SetParent(shield.transform,false);
   var image=child.AddComponent<Image>();image.color=new Color(0,0,0,.001f);image.raycastTarget=true;
   var r=image.rectTransform;r.anchorMin=new Vector2(0,0);r.anchorMax=new Vector2(1,1);r.sizeDelta=new Vector2(0,0);r.anchoredPosition=new Vector2(0,0);
  }
  shield.SetActive(true);
 }
 Rect R(float l,float t,float w,float h)=>new(x+l*scale,y+t*scale,w*scale,h*scale);
 static Color Ink=>new Color(.9f,.94f,.95f,1);
 static Color Mint=>new Color(.4f,.92f,.76f,1);
 void Fill(float l,float t,float w,float h,Color c){GUI.color=c;GUI.DrawTexture(R(l,t,w,h),Texture2D.whiteTexture);}
 void Txt(float l,float t,float w,string msg,GUIStyle style=null,bool accent=false){GUI.color=accent?Mint:Ink;GUI.Label(R(l,t,w,34),Language.T(msg),style??label);}
 bool Btn(float l,float t,float w,string msg,bool active=false,float h=36){
  GUI.color=active?Mint:Ink;return GUI.Button(R(l,t,w,h),Language.T(msg),button);
 }
 internal static bool BlockEscape()=>current?.open==true||escFrame==UnityEngine.Time.frameCount;
 bool Dirty()=>!a.SequenceEqual(saved);
 void Hide(){open=false;confirm=false;if(shield)shield.SetActive(false);current=null;}
 void Suspend(){Commit();pending=Dirty();Hide();}
 void Exit(){
  Commit();
  if(!Dirty()){pending=false;Hide();return;}
  confirm=true;status="";
 }
 void Save(bool leave=true){
  Commit();
  if(!Gate.Allows()){Suspend();return;}
  try{
   Data.Save(a,saved,original);SaveShops();saved=(string[])a.Clone();pending=false;confirm=false;unfocus=true;
   status="已保存，重启服务端和游戏生效。";
   if(leave)Hide();
  }
  catch(Exception e){Entry.L.LogError(e);status=e is InvalidOperationException?e.Message:"保存失败，请检查文件权限。";}
 }
 void Fault(Exception e){pending=a!=null&&saved!=null&&Dirty();Hide();if(!reported){reported=true;Entry.L.LogError("CF panel "+e);}}
 public void OnDisable(){if(open)Suspend();}
 public void OnDestroy(){Hide();if(shield)UnityEngine.Object.Destroy(shield);}
 public void Update(){
  try{
   if(!Entry.Enabled.Value){if(open)Suspend();return;}
   if(open&&(!Gate.Allows()||Input.GetKeyDown(KeyCode.F12))){Suspend();return;}
   if(open&&Input.GetKeyDown(KeyCode.Escape)){
    escFrame=UnityEngine.Time.frameCount;
    if(confirm)confirm=false;else Exit();return;
   }
   if(open&&!confirm&&fallback)BasicKeys();
   var key=Entry.Hotkey.Value;
   if(key is KeyCode.None or KeyCode.F12 or KeyCode.Escape)key=KeyCode.F9;
   if(!Input.GetKeyDown(key))return;
   if(open){if(confirm)confirm=false;else Exit();return;}
   if(!Gate.Allows()||Gate.SettingsVisible()||Input.GetKeyDown(KeyCode.F12))return;
   if(!pending){actor=null;ready.Clear();a=Data.Read();original=(string[])a.Clone();saved=(string[])a.Clone();}
   live.Clear();loading=Data.Fetch();status="";unfocus=true;Protect();open=true;current=this;confirm=pending;
  }catch(Exception e){Fault(e);}
 }
 void Styles(){
  float f=Math.Min(1.2f,Math.Min(Screen.width*.90f/1152,Screen.height*.79f/516));
  x=(Screen.width-1152*f)/2;y=(Screen.height-516*f)/2;
  if(f==scale&&field!=null)return;
  scale=f;
  GUIStyle Text(int size)=>new GUIStyle(GUI.skin.label){fontSize=(int)(size*f),alignment=TextAnchor.MiddleLeft};
  label=Text(15);small=Text(13);title=Text(20);
  button=new GUIStyle(GUI.skin.button){fontSize=(int)(15*f),alignment=TextAnchor.MiddleCenter};
  field=button;if(!fallback)try{field=NativeStyle(f);}catch(Exception e){Fallback(e);}
 }
 string Get(int i,int j){
  if(i>=25&&i<=150){
   var v=a[i].Split(' ',StringSplitOptions.RemoveEmptyEntries);
   return v.Length==3?v[j]:"";
  }
  if(i>=names.Length)return a[i];
  if(a[i]==""&&live.TryGetValue(names[i],out var n))return n.ToString();
  return a[i];
 }
 void Commit(){
  if(edit<0)return;
  int i=edit;edit=-1;
  string before=Get(i,col);
  if(input==before)return;
  if(i>=names.Length){
   if(!decimal.TryParse(input.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out var value)||Math.Abs(value)>99.9999m){
    status="好感输入无效，已保留原值。";return;
   }
   a[i]=Display((int)Math.Round(value*10000m,MidpointRounding.AwayFromZero));status="";
  }else if(i==cap){
   if(string.IsNullOrWhiteSpace(input)){a[i]="";status="已选择按信誉计算上限。";return;}
   var limit=Data.Number(input,200);
   if(limit==""){status="上限需为整数，已保留原值。";return;}
   a[i]=limit;status="";
  }else if(i>=8&&i<=22||i>=152){
   var n=Data.Number(input,i>=16&&i<=22?9999:51);
   if(input!=""&&n==""){status="请输入整数，已保留原值。";return;}
   a[i]=n;
  }else{
   if(!decimal.TryParse(input,NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out var n)){
    status="请输入数字，已保留原值。";return;
   }
   if(i<=7)a[i]=Math.Clamp(n,.1m,100m).ToString("0.########",CultureInfo.InvariantCulture);
   else{
    var fields=new[]{Get(i,0),Get(i,1),Get(i,2)};
    fields[col]=(col<2?Math.Clamp(decimal.Truncate(n),1,100):Math.Clamp(n,0,99999)).ToString("0.########",CultureInfo.InvariantCulture);
    a[i]=string.Join(" ",fields);
   }
  }
 }
 void Field(int i,int j,float l,float t,float w){
  string id="cf_"+i+"_"+j;
  bool active=edit==i&&col==j;
  var old=active?input:Get(i,j);
  GUI.color=a[i]!=saved[i]?Mint:Ink;
  string value=old;
  if(!fallback)try{value=Native(id,l,t,w,old);}catch(Exception e){Fallback(e);}
  if(fallback){
   if(Btn(l,t,w,active?input+"|":old,active,29)){Commit();edit=i;col=j;input=Get(i,j);replace=true;status="直接键入数字，回车或点击下一项。";}
   return;
  }
  if(value!=old){
   if(!active){Commit();edit=i;col=j;}
   input=value.Length>12?value[..12]:value;status="";
  }
 }
 void GridValue(int i,int k){
  int l=20+k%3*373,t=131+k/3*39;
  Fill(l,t,365,35,new Color(.108f,.144f,.17f,1));
  Txt(l+10,t,250,names[i],label,a[i]!=saved[i]);
  Field(i,0,l+276,t+3,82);
 }
 void Move(int target){Commit();page=target;unfocus=true;}
 void Prompt(){
  Fill(0,0,1152,516,new Color(.04f,.06f,.08f,.98f));
  Fill(341,142,470,232,new Color(.105f,.14f,.167f,1));Fill(341,142,470,3,Mint);
  Txt(371,168,400,"是否确认保存修改？",title);
  Txt(371,213,409,status==""?"保存并退出后，重启本机服务端和游戏生效。":status,label,true);
  Txt(371,247,410,"取消可返回编辑。技能和血量修改会写入存档。",small);
  if(Btn(371,304,194,"取消")){confirm=false;status="";unfocus=true;}
  if(Btn(586,304,194,"保存",true))Save();
 }
 void Role(bool skill,ref int pages){
  var list=skill?skills:body;
  int count=0;
  foreach(int i in list)if(live.ContainsKey(names[i]))count++;
  pages=Math.Max(1,(count+23)/24);
  page=Math.Clamp(page,0,pages-1);
  if(count==0){
   Txt(30,160,810,loading!=null?"正在读取当前角色…":"未读取到角色数值，已隐藏输入框。请检查服务端版本。",label);
   return;
  }
  int n=0;
  foreach(int i in list){
   if(!live.ContainsKey(names[i]))continue;
   if(n/24==page)GridValue(i,n%24);
   n++;
  }
 }
 static readonly int[] body={16,17,18,19,20,21,22};
 string actor;
 string[] shopIds=[],shopLabels=[],originals=[];
 static string Display(int n)=>(n/10000m).ToString("0.00##",CultureInfo.InvariantCulture);
 static bool IsId(string id)=>id.Length==24&&id.All(Uri.IsHexDigit);
 string OrderFile()=>Path.Combine(Data.Folder,"ContainerFlow.traders."+actor+".json");
 void LoadShops(){
  if(actor!=null)return;
  var rows=live.Keys.Where(k=>k.StartsWith("TR|")).Select(k=>k.Split('|'))
    .Where(r=>r.Length==4&&IsId(r[1])&&IsId(r[2])).OrderBy(r=>r[3],StringComparer.Ordinal).ToArray();
  if(rows.Length==0||rows.Any(r=>r[1]!=rows[0][1]))return;
  actor=rows[0][1];shopIds=rows.Select(r=>r[2]).ToArray();shopLabels=rows.Select(r=>r[3]).ToArray();
  originals=rows.Select(r=>Display(live[string.Join("|",r)])).ToArray();
  var existing=(string[])originals.Clone();
  try{
   if(File.Exists(OrderFile())){
    var edits=JsonSerializer.Deserialize<Dictionary<string,int[]>>(File.ReadAllText(OrderFile()));
    for(int i=0;i<rows.Length;i++)
     if(edits.TryGetValue(shopIds[i],out var v)&&v?.Length==2&&Display(v[0])==originals[i])existing[i]=Display(v[1]);
   }
  }catch(Exception e){Entry.L.LogError(e);}
  a=a.Take(names.Length).Concat(existing).ToArray();
  saved=saved.Take(names.Length).Concat(existing).ToArray();
 }
 void SaveShops(){
  if(actor==null||a.Skip(names.Length).SequenceEqual(saved.Skip(names.Length)))return;
  var edits=new Dictionary<string,int[]>();
  int Units(string s)=>(int)(decimal.Parse(s,CultureInfo.InvariantCulture)*10000m);
  for(int j=0;j<shopIds.Length;j++){
   string v=a[names.Length+j];
   if(v!=originals[j])edits[shopIds[j]]=[Units(originals[j]),Units(v)];
  }
  string path=OrderFile();
  if(edits.Count==0){File.Delete(path);return;}
  File.WriteAllText(path+".tmp",JsonSerializer.Serialize(edits));
  File.Move(path+".tmp",path,true);
 }
 void Traders(ref int pages){
  if(actor==null){Txt(30,160,805,loading!=null?"正在读取商人好感…":"未读到当前角色的商人好感，请确认双端均已更新。");return;}
  pages=(shopIds.Length+11)/12;page=Math.Clamp(page,0,pages-1);
  for(int c=0;c<2;c++){
   int left=22+560*c;
   Txt(left+8,126,264,"商人",small);Txt(left+295,126,96,"当前好感",small);Txt(left+439,126,100,"目标好感",small);
  }
  for(int k=0;k<12&&page*12+k<shopIds.Length;k++){
   int j=page*12+k,i=names.Length+j,l=22+560*(k%2),t=166+43*(k/2);
   Fill(l,t,548,38,new Color(.108f,.144f,.17f,1));
   Txt(l+8,t+2,277,shopLabels[j],small,a[i]!=saved[i]);
   Txt(l+295,t+2,90,originals[j]);
   Field(i,0,l+430,t+4,105);
  }
  Txt(27,418,820,"目标值填回当前值可取消待生效修改。保存后重启服务端和游戏。",small);
 }
 void Market(){
  bool yes=bool.TryParse(a[unlock],out var on)&&on;
  Txt(30,130,310,"1 级起可购买和上架");
  if(Btn(440,130,140,yes?"已开启":"已关闭",yes,32)){a[unlock]=(!yes).ToString();status="";}
  if(Btn(974,130,140,"刷新数据",false,32)&&loading==null){Commit();loading=Data.Fetch();status="";}
  if(loading!=null){Txt(30,193,800,"正在读取当前角色的跳蚤市场数据…");return;}
  if(!live.TryGetValue("在售数量",out int listed)){Txt(30,193,800,"未读取到市场数据，请检查服务端版本后刷新。");return;}
  Txt(30,184,300,"当前在售",small);Txt(30,217,300,listed+" 条",title,true);
  if(live.TryGetValue("市场等级",out int lv))Txt(815,184,282,"当前市场门槛   "+lv+" 级",small);
  if(!live.TryGetValue("普通名额",out int normal)||!live.TryGetValue("特殊名额",out int special)){
   Txt(30,280,800,"未匹配到当前信誉档位，已隐藏上限输入。");return;
  }
  Txt(365,184,300,"当前信誉档位上限",small);
  Txt(365,217,560,normal==special?normal+" 条":$"普通版 {normal} 条    特殊版 {special} 条",title,true);
  Txt(30,275,310,"自定义同时上架上限（1–200）");
  if(a[cap]==""&&edit!=cap){
   if(Btn(440,275,140,"按信誉",true,32)){a[cap]=Math.Clamp(normal,1,200).ToString();unfocus=true;}
  }else Field(cap,0,440,276,140);
  if(Btn(656,275,176,"恢复按信誉计算",false,32)){edit=-1;a[cap]="";unfocus=true;status="已选择按信誉计算上限。";}
  Txt(30,338,810,"点击「按信誉」切换为固定上限。固定值适用于全部信誉档位和版本。",small);
  Txt(30,373,810,"保存后需重启服务端和游戏。降低上限不会主动撤回商品。",small);
 }
 void Draw(){
  Styles();
  if(unfocus){if(!fallback)try{ClearFocus();}catch(Exception e){Fallback(e);}unfocus=false;}
  if(confirm){Prompt();return;}
  if(loading?.IsCompleted==true){live=loading.GetAwaiter().GetResult();loading=null;Data.BindBoxes(live,original,a,saved,ready);LoadShops();}
  Fill(0,0,1152,516,new Color(.055f,.078f,.096f,.99f));Fill(0,0,1152,3,Mint);
  Txt(20,9,540,"ContainerFlow    /    特殊一键设置",title);
  if(Btn(847,10,178,"中文 / English",false,31)){if(!Language.Toggle())status="语言偏好未保存，仅本次有效。";}
  if(Btn(1036,10,96,"关闭",false,31)){Exit();return;}
  for(int i=0;i<tabs.Length;i++)if(Btn(20+i*124,54,120,tabs[i],tab==i,33)){Move(0);tab=i;status="";return;}
  Txt(20,91,1112,hints[tab],small,true);
  int pages=1;
  if(tab==0){
   for(int j=0;j<5;j++){
    int i=first[j];int t=131+j*49;
    Txt(30,t,470,i==0?"应用已保存的修改":names[i]);
    bool b=bool.TryParse(a[i],out var yes)&&yes;
    if(Btn(688,t,133,b?"已开启":"已关闭",b,32)){a[i]=(!b).ToString();status="";}
   }
   Txt(30,401,811,"赛季功能为实验选项。停用前请清空已扩容的箱子。",small);
  }else if(tab==1){
   for(int i=3;i<=7;i++)GridValue(i,i-3);
   Txt(30,250,800,"上次保存的倍率",small,true);
   for(int i=3;i<=7;i++)Txt(30+(i-3)%3*373,287+(i-3)/3*36,366,names[i]+"   × "+saved[i],small);
   if(Btn(30,386,232,"恢复游戏默认值",false,35)){
    edit=-1;unfocus=true;for(int i=3;i<=7;i++)a[i]="1";status="本页倍率已还原为 1，保存后生效。";
   }
   Txt(288,386,555,"只重置本页五项倍率。",small);
  }else if(tab==2||tab==3){
   Role(tab==2,ref pages);
  }else if(tab==5){
   Market();
  }else if(tab==6){
   Traders(ref pages);
  }else{
   pages=GearUi.Pages(tab);
   Txt(32,120,430,GearUi.Title(CaseView.Section(Language.T("容器"),page),tab),small);Txt(517,120,120,"列",small);Txt(757,120,120,"行",small);Txt(990,120,125,GearUi.Kg(tab),small);
   for(int k=0;k<8&&page*8+k<GearUi.Count(tab);k++){
    int i=GearUi.Start(tab)+page*8+k,t=155+k*36;
    Txt(32,t,412,CaseView.Caption(names[i],Language.T(names[i]),live,a[i]),small,a[i]!=saved[i]);
    if(loading!=null||!ready.Contains(i)){
     Txt(450,t,535,loading!=null?"正在读取…":live.Any(x=>x.Key.StartsWith("BOX|"+names[i]+"|")&&x.Value==1)?"自定义容器配置接管   "+a[i]:"未读取到有效尺寸，禁止编辑",small);
     continue;
    }
    for(int j=0;j<GearUi.Columns(tab);j++)Field(i,j,448+j*240,t+2,170);
   }
  }
  if(!fallback&&edit>=0)try{if(Focused()!="cf_"+edit+"_"+col)Commit();}catch(Exception e){Fallback(e);}
  Fill(20,453,1112,1,new Color(.22f,.29f,.32f,1));
  string note=Dirty()||edit>=0?"有未保存的修改":"没有未保存的修改";
  if(tab==2||tab==3){
   if(loading!=null)note="正在读取角色数值…";
   else if(live.Count==0)note="角色读取失败，已隐藏输入框";
  }
  Txt(20,466,435,status==""?note:status,small,true);
  if(pages>1){
   if(page>0&&Btn(470,467,78,"上一页",false,31))Move(page-1);
   Txt(562,466,64,$"{page+1} / {pages}");
   if(page+1<pages&&Btn(623,467,78,"下一页",false,31))Move(page+1);
  }
  if(Btn(1016,467,116,"保存修改",true,31)){Save(false);return;}
  if(Btn(898,467,108,"撤销修改",false,31)){edit=-1;a=(string[])saved.Clone();unfocus=true;status="";}
 }
 public void OnGUI(){
  if(!open)return;
  var color=GUI.color;var depth=GUI.depth;
  try{if(!Gate.Allows()){Suspend();return;}GUI.depth=-30000;Draw();}
  catch(Exception e){Fault(e);}finally{GUI.color=color;GUI.depth=depth;}
 }
}
