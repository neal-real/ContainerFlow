using System;using System.Linq;using System.Reflection;using System.Collections.Generic;
class CaseTest{
 static void Main(string[] args){
 var m=Assembly.LoadFrom(args[0]);var flags=BindingFlags.Static|BindingFlags.NonPublic;
 var l=m.GetType("FlowPanel.Language");var t=l.GetMethod("T",flags);
 var cv=m.GetType("FlowPanel.CaseView");var row=cv.GetMethod("Caption",flags);var header=cv.GetMethod("Section",flags);
 var keys=(string[])m.GetType("FlowPanel.Values").GetField("names",flags).GetValue(null);
 var d=new Dictionary<string,int>();foreach(var key in keys.Skip(25).Take(36))d.Add("BOX|"+key+"|"+Array.IndexOf(keys,key)+" 12 0|",0);
 var original=new string[keys.Length];var saved=new string[keys.Length];var inputs=new string[keys.Length];var ready=new HashSet<int>();
 for(int i=0;i<keys.Length;i++)original[i]="";
 m.GetType("FlowPanel.Data").GetMethod("BindBoxes",flags).Invoke(null,new object[]{d,original,inputs,saved,ready});
 if(ready.Count!=36)throw new Exception("binding");
 foreach(bool en in new[]{true,false}){
 l.GetField("english",flags).SetValue(null,en);
 for(int i=25;i<=60;i++){
 var key=keys[i];var name=(string)t.Invoke(null,new object[]{key});
 if(i%8==1)Console.WriteLine(header.Invoke(null,new object[]{en?"Container":"容器",(i-25)/8}));
 foreach(bool diff in new[]{true,false}){
 var cap=(string)row.Invoke(null,new object[]{key,name,d,diff?"12 12 0":inputs[i]});
 if(cap!=(diff?"!  ":"")+name+"  "+i+"×12")throw new Exception(cap);
 }
 }}
 Console.WriteLine("36 bindings, 144 captions OK");
 }}
