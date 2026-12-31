using System; using System.IO; using System.Linq; using System.Reflection; using System.Runtime.CompilerServices;
[System.Security.SecurityCritical] static class C { [MethodImpl(MethodImplOptions.InternalCall)] static extern IntPtr Jit(IntPtr m); static int Main(){
 int tot=0,bad=0,skip=0;
 foreach(var f in File.ReadAllText("list.txt").Replace("\r","").Split((char)10)){
  if(f.Length==0) continue; Assembly a; Type[] ts;
  try{ a=Assembly.LoadFrom(f); try{ts=a.GetTypes();}catch(ReflectionTypeLoadException e){ts=e.Types.Where(x=>x!=null).ToArray(); Console.WriteLine("TIPI "+Path.GetFileName(f)+" "+e.LoaderExceptions[0].Message);} }catch(Exception e){Console.WriteLine("CARICA "+f+" "+e.Message);bad++;continue;}
  int n=0;
  foreach(var t in ts){ if(t.ContainsGenericParameters){skip++;continue;}
   var fl=BindingFlags.DeclaredOnly|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
   foreach(var m in t.GetMethods(fl).Cast<MethodBase>().Concat(t.GetConstructors(fl))){
    if(m.IsAbstract||(m.GetMethodImplementationFlags()&MethodImplAttributes.CodeTypeMask)!=0) continue; MethodBase k=m;
    if(m.IsGenericMethodDefinition&&m is MethodInfo){ try{ k=((MethodInfo)m).MakeGenericMethod(m.GetGenericArguments().Select(x=>typeof(object)).ToArray()); }catch{skip++;continue;} }
    n++; try{ if(Jit(k.MethodHandle.Value)==IntPtr.Zero) throw new Exception("non compila");}catch(Exception e){ var x=e; while(x.InnerException!=null)x=x.InnerException; bad++; Console.WriteLine("KO "+Path.GetFileName(f)+" "+t.FullName+"."+m.Name+": "+x.Message); }
   }}
  tot+=n; }
 Console.WriteLine("metodi "+tot+", vietati "+bad+", saltati "+skip); return bad; }}
