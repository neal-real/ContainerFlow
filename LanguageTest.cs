using System;using System.IO;using System.Reflection;
class Test {
static Type l;
static object Call(string name,params object[] args){return l.GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,args);}
static void Main(string[] args){
 l=Assembly.LoadFile(args[0]).GetType("FlowPanel.Language",true);
 var folder="testdir";Directory.CreateDirectory(folder);var file=folder+"/ContainerFlow.language.txt";
 File.WriteAllText(file,"zh");Call("Init",folder);
 for(int z=0;z<2;z++){
 int n=0;foreach(string line in File.ReadAllLines("test.tsv")){var v=line.Split('\t');var result=(string)Call("T",v[0]);if(result!=v[z])throw new Exception(v[0]+" -> "+result);n++;}
 Console.WriteLine(z+" passed "+n);
 if(!(bool)Call("Toggle"))throw new Exception();Call("Init",folder);
 }
 if((string)Call("T","保存")!="保存")throw new Exception();Console.WriteLine("reload ok");
 }}
