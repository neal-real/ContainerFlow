using System;using System.Linq;using System.Reflection;
class WindowTest{static void Main(string[] a){
var w=Assembly.LoadFrom(a[0]).GetType("FlowPanel.Window");
Func<string,object> get=n=>w.GetField(n,BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
var tabs=(string[])get("tabs");var hints=(string[])get("hints");var body=(int[])get("body");
if(!body.SequenceEqual(Enumerable.Range(16,7))||tabs.Length!=9||hints.Length!=9||tabs[8]!="背包"||tabs[7]!="安全箱"||hints.Any(string.IsNullOrEmpty))throw new Exception();
Console.WriteLine("Window initialization OK, 9 tabs, 9 hints, body="+string.Join(",",body));}}
