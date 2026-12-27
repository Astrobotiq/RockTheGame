// unity command eval gövdesi. __NN__ calistir.sh tarafından oda kimliğiyle değiştirilir.
var files=System.IO.Directory.GetFiles("docs/oda-verisi","__NN__-*.json");
if(files.Length!=1) return "json bulunamadi";
var J=Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(files[0]));
var stem=System.IO.Path.GetFileNameWithoutExtension(files[0]);
var parts=stem.Split('-'); var ad="";
for(int i=1;i<parts.Length;i++) ad+=(i>1?"-":"")+char.ToUpperInvariant(parts[i][0])+parts[i].Substring(1);
var path="Assets/Prefab/New/Room/RoomNew-"+parts[0]+"-"+ad+" Variant.prefab";
bool overwrite="__ARG__"=="ustune";
if(!overwrite && UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path)!=null) return "ZATEN VAR "+path;
System.Func<Newtonsoft.Json.Linq.JToken,float> F=t=>(float)t;
System.Func<string,Newtonsoft.Json.Linq.JArray> A=k=>J[k] as Newtonsoft.Json.Linq.JArray ?? new Newtonsoft.Json.Linq.JArray();
float W=F(J["w"]), H=F(J["h"]); int id=(int)J["id"]; int prev=J["prev"]!=null?(int)J["prev"]:id-1;
System.Func<float,float,UnityEngine.Vector3> L=(x,y)=>new UnityEngine.Vector3(x-W/2f,y-H/2f,0);
System.Action<UnityEngine.Object> Rec=o=>UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(o);
System.Func<string,UnityEngine.GameObject> Load=p=>UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefab/New/"+p+".prefab");
var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try{
 var go=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(Load("Room/RoomNew"),scene);
 go.transform.position=UnityEngine.Vector3.zero; go.transform.localScale=UnityEngine.Vector3.one; Rec(go.transform);
 var box=go.GetComponent<UnityEngine.BoxCollider2D>(); box.size=new UnityEngine.Vector2(W,H); box.offset=UnityEngine.Vector2.zero; Rec(box);
 var content=go.transform.Find("DynamicContent"); var c1=content.Find("Checkpoint1");
 for(int i=content.childCount-1;i>=0;i--){ var c=content.GetChild(i); if(c.GetComponent<UnityEngine.Grid>()!=null||c==c1) continue; UnityEngine.Object.DestroyImmediate(c.gameObject); }
 System.Func<string,string,float,float,UnityEngine.GameObject> Add=(asset,name,x,y)=>{ var o=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(Load(asset),content); o.name=name; o.transform.localPosition=L(x,y); Rec(o); Rec(o.transform); return o; };
 System.Action<UnityEngine.Transform,UnityEngine.Vector3> Put=(t,p)=>{ t.localPosition=p; Rec(t); };

 // checkpointler
 Put(c1,L(F(J["start"][0]),F(J["start"][1])+1.5f));
 int cpn=2; foreach(var c in A("cps")){ var cp=UnityEngine.Object.Instantiate(c1.gameObject,content); cp.name="Checkpoint"+(cpn++); cp.transform.localPosition=L(F(c[0]),F(c[1])+1.5f); }
 var so=new UnityEditor.SerializedObject(go.GetComponent("Room"));
 so.FindProperty("roomId").intValue=id; so.FindProperty("previousRoomId").intValue=prev; so.FindProperty("roomTitle").stringValue="";
 so.FindProperty("initialCheckpoint").objectReferenceValue=c1.GetComponent("Checkpoint"); so.ApplyModifiedPropertiesWithoutUndo();

 // zemin
 var tile=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.TileBase>("Assets/GymGround.asset");
 var ground=content.Find("Grid/Ground").GetComponent<UnityEngine.Tilemaps.Tilemap>();
 // tek sayili w/h: karolar oda koordinatina otursun diye Grid yarim birim kayar
 var grid=content.Find("Grid"); Put(grid,new UnityEngine.Vector3((int)(W/2)-W/2f,(int)(H/2)-H/2f,0));
 foreach(var r in A("solid")) for(int x=(int)r[0];x<(int)r[0]+(int)r[2];x++) for(int y=(int)F(r[1]);y<(int)F(r[1])+(int)F(r[3]);y++)
   ground.SetTile(new UnityEngine.Vector3Int(x-(int)(W/2),y-(int)(H/2),0),tile);

 int n=0; foreach(var r in A("acid")){ var o=Add("Death/Acid","Acid"+(++n),F(r[0])+F(r[2])/2f,F(r[1])+F(r[3])/2f); o.transform.localScale=new UnityEngine.Vector3(F(r[2]),F(r[3]),1); Rec(o.transform); }

 n=0; foreach(var r in A("death")){ var o=Add("Death/DeathArea","DeathArea"+(++n),F(r[0])+F(r[2])/2f,F(r[1])+F(r[3])/2f); var dc=o.GetComponent<UnityEngine.BoxCollider2D>(); dc.size=new UnityEngine.Vector2(F(r[2]),F(r[3])); Rec(dc); }

 n=0; foreach(var r in A("oneway")){ var o=Add("Platforms/OneWayPlatform/OneWayPlatform","Oneway"+(++n),F(r[0])+F(r[2])/2f,F(r[1])-0.1f); o.transform.localScale=new UnityEngine.Vector3(F(r[2]),0.2f,1); Rec(o.transform); }

 // hareketli kutular: hazard, hep giden, tetiklenen
 System.Func<string,string,Newtonsoft.Json.Linq.JToken,string,string,bool,UnityEngine.GameObject> Mover=(asset,name,d,sName,eName,triggered)=>{
   var a=d["a"]; var b=d["b"]??d["a"];
   var o=Add(asset,name,F(a[0]),F(a[1]));
   var sq=o.transform.Find("Square"); sq.localPosition=UnityEngine.Vector3.zero; sq.localScale=new UnityEngine.Vector3(F(d["w"]),F(d["h"]),1); Rec(sq);
   Put(o.transform.Find(sName),UnityEngine.Vector3.zero); Put(o.transform.Find(eName),new UnityEngine.Vector3(F(b[0])-F(a[0]),F(b[1])-F(a[1]),0));
   var strat=sq.GetComponent<New_Scripts.Platform.TransformPingPongStrategy>(); var ps=new UnityEditor.SerializedObject(strat);
   if(d["T"]!=null) ps.FindProperty("period").floatValue=F(d["T"]);
   ps.FindProperty("phaseOffset").floatValue=d["ph"]!=null?F(d["ph"]):0f; ps.ApplyModifiedPropertiesWithoutUndo(); Rec(strat);
   New_Scripts.Platform.MovementStrategy used=strat;
   if(d["acc"]!=null){
     var ac=sq.gameObject.AddComponent<New_Scripts.Platform.AcceleratingPingPongStrategy>(); var os=new UnityEditor.SerializedObject(ac);
     os.FindProperty("startTransform").objectReferenceValue=o.transform.Find(sName); os.FindProperty("endTransform").objectReferenceValue=o.transform.Find(eName);
     os.FindProperty("forwardDuration").floatValue=F(d["acc"][0]); os.FindProperty("endDelay").floatValue=F(d["acc"][1]); os.FindProperty("returnDuration").floatValue=F(d["acc"][2]);
     os.FindProperty("phaseOffset").floatValue=d["ph"]!=null?F(d["ph"]):0f; os.FindProperty("jumpBoostMultiplier").floatValue=0f; os.ApplyModifiedPropertiesWithoutUndo();
     var ctl=sq.GetComponent<New_Scripts.Platform.PlatformController>(); if(ctl!=null){ var cs=new UnityEditor.SerializedObject(ctl); cs.FindProperty("movementStrategy").objectReferenceValue=ac; cs.ApplyModifiedPropertiesWithoutUndo(); Rec(ctl); }
     UnityEngine.Object.DestroyImmediate(strat); used=ac; }
   if(triggered){
     var old=sq.GetComponent<New_Scripts.Platform.PlatformController>(); if(old!=null) UnityEngine.Object.DestroyImmediate(old);
     var tc=sq.gameObject.AddComponent<New_Scripts.Platform.TriggeredPlatformController>(); var ts=new UnityEditor.SerializedObject(tc);
     ts.FindProperty("movementStrategy").objectReferenceValue=used;
     var refRoom=Load("Room/RoomNew-11 Variant").GetComponentInChildren<New_Scripts.Platform.TriggeredPlatformController>(true);
     ts.FindProperty("playerLayer").intValue=new UnityEditor.SerializedObject(refRoom).FindProperty("playerLayer").intValue;
     ts.ApplyModifiedPropertiesWithoutUndo(); }
   return o; };
 int hz=0, orb=0;
 foreach(var d in A("haz")){ if(d["blok"]!=null) continue; // hareketli blogun dikeni: asagida Mov ile kurulur
   if((string)d["k"]=="box") Mover("Death/MovingDeath","Haz"+(++hz),d,"StartPos","EndPos",false);
   else {
     var o=Add("Death/RotatingDeath Variant","Orb"+(++orb),F(d["c"][0]),F(d["c"][1]));
     var death=o.transform.Find("Death"); float R=F(d["R"]), ang=((F(d["ang"])%360f)+360f)%360f, rad=ang*UnityEngine.Mathf.Deg2Rad;
     var st=death.GetComponent<New_Scripts.Platform.CircularMovementStrategy>(); var ps=new UnityEditor.SerializedObject(st);
     ps.FindProperty("radius").floatValue=R; ps.FindProperty("period").floatValue=F(d["T"]); ps.FindProperty("clockwise").boolValue=(int)d["cw"]==1; ps.FindProperty("initialAngle").floatValue=ang; ps.ApplyModifiedPropertiesWithoutUndo(); Rec(st);
     Put(death,new UnityEngine.Vector3(R*UnityEngine.Mathf.Cos(rad),R*UnityEngine.Mathf.Sin(rad),0));
     var ball=death.Find("Circle (1)"); ball.localScale=new UnityEngine.Vector3(F(d["r"])*2f,F(d["r"])*2f,1); Rec(ball);
     foreach(var extra in new[]{"Circle","Circle (2)"}){ var t=death.Find(extra); t.gameObject.SetActive(false); Rec(t.gameObject); }
   } }
 n=0; foreach(var d in A("mov")) Mover("Platforms/MovingPlatform-Transform Variant","Mov"+(++n),d,"Start","End",false);
 // hareketli blogun yuzundeki diken: Square olcekli oldugu icin ters olcekli ara nesnenin altinda durur, blokla birlikte gider
 n=0; foreach(var d in A("haz")){ if(d["blok"]==null) continue; n++; int bi=(int)d["blok"]; var m=A("mov")[bi-1]; var f=(string)d["f"]; bool vert=f=="R"||f=="L";
   var sq=content.Find("Mov"+bi+"/Square"); var tut=new UnityEngine.GameObject("Dikenler"+n).transform; tut.SetParent(sq,false); tut.localScale=new UnityEngine.Vector3(1f/F(m["w"]),1f/F(m["h"]),1f);
   var lp=((UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(Load("Death/SpikePath"),tut)).GetComponent<New_Scripts.Death.SpikePath>(); lp.name="BlokDiken"+n;
   lp.shape=New_Scripts.Death.SpikePathShape.Line; lp.direction=New_Scripts.Death.SpikeDirection.Outward; lp.style=New_Scripts.Death.SpikeStyle.Quartz; lp.lineLength=F(vert?d["h"]:d["w"]); lp.taperLength=New_Scripts.Death.SpikePath.SurfaceTaperLength; lp.visibleRanges.Clear();
   float yuz=(vert?F(m["w"]):F(m["h"]))/2f+lp.coreThickness*0.5f; if(f=="D"||f=="L") yuz=-yuz; float kay=vert?F(d["a"][1])-F(m["a"][1]):F(d["a"][0])-F(m["a"][0]);
   lp.transform.localPosition=vert?new UnityEngine.Vector3(yuz,kay,0):new UnityEngine.Vector3(kay,yuz,0); lp.transform.localEulerAngles=new UnityEngine.Vector3(0,0,f=="U"?0:f=="D"?180:f=="R"?-90:90); Rec(lp.transform); lp.Rebuild(); Rec(lp); }
 n=0; foreach(var d in A("trig")) Mover("Platforms/MovingPlatform-Transform Variant","Trig"+(++n),d,"Start","End",true);
 // kesirli yukseklikli blok: karo 1 birimlik (RuleTile hucre donusumunu kayitta siliyor), ustte kalan dilim duran kati platform
 n=0; foreach(var r in A("solid")){ float frac=F(r[3])-(int)F(r[3]); if(frac<0.001f) continue;
   var half=new Newtonsoft.Json.Linq.JObject(); half["w"]=F(r[2]); half["h"]=frac; half["a"]=new Newtonsoft.Json.Linq.JArray(F(r[0])+F(r[2])/2f,F(r[1])+(int)F(r[3])+frac/2f);
   Mover("Platforms/MovingPlatform-Transform Variant","Yarim"+(++n),half,"Start","End",false); }

 // kirilan platformlar
 n=0; foreach(var d in A("brk")){
   int cnt=(int)d["n"]; var o=Add("Platforms/BreakablePlatforms/SegmentedBreakablePlatform","Brk"+(++n),F(d["x"])+cnt/2f,F(d["y"])-0.5f);
   var comp=o.GetComponent<New_Scripts.Platform.SegmentedBreakablePlatform>(); var ps=new UnityEditor.SerializedObject(comp);
   var unit=ps.FindProperty("blockPrefab").objectReferenceValue;
   var holder=ps.FindProperty("blocksHolder").objectReferenceValue as UnityEngine.Transform ?? o.transform;
   ps.FindProperty("blockCount").intValue=cnt; var list=ps.FindProperty("blocks"); list.arraySize=cnt;
   float bw=ps.FindProperty("blockWidth").floatValue;
   for(int i=0;i<cnt;i++){ var u=(UnityEngine.Component)UnityEditor.PrefabUtility.InstantiatePrefab(unit,holder); u.name="BlockUnit_"+i; u.transform.localPosition=new UnityEngine.Vector3(-cnt*bw/2f+bw/2f+i*bw,0,0); Rec(u.transform); list.GetArrayElementAtIndex(i).objectReferenceValue=u; }
   ps.ApplyModifiedPropertiesWithoutUndo(); Rec(comp); }

 // launch pad: collider alt yuzu zemine, genislik veriye gore (x olcegi)
 n=0; foreach(var p in A("pads")){
   var o=Add("Platforms/JumpPad/LaunchPad-LiquidLight","Pad"+(++n),0,0); var bc=o.GetComponent<UnityEngine.BoxCollider2D>();
   float sx=F(p[2])/bc.size.x; o.transform.localScale=new UnityEngine.Vector3(sx,1,1);
   o.transform.localPosition=L(F(p[0])+F(p[2])/2f-bc.offset.x*sx, F(p[1])-(bc.offset.y-bc.size.y/2f)); Rec(o.transform); }

 // yercekimi bolgeleri ve anahtarsiz kapilar (node'lardan once: node'lar bunlara baglanir)
 var zones=new System.Collections.Generic.List<New_Scripts.Gravity.GravityZone>(); New_Scripts.Gravity.GravityZone flipZone=null;
 n=0; foreach(var r in A("zones")){
   var o=Add("Gravity/GravityZone","Zone"+(++n),F(r[0])+F(r[2])/2f,F(r[1])+F(r[3])/2f);
   var bc=o.GetComponent<UnityEngine.BoxCollider2D>(); bc.size=new UnityEngine.Vector2(F(r[2]),F(r[3])); Rec(bc);
   var z=o.GetComponent<New_Scripts.Gravity.GravityZone>(); var zs=new UnityEditor.SerializedObject(z); var dp=zs.FindProperty("direction");
   dp.enumValueIndex=System.Array.IndexOf(dp.enumNames,(int)r[4]<0?"Up":"Down"); zs.ApplyModifiedPropertiesWithoutUndo(); Rec(z); zones.Add(z);
   if(((Newtonsoft.Json.Linq.JArray)r).Count>5 && (int)r[5]==1) flipZone=z; }
 var tdoors=new System.Collections.Generic.List<New_Scripts.Door.RoomDoor>();
 n=0; foreach(var r in A("tdoors")){
   var o=Add("Door/Door","TDoor"+(++n),F(r[0])+F(r[2])/2f,F(r[1])+F(r[3])/2f);
   var piv=o.transform.Find("Pivot"); piv.localScale=new UnityEngine.Vector3(F(r[2]),F(r[3]),1); Rec(piv);
   var dr=o.GetComponent<New_Scripts.Door.RoomDoor>(); var ds=new UnityEditor.SerializedObject(dr); ds.FindProperty("startOpen").boolValue=(int)r[4]==1; ds.ApplyModifiedPropertiesWithoutUndo(); Rec(dr); tdoors.Add(dr); }
 n=0; foreach(var p in A("cpads")){
   var o=Add("Platforms/JumpPad/LaunchPad-LiquidLight-Circle","Cpad"+(++n),F(p[0]),F(p[1]));
   float s=F(p[2])/o.GetComponent<UnityEngine.CircleCollider2D>().radius; o.transform.localScale=new UnityEngine.Vector3(s,s,s); Rec(o.transform); }
 // akan bantlar: sinirlar merkez noktasi, parca i merkezde a+(b-a)*i/n
 n=0; foreach(var d in A("wrap")){
   bool isPad=d["pad"]!=null&&(int)d["pad"]==1; var a=d["a"]; var b=d["b"]; int cnt=(int)d["n"]; float w=F(d["w"]), h=F(d["h"]), v=F(d["v"]);
   var o=Add("Platforms/PlatformWrapper/"+(isPad?"WrappingLaunchPadManager Variant":"WrappingPlatformManager"),"Wrap"+(++n),F(a[0]),F(a[1]));
   var delta=new UnityEngine.Vector3(F(b[0])-F(a[0]),F(b[1])-F(a[1]),0); Put(o.transform.Find("Start"),UnityEngine.Vector3.zero); Put(o.transform.Find("End"),delta);
   var m=o.GetComponent<New_Scripts.Platform.WrappingPlatformManager>(); var ms=new UnityEditor.SerializedObject(m); var list=ms.FindProperty("platforms");
   var made=new System.Collections.Generic.List<New_Scripts.Platform.PlatformController>();
   if(isPad){
     var ready=new System.Collections.Generic.List<New_Scripts.Platform.PlatformController>(); foreach(UnityEngine.Transform t in o.transform){ var pc=t.GetComponent<New_Scripts.Platform.PlatformController>(); if(pc!=null) ready.Add(pc); }
     if(cnt>ready.Count) return "WRAP: hazir ped sayisi yetmiyor "+cnt;
     for(int i=0;i<ready.Count;i++){ var t=ready[i].transform; if(i>=cnt){ t.gameObject.SetActive(false); Rec(t.gameObject); continue; }
       Put(t,delta*i/cnt);
       // prefab'da ped kokun 1,12 altinda: bant basa sararken parcayi Start-End cizgisine koydugu icin kok = parca merkezi olmali
       float cy=h/2f-0.15f; var bc=t.GetComponent<UnityEngine.BoxCollider2D>(); bc.size=new UnityEngine.Vector2(w,0.3f); bc.offset=new UnityEngine.Vector2(0,cy); Rec(bc);
       var lp=t.GetComponent<New_Scripts.Platform.LaunchPad>(); var ls=new UnityEditor.SerializedObject(lp); ls.FindProperty("detectionOffset").vector2Value=new UnityEngine.Vector2(0,cy+0.22f); ls.FindProperty("detectionSize").vector2Value=new UnityEngine.Vector2(w+0.02f,0.1f); ls.ApplyModifiedPropertiesWithoutUndo(); Rec(lp);
       foreach(var cn in new[]{"Visual","Burst"}){ var vt=t.Find(cn); vt.localPosition=new UnityEngine.Vector3(0,cy-0.13f,vt.localPosition.z); Rec(vt); }
       made.Add(ready[i]); }
   } else {
     for(int i=0;i<cnt;i++){ var p=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(Load("Platforms/MovingPlatform"),o.transform); p.name="Part"+(i+1); Put(p.transform,delta*i/cnt);
       var sq=p.transform.Find("Square"); sq.localPosition=UnityEngine.Vector3.zero; sq.localScale=new UnityEngine.Vector3(w,h,1); Rec(sq);
       var pc=sq.GetComponent<New_Scripts.Platform.PlatformController>(); var cs2=new UnityEditor.SerializedObject(pc); cs2.FindProperty("movementStrategy").objectReferenceValue=null; cs2.ApplyModifiedPropertiesWithoutUndo(); Rec(pc);
       UnityEngine.Object.DestroyImmediate(sq.GetComponent<New_Scripts.Platform.LinearPingPongStrategy>()); // oda 15'teki gibi stratejisiz
       var psr=sq.GetComponent<UnityEngine.SpriteRenderer>(); psr.sortingOrder=-1; Rec(psr); // zemin karosu (Platform 0) bandin onunde
       made.Add(pc); }
   }
   list.arraySize=made.Count; for(int i=0;i<made.Count;i++) list.GetArrayElementAtIndex(i).objectReferenceValue=made[i];
   ms.FindProperty("minSpeed").floatValue=v; ms.FindProperty("maxSpeed").floatValue=v; ms.ApplyModifiedPropertiesWithoutUndo(); Rec(m); }
 n=0; foreach(var d in A("swap")){
   var a=d["a"]; var b=d["b"]; if(F(a[2])!=F(b[2])||F(a[3])!=F(b[3])) return "SWAP cerceve boyutlari farkli";
   var o=Add("Platforms/SwapBlock/SwapBlockPair","Swap"+(++n),F(a[0]),F(a[1]));
   var comp=o.GetComponent<New_Scripts.Platform.SwapBlockPair>(); var cs=new UnityEditor.SerializedObject(comp); float cell=cs.FindProperty("cellSize").floatValue;
   cs.FindProperty("cols").intValue=UnityEngine.Mathf.RoundToInt(F(a[2])/cell); cs.FindProperty("rows").intValue=UnityEngine.Mathf.RoundToInt(F(a[3])/cell); cs.ApplyModifiedPropertiesWithoutUndo(); Rec(comp);
   Put(o.transform.Find("FrameA"),UnityEngine.Vector3.zero); Put(o.transform.Find("FrameB"),new UnityEngine.Vector3(F(b[0])-F(a[0]),F(b[1])-F(a[1]),0)); }
 if(J["sun"]!=null){
   var o=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(Load("Clockwork/ClockworkSun"),go.transform);
   var at=J["sunAt"]; o.transform.localPosition=L(F(at[0]),F(at[1])); o.transform.localScale=new UnityEngine.Vector3(F(at[2]),F(at[2]),F(at[2])); Rec(o.transform);
   var tm=o.GetComponent<New_Scripts.Clockwork.RoomSunTimer>(); var ts=new UnityEditor.SerializedObject(tm); ts.FindProperty("daySeconds").floatValue=F(J["sun"]); ts.ApplyModifiedPropertiesWithoutUndo(); Rec(tm); }

 n=0; foreach(var p in A("nodes")){
   ++n;
   if(p is Newtonsoft.Json.Linq.JObject jp && jp["spin"]!=null){
     var o=Add(jp["rev"]!=null&&(int)jp["rev"]==1?"Node/Node-SpiralReversing":"Node/Node-Spiral","Node"+n,F(jp["p"][0]),F(jp["p"][1]));
     var sp=o.GetComponent("SpiralNode"); var ss=new UnityEditor.SerializedObject(sp); var dp=ss.FindProperty("direction");
     dp.enumValueIndex=System.Array.IndexOf(dp.enumNames,(int)jp["spin"]==1?"CounterClockwise":"Clockwise"); ss.ApplyModifiedPropertiesWithoutUndo(); Rec(sp);
   } else if(p is Newtonsoft.Json.Linq.JObject jt && (string)jt["turn"]=="flip"){
     if(flipZone==null) return "cevrilecek zone yok";
     var o=Add("Node/Node-GravityFlip","Node"+n,F(jt["p"][0]),F(jt["p"][1]));
     foreach(var c in new UnityEngine.Component[]{o.GetComponent<New_Scripts.Player.Nodes.Rotation.GravityFlipRotationEffect>(),o.GetComponentInChildren<New_Scripts.Gravity.GravityNodeVisual>(true)}){
       var so3=new UnityEditor.SerializedObject(c); so3.FindProperty("zone").objectReferenceValue=flipZone; so3.ApplyModifiedPropertiesWithoutUndo(); Rec(c); }
     var vis=flipZone.GetComponent<New_Scripts.Gravity.GravityZoneVisual>(); var vs=new UnityEditor.SerializedObject(vis); // ayni bolgeyi ceviren ikinci node: dalga ilkinden cikar, digeri yalniz temiz daire alir
     if(vs.FindProperty("waveOrigin").objectReferenceValue==null) vs.FindProperty("waveOrigin").objectReferenceValue=o.transform;
     else { var cl=vs.FindProperty("clearAround"); cl.arraySize++; cl.GetArrayElementAtIndex(cl.arraySize-1).objectReferenceValue=o.transform; } vs.ApplyModifiedPropertiesWithoutUndo(); Rec(vis);
   } else if(p is Newtonsoft.Json.Linq.JObject jd && (string)jd["turn"]=="door"){
     var o=Add("Node/Node-EventTrigger","Node"+n,F(jd["p"][0]),F(jd["p"][1]));
     UnityEngine.MonoBehaviour trg=null; foreach(var c in o.GetComponents<UnityEngine.MonoBehaviour>()) if(c.GetType().Name=="RotationEventTrigger") trg=c;
     var fld=trg.GetType().GetField("OnRotationCompleted",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);
     var ev=(UnityEngine.Events.UnityEvent)fld.GetValue(trg); if(ev==null){ ev=new UnityEngine.Events.UnityEvent(); fld.SetValue(trg,ev); }
     while(ev.GetPersistentEventCount()>0) UnityEditor.Events.UnityEventTools.RemovePersistentListener(ev,0); // prefab hedefsiz bir Open ile geliyor
     foreach(var i in jd["open"]) UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(ev,new UnityEngine.Events.UnityAction(tdoors[(int)i].Open));
     foreach(var i in jd["close"]) UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(ev,new UnityEngine.Events.UnityAction(tdoors[(int)i].Close));
     Rec(trg);
     // kapi node'u her baglantida yeniden calissin: olumde kapi ve node sifirlanmadigi icin OncePerNode odayi kilitler
     var fr=o.GetComponent<New_Scripts.Player.Nodes.Rotation.FullRotationNode>(); var fs=new UnityEditor.SerializedObject(fr); fs.FindProperty("restrictionMode").enumValueIndex=0; fs.ApplyModifiedPropertiesWithoutUndo(); Rec(fr);
   } else if(p is Newtonsoft.Json.Linq.JObject po){
     // platforma bagli node: Square'in cocugu, ters olcekle dunya olcegi 1 kalir
     var tr=content.Find("Trig"+((int)po["trig"]+1)); var sq=tr.Find("Square"); var s=sq.localScale;
     var nd=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(Load("Node/Node-Normal"),sq); nd.name="Node"+n;
     nd.transform.localScale=new UnityEngine.Vector3(1f/s.x,1f/s.y,1); nd.transform.localPosition=new UnityEngine.Vector3(F(po["off"][0])/s.x,F(po["off"][1])/s.y,0); Rec(nd); Rec(nd.transform);
   } else Add("Node/Node-Normal","Node"+n,F(p[0]),F(p[1])); }
 n=0; foreach(var p in A("tpads")){
   var o=Add("Platforms/JumpPad/LaunchPad-LiquidLight-Triangle","Tpad"+(++n),F(p[0]),F(p[1]));
   var det=o.transform.Find("Detection").GetComponent<UnityEngine.PolygonCollider2D>(); float leg=det.points[1].x-det.points[0].x;
   float s=F(p[3])/leg; int dir=(int)p[2]; o.transform.localScale=new UnityEngine.Vector3(dir*s,s,1); Rec(o.transform);
   var pad=o.GetComponent<New_Scripts.Platform.LaunchPad>(); var so2=new UnityEditor.SerializedObject(pad); so2.FindProperty("launchAngleOffset").floatValue=dir>0?-45f:45f; so2.ApplyModifiedPropertiesWithoutUndo(); Rec(pad); }
 n=0; foreach(var p in A("jars")) Add("Collectable/FairyJar","Jar"+(++n),F(p[0]),F(p[1]));
 if(J["star"]!=null) Add("Collectable/Collectable-Star","Collectable-Star",F(J["star"][0]),F(J["star"][1]));
 if(A("keys").Count>0){
   var ks=new System.Collections.Generic.List<UnityEngine.GameObject>(); n=0; foreach(var p in A("keys")) ks.Add(Add("Collectable/Collectable-Keyshard","Key"+(++n),F(p[0]),F(p[1])));
   var d=J["door"]; var door=Add("Door/Door","Door",F(d[0])+F(d[2])/2f,F(d[1])+F(d[3])/2f);
   // tel gorseli 1 birim genis ve dikey cizer: yatay kapida kok 90 derece doner, olcu Pivot'ta (kalinlik, uzunluk)
   bool flat=F(d[2])>F(d[3]); var dp2=door.transform.Find("Pivot"); dp2.localScale=new UnityEngine.Vector3(flat?F(d[3]):F(d[2]),flat?F(d[2]):F(d[3]),1); Rec(dp2);
   if(flat){ door.transform.localEulerAngles=new UnityEngine.Vector3(0,0,90); Rec(door.transform); }
   var mgr=Add("Managers/RoomKeyManager","RoomKeyManager",W/2f,H/2f);
   var comp=mgr.GetComponent<New_Scripts.Collectible.RoomKeyManager>(); var ms=new UnityEditor.SerializedObject(comp);
   var list=ms.FindProperty("keys"); list.arraySize=ks.Count; for(int i=0;i<ks.Count;i++) list.GetArrayElementAtIndex(i).objectReferenceValue=ks[i].GetComponent("Collectible");
   ms.FindProperty("door").objectReferenceValue=door.GetComponent("RoomDoor");
   var at=ms.FindProperty("actionType"); at.enumValueIndex=System.Array.IndexOf(at.enumNames,"Open"); ms.ApplyModifiedPropertiesWithoutUndo(); Rec(comp); }

 // odaya ozel: 89 baslangic rafina kamera bolgesi (alan [0,31,6,6], cerceve butun oda)
 if(id==89){ var cz=Add("Camera/CameraTriggerArea","CameraTriggerArea",3f,34f); var cb=cz.GetComponent<UnityEngine.BoxCollider2D>(); cb.size=new UnityEngine.Vector2(6,6); cb.offset=UnityEngine.Vector2.zero; Rec(cb);
   var cc=cz.GetComponent<New_Scripts.Player.CameraOverrideZone>(); var co=new UnityEditor.SerializedObject(cc); var ft=co.FindProperty("settings.focusType"); ft.enumValueIndex=System.Array.IndexOf(ft.enumNames,"FrameArea");
   co.FindProperty("settings.frame").rectValue=new UnityEngine.Rect(-3f,-34f,W,H); co.ApplyModifiedPropertiesWithoutUndo(); Rec(cc); }
 // odaya ozel: 90 kavanoz zincirinin iki ucu elle
 if(id==90){ var ch=content.Find("Jar1").GetComponent<New_Scripts.Collectible.FairyJarChain>(); var so3=new UnityEditor.SerializedObject(ch);
   so3.FindProperty("autoAttach").boolValue=false; so3.FindProperty("layout").enumValueIndex=1; so3.FindProperty("anchors").arraySize=2; so3.ApplyModifiedPropertiesWithoutUndo();
   ch.SetAnchorWorld(0,go.transform.TransformPoint(L(17.7f,25f))); ch.SetAnchorWorld(1,go.transform.TransformPoint(L(25.3f,25f))); Rec(ch);
   var line=ch.transform.Find("Chain").GetComponent<UnityEngine.LineRenderer>(); Rec(line); }

 // gorunmez duvarlar (oda kokunun altinda)
 n=0; foreach(var r in A("rwall")){
   var o=new UnityEngine.GameObject("RoomWall"+(++n)); o.transform.SetParent(go.transform,false); o.transform.localPosition=L(F(r[0])+F(r[2])/2f,F(r[1])+F(r[3])/2f);
   var bc=o.AddComponent<UnityEngine.BoxCollider2D>(); bc.size=new UnityEngine.Vector2(F(r[2]),F(r[3]));
   o.AddComponent<New_Scripts.LevelChange.RoomExitMarker>().Configure(New_Scripts.LevelChange.ExitMarkerMode.Wall); }

 // dikenler (zemin bittikten sonra)
 var fail=""; n=0;
 var spikeList=new System.Collections.Generic.List<(string name,Newtonsoft.Json.Linq.JToken d)>(); var solidCells=new System.Collections.Generic.HashSet<(int,int)>();
 foreach(var r in A("solid")) for(int x=(int)r[0];x<(int)r[0]+(int)r[2];x++) for(int y=(int)F(r[1]);y<(int)F(r[1])+(int)F(r[3]);y++) solidCells.Add((x,y));
 int si=0; foreach(var d in A("spikes")){ si++; var f=(string)d["f"]; bool vert=f=="R"||f=="L"; int face=(int)F(vert?d["x"]:d["y"]), a0=(int)F(vert?d["y"]:d["x"]), len=(int)F(d["len"]);
   int behind=(f=="U"||f=="R")?face-1:face, front=(f=="U"||f=="R")?face:face-1;
   var seg=new System.Collections.Generic.List<int[]>(); for(int t=a0;t<a0+len;t++){ bool open=solidCells.Contains(vert?(behind,t):(t,behind))&&!solidCells.Contains(vert?(front,t):(t,front)); if(!open) continue; if(seg.Count>0&&seg[seg.Count-1][1]==t) seg[seg.Count-1][1]=t+1; else seg.Add(new[]{t,t+1}); }
   // yuzey yolu 0,5 adimina oturur: daha ince olculu diken duz cizgiyle kurulur
   System.Func<float,bool> offStep=v=>UnityEngine.Mathf.Abs(v*2f-UnityEngine.Mathf.Round(v*2f))>0.11f;
   float rf=F(vert?d["x"]:d["y"]), ra=F(vert?d["y"]:d["x"]);
   // yarim dilime degen diken (karo yuzeyi orada bitiyor) duz cizgiyle kurulur
   bool half=false; foreach(var r in A("solid")){ float top=F(r[1])+F(r[3]); if(top-UnityEngine.Mathf.Floor(top)<0.001f) continue; float hf=F(vert?d["x"]:d["y"]), ha=F(vert?d["y"]:d["x"]);
     if(vert?((hf==F(r[0])||hf==F(r[0])+F(r[2]))&&ha<top+0.01f&&ha+F(d["len"])>UnityEngine.Mathf.Floor(top)+0.01f):UnityEngine.Mathf.Abs(hf-top)<0.01f) half=true; }
   if(half||offStep(ra)||rf!=(int)rf){ d["line"]=true; spikeList.Add(("Spike"+si,d)); continue; }
   if(seg.Count==0||(seg.Count==1&&seg[0][0]==a0&&seg[0][1]==a0+len)) spikeList.Add(("Spike"+si,d));
   else for(int i=0;i<seg.Count;i++){ var c=(Newtonsoft.Json.Linq.JObject)d.DeepClone(); c[vert?"y":"x"]=seg[i][0]; c["len"]=seg[i][1]-seg[i][0]; spikeList.Add(("Spike"+si+(i>0?((char)('a'+i)).ToString():""),c)); } }
 // duz cizgi (Line): f yonune bakar, yuz ve aralik tam olcuyle
 System.Action<string,string,float,float,float> MakeLine=(nm,f,face,a,len)=>{
   var lp=((UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(Load("Death/SpikePath"),content)).GetComponent<New_Scripts.Death.SpikePath>(); lp.name=nm;
   lp.shape=New_Scripts.Death.SpikePathShape.Line; lp.direction=New_Scripts.Death.SpikeDirection.Outward; lp.style=New_Scripts.Death.SpikeStyle.Quartz; lp.lineLength=len; lp.taperLength=New_Scripts.Death.SpikePath.SurfaceTaperLength; lp.visibleRanges.Clear();
   float off=face+((f=="U"||f=="R")?1f:-1f)*lp.coreThickness*0.5f, mid=a+len/2f;
   lp.transform.localPosition=(f=="R"||f=="L")?new UnityEngine.Vector3(off,mid,0):new UnityEngine.Vector3(mid,off,0);
   lp.transform.localEulerAngles=new UnityEngine.Vector3(0,0,f=="U"?0:f=="D"?180:f=="R"?-90:90); Rec(lp.transform); lp.Rebuild(); Rec(lp); };
 foreach(var item in spikeList){
   var d=item.d; n++; var f=(string)d["f"]; bool vert=f=="R"||f=="L"; float look=(f=="R"||f=="U")?1f:-1f;
   float face=vert?F(d["x"])-W/2f:F(d["y"])-H/2f; float a=vert?F(d["y"])-H/2f:F(d["x"])-W/2f; float b=a+F(d["len"]);
   System.Func<float,float,UnityEngine.Vector2> P=(c,t)=>vert?new UnityEngine.Vector2(c,t):new UnityEngine.Vector2(t,c);
   // yuzeyde karo yok, tente var: Duvar sekli karo ister, bu yuzden duz cizgi (Line, disa) kullanilir
   bool onAwning=false; if(f=="U") foreach(var r in A("oneway")) if(UnityEngine.Mathf.Abs(F(r[1])-F(d["y"]))<0.01f) onAwning=true;
   if(onAwning){ for(int x=(int)F(d["x"]);x<(int)F(d["x"])+(int)F(d["len"]);x++) if(ground.HasTile(new UnityEngine.Vector3Int(x-(int)(W/2),(int)F(d["y"])-1-(int)(H/2),0))) onAwning=false; }
   if(d["line"]!=null){ MakeLine(item.name,f,face,a,F(d["len"])); continue; }
   if(onAwning){
     var lp=((UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(Load("Death/SpikePath"),content)).GetComponent<New_Scripts.Death.SpikePath>(); lp.name=item.name;
     lp.shape=New_Scripts.Death.SpikePathShape.Line; lp.direction=New_Scripts.Death.SpikeDirection.Outward; lp.style=New_Scripts.Death.SpikeStyle.Quartz; lp.lineLength=F(d["len"]); lp.taperLength=New_Scripts.Death.SpikePath.SurfaceTaperLength; lp.visibleRanges.Clear();
     lp.transform.localPosition=new UnityEngine.Vector3(a+F(d["len"])/2f,face+lp.coreThickness*0.5f,0); Rec(lp.transform); lp.Rebuild(); Rec(lp); continue; }
   string err; var sp=New_Scripts.Editor.SpikeSurfaceEditing.Create(ground,P(face,(a+b)/2f),out err);
   if(sp==null){ fail+=" "+item.name+":"+err; continue; }
   sp.name=item.name; sp.style=New_Scripts.Death.SpikeStyle.Quartz; sp.surfaceClosed=false;
   var org=(UnityEngine.Vector2)sp.transform.position; sp.surfaceStart=P(face,a)-org; sp.surfaceEnd=P(face,b)-org;
   bool ok=false;
   foreach(var fwd in new[]{true,false}){ sp.surfaceForward=fwd; sp.Rebuild();
     float cmin=1e9f,cmax=-1e9f,tmin=1e9f,tmax=-1e9f;
     foreach(var col in sp.GetComponents<UnityEngine.PolygonCollider2D>()) if(col.enabled) for(int i=0;i<col.pathCount;i++) foreach(var q in col.GetPath(i)){ var w=sp.transform.TransformPoint(q); float c=vert?w.x:w.y, t=vert?w.y:w.x; cmin=UnityEngine.Mathf.Min(cmin,c); cmax=UnityEngine.Mathf.Max(cmax,c); tmin=UnityEngine.Mathf.Min(tmin,t); tmax=UnityEngine.Mathf.Max(tmax,t); }
     if(tmax-tmin>b-a-0.5f && cmax-cmin<1f && tmin>a-0.5f && tmax<b+0.5f && (look>0?cmin>face-0.1f:cmax<face+0.1f)){ ok=true; break; } }
   Rec(sp);
   if(!ok && f=="D"){
     // ust koselerde capraz degen karo dis hatti kistiriyor: duz cizgi 180 derece dondurulur
     UnityEngine.Object.DestroyImmediate(sp.gameObject);
     var lp=((UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(Load("Death/SpikePath"),content)).GetComponent<New_Scripts.Death.SpikePath>(); lp.name=item.name;
     lp.shape=New_Scripts.Death.SpikePathShape.Line; lp.direction=New_Scripts.Death.SpikeDirection.Outward; lp.style=New_Scripts.Death.SpikeStyle.Quartz; lp.lineLength=F(d["len"]); lp.taperLength=New_Scripts.Death.SpikePath.SurfaceTaperLength; lp.visibleRanges.Clear();
     lp.transform.localPosition=new UnityEngine.Vector3(a+F(d["len"])/2f,face-lp.coreThickness*0.5f,0); lp.transform.localEulerAngles=new UnityEngine.Vector3(0,0,180); Rec(lp.transform); lp.Rebuild(); Rec(lp); continue; }
   if(!ok){ UnityEngine.Object.DestroyImmediate(sp.gameObject); MakeLine(item.name,f,face,a,F(d["len"])); } }

 // "diken":"sinir": goruntu oldurme bandinda biter (boy 0.2 x 1.25 = ayni 0.25 bant)
 bool fit=(string)J["diken"]=="sinir"; string look2=fit?"Fit":"Tight";
 // dar gorunus (hazards.md): goruntu oldurme bandina yakin; varsayilan 1 birimlik diken banttan cok uzun
 var tightS=UnityEditor.AssetDatabase.LoadAssetAtPath<New_Scripts.Death.SpikePathSettingsSO>("Assets/Scripts/New-Scripts/Death/SO/SpikePathSettings"+look2+".asset"); var tightM=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Material/Hazard/M_SpikePath"+look2+".mat");
 if(tightS==null||tightM==null) return "dar diken ayari bulunamadi, kaydedilmedi";
 foreach(var sp in content.GetComponentsInChildren<New_Scripts.Death.SpikePath>(true)){ sp.spikeHeight=fit?0.2f:0.35f; sp.spacing=fit?0.3f:0.5f; sp.settings=tightS; var mr=sp.GetComponent<UnityEngine.MeshRenderer>(); mr.sharedMaterial=tightM; sp.Rebuild(); Rec(sp); Rec(mr); foreach(var pc in sp.GetComponents<UnityEngine.PolygonCollider2D>()) Rec(pc); }
 bool saved; UnityEditor.PrefabUtility.SaveAsPrefabAsset(go,path,out saved);
 return "saved="+saved+" "+path+(fail==""?"":" SORUN:"+fail);
} finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
