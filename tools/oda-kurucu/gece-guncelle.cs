// unity command eval gövdesi: OdaDenemeGece sahnesini guncel dizilim.json'a getirir (eksik odayi ekler, konumlari yazar).
var target="Assets/Scenes/OdaDenemeGece.unity"; var log=new System.Text.StringBuilder();
var main=UnityEngine.SceneManagement.SceneManager.GetActiveScene(); log.AppendLine("once "+main.name+" dirty="+main.isDirty);
if(main.isDirty || UnityEditor.EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetSceneByPath(target).isLoaded){ System.IO.File.WriteAllText("C:/Users/e-r-e/AppData/Local/Temp/claude/s/859351335795/scratchpad/gunc.txt","durdum: NewScene kirli ya da hedef sahne acik"); return "durdum"; }
var J=Newtonsoft.Json.Linq.JArray.Parse(System.IO.File.ReadAllText("docs/oda-verisi/dizilim.json"));
var sc=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(target,UnityEditor.SceneManagement.OpenSceneMode.Additive);
try{
 var have=new System.Collections.Generic.Dictionary<int,New_Scripts.LevelChange.Room>(); foreach(var g in sc.GetRootGameObjects()) foreach(var r in g.GetComponentsInChildren<New_Scripts.LevelChange.Room>(true)) have[r.RoomId]=r;
 log.AppendLine("once oda="+have.Count);
 int added=0,moved=0;
 foreach(var e in J){ int id=(int)e["id"]; var at=new UnityEngine.Vector3((float)e["merkez"][0],(float)e["merkez"][1],0); New_Scripts.LevelChange.Room r;
  if(!have.TryGetValue(id,out r)){ var f=System.IO.Directory.GetFiles("Assets/Prefab/New/Room","RoomNew-"+id+"-* Variant.prefab"); if(f.Length!=1){ log.AppendLine("prefab yok "+id); continue; }
    var o=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(f[0].Replace('\\','/')),sc); o.transform.position=at; UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(o.transform); added++; }
  else if((r.transform.position-at).magnitude>0.01f){ moved++; log.AppendLine("konum farkli (dokunulmadi) "+id); } }
 log.AppendLine("eklenen="+added+" konumu farkli="+moved);
 UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); log.AppendLine("kaydedildi="+UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc));
} catch(System.Exception ex){ log.AppendLine("HATA "+ex); }
finally { UnityEditor.SceneManagement.EditorSceneManager.CloseScene(sc,true); log.AppendLine("sonra dirty="+main.isDirty); System.IO.File.WriteAllText("C:/Users/e-r-e/AppData/Local/Temp/claude/s/859351335795/scratchpad/gunc.txt",log.ToString()); }
return log.ToString();
