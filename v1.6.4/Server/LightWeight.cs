namespace ContainerFlow {
internal static class LightWeight {
 internal static bool CanChange(double kg) => kg > 0.0;
 internal static double GetKg(object item,object props){
  var type=item.GetType();
  var idProp=type.GetProperty("Id") ?? type.GetProperty("_id");
  var value=idProp==null?null:idProp.GetValue(item,null);
  string id=value==null?"":value.ToString();
  if(id=="5449016a4bdc2d6f028b456f" || id=="569668774bdc2da2298b4568" || id=="5696686a4bdc2da3298b456a")return 0.0;
  var kind=props.GetType();
  var cap=kind.GetProperty("StackMaxSize") ?? kind.GetProperty("StackMaxCount");
  object size=cap==null?null:cap.GetValue(props,null);
  double n=size==null?1.0:System.Convert.ToDouble(size);
  if(n>1.0)return 0.01/n;
  var parent=type.GetProperty("Parent");
  var raw=parent==null?null:parent.GetValue(item,null);
  string category=raw==null?"":raw.ToString();
  if(category=="543be5dd4bdc2deb348b4569")return 0.0;
  if(category=="5485a8684bdc2da71d8b4567")return 0.00001;
  return 0.01;
 }
}
}
