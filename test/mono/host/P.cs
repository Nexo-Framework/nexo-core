using System.Runtime.InteropServices;
unsafe class P {
  const string D="mono-2.0-sgen.dll";
  [DllImport(D)] static extern void mono_set_dirs(string a,string b);
  [DllImport(D)] static extern void mono_security_enable_core_clr();
  [DllImport(D)] static extern void mono_security_set_core_clr_platform_callback(IntPtr cb);
  [DllImport(D)] static extern IntPtr mono_jit_init_version(string n,string v);
  [DllImport(D)] static extern IntPtr mono_domain_assembly_open(IntPtr d,string f);
  [DllImport(D)] static extern int mono_jit_exec(IntPtr d,IntPtr a,int c,IntPtr* v);
  [UnmanagedCallersOnly(CallConvs=new[]{typeof(System.Runtime.CompilerServices.CallConvCdecl)})]
  static int Plat(IntPtr s){ var p=(Marshal.PtrToStringAnsi(s)??"").Replace('\\','/'); return p.Contains("/lib/mono/")?1:0; }
  [DllImport(D)] static extern IntPtr mono_dl_fallback_register(IntPtr l,IntPtr s,IntPtr c,IntPtr u);
  [UnmanagedCallersOnly(CallConvs=new[]{typeof(System.Runtime.CompilerServices.CallConvCdecl)})] static IntPtr FL(IntPtr n,int f,IntPtr* e,IntPtr u){ var s=Marshal.PtrToStringUTF8(n)??""; return s.Contains("rage-scripting")||s.Contains("citizen")||s.Contains("CoreRT")||s.Contains("scripting-core")?1:0; }
  [UnmanagedCallersOnly(CallConvs=new[]{typeof(System.Runtime.CompilerServices.CallConvCdecl)})] static IntPtr FS(IntPtr h,IntPtr n,IntPtr* e,IntPtr u)=>(IntPtr)(delegate* unmanaged[Cdecl]<IntPtr>)&Zero;
  [UnmanagedCallersOnly(CallConvs=new[]{typeof(System.Runtime.CompilerServices.CallConvCdecl)})] static IntPtr Zero(){ if(Buf==0){ Buf=Marshal.AllocHGlobal(65536); for(int i=0;i<8192;i++) ((IntPtr*)Buf)[i]=(IntPtr)(delegate* unmanaged[Cdecl]<IntPtr>)&Nil; } return Buf; }
  static IntPtr Buf; [UnmanagedCallersOnly(CallConvs=new[]{typeof(System.Runtime.CompilerServices.CallConvCdecl)})] static IntPtr Nil()=>0;
  [DllImport(D)] static extern void mono_add_internal_call(string n,IntPtr f);
  [DllImport(D)] static extern IntPtr mono_compile_method(IntPtr m);
  [UnmanagedCallersOnly(CallConvs=new[]{typeof(System.Runtime.CompilerServices.CallConvCdecl)})] static IntPtr Jit(IntPtr m){ var r=mono_compile_method(m); if(r!=0) return r; IntPtr ex=0; mono_runtime_invoke(m,0,0,&ex); if(ex!=0){ IntPtr e2=0; var s=mono_object_to_string(ex,&e2); Console.WriteLine("PERCHE "+(s==0?"?":Marshal.PtrToStringUTF8(mono_string_to_utf8(s))!.Split('\n')[0])); } return 0; }
  [DllImport(D)] static extern IntPtr mono_runtime_invoke(IntPtr m,IntPtr o,IntPtr a,IntPtr* e);
  [DllImport(D)] static extern IntPtr mono_object_to_string(IntPtr o,IntPtr* e);
  [DllImport(D)] static extern IntPtr mono_string_to_utf8(IntPtr s);
  static int Main(string[] a){
    NativeLibrary.SetDllImportResolver(typeof(P).Assembly,(n,x,y)=>NativeLibrary.Load(a[0]+"/"+D));
    mono_set_dirs(a[0]+"/lib",a[0]+"/lib");
    if(a[2]=="1"){ mono_security_set_core_clr_platform_callback((IntPtr)(delegate* unmanaged[Cdecl]<IntPtr,int>)&Plat); mono_security_enable_core_clr(); }
    var d=mono_jit_init_version("t","v4.0.30319"); if(a.Length>3) mono_dl_fallback_register((IntPtr)(delegate* unmanaged[Cdecl]<IntPtr,int,IntPtr*,IntPtr,IntPtr>)&FL,(IntPtr)(delegate* unmanaged[Cdecl]<IntPtr,IntPtr,IntPtr*,IntPtr,IntPtr>)&FS,0,0); mono_add_internal_call("C::Jit",(IntPtr)(delegate* unmanaged[Cdecl]<IntPtr,IntPtr>)&Jit); var asm=mono_domain_assembly_open(d,a[1]);
    if(asm==0){Console.WriteLine("no asm");return 2;}
    IntPtr* v=stackalloc IntPtr[1]; v[0]=Marshal.StringToHGlobalAnsi(a[1]); int r=mono_jit_exec(d,asm,1,v); Console.Out.Flush(); Environment.Exit(r); return r; }
}
