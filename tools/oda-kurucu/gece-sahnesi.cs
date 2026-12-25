// unity command eval gövdesi: TestRooms kopyasından Assets/Scenes/OdaDenemeGece.unity kurar (dizilim.json). NewScene'e dokunmaz.
var target="Assets/Scenes/OdaDenemeGece.unity"; var log=new System.Text.StringBuilder();
var main=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
System.Action<string> D=step=>log.AppendLine(step+": "+main.name+" dirty="+main.isDirty);
D("once");
if(main.isDirty) return "NewScene kirli, durdum";
if(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(target)!=null) return "ZATEN VAR "+target;
var J=Newtonsoft.Json.Linq.JArray.Parse(System.IO.File.ReadAllText("docs/oda-verisi/dizilim.json"));
var prefabs=new System.Collections.Generic.Dictionary<int,UnityEngine.GameObject>();
foreach(var e in J){ int id=(int)e["id"]; var f=System.IO.Directory.GetFiles("Assets/Prefab/New/Room","RoomNew-"+id+"-* Variant.prefab"); if(f.Length!=1) return "prefab sayisi "+f.Length+" oda "+id; prefabs[id]=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(f[0].Replace('\\','/')); }
if(!UnityEditor.AssetDatabase.CopyAsset("Assets/Scenes/TestRooms.unity",target)) return "kopyalanamadi";
D("kopya");
var sc=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(target,UnityEditor.SceneManagement.OpenSceneMode.Additive);
try{
 D("acildi");
 int removed=0; foreach(var g in sc.GetRootGameObjects()) if(g.GetComponentInChildren<New_Scripts.LevelChange.Room>(true)!=null){ UnityEngine.Object.DestroyImmediate(g); removed++; }
 log.AppendLine("silinen test odasi="+removed); D("silindi");
 New_Scripts.LevelChange.Room start=null;
 foreach(var e in J){ int id=(int)e["id"]; var o=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefabs[id],sc); o.transform.position=new UnityEngine.Vector3((float)e["merkez"][0],(float)e["merkez"][1],0); UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(o.transform); if(id==46) start=o.GetComponent<New_Scripts.LevelChange.Room>(); }
 D("yerlesti");
 int boot=0; foreach(var g in sc.GetRootGameObjects()) foreach(var b in g.GetComponentsInChildren<New_Scripts.LevelChange.LevelBootstrapper>(true)){ var so=new UnityEditor.SerializedObject(b); so.FindProperty("startingRoom").objectReferenceValue=start; so.ApplyModifiedPropertiesWithoutUndo(); boot++; }
 log.AppendLine("bootstrapper="+boot+" startingRoom="+(start?start.name:"YOK"));
 UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc);
 log.AppendLine("kaydedildi="+UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc));
 D("kayit");
} finally { UnityEditor.SceneManagement.EditorSceneManager.CloseScene(sc,true); }
D("kapandi");
return log.ToString();
