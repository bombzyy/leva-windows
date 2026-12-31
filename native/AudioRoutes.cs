using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

internal static class AudioRoutes {
 [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]class Core{}
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Enumerator{
  void List(int flow,int mask,out Collection list);
  void Default(int flow,int role,out Device device);
  void ById([MarshalAs(UnmanagedType.LPWStr)]string id,out Device device);
 }
 [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Collection{void Count(out int n);void Item(int index,out Device device);}
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Device{
  void Activate(ref Guid id,int ctx,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)]out object output);
  void Store(int access,out Properties props);
  void Id([MarshalAs(UnmanagedType.LPWStr)]out string id);
  void State(out int state);
 }
 [StructLayout(LayoutKind.Sequential,Pack=4)]struct Key{public Guid fmt;public int id;}
 [StructLayout(LayoutKind.Explicit,Size=24)]struct Value{
  [FieldOffset(0)]public ushort type;
  [FieldOffset(8)]public IntPtr pointer;
 }
 [DllImport("ole32.dll")]static extern int PropVariantClear(ref Value v);
 [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Properties{void Count();void At();void Read(ref Key key,out Value v);}
 [ComImport,Guid("2A07407E-6497-4A18-9787-32F79BD0D98F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Topology{void Count(out int count);void ConnectorAt(int index,out Connector connector);}
 [ComImport,Guid("9C2C4058-23F5-41DE-877A-DF3AF236A09E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Connector{void Type();void Flow();void Join();void Leave();void Linked();void Peer();void PeerId();void NodeId([MarshalAs(UnmanagedType.LPWStr)]out string id);}
 [StructLayout(LayoutKind.Sequential)]struct Property{public Guid set;public uint id,flags;}
 [ComImport,Guid("28F54685-06FD-11D2-B27A-00A0C9223196"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Ks{[PreserveSig]int KsProperty(ref Property p,uint size,IntPtr data,uint len,out uint returned);}
 // Windows desktop PolicyConfig. Resolve at runtime and verify both media roles.
 [ComImport,Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]class PolicyClient{}
 [ComImport,Guid("F8679F50-850A-41CF-9C72-430F290290C8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Policy{
  void Mix();void Format();void Reset();void SetFormat();void Period();void SetPeriod();void Mode();void SetMode();void Read();void Write();
  void SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)]string id,int role);
 }
 internal class Port{public string name,id,filter;public Guid container;public bool active,render;}
 internal static T DefaultService<T>(int flow=0){
  Device d;((Enumerator)new Core()).Default(flow,1,out d);return Activate<T>(d);
 }
 static T Activate<T>(Device d){
  Guid iid=typeof(T).GUID;object result;d.Activate(ref iid,23,IntPtr.Zero,out result);return (T)result;
 }
 static string Read(Device d,string fmt,int index){
  Properties bag;d.Store(0,out bag);
  var key=new Key{fmt=new Guid(fmt),id=index};Value v;bag.Read(ref key,out v);
  try{
   if(v.pointer!=IntPtr.Zero){
    if(v.type==31)return Marshal.PtrToStringUni(v.pointer);
    if(v.type==72)return Marshal.PtrToStructure(v.pointer,typeof(Guid)).ToString();
   }
   return "";
  }finally{PropVariantClear(ref v);}
 }
 static Guid Container(Device d){
  Guid g;Guid.TryParse(Read(d,"8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c",2),out g);return g;
 }
 internal static List<Port> Ports(bool bluetooth,int flow=0){
  var result=new List<Port>();var api=(Enumerator)new Core();Collection list;
  api.List(bluetooth?2:flow,bluetooth?15:1,out list);
  int count;list.Count(out count);
  for(int i=0;i<count;i++)try{
   Device d;list.Item(i,out d);var port=new Port();
   d.Id(out port.id);int state;d.State(out state);port.active=state==1;port.render=port.id.StartsWith("{0.0.0.");
   port.name=Read(d,"a45c254e-df1c-4efd-8020-67d146a850e0",14);
   if(!bluetooth){result.Add(port);continue;}
   var topology=Activate<Topology>(d);Connector link;topology.ConnectorAt(0,out link);link.NodeId(out port.filter);
   string filter=port.filter.ToUpperInvariant();
   if(!filter.Contains("BTHENUM")&&!filter.Contains("BTHHFENUM")&&!filter.Contains("BTHLE"))continue;
   port.container=Container(d);
   if(port.container==Guid.Empty){Device node;api.ById(port.filter,out node);port.container=Container(node);}
   if(port.container!=Guid.Empty)result.Add(port);
  }catch(COMException){}catch(InvalidCastException){}
  return result;
 }
 internal static string Current(int role,int flow=0){
  try{
   var api=(Enumerator)new Core();Device d;api.Default(flow,role,out d);string id;d.Id(out id);return id;
  }catch(COMException){return null;}
 }
 internal static void Set(string id,int flow=0){
  if(!Ports(false,flow).Any(a=>a.id==id))throw new InvalidOperationException("Output no longer available.");
  var client=(Policy)new PolicyClient();
  string[] before={Current(0,flow),Current(1,flow)};
  try{
   for(int i=0;i<2;i++)if(before[i]!=id)client.SetDefaultEndpoint(id,i);
   if(Current(1,flow)!=id||Current(0,flow)!=id)throw new InvalidOperationException("Default output was not updated.");
  }catch{
   for(int i=0;i<2;i++)if(before[i]!=null&&Current(i,flow)==id)try{client.SetDefaultEndpoint(before[i],i);}catch(COMException){}
   throw;
  }
 }
 internal static bool Request(Guid container,bool connect){
  if(container==Guid.Empty)return false;
  var ports=Ports(true).Where(t=>t.container==container).OrderByDescending(t=>t.render).GroupBy(t=>t.filter);
  var api=(Enumerator)new Core();bool accepted=false;
  foreach(var group in ports)try{
   Device d;api.ById(group.Key,out d);
   var ks=Activate<Ks>(d);
   var p=new Property{set=new Guid("7FA06C40-B8F6-4C7E-8556-E8C33A12E54D"),id=connect?0u:1u,flags=1};
   uint done;
   if(ks.KsProperty(ref p,(uint)Marshal.SizeOf(typeof(Property)),IntPtr.Zero,0,out done)>=0)accepted=true;
  }catch(COMException){}
  return accepted;
 }
}
