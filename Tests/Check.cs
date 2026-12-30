using System;
using System.IO;
using System.Globalization;
using System.Reflection;
using System.Runtime.Serialization;
using System.Collections.Generic;
class Check
{
    const BindingFlags Any = BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    static void Require(bool ok, string message) { if(!ok)throw new Exception(message); }
    static int Main(string[] args) {
        string managed=args[0],core=args[1];
        AppDomain.CurrentDomain.AssemblyResolve += (s,e)=>{
            string file=new AssemblyName(e.Name).Name + ".dll";
            foreach(string dir in new[]{managed,core}) {
                string path=Path.Combine(dir,file);
                if(File.Exists(path)) return Assembly.LoadFrom(path);
            }
            return null;
        };
        var mod=Assembly.LoadFrom(args[2]);
        var game=Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll"));
        var language=game.GetType("Bulbul.GameLanguageType",true);
        var pack=mod.GetType("MyPaceWB.InterfaceText",true);
        var labels=mod.GetType("MyPaceWB.Label",true);
        var names=Enum.GetNames(language);
        var scopeCaptions=new HashSet<string>();
        int cells=0;
        foreach(string name in names) {
            if(name=="None") continue;
            var p=pack.GetMethod("For",Any).Invoke(null,new object[]{Enum.Parse(language,name)});
            var culture=(CultureInfo)pack.GetField("Culture",Any).GetValue(p);
            foreach(string label in Enum.GetNames(labels)){
                if(label=="Dynamic") continue;
                string value=(string)pack.GetProperty("Item",Any).GetValue(p,new object[]{Enum.Parse(labels,label)});
                Require(!String.IsNullOrWhiteSpace(value) && value.IndexOf('\ufffd')<0,"missing: "+name+" "+label);
                if (label=="Scope") scopeCaptions.Add(value);
                cells++;
            }
            string ev=(-.35f).ToString("+0.00;-0.00;0.00",culture);
            Require(ev==((name=="Portuguese"||name=="Russian")?"-0,35":"-0.35"),name+" EV");
            Console.WriteLine(name+" "+culture.Name+" "+ev);
        }
        Require(scopeCaptions.Count==7 && cells==147,"translation coverage");
        foreach(int n in new[]{0,888}) {
            var unknown=pack.GetMethod("For",Any).Invoke(null,new object[]{Enum.ToObject(language,n)});
            Require(((CultureInfo)pack.GetField("Culture",Any).GetValue(unknown)).Name=="en-US","fallback");
        }
        Console.WriteLine("PASS translations: "+cells+" + unknown fallback");
        var plugin=mod.GetType("MyPaceWB.Plugin",true);
        var instance=FormatterServices.GetUninitializedObject(plugin);
        GC.SuppressFinalize(instance);
        int paints=0, changes=0;
        plugin.GetField("refreshText",Any).SetValue(instance,new Action(()=>paints++));
        plugin.GetField("wasVisible",Any).SetValue(instance,true);
        var refresh=plugin.GetMethod("RefreshLanguage",Any);
        foreach(string name in new[]{"ChineseSimplified","English","Japanese","Portuguese","Russian","Korean","ChineseTraditional","ChineseSimplified"}) {
            object lang=Enum.Parse(language,name);
            plugin.GetField("lastStatus",Any).SetValue(instance,"old status");
            plugin.GetField("refresh",Any).SetValue(instance,false);
            refresh.Invoke(instance,new object[]{lang});
            changes++;
            Require(paints==changes && plugin.GetField("lastStatus",Any).GetValue(instance)==null &&
                (bool)plugin.GetField("refresh",Any).GetValue(instance), "failed to refresh "+name);
            Require(lang.Equals(plugin.GetField("displayedLanguage",Any).GetValue(instance)), "wrong language");
            refresh.Invoke(instance,new object[]{lang});
            Require(paints==changes,"repeated paint");
        }
        plugin.GetField("wasVisible",Any).SetValue(instance,false);
        refresh.Invoke(instance,new object[]{Enum.Parse(language,"ChineseSimplified")});
        Require(paints==changes+1,"not refreshed on reopen");
        Console.WriteLine("PASS language refresh: "+changes+" changes, repeat suppression and reopen");
        var urp=Assembly.LoadFrom(Path.Combine(managed,"Unity.RenderPipelines.Universal.Runtime.dll"));
        var basePass=urp.GetType("UnityEngine.Rendering.Universal.ScriptableRenderPass",true);
        var flag=basePass.GetProperty("useNativeRenderPass",Any);
        var prepare=mod.GetType("MyPaceWB.RenderCompatibility",true).GetMethod("Prepare",Any);
        var handle=basePass.GetField("m_UsesRTHandles",Any);
        var gradeT=mod.GetType("MyPaceWB.Plugin+GradePass",true);
        var control=FormatterServices.GetUninitializedObject(gradeT);
        flag.SetValue(control,true,null);
        handle.SetValue(control,true);
        var rendererType=urp.GetType("UnityEngine.Rendering.Universal.ScriptableRenderer",true);
        var renderer=FormatterServices.GetUninitializedObject(urp.GetType("UnityEngine.Rendering.Universal.UniversalRenderer",true));
        GC.SuppressFinalize(renderer);
        var global=rendererType.GetField("useRenderPassEnabled",Any);
        var route=rendererType.GetMethod("IsRenderPassEnabled",Any);
        global.SetValue(renderer,true);
        Func<object,bool> native=p=>(bool)route.Invoke(renderer,new object[]{p});
        Require(native(control),"baseline path");
        foreach(string type in new[]{"GradePass","SamplePass"}) {
            var pass=FormatterServices.GetUninitializedObject(mod.GetType("MyPaceWB.Plugin+"+type,true));
            flag.SetValue(pass,true,null);
            handle.SetValue(pass,true);
            Require((bool)flag.GetValue(pass,null), "test preload");
            Require(native(pass), "baseline native");
            prepare.Invoke(null,new object[]{pass});
            Require(!(bool)flag.GetValue(pass,null), type+" native flag remains set");
            Require((bool)handle.GetValue(pass),"RT handles changed");
            Require((bool)flag.GetValue(control,null),"another pass was modified");
            Require(!native(pass) && native(control) && (bool)global.GetValue(renderer), "URP routing");
            Console.WriteLine("PASS "+type+" useNativeRenderPass true -> false; independent control true");
        }
        global.SetValue(renderer,false);
        Require(!native(control),"native renderer disabled");
        Console.WriteLine("PASS IsRenderPassEnabled for both passes and unmodified control");
        return 0;
    }
}
