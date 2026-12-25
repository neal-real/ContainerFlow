using System;
using System.Collections;
namespace FlowPanel {
internal static class CaseView {
 internal static string Section(string language,int page) {
  bool en=language=="Container";
  switch(page){
   case 0:return en?"Weapons & ammo  ·  Live size":"武器与弹药  ·  当前尺寸";
   case 1:return en?"Storage & supplies  ·  Live size":"收纳与补给  ·  当前尺寸";
   case 2:return en?"Keys & valuables  ·  Live size":"钥匙与贵重物品  ·  当前尺寸";
   case 3:return en?"Event variants  ·  Live size":"活动与联名款  ·  当前尺寸";
   default:return en?"Special variants  ·  Live size":"特殊与候选款  ·  当前尺寸";
  }
 }
 internal static string Caption(string key,string label,object snapshot,string target) {
  IDictionary data=snapshot as IDictionary;
  if(data==null)return label;
  string prefix="BOX|"+key+"|";
  var it=data.Keys.GetEnumerator();
  while(it.MoveNext()){
   string row=it.Current as string;
   if(row==null||!row.StartsWith(prefix,StringComparison.Ordinal))continue;
   int x=row.IndexOf(' ',prefix.Length);
   if(x<=prefix.Length)return label;
   int y=row.IndexOf(' ',x+1);
   if(y<=x+1)return label;
   string size=row.Substring(prefix.Length,y-prefix.Length);
   bool mismatch=!string.IsNullOrEmpty(target)&&!target.StartsWith(size+" ",StringComparison.Ordinal);
   return (mismatch?"!  ":"")+label+"  "+size.Replace(" ","×");
  }
  return label;
 }
}}
