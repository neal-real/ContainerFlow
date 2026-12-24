namespace FlowPanel {
internal static class GearUi {
 internal static int Start(int tab){return tab==7?61:tab==8?78:25;}
 internal static int Count(int tab){return tab==7?17:tab==8?73:36;}
 internal static int Pages(int tab){return tab==7?3:tab==8?10:5;}
 internal static int Columns(int tab){return tab==4?3:2;}
 internal static string Kg(int tab){return tab==4?"空重 kg":"";}
 internal static string Title(string normal,int tab){
  bool en=normal.IndexOf("Live size",System.StringComparison.Ordinal)>=0;
  if(tab==7)return en?"Secure cases  ·  Live size":"安全箱分区  ·  当前尺寸";
  if(tab==8)return en?"Backpacks  ·  Live size":"背包分区  ·  当前尺寸";
  return normal;
 }
 internal static string English(string text){
  if(text=="安全箱")return "Secure";
  if(text=="背包")return "Backpacks";
  if(text=="警告：同款 AI 背包也会同步修改！分区独立，缩小前请清空对应分区。")return "Warning: AI using the same backpack will also be affected. Empty a compartment before shrinking it.";
  if(text=="安全箱按分区修改。编号后是原始尺寸，末尾是当前尺寸。缩小前请清空对应分区。")return "Edit each compartment separately. Original size follows the index. Live size is last. Empty before shrinking.";
  return text;
 }
}}
