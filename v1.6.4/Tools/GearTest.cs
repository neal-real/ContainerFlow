using System;using System.Linq;using System.IO;using System.Reflection;using System.Collections.Generic;
class GearTest{
 static BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic;
 static object F(Type t,string n,params object[] x){return t.GetMethod(n,flags).Invoke(null,x);}
 static void Check(bool b,string why){if(!b)throw new Exception(why);}
 static void Main(string[] args){
 var cli=Assembly.LoadFrom(args[0]);var srv=Assembly.LoadFrom(args[1]);var gear=srv.GetType("ContainerFlow.GearGrids");
 var map=new Dictionary<string,string>();F(gear,"Extend",map);
 var rows=File.ReadAllLines(args[2]).Select(x=>x.Split('\t')).ToArray();
 var ui=cli.GetType("FlowPanel.GearUi");var data=cli.GetType("FlowPanel.Data");var vals=cli.GetType("FlowPanel.Values");
 var keys=(string[])vals.GetField("names",flags).GetValue(null);var skills=(int[])vals.GetField("skills",flags).GetValue(null);
 Check(keys.Length==211&&keys.Distinct().Count()==211&&keys[151]=="自定义容器"&&keys[209]=="跳蚤买卖免等级"&&keys[210]=="同时上架上限","index");
 Check(skills.All(i=>i<16||i>=152&&i<=208)&&skills.Distinct().Count()==65,"skills");
 var live=new Dictionary<string,int>();
 for(int j=0;j<90;j++){
 var r=rows[j];var k=keys[61+j];Check(k==r[0]&&map[k]==r[1],"map");
 var tok=((string)F(gear,"Token",k)).Trim();Check(int.Parse(tok)==int.Parse(r[2])&&(int)F(gear,"Index",k)==int.Parse(tok)&&(bool)F(gear,"ResizeOnly",tok),"token");
 live["BOX|"+k+"|"+r[3]+" "+r[4]+" 1|"]=0;}
 Check((string)F(gear,"Token","武器箱")==" 0 "&&!(bool)F(gear,"ResizeOnly","0"),"old");
 foreach(int tab in new[]{4,7,8}){var n=(int)F(ui,"Count",tab);Check((int)F(ui,"Pages",tab)==(n+7)/8&&(int)F(ui,"Columns",tab)==(tab==4?3:2),"pages");}
 var lang=cli.GetType("FlowPanel.Language");lang.GetField("english",flags).SetValue(null,true);
 Check((string)F(lang,"T","背包")=="Backpacks"&&((string)F(lang,"T","警告：同款 AI 背包也会同步修改！分区独立，缩小前请清空对应分区。")).Contains("AI"),"warning");
 Console.WriteLine("90 grids, skills, labels and pages OK");
 var original=(string[])F(data,"Read");var inputs=(string[])original.Clone();var saved=(string[])original.Clone();var ready=new HashSet<int>();
 F(data,"BindBoxes",live,original,inputs,saved,ready);
 Check(ready.Count==90&&inputs[65]=="4 2 1"&&inputs[66]=="1 2 1","theta");
 var test=Array.FindIndex(keys,x=>x.StartsWith("RUSH 100 [4/4]"));Check(inputs[test]=="5 7 1","rush");inputs[66]="2 4 1";inputs[test]="7 8 1";
 F(data,"Save",inputs,saved,original);
 var read=(string[])F(data,"Read");
 Check(read[66]=="2 4 1"&&read[65]==""&&read[test]=="7 8 1"&&read[test-1]==""&&read[25]=="20 20 1"&&read[210]=="168","roundtrip");
 Console.WriteLine("independent grid roundtrip OK");}}
