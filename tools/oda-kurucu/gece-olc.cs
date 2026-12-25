// unity command eval gövdesi: OdaDenemeGece sahnesini additive açıp ölçer ve oda denetimini çalıştırır; kaydetmeden kapatır.
var target="Assets/Scenes/OdaDenemeGece.unity"; var log=new System.Text.StringBuilder();
var main=UnityEngine.SceneManagement.SceneManager.GetActiveScene(); log.AppendLine("once dirty="+main.isDirty);
var J=Newtonsoft.Json.Linq.JArray.Parse(System.IO.File.ReadAllText("docs/oda-verisi/dizilim.json"));
var sc=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(target,UnityEditor.SceneManagement.OpenSceneMode.Additive);
try{
 var rooms=new System.Collections.Generic.Dictionary<int,New_Scripts.LevelChange.Room>(); var all=new System.Collections.Generic.List<New_Scripts.LevelChange.Room>();
 foreach(var g in sc.GetRootGameObjects()) all.AddRange(g.GetComponentsInChildren<New_Scripts.LevelChange.Room>(true));
 int dup=0,empty=0; foreach(var r in all){ if(r.RoomId<=0) empty++; if(rooms.ContainsKey(r.RoomId)) dup++; else rooms[r.RoomId]=r; }
 int missing=0,pos=0,link=0; foreach(var e in J){ int id=(int)e["id"]; New_Scripts.LevelChange.Room r; if(!rooms.TryGetValue(id,out r)){ missing++; continue; }
   var p=r.transform.position; if(UnityEngine.Mathf.Abs(p.x-(float)e["merkez"][0])>0.01f||UnityEngine.Mathf.Abs(p.y-(float)e["merkez"][1])>0.01f){ pos++; log.AppendLine("konum farki oda "+id+" "+p); }
   if(!UnityEditor.PrefabUtility.IsAnyPrefabInstanceRoot(r.gameObject)) link++; }
 log.AppendLine("oda="+all.Count+" beklenen="+J.Count+" eksik="+missing+" yinelenenKimlik="+dup+" bosKimlik="+empty+" konumFarki="+pos+" prefabBagiKopuk="+link);
 int ms=0,mp=0,br=0; foreach(var g in sc.GetRootGameObjects()) foreach(var t in g.GetComponentsInChildren<UnityEngine.Transform>(true)){ ms+=UnityEditor.GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject); if(UnityEditor.PrefabUtility.IsPrefabAssetMissing(t.gameObject)) mp++;
   foreach(var c in t.GetComponents<UnityEngine.Component>()){ if(c==null) continue; var it=new UnityEditor.SerializedObject(c).GetIterator(); while(it.Next(true)) if(it.propertyType==UnityEditor.SerializedPropertyType.ObjectReference&&it.objectReferenceValue==null&&it.objectReferenceInstanceIDValue!=0){ br++; if(br<=10) log.AppendLine("kopuk "+t.name+"."+c.GetType().Name+"."+it.propertyPath); } } }
 log.AppendLine("eksikScript="+ms+" eksikPrefab="+mp+" kopukRef="+br);
 foreach(var g in sc.GetRootGameObjects()) foreach(var b in g.GetComponentsInChildren<New_Scripts.LevelChange.LevelBootstrapper>(true)){ var so=new UnityEditor.SerializedObject(b); var s=so.FindProperty("startingRoom").objectReferenceValue as New_Scripts.LevelChange.Room; log.AppendLine("startingRoom="+(s?s.RoomId.ToString():"YOK")); }

 // grafik denetimi: yalniz bu sahnenin odalari
 var shapes=new System.Collections.Generic.List<New_Scripts.LevelChange.RoomShape>(); var withPrev=new System.Collections.Generic.HashSet<int>();
 foreach(var r in all){ if(r.Shape.Areas.Count==0){ log.AppendLine("sinirsiz oda "+r.RoomId); continue; } shapes.Add(r.Shape); if(r.PreviousRoomId>0) withPrev.Add(r.RoomId); }
 var issues=New_Scripts.Editor.RoomGraphValidator.Validate(shapes,null,46,withPrev);
 // oda ici kontroller: sahne denetimi butun yuklu sahneleri gorur, yalniz bu sahnenin odalari ve grafik disi turler alinir
 var graphKinds=new[]{"Çakışma","Komşusuz","AynıKimlik","AnaYolKopuk","GeçersizKimlik"};
 var ids=new System.Collections.Generic.HashSet<int>(rooms.Keys);
 var other=new System.Collections.Generic.HashSet<int>(); foreach(var r in UnityEngine.Object.FindObjectsByType<New_Scripts.LevelChange.Room>(UnityEngine.FindObjectsInactive.Include,UnityEngine.FindObjectsSortMode.None)) if(r.gameObject.scene!=sc) other.Add(r.RoomId);
 log.AppendLine("diger sahnede de olan kimlikler="+string.Join(",",System.Linq.Enumerable.Intersect(ids,other)));
 foreach(var i in New_Scripts.Editor.RoomGraphValidator.ValidateScene()) if(ids.Contains(i.RoomId)&&System.Array.IndexOf(graphKinds,i.Kind)<0) issues.Add(i); // acik NewScene de ayni kimligi tasiyorsa (other) uyari konumundan ayirt edilir
 int warn=0,info=0; foreach(var i in System.Linq.Enumerable.OrderBy(issues,x=>x.RoomId)){ if(i.InfoOnly){ info++; continue; } warn++; log.AppendLine("UYARI [Oda "+i.RoomId+"] "+i.Kind+": "+i.Message); }
 log.AppendLine("denetim: "+warn+" uyari, "+info+" bilgi");

 // komsuluk: gercek ve beklenen
 var nb=New_Scripts.LevelChange.RoomGraph.BuildNeighbors(shapes);
 var serit=new System.Collections.Generic.Dictionary<int,int>(); foreach(var e in J) serit[(int)e["id"]]=(int)e["serit"];
 var expected=new System.Collections.Generic.HashSet<(int,int)>(); System.Action<int,int> Add=(a,b)=>{ if(serit.ContainsKey(a)&&serit.ContainsKey(b)&&serit[a]==serit[b]) expected.Add((System.Math.Min(a,b),System.Math.Max(a,b))); };
 foreach(var e in J){ int id=(int)e["id"]; var f=System.IO.Directory.GetFiles("docs/oda-verisi",id+"-*.json")[0]; var d=Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(f));
   New_Scripts.LevelChange.Room rr; if(!rooms.TryGetValue(id,out rr)) continue; Add(id,rr.PreviousRoomId); if(id==116) Add(116,113); if(d["planPrev"]!=null) Add(id,(int)d["planPrev"]); }
 var actual=new System.Collections.Generic.HashSet<(int,int)>(); foreach(var kv in nb) foreach(var o in kv.Value) actual.Add((System.Math.Min(kv.Key,o),System.Math.Max(kv.Key,o)));
 foreach(var x in System.Linq.Enumerable.OrderBy(expected,v=>v.Item1)) if(!actual.Contains(x)) log.AppendLine("BEKLENEN AMA YOK "+x.Item1+"-"+x.Item2+" (serit "+serit[x.Item1]+")");
 foreach(var x in System.Linq.Enumerable.OrderBy(actual,v=>v.Item1)) if(!expected.Contains(x)) log.AppendLine("BEKLENMEYEN "+x.Item1+"-"+x.Item2+" (serit "+serit[x.Item1]+"/"+serit[x.Item2]+")");
 log.AppendLine("komsuluk beklenen="+expected.Count+" gercek="+actual.Count);
} catch(System.Exception ex){ log.AppendLine("HATA "+ex); }
finally { UnityEditor.SceneManagement.EditorSceneManager.CloseScene(sc,true); System.IO.File.WriteAllText("C:/Users/e-r-e/AppData/Local/Temp/claude/s/859351335795/scratchpad/gece.txt",log.ToString()); } // komut 5 sn'de duserse sonuc dosyada kalir
log.AppendLine("sonra dirty="+main.isDirty+" acikSahne="+UnityEngine.SceneManagement.SceneManager.sceneCount);
return log.ToString();
