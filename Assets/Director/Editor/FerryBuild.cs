using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;
namespace Harameya.Film.Editor {
 public static class FerryBuild {
    const string Main="Assets/Director/LastFerry.unity",Test="Assets/LocalTest/Rehearsal.unity";
    static void MakeScene(bool preview){
        var path=preview?Test:Main;
        if(System.IO.File.Exists(path))return;
        var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var go=new GameObject("Last Ferry",typeof(Camera),typeof(AudioListener),typeof(Director),typeof(FinalCamera));
        go.tag="MainCamera";
        go.GetComponent<Director>().rehearsal=preview;
        if(!EditorSceneManager.SaveScene(s,path))throw new System.Exception("Scene write failed");
    }
    [MenuItem("Ferry/Validate production")]
    public static void Check(){
        var errors=new System.Collections.Generic.List<string>();
        var seen=new System.Collections.Generic.Dictionary<string,string>();
        foreach(var file in System.IO.Directory.EnumerateFiles("Assets","*.meta",System.IO.SearchOption.AllDirectories)){
            var guid=System.IO.File.ReadLines(file).FirstOrDefault(s=>s.StartsWith("guid: "));
            if(guid==null)errors.Add("Invalid meta "+file);
            else if(!seen.TryAdd(guid,file))errors.Add("Duplicate GUID "+file+" and "+seen[guid]);
        }
        foreach(var id in new[]{"Latin","Title","Job","ElMarsa","Contact16","Contact33","Contact36","PlanTitle","PlanRail","PlanBridge","PlanStamp","PlanTip","PlanDot","PlanRing","PlanYard","PlanNile","PlanFerry","PlanScale","PlanMill","PlanMarket","PlanCorniche"}.Concat(Enumerable.Range(1,11).Select(i=>"Line"+i.ToString("00"))))
            if(!Resources.Load<Texture2D>("Ferry/"+id))errors.Add("Missing lettering "+id);
        foreach(var id in new[]{"Score","Rain"})if(!Resources.Load<AudioClip>("Ferry/"+id))errors.Add("Missing audio "+id);
        foreach(var id in new[]{"Mirror","Print","Glass","Apartment"})if(!Resources.Load<Shader>("Ferry/"+id))errors.Add("Missing shader "+id);
        foreach(var id in Enumerable.Range(0,12).Select(i=>"Key"+i))
            if(!Resources.Load<Texture2D>("Ferry/"+id))errors.Add("Missing keypad "+id);
        foreach(var id in new[]{"Delivery","Glyphs"})
            if(!Resources.Load<TextAsset>("Ferry/"+id))errors.Add("Missing data "+id);
        if(Resources.Load<TextAsset>("Ferry/Glyphs")?.bytes.Length!=320*168)errors.Add("Invalid handset atlas");
        foreach(var id in new[]{"December","Scarf","Kilim","Docket","GateNote","LoadNote","Tiles","LocalTV0","LocalTV1","LocalTV2"}.Concat(Enumerable.Range(1,16).Select(i=>"Delivery"+i.ToString("00"))))
            if(!Resources.Load<Texture2D>("Ferry/"+id))errors.Add("Missing prop "+id);
        foreach(var key in Director.Modules){
            var go=Resources.Load<GameObject>("Film/"+key);
            if(!go||!go.activeSelf){errors.Add("Missing or inactive Film/"+key);continue;}
            if(!AssetDatabase.GetAssetPath(go).StartsWith("Assets/"+key+"Unit/"))errors.Add(key+" wrong prefab source");
            if(go.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>(true).Length>0)errors.Add(key+" extra UI focus owner");
            if(go.GetComponentsInChildren<Camera>(true).Length+go.GetComponentsInChildren<AudioListener>(true).Length>0)errors.Add(key+" camera/listener");
            foreach(var t in go.GetComponentsInChildren<Transform>(true)){
                if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)errors.Add(t.name+" missing script");
                if(t.TryGetComponent<Renderer>(out var r)&&r.sharedMaterials.Any(m=>!m||!m.shader||!m.shader.isSupported))errors.Add(t.name+" broken material");
            }
            foreach(var p in AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(go),true))
                if(p.StartsWith("Assets/LocalTest")||p.StartsWith("Assets/Warsha/")||p.Contains("Ahwa2006"))errors.Add(p);
        }
        var session=Resources.Load<GameObject>("Film/CrewSession");
        if(!session||!session.GetComponent<Harameya.Online.CrewSession>())errors.Add("Missing Crew session");
        foreach(var name in new[]{"Ziad","Seif","Gomaa","Hesham","Essmat","Fathallah","Wageeh"}){
            var peer=Resources.Load<GameObject>("Film/Peers/"+name);
            if(!peer||!peer.transform.Find("Voice")||peer.GetComponentsInChildren<Camera>(true).Length!=0||
                peer.GetComponentsInChildren<AudioListener>(true).Length!=0)errors.Add("Invalid Crew peer "+name);
        }
        if(System.IO.Directory.Exists("Assets/LocalTest/Resources"))errors.Add("Remove local Resources before shipping");
        if(errors.Count!=0)throw new System.Exception(string.Join(", ",errors));
        Debug.Log("FERRY production references passed");
    }
    [MenuItem("Ferry/Build rehearsal")]
    public static void Preview()=>Build(true);
    [MenuItem("Ferry/Build production")]
    public static void Release()=>Build(false);
    public static void Verify()=>Build(false,true);
    // Export both variants from the same imported assets, each with its own build defines.
    public static void ReviewAndRelease(){Verify();Release();}
    static void Build(bool preview,bool audit=false){
        if(!preview)Check();
        if(preview&&!System.IO.File.Exists("Assets/LocalTest/Rehearsal.cs"))throw new System.Exception("Local director rehearsal requires the ignored Assets/LocalTest harness.");
        MakeScene(false);
        if(preview)MakeScene(true);
        if(!preview)EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Main,true)};
        var b=new BuildPlayerOptions{scenes=new[]{preview?Test:Main},target=BuildTarget.StandaloneWindows64,
            locationPathName=audit?"Builds/Review/Ferry.exe":preview?"Builds/Rehearsal/Last Ferry.exe":"Builds/Warsha El Harameya/Warsha El Harameya.exe",
            extraScriptingDefines=audit?new[]{"FERRY_QA"}:preview?new[]{"FERRY_PREVIEW"}:new string[0]};
        var report=BuildPipeline.BuildPlayer(b);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Ferry export failed");
        var output=System.IO.Path.GetDirectoryName(b.locationPathName);
        foreach(var file in new[]{"LiteNetLib.txt","Concentus.txt"})
            System.IO.File.Copy("Assets/NetworkUnit/"+file,System.IO.Path.Combine(output,file),true);
        System.IO.File.Copy("CREDITS.md",System.IO.Path.Combine(output,"CREDITS.md"),true);
        Debug.Log("FERRY built "+b.locationPathName);
    }
 }
}
