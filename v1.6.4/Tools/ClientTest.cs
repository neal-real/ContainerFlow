using System;using System.Reflection;
class ClientTest{static void Main(string[] args){
var a=Assembly.LoadFrom(args[0]);Console.WriteLine(a.FullName);var l=a.GetType("FlowPanel.Language");var flags=BindingFlags.NonPublic|BindingFlags.Static;var f=l.GetMethod("T",flags);
foreach(bool en in new[]{false,true}){
l.GetField("english",flags).SetValue(null,en);
foreach(string s in new[]{"BTR · 装甲车司机","Lightkeeper · 灯塔商人","零重物品保持不变。开启统一重量后，现金为零，普通物品每件或每满堆 0.01 公斤。","语言偏好未保存，仅本次有效。"})Console.WriteLine(f.Invoke(null,new object[]{s}));}
}}
