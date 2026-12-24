using System;using System.Reflection;
class Test{
public string Id{get;set;} public double? StackMaxSize{get;set;} public string Parent{get;set;}
static void Main(string[] args){
var a=Assembly.LoadFrom(args[0]);Console.WriteLine(a.FullName);
var guard=a.GetType("ContainerFlow.LightWeight").GetMethod("CanChange",BindingFlags.Static|BindingFlags.NonPublic);
foreach(double kg in new[]{0.0,-0.0,-1.0,0.000001,0.01,3.7}){bool result=(bool)guard.Invoke(null,new object[]{kg});if(result!=(kg>0))throw new Exception();Console.WriteLine(kg+" change="+result);}
var f=a.GetType("ContainerFlow.LightWeight").GetMethod("GetKg",BindingFlags.Static|BindingFlags.NonPublic);
foreach(var t in new[]{new Test{Id="5449016a4bdc2d6f028b456f"},new Test{Id="569668774bdc2da2298b4568"},new Test{Id="5696686a4bdc2da3298b456a"},new Test{StackMaxSize=50},new Test{StackMaxSize=1},new Test{Parent="5485a8684bdc2da71d8b4567"}})Console.WriteLine(f.Invoke(null,new object[]{t,t}));
var g=a.GetType("ContainerFlow.StandingEdit").GetMethod("Label",BindingFlags.Static|BindingFlags.NonPublic);
foreach(var id in new[]{"656f0f98d80a697f855d34b1","54cb50c76803fa8b248b4571","638f541a29ffd1183d187f57","123"})Console.WriteLine(g.Invoke(null,new object[]{id})??"skipped");
}}
