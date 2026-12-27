// unity command eval gövdesi: kayıtlı prefab'ı yeniden açıp JSON ile karşılaştırır. Yalnız farkları (> 0.05) yazar.
var files=System.IO.Directory.GetFiles("docs/oda-verisi","__NN__-*.json");
if(files.Length!=1) return "json bulunamadi";
var J=Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(files[0]));
var parts=System.IO.Path.GetFileNameWithoutExtension(files[0]).Split('-'); var ad="";
for(int i=1;i<parts.Length;i++) ad+=(i>1?"-":"")+char.ToUpperInvariant(parts[i][0])+parts[i].Substring(1);
var path="Assets/Prefab/New/Room/RoomNew-"+parts[0]+"-"+ad+" Variant.prefab";
if(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path)==null) return "PREFAB YOK "+path;
System.Func<Newtonsoft.Json.Linq.JToken,float> F=t=>(float)t;
System.Func<string,Newtonsoft.Json.Linq.JArray> A=k=>J[k] as Newtonsoft.Json.Linq.JArray ?? new Newtonsoft.Json.Linq.JArray();
float W=F(J["w"]), H=F(J["h"]); int id=(int)J["id"]; int prev=J["prev"]!=null?(int)J["prev"]:id-1;
var diffs=new System.Collections.Generic.List<string>(); int checks=0;
System.Action<string,float,float> N=(what,got,want)=>{ checks++; if(UnityEngine.Mathf.Abs(got-want)>0.05f) diffs.Add(what+" "+got.ToString("0.###")+" (beklenen "+want.ToString("0.###")+")"); };
System.Action<string,bool> Ok=(what,cond)=>{ checks++; if(!cond) diffs.Add(what); };
System.Func<UnityEngine.Vector3,UnityEngine.Vector2> R=w=>new UnityEngine.Vector2(w.x+W/2f,w.y+H/2f);
System.Action<string,UnityEngine.Vector3,float,float> Pt=(what,w,x,y)=>{ N(what+".x",R(w).x,x); N(what+".y",R(w).y,y); };
// kutu sinirlari: xmin,xmax,ymin,ymax (oda koordinati)
System.Func<UnityEngine.BoxCollider2D,float[]> B=c=>{ var p=R(c.transform.TransformPoint(c.offset-c.size*0.5f)); var q=R(c.transform.TransformPoint(c.offset+c.size*0.5f)); return new[]{UnityEngine.Mathf.Min(p.x,q.x),UnityEngine.Mathf.Max(p.x,q.x),UnityEngine.Mathf.Min(p.y,q.y),UnityEngine.Mathf.Max(p.y,q.y)}; };
System.Action<string,float[],float,float,float,float> Box=(what,b,x0,x1,y0,y1)=>{ N(what+".xmin",b[0],x0); N(what+".xmax",b[1],x1); N(what+".ymin",b[2],y0); N(what+".ymax",b[3],y1); };
var go=UnityEditor.PrefabUtility.LoadPrefabContents(path);
int missS=0,missP=0,broken=0;
try{
 var content=go.transform.Find("DynamicContent"); int expected=2; // Grid + Checkpoint1
 System.Func<string,UnityEngine.Transform> T=name=>{ var t=content.Find(name); if(t==null) diffs.Add("EKSIK OBJE "+name); return t; };
 var box=go.GetComponent<UnityEngine.BoxCollider2D>(); N("oda.w",box.size.x,W); N("oda.h",box.size.y,H); N("oda.offx",box.offset.x,0); N("oda.offy",box.offset.y,0);
 var rs=new UnityEditor.SerializedObject(go.GetComponent("Room"));
 N("roomId",rs.FindProperty("roomId").intValue,id); N("previousRoomId",rs.FindProperty("previousRoomId").intValue,prev); Ok("baslik bos degil",rs.FindProperty("roomTitle").stringValue=="");
 var c1=T("Checkpoint1"); Pt("Checkpoint1",c1.position,F(J["start"][0]),F(J["start"][1])+1.5f);
 var icp=rs.FindProperty("initialCheckpoint").objectReferenceValue as UnityEngine.Component; Ok("initialCheckpoint bagli degil",icp!=null && icp.transform==c1);
 int n=1; foreach(var c in A("cps")){ var t=T("Checkpoint"+(++n)); if(t) Pt(t.name,t.position,F(c[0]),F(c[1])+1.5f); expected++; }

 var g=content.Find("Grid/Ground").GetComponent<UnityEngine.Tilemaps.Tilemap>();
 var want=new System.Collections.Generic.HashSet<UnityEngine.Vector2Int>();
 foreach(var r in A("solid")) for(int x=(int)r[0];x<(int)r[0]+(int)r[2];x++) for(int y=(int)F(r[1]);y<(int)F(r[1])+(int)F(r[3]);y++) want.Add(new UnityEngine.Vector2Int(x,y));
 int have=0,extra=0,miss=0; var found=new System.Collections.Generic.HashSet<UnityEngine.Vector2Int>(); foreach(var c in g.cellBounds.allPositionsWithin){ var t=g.GetTile(c); if(t==null) continue; have++; var p=R(g.CellToWorld(c)); var key=new UnityEngine.Vector2Int(UnityEngine.Mathf.RoundToInt(p.x),UnityEngine.Mathf.RoundToInt(p.y)); if(t.name!="GymGround"||!want.Contains(key)||(p-(UnityEngine.Vector2)key).magnitude>0.05f) extra++; else found.Add(key); }
 foreach(var w in want) if(!found.Contains(w)) miss++;
 Ok("Ground fazla="+extra+" eksik="+miss,extra==0&&miss==0);

 n=0; foreach(var r in A("acid")){ var t=T("Acid"+(++n)); expected++; if(!t) continue; var b=B(t.GetComponent<UnityEngine.BoxCollider2D>());
   N(t.name+".xmin",b[0],F(r[0])); N(t.name+".xmax",b[1],F(r[0])+F(r[2])); Ok(t.name+" ust "+b[3].ToString("0.###")+" > "+(F(r[1])+F(r[3])),b[3]<=F(r[1])+F(r[3])+0.05f); }
 n=0; foreach(var r in A("death")){ var t=T("DeathArea"+(++n)); expected++; if(!t) continue; var dc=t.GetComponent<UnityEngine.BoxCollider2D>(); Box(t.name,B(dc),F(r[0]),F(r[0])+F(r[2]),F(r[1]),F(r[1])+F(r[3])); Ok(t.name+" oldurmuyor",dc.isTrigger&&t.GetComponent<New_Scripts.Death.DeathZone>()!=null); }
 n=0; foreach(var r in A("oneway")){ var t=T("Oneway"+(++n)); expected++; if(t) Box(t.name,B(t.GetComponent<UnityEngine.BoxCollider2D>()),F(r[0]),F(r[0])+F(r[2]),F(r[1])-0.2f,F(r[1])); }

 System.Action<string,Newtonsoft.Json.Linq.JToken,bool> Mover=(name,d,triggered)=>{ var t=T(name); expected++; if(!t) return;
   var a=d["a"]; var bb=d["b"]??d["a"]; var sq=t.Find("Square"); var bc=sq.GetComponent<UnityEngine.BoxCollider2D>();
   Box(name,B(bc),F(a[0])-F(d["w"])/2f,F(a[0])+F(d["w"])/2f,F(a[1])-F(d["h"])/2f,F(a[1])+F(d["h"])/2f);
   var acc=sq.GetComponent<New_Scripts.Platform.AcceleratingPingPongStrategy>(); var tpp=sq.GetComponent<New_Scripts.Platform.TransformPingPongStrategy>();
   Ok(name+" strateji turu",d["acc"]!=null?(acc!=null&&tpp==null):(tpp!=null&&acc==null));
   var used=d["acc"]!=null?(UnityEngine.Object)acc:(UnityEngine.Object)tpp; if(used==null) return;
   var st=new UnityEditor.SerializedObject(used);
   var ctlc=(UnityEngine.Component)sq.GetComponent<New_Scripts.Platform.TriggeredPlatformController>() ?? sq.GetComponent<New_Scripts.Platform.PlatformController>();
   if(ctlc!=null) Ok(name+" denetleyici stratejisi",new UnityEditor.SerializedObject(ctlc).FindProperty("movementStrategy").objectReferenceValue==used);
   if(d["acc"]!=null){ N(name+".gidis",st.FindProperty("forwardDuration").floatValue,F(d["acc"][0])); N(name+".bekleme",st.FindProperty("endDelay").floatValue,F(d["acc"][1])); N(name+".donus",st.FindProperty("returnDuration").floatValue,F(d["acc"][2])); N(name+".boost",st.FindProperty("jumpBoostMultiplier").floatValue,0); }
   var s=st.FindProperty("startTransform").objectReferenceValue as UnityEngine.Transform; var e=st.FindProperty("endTransform").objectReferenceValue as UnityEngine.Transform;
   Ok(name+" uc referansi yok",s&&e); if(s&&e){ Pt(name+".bas",s.position,F(a[0]),F(a[1])); Pt(name+".son",e.position,F(bb[0]),F(bb[1])); }
   if(d["T"]!=null&&d["acc"]==null) N(name+".period",st.FindProperty("period").floatValue,F(d["T"])); N(name+".faz",st.FindProperty("phaseOffset").floatValue,d["ph"]!=null?F(d["ph"]):0f);
   var tc=sq.GetComponent<New_Scripts.Platform.TriggeredPlatformController>(); var pc=sq.GetComponent<New_Scripts.Platform.PlatformController>();
   if(triggered){ Ok(name+" tetik denetleyicisi yanlis",tc!=null&&pc==null); if(tc){ var ts=new UnityEditor.SerializedObject(tc); Ok(name+" strateji/layer bos",ts.FindProperty("movementStrategy").objectReferenceValue!=null && ts.FindProperty("playerLayer").intValue!=0); } }
   else Ok(name+" denetleyici yanlis",pc!=null&&tc==null); };
 var bag=new System.Collections.Generic.List<string>(); int hz=0,orb=0,bd=0;
 foreach(var d in A("haz")){
   if(d["blok"]!=null){ bd++; var bt=content.Find("Mov"+(int)d["blok"]+"/Square/Dikenler"+bd+"/BlokDiken"+bd); if(!bt){ diffs.Add("EKSIK BlokDiken"+bd); continue; }
     float bx0=1e9f,bx1=-1e9f,by0=1e9f,by1=-1e9f; foreach(var pc in bt.GetComponents<UnityEngine.PolygonCollider2D>()) if(pc.enabled) for(int i=0;i<pc.pathCount;i++) foreach(var q in pc.GetPath(i)){ var p=R(bt.TransformPoint(q+pc.offset)); bx0=UnityEngine.Mathf.Min(bx0,p.x); bx1=UnityEngine.Mathf.Max(bx1,p.x); by0=UnityEngine.Mathf.Min(by0,p.y); by1=UnityEngine.Mathf.Max(by1,p.y); }
     bag.Add(bt.name+" olduren alan x "+bx0.ToString("0.##")+".."+bx1.ToString("0.##")+" y "+by0.ToString("0.##")+".."+by1.ToString("0.##")+" veri x "+(F(d["a"][0])-F(d["w"])/2f).ToString("0.##")+".."+(F(d["a"][0])+F(d["w"])/2f).ToString("0.##")+" y "+(F(d["a"][1])-F(d["h"])/2f).ToString("0.##")+".."+(F(d["a"][1])+F(d["h"])/2f).ToString("0.##")+" olcek "+bt.lossyScale);
     Ok(bt.name+" oldurmuyor",bt.GetComponent<New_Scripts.Death.DeathZone>()!=null&&bx1>bx0); Ok(bt.name+" olcek",(bt.lossyScale-UnityEngine.Vector3.one).magnitude<0.01f); continue; }
   if((string)d["k"]=="box"){ Mover("Haz"+(++hz),d,false); continue; }
   var t=T("Orb"+(++orb)); expected++; if(!t) continue;
   var death=t.Find("Death"); var st=new UnityEditor.SerializedObject(death.GetComponent<New_Scripts.Platform.CircularMovementStrategy>());
   float Rr=F(d["R"]), ang=((F(d["ang"])%360f)+360f)%360f, rad=ang*UnityEngine.Mathf.Deg2Rad;
   var ce=st.FindProperty("centerTransform").objectReferenceValue as UnityEngine.Transform; Ok(t.name+" merkez yok",ce); if(ce) Pt(t.name+".merkez",ce.position,F(d["c"][0]),F(d["c"][1]));
   N(t.name+".R",st.FindProperty("radius").floatValue,Rr); N(t.name+".T",st.FindProperty("period").floatValue,F(d["T"])); N(t.name+".aci",st.FindProperty("initialAngle").floatValue,ang); Ok(t.name+" yon",st.FindProperty("clockwise").boolValue==((int)d["cw"]==1));
   int active=0; foreach(var c in death.GetComponentsInChildren<UnityEngine.CircleCollider2D>(false)){ active++; Pt(t.name+".top",c.transform.TransformPoint(c.offset),F(d["c"][0])+Rr*UnityEngine.Mathf.Cos(rad),F(d["c"][1])+Rr*UnityEngine.Mathf.Sin(rad)); N(t.name+".r",c.radius*c.transform.lossyScale.x,F(d["r"])); }
   Ok(t.name+" etkin top "+active,active==1); }
 n=0; foreach(var d in A("mov")) Mover("Mov"+(++n),d,false);
 n=0; foreach(var d in A("trig")) Mover("Trig"+(++n),d,true);

 n=0; foreach(var d in A("brk")){ var t=T("Brk"+(++n)); expected++; if(!t) continue; int cnt=(int)d["n"];
   var cols=t.GetComponentsInChildren<UnityEngine.BoxCollider2D>(true); N(t.name+".blok",cols.Length,cnt); if(cols.Length==0) continue;
   float x0=1e9f,x1=-1e9f,y1=-1e9f; foreach(var c in cols){ var b=B(c); x0=UnityEngine.Mathf.Min(x0,b[0]); x1=UnityEngine.Mathf.Max(x1,b[1]); y1=UnityEngine.Mathf.Max(y1,b[3]); }
   N(t.name+".xmin",x0,F(d["x"])); N(t.name+".xmax",x1,F(d["x"])+cnt); N(t.name+".ust",y1,F(d["y"]));
   var ps=new UnityEditor.SerializedObject(t.GetComponent<New_Scripts.Platform.SegmentedBreakablePlatform>()); var l=ps.FindProperty("blocks"); bool filled=l.arraySize==cnt; for(int i=0;i<l.arraySize;i++) filled&=l.GetArrayElementAtIndex(i).objectReferenceValue!=null; Ok(t.name+" blok listesi",filled); }
 n=0; foreach(var p in A("pads")){ var t=T("Pad"+(++n)); expected++; if(!t) continue; var b=B(t.GetComponent<UnityEngine.BoxCollider2D>()); N(t.name+".xmin",b[0],F(p[0])); N(t.name+".xmax",b[1],F(p[0])+F(p[2])); N(t.name+".taban",b[2],F(p[1])); N(t.name+".aci",t.eulerAngles.z,0); }
 var zones=new System.Collections.Generic.List<New_Scripts.Gravity.GravityZone>(); New_Scripts.Gravity.GravityZone flipZone=null; 
 System.Func<UnityEngine.Object,string,UnityEditor.SerializedProperty> SP=(c,nm)=>new UnityEditor.SerializedObject(c).FindProperty(nm);
 System.Func<UnityEditor.SerializedProperty,string> EN=pr=>pr.enumNames[pr.enumValueIndex];
 n=0; foreach(var r in A("zones")){ var t=T("Zone"+(++n)); expected++; if(!t){ zones.Add(null); continue; } var z=t.GetComponent<New_Scripts.Gravity.GravityZone>(); zones.Add(z);
   Box(t.name,B(t.GetComponent<UnityEngine.BoxCollider2D>()),F(r[0]),F(r[0])+F(r[2]),F(r[1]),F(r[1])+F(r[3])); N(t.name+".olcek",t.lossyScale.x,1);
   bag.Add(t.name+" baslangic yonu "+EN(SP(z,"direction"))); Ok(t.name+" yon",EN(SP(z,"direction"))==((int)r[4]<0?"Up":"Down")); Ok(t.name+" kanal bos",SP(z,"changedChannel").objectReferenceValue!=null);
   if(((Newtonsoft.Json.Linq.JArray)r).Count>5 && (int)r[5]==1) flipZone=z; }
 var tdoors=new System.Collections.Generic.List<New_Scripts.Door.RoomDoor>();
 n=0; foreach(var r in A("tdoors")){ var t=T("TDoor"+(++n)); expected++; if(!t){ tdoors.Add(null); continue; } var dr=t.GetComponent<New_Scripts.Door.RoomDoor>(); tdoors.Add(dr);
   var c=t.GetComponentInChildren<UnityEngine.BoxCollider2D>(true); Box(t.name,B(c),F(r[0]),F(r[0])+F(r[2]),F(r[1]),F(r[1])+F(r[3])); Ok(t.name+" collider kapali",c.enabled);
   Ok(t.name+" startOpen",SP(dr,"startOpen").boolValue==((int)r[4]==1)); Ok(t.name+" collider referansi",SP(dr,"doorCollider").objectReferenceValue==c); }
 n=0; foreach(var p in A("cpads")){ var t=T("Cpad"+(++n)); expected++; if(!t) continue; var c=t.GetComponent<UnityEngine.CircleCollider2D>(); Pt(t.name,c.transform.TransformPoint(c.offset),F(p[0]),F(p[1])); N(t.name+".r",c.radius*t.lossyScale.x,F(p[2]));
   var pd=t.GetComponent<New_Scripts.Platform.LaunchPad>(); Ok(t.name+" disa atis",EN(SP(pd,"directionMode"))=="OutwardFromCenter"); Ok(t.name+" algilama referansi",SP(pd,"detectionCollider").objectReferenceValue!=null); }
 n=0; foreach(var d in A("wrap")){ var t=T("Wrap"+(++n)); expected++; if(!t) continue; bool isPad=d["pad"]!=null&&(int)d["pad"]==1; var a=d["a"]; var bb=d["b"]; int cnt=(int)d["n"]; float w=F(d["w"]), h=F(d["h"]);
   var m=t.GetComponent<New_Scripts.Platform.WrappingPlatformManager>(); var l=SP(m,"leftBound").objectReferenceValue as UnityEngine.Transform; var r2=SP(m,"rightBound").objectReferenceValue as UnityEngine.Transform;
   Ok(t.name+" sinir bos",l!=null&&r2!=null); if(l==null||r2==null) continue; Pt(t.name+".a",l.position,F(a[0]),F(a[1])); Pt(t.name+".b",r2.position,F(bb[0]),F(bb[1]));
   N(t.name+".minSpeed",SP(m,"minSpeed").floatValue,F(d["v"])); N(t.name+".maxSpeed",SP(m,"maxSpeed").floatValue,F(d["v"]));
   var list=SP(m,"platforms"); N(t.name+".parca sayisi",list.arraySize,cnt);
   var txt=t.name+(isPad?"(ped)":"")+" a="+R(l.position).ToString("0.##")+" b="+R(r2.position).ToString("0.##")+" v="+SP(m,"minSpeed").floatValue+"/"+SP(m,"maxSpeed").floatValue+" merkezler=";
   for(int i=0;i<list.arraySize;i++){ var pc=list.GetArrayElementAtIndex(i).objectReferenceValue as New_Scripts.Platform.PlatformController; Ok(t.name+" bos oge "+i,pc!=null); if(pc==null) continue;
     Ok(t.name+" parca "+i+" stratejili",pc.Strategy==null&&pc.GetComponent<New_Scripts.Platform.MovementStrategy>()==null); Ok(t.name+" parca "+i+" kapali",pc.gameObject.activeInHierarchy);
     float ex=F(a[0])+(F(bb[0])-F(a[0]))*i/cnt, ey=F(a[1])+(F(bb[1])-F(a[1]))*i/cnt;
     Pt(t.name+" parca "+i+" kok",pc.transform.position,ex,ey);
     var bx=B(pc.GetComponent<UnityEngine.BoxCollider2D>()); N(t.name+" parca "+i+".xmin",bx[0],ex-w/2f); N(t.name+" parca "+i+".xmax",bx[1],ex+w/2f); N(t.name+" parca "+i+".ust",bx[3],ey+h/2f);
     if(!isPad) N(t.name+" parca "+i+".alt",bx[2],ey-h/2f);
     else { var lp=pc.GetComponent<New_Scripts.Platform.LaunchPad>(); N(t.name+" ped "+i+" aci",pc.transform.eulerAngles.z,0); N(t.name+" ped "+i+" launchAngleOffset",SP(lp,"launchAngleOffset").floatValue,0);
       var det=R(pc.transform.TransformPoint(SP(lp,"detectionOffset").vector2Value)); N(t.name+" ped "+i+" algilama alti",det.y-SP(lp,"detectionSize").vector2Value.y/2f,ey+h/2f+0.02f); }
     txt+=new UnityEngine.Vector2((bx[0]+bx[1])/2f,isPad?bx[3]-h/2f:(bx[2]+bx[3])/2f).ToString("0.##"); }
   foreach(UnityEngine.Transform ch in t){ if(!ch.gameObject.activeSelf) continue; var pc=ch.GetComponentInChildren<New_Scripts.Platform.PlatformController>(true); if(pc==null) continue; bool listed=false; for(int i=0;i<list.arraySize;i++) listed|=list.GetArrayElementAtIndex(i).objectReferenceValue==pc; Ok(t.name+" listede olmayan acik parca "+ch.name,listed); }
   bag.Add(txt); }
 n=0; foreach(var d in A("swap")){ var t=T("Swap"+(++n)); expected++; if(!t) continue; var c=t.GetComponent<New_Scripts.Platform.SwapBlockPair>(); float cell=SP(c,"cellSize").floatValue;
   foreach(var side in new[]{"a","b"}){ var fr=SP(c,side=="a"?"frameA":"frameB").objectReferenceValue as UnityEngine.Component; Ok(t.name+" cerceve "+side+" bos",fr); if(!fr) continue;
     Pt(t.name+"."+side,fr.transform.position,F(d[side][0]),F(d[side][1])); N(t.name+"."+side+".en",SP(c,"cols").intValue*cell,F(d[side][2])); N(t.name+"."+side+".boy",SP(c,"rows").intValue*cell,F(d[side][3])); }
   var gr=new New_Scripts.Platform.SwapBlockGrid(SP(c,"cols").intValue,SP(c,"rows").intValue); Ok(t.name+" a dolu baslar",gr.IsSolid(UnityEngine.Vector2Int.zero,New_Scripts.Platform.SwapBlockSide.A));
   bag.Add(t.name+": FrameA/FrameB, "+SP(c,"cols").intValue+"x"+SP(c,"rows").intValue+" hucre ("+cell+")"); }
 if(J["sun"]!=null){ var t=go.transform.Find("ClockworkSun"); Ok("ClockworkSun odanin cocugu degil",t); if(t){ var at=J["sunAt"]; Pt("Sun",t.position,F(at[0]),F(at[1])); N("Sun.olcekX",t.localScale.x,F(at[2])); N("Sun.olcekY",t.localScale.y,F(at[2]));
     var tm=t.GetComponent<New_Scripts.Clockwork.RoomSunTimer>(); N("Sun.daySeconds",SP(tm,"daySeconds").floatValue,F(J["sun"])); Ok("gunes parent Room yok",t.GetComponentInParent<New_Scripts.LevelChange.Room>(true)!=null || t.parent.GetComponent("Room")!=null); bag.Add("gunes daySeconds="+F(J["sun"])+" (room alani bos, ust Room)"); } }
 else Ok("fazladan ClockworkSun",go.GetComponentsInChildren<New_Scripts.Clockwork.RoomSunTimer>(true).Length==0);

 n=0; foreach(var p in A("nodes")){ ++n;
   if(p is Newtonsoft.Json.Linq.JObject jn && jn["p"]!=null){ var t=T("Node"+n); expected++; if(!t) continue; Pt(t.name,t.position,F(jn["p"][0]),F(jn["p"][1]));
     if(jn["spin"]!=null){ var sp=t.GetComponent("SpiralNode"); Ok(t.name+" spiral degil",sp); if(!sp) continue; bool rev=jn["rev"]!=null&&(int)jn["rev"]==1;
       Ok(t.name+" donus yonu",EN(SP(sp,"direction"))==((int)jn["spin"]==1?"CounterClockwise":"Clockwise")); Ok(t.name+" ters donme ayari",(SP(sp,"reverseEveryDegrees").floatValue>0)==rev); }
     else if((string)jn["turn"]=="flip"){ var fx=t.GetComponent<New_Scripts.Player.Nodes.Rotation.GravityFlipRotationEffect>(); var vis=t.GetComponentInChildren<New_Scripts.Gravity.GravityNodeVisual>(true);
       Ok(t.name+" effect.zone",fx&&flipZone&&SP(fx,"zone").objectReferenceValue==flipZone); Ok(t.name+" gorsel.zone",vis&&SP(vis,"zone").objectReferenceValue==flipZone);
       var zoneRole="YOK"; if(flipZone){ var zv=flipZone.GetComponent<New_Scripts.Gravity.GravityZoneVisual>(); if(SP(zv,"waveOrigin").objectReferenceValue==t) zoneRole="waveOrigin"; var cl=SP(zv,"clearAround"); for(int i=0;i<cl.arraySize;i++) if(cl.GetArrayElementAtIndex(i).objectReferenceValue==t) zoneRole="clearAround"; } Ok(t.name+" zone gorseline bagli degil",zoneRole!="YOK");
       bag.Add(t.name+" (flip): effect.zone, gorsel.zone -> "+(flipZone?flipZone.name:"YOK")+", zone."+zoneRole+" -> "+t.name); }
     else { UnityEngine.MonoBehaviour trg=null; foreach(var c in t.GetComponents<UnityEngine.MonoBehaviour>()) if(c.GetType().Name=="RotationEventTrigger") trg=c; Ok(t.name+" trigger yok",trg); if(!trg) continue;
       Ok(t.name+" restrictionMode OncePerConnection degil",SP(t.GetComponent<New_Scripts.Player.Nodes.Rotation.FullRotationNode>(),"restrictionMode").enumValueIndex==0);
       var wantL=new System.Collections.Generic.List<string>(); foreach(var i in jn["open"]) wantL.Add("TDoor"+((int)i+1)+".Open"); foreach(var i in jn["close"]) wantL.Add("TDoor"+((int)i+1)+".Close");
       var calls=SP(trg,"OnRotationCompleted").FindPropertyRelative("m_PersistentCalls.m_Calls"); var gotL=new System.Collections.Generic.List<string>();
       for(int i=0;i<calls.arraySize;i++){ var k=calls.GetArrayElementAtIndex(i); var tg=k.FindPropertyRelative("m_Target").objectReferenceValue as New_Scripts.Door.RoomDoor; gotL.Add((tg&&tdoors.Contains(tg)?tg.name:"BOS")+"."+k.FindPropertyRelative("m_MethodName").stringValue);
         Ok(t.name+" cagri "+i+" mode/state",k.FindPropertyRelative("m_Mode").intValue==1&&k.FindPropertyRelative("m_CallState").intValue==2); }
       Ok(t.name+" olaylar ["+string.Join(",",gotL)+"] beklenen ["+string.Join(",",wantL)+"]",string.Join(",",gotL)==string.Join(",",wantL)); bag.Add(t.name+" (kapi): "+string.Join(", ",gotL)); } }
   else if(p is Newtonsoft.Json.Linq.JObject po){ int ti=(int)po["trig"]; var d=A("trig")[ti]; var t=content.Find("Trig"+(ti+1)+"/Square/Node"+n); if(!t){ diffs.Add("EKSIK OBJE bagli Node"+n); continue; }
     float ox=F(po["off"][0]), oy=F(po["off"][1]); Pt(t.name,t.position,F(d["a"][0])+ox,F(d["a"][1])+oy); N(t.name+".olcekX",t.lossyScale.x,1); N(t.name+".olcekY",t.lossyScale.y,1);
     // platform sona tasininca node da ayni farkla gitmeli
     var sq=t.parent; var p0=sq.position; var np0=t.position; var delta=new UnityEngine.Vector3(F(d["b"][0])-F(d["a"][0]),F(d["b"][1])-F(d["a"][1]),0); sq.position=p0+delta; var moved=t.position-np0; sq.position=p0; N(t.name+".takipX",moved.x,delta.x); N(t.name+".takipY",moved.y,delta.y);
     Ok(t.name+" Rigidbody2D altinda degil",t.GetComponentInParent<UnityEngine.Rigidbody2D>(true)!=null && t.GetComponentInParent<UnityEngine.Rigidbody2D>(true).transform==sq); }
   else { var t=T("Node"+n); expected++; if(t) Pt(t.name,t.position,F(p[0]),F(p[1])); } }
 n=0; foreach(var p in A("tpads")){ var t=T("Tpad"+(++n)); expected++; if(!t) continue; int dir=(int)p[2]; float side=F(p[3]);
   Pt(t.name+".kose",t.position,F(p[0]),F(p[1]));
   System.Func<UnityEngine.PolygonCollider2D,float[]> E=c=>{ float x0=1e9f,x1=-1e9f,y0=1e9f,y1=-1e9f; foreach(var q in c.points){ var w=R(c.transform.TransformPoint(q)); x0=UnityEngine.Mathf.Min(x0,w.x); x1=UnityEngine.Mathf.Max(x1,w.x); y0=UnityEngine.Mathf.Min(y0,w.y); y1=UnityEngine.Mathf.Max(y1,w.y);} return new[]{x0,x1,y0,y1}; };
   var det=E(t.Find("Detection").GetComponent<UnityEngine.PolygonCollider2D>()); N(t.name+".algilamaEn",det[1]-det[0],side); N(t.name+".algilamaBoy",det[3]-det[2],side);
   var solid=E(t.GetComponent<UnityEngine.PolygonCollider2D>()); N(t.name+".govdeUc",dir>0?solid[0]:solid[1],F(p[0])); N(t.name+".govdeAlt",solid[2],F(p[1]));
   var so2=new UnityEditor.SerializedObject(t.GetComponent<New_Scripts.Platform.LaunchPad>()); var up=UnityEngine.Quaternion.Euler(0,0,so2.FindProperty("launchAngleOffset").floatValue)*t.up;
   N(t.name+".atisX",up.x,dir*0.7071f); N(t.name+".atisY",up.y,0.7071f); Ok(t.name+" algilama referansi",so2.FindProperty("detectionCollider").objectReferenceValue!=null); }
 n=0; foreach(var p in A("jars")){ var t=T("Jar"+(++n)); expected++; if(t) Pt(t.name,t.position,F(p[0]),F(p[1])); }
 if(J["star"]!=null){ var t=T("Collectable-Star"); expected++; if(t) Pt("Star",t.position,F(J["star"][0]),F(J["star"][1])); }
 if(A("keys").Count>0){
   var ks=new System.Collections.Generic.List<UnityEngine.Transform>(); n=0; foreach(var p in A("keys")){ var t=T("Key"+(++n)); expected++; if(t){ Pt(t.name,t.position,F(p[0]),F(p[1])); ks.Add(t);} }
   var d=J["door"]; var door=T("Door"); var mgr=T("RoomKeyManager"); expected+=2;
   if(door){ var c=door.GetComponentInChildren<UnityEngine.BoxCollider2D>(true); Box("Door",B(c),F(d[0]),F(d[0])+F(d[2]),F(d[1]),F(d[1])+F(d[3])); Ok("kapi collider kapali",c.enabled); Ok("startOpen acik",!new UnityEditor.SerializedObject(door.GetComponent("RoomDoor")).FindProperty("startOpen").boolValue); }
   if(mgr){ var ms=new UnityEditor.SerializedObject(mgr.GetComponent<New_Scripts.Collectible.RoomKeyManager>()); var l=ms.FindProperty("keys"); bool all=l.arraySize==ks.Count; for(int i=0;i<l.arraySize&&i<ks.Count;i++){ var o=l.GetArrayElementAtIndex(i).objectReferenceValue as UnityEngine.Component; all&=o!=null&&o.transform==ks[i]; }
     var md=ms.FindProperty("door").objectReferenceValue as UnityEngine.Component; var at=ms.FindProperty("actionType"); Ok("anahtar-kapi bagi",all&&md!=null&&md.transform==door&&at.enumNames[at.enumValueIndex]=="Open"); } }
 if(A("keys").Count>0){ var dt=content.Find("Door"); if(dt){ var dd=J["door"]; bool flat=F(dd[2])>F(dd[3]); N("kapi donusu",dt.eulerAngles.z,flat?90:0); var bb3=B(dt.GetComponentInChildren<UnityEngine.BoxCollider2D>(true));
   bag.Add("Kapi ["+bb3[0].ToString("0.##")+","+bb3[2].ToString("0.##")+" "+(bb3[1]-bb3[0]).ToString("0.##")+"x"+(bb3[3]-bb3[2]).ToString("0.##")+"] kok z="+dt.eulerAngles.z.ToString("0")+", anahtar="+A("keys").Count); } }
 if(id==89){ var t=T("CameraTriggerArea"); expected++; if(t){ var cb=t.GetComponent<UnityEngine.BoxCollider2D>(); Box("kamera alani",B(cb),0,6,31,37); var cc=t.GetComponent<New_Scripts.Player.CameraOverrideZone>(); var ft=SP(cc,"settings.focusType"); var fr=SP(cc,"settings.frame").rectValue;
   Ok("kamera focusType",ft.enumNames[ft.enumValueIndex]=="FrameArea"); var lo=R(t.TransformPoint(fr.min)); var hi=R(t.TransformPoint(fr.max)); N("cerceve.xmin",lo.x,0); N("cerceve.ymin",lo.y,0); N("cerceve.xmax",hi.x,44); N("cerceve.ymax",hi.y,44);
   bag.Add("kamera alan ["+B(cb)[0].ToString("0.##")+","+B(cb)[2].ToString("0.##")+" "+cb.size.x+"x"+cb.size.y+"] "+ft.enumNames[ft.enumValueIndex]+" frame(yerel)="+fr+" oda="+lo.ToString("0.##")+"-"+hi.ToString("0.##")+" priority="+SP(cc,"priority").intValue+" blend="+SP(cc,"settings.blendTime").floatValue+" pad="+SP(cc,"settings.framePadding").floatValue); } }
 if(id==90){ var t=content.Find("Jar1"); var ch=t.GetComponent<New_Scripts.Collectible.FairyJarChain>(); var an=SP(ch,"anchors"); N("zincir ucu sayisi",an.arraySize,2); Ok("autoAttach acik",!SP(ch,"autoAttach").boolValue); var ly=SP(ch,"layout");
   var s="zincir "+ly.enumNames[ly.enumValueIndex]+" autoAttach="+SP(ch,"autoAttach").boolValue+" uclar="; for(int i=0;i<an.arraySize;i++){ var p=R(ch.GetAnchorWorld(i)); N("zincir ucu "+i+".x",p.x,i==0?17.7f:25.3f); N("zincir ucu "+i+".y",p.y,25); s+=p.ToString("0.##"); }
   var line=t.Find("Chain").GetComponent<UnityEngine.LineRenderer>(); for(int i=0;i<line.positionCount;i++) s+=(i==0?" cizgi=":"")+R(line.transform.TransformPoint(line.GetPosition(i))).ToString("0.##"); bag.Add(s); }
 foreach(var sw in go.GetComponentsInChildren<New_Scripts.Platform.SwapBlockPair>(true)) foreach(UnityEngine.Transform f in sw.transform) if(f.name.StartsWith("Frame")){ var ln=UnityEngine.LayerMask.LayerToName(f.gameObject.layer); Ok(sw.name+" "+f.name+" katmani "+ln,ln=="Ground"); bag.Add(sw.name+"."+f.name+" katman="+ln+" kose="+R(f.position).ToString("0.##")); }
 foreach(var fn in go.GetComponentsInChildren<New_Scripts.Player.Nodes.Rotation.FullRotationNode>(true)) bag.Add(fn.name+" restrictionMode="+SP(fn,"restrictionMode").enumNames[SP(fn,"restrictionMode").enumValueIndex]);
 var hzn=0; foreach(var d in A("haz")) if((string)d["k"]=="box"&&d["blok"]==null){ var t=content.Find("Haz"+(++hzn)); if(!t) continue; var sq=t.Find("Square"); var st=sq.GetComponent<New_Scripts.Platform.TransformPingPongStrategy>(); var bx=B(sq.GetComponent<UnityEngine.BoxCollider2D>());
   bag.Add(t.name+" kutu x "+bx[0].ToString("0.##")+".."+bx[1].ToString("0.##")+" y "+bx[2].ToString("0.##")+".."+bx[3].ToString("0.##")+" a="+R(t.Find("StartPos").position).ToString("0.##")+" b="+R(t.Find("EndPos").position).ToString("0.##")+" T="+SP(st,"period").floatValue+" faz="+SP(st,"phaseOffset").floatValue); }
 foreach(var bp in go.GetComponentsInChildren<New_Scripts.Platform.SegmentedBreakablePlatform>(true)) bag.Add(bp.name+" blok="+SP(bp,"blockCount").intValue);
 if(A("wrap").Count>0){ var gsr=content.Find("Grid/Ground").GetComponent<UnityEngine.Tilemaps.TilemapRenderer>(); var wm=content.Find("Wrap1"); foreach(var sr in wm.GetComponentsInChildren<UnityEngine.SpriteRenderer>(true)) Ok(sr.name+" zeminin onunde",UnityEngine.SortingLayer.GetLayerValueFromID(sr.sortingLayerID)<UnityEngine.SortingLayer.GetLayerValueFromID(gsr.sortingLayerID)||(sr.sortingLayerID==gsr.sortingLayerID&&sr.sortingOrder<gsr.sortingOrder));
   bag.Add("sira: zemin "+gsr.sortingLayerName+"/"+gsr.sortingOrder+", bant parcasi "+wm.GetComponentInChildren<UnityEngine.SpriteRenderer>().sortingLayerName+"/"+wm.GetComponentInChildren<UnityEngine.SpriteRenderer>().sortingOrder); }
 // platform cocugu node: yol boyunca collider'lar zemine (solid + acid degil) degiyor mu
 var tn=0; foreach(var d in A("trig")){ var t=content.Find("Trig"+(++tn)); if(!t) continue; var sq=t.Find("Square"); var nodeT=new System.Collections.Generic.List<UnityEngine.Transform>(); foreach(var nd in A("nodes")) if(nd is Newtonsoft.Json.Linq.JObject && nd["trig"]!=null && (int)nd["trig"]==tn-1) foreach(var tr in t.GetComponentsInChildren<UnityEngine.Transform>(true)) if(tr.name.StartsWith("Node")&&tr.GetComponent<UnityEngine.Collider2D>()!=null&&!nodeT.Contains(tr)) nodeT.Add(tr);
   if(nodeT.Count==0) continue; var a=d["a"]; var bb=d["b"]??d["a"]; var start=R(sq.position);
   var cols=new System.Collections.Generic.List<UnityEngine.BoxCollider2D>(); var items=new System.Collections.Generic.List<(string,float[],bool)>(); var pb=B(sq.GetComponent<UnityEngine.BoxCollider2D>()); items.Add(("platform",pb,false));
   foreach(var nt in nodeT){ bag.Add(t.name+" "+nt.name+" (parent "+nt.parent.name+") platform merkezine gore="+(R(nt.position)-start).ToString("0.###")); foreach(var col in nt.GetComponentsInChildren<UnityEngine.Collider2D>(true)){ var c=R(col.transform.TransformPoint(col.offset)); var cc=col as UnityEngine.CircleCollider2D; var bc2=col as UnityEngine.BoxCollider2D; var s=col.transform.lossyScale; float hx=cc!=null?cc.radius*UnityEngine.Mathf.Abs(s.x):bc2!=null?bc2.size.x*UnityEngine.Mathf.Abs(s.x)/2f:0, hy=cc!=null?hx:bc2!=null?bc2.size.y*UnityEngine.Mathf.Abs(s.y)/2f:0; items.Add((col.name+(col.isTrigger?"(trigger)":""),new[]{c.x-hx,c.x+hx,c.y-hy,c.y+hy},col.isTrigger)); } }
   foreach(var it in items){ float min=1e9f; var dx=F(bb[0])-F(a[0]); var dy=F(bb[1])-F(a[1]); for(int s=0;s<=2000;s++){ float ox=dx*s/2000f, oy=dy*s/2000f; foreach(var r in A("solid")){ float gx=UnityEngine.Mathf.Max(F(r[0])-(it.Item2[1]+ox),(it.Item2[0]+ox)-(F(r[0])+F(r[2]))), gy=UnityEngine.Mathf.Max(F(r[1])-(it.Item2[3]+oy),(it.Item2[2]+oy)-(F(r[1])+F(r[3]))); min=UnityEngine.Mathf.Min(min,UnityEngine.Mathf.Max(gx,gy)); } }
     Ok(t.name+" "+it.Item1+" zemine giriyor "+min.ToString("0.###"),it.Item3||min>=-0.001f); bag.Add(t.name+" yol boyunca "+it.Item1+" zemine en az bosluk="+min.ToString("0.###")+" (boyut "+(it.Item2[1]-it.Item2[0]).ToString("0.##")+"x"+(it.Item2[3]-it.Item2[2]).ToString("0.##")+")"); } }
 n=0; foreach(var r in A("solid")){ float frac=F(r[3])-(int)F(r[3]); if(frac<0.001f) continue; var t=T("Yarim"+(++n)); expected++; if(!t) continue;
   var sq=t.Find("Square"); var bx=B(sq.GetComponent<UnityEngine.BoxCollider2D>()); Box(t.name,bx,F(r[0]),F(r[0])+F(r[2]),F(r[1])+(int)F(r[3]),F(r[1])+F(r[3])); Ok(t.name+" katman",UnityEngine.LayerMask.LayerToName(sq.gameObject.layer)=="Ground");
   bag.Add(t.name+" duran kati x "+bx[0]+".."+bx[1]+" y "+bx[2]+".."+bx[3]); }
 var walls=go.GetComponentsInChildren<New_Scripts.LevelChange.RoomExitMarker>(true); N("duvar sayisi",walls.Length,A("rwall").Count);
 n=0; foreach(var r in A("rwall")){ var t=go.transform.Find("RoomWall"+(++n)); if(!t){ diffs.Add("EKSIK RoomWall"+n); continue; } var bc=t.GetComponent<UnityEngine.BoxCollider2D>(); Box(t.name,B(bc),F(r[0]),F(r[0])+F(r[2]),F(r[1]),F(r[1])+F(r[3]));
   Ok(t.name+" mod/katman",t.GetComponent<New_Scripts.LevelChange.RoomExitMarker>().Mode==New_Scripts.LevelChange.ExitMarkerMode.Wall && !bc.isTrigger && t.gameObject.layer==UnityEngine.LayerMask.NameToLayer("RoomWall")); }

 var spikeList=new System.Collections.Generic.List<(string name,Newtonsoft.Json.Linq.JToken d)>(); var solidCells=new System.Collections.Generic.HashSet<(int,int)>();
 foreach(var r in A("solid")) for(int x=(int)r[0];x<(int)r[0]+(int)r[2];x++) for(int y=(int)F(r[1]);y<(int)F(r[1])+(int)F(r[3]);y++) solidCells.Add((x,y));
 int si=0; foreach(var d in A("spikes")){ si++; var f=(string)d["f"]; bool vert=f=="R"||f=="L"; int face=(int)F(vert?d["x"]:d["y"]), a0=(int)F(vert?d["y"]:d["x"]), len=(int)F(d["len"]);
   int behind=(f=="U"||f=="R")?face-1:face, front=(f=="U"||f=="R")?face:face-1;
   // yarim dilime degen diken (karo yuzeyi orada bitiyor) duz cizgiyle kurulur
   bool half=false; foreach(var r in A("solid")){ float top=F(r[1])+F(r[3]); if(top-UnityEngine.Mathf.Floor(top)<0.001f) continue; float hf=F(vert?d["x"]:d["y"]), ha=F(vert?d["y"]:d["x"]);
     if(vert?((hf==F(r[0])||hf==F(r[0])+F(r[2]))&&ha<top+0.01f&&ha+F(d["len"])>UnityEngine.Mathf.Floor(top)+0.01f):UnityEngine.Mathf.Abs(hf-top)<0.01f) half=true; }
   if(half){ spikeList.Add(("Spike"+si,d)); continue; }
   var seg=new System.Collections.Generic.List<int[]>(); for(int t=a0;t<a0+len;t++){ bool open=solidCells.Contains(vert?(behind,t):(t,behind))&&!solidCells.Contains(vert?(front,t):(t,front)); if(!open) continue; if(seg.Count>0&&seg[seg.Count-1][1]==t) seg[seg.Count-1][1]=t+1; else seg.Add(new[]{t,t+1}); }
   if(seg.Count==0||(seg.Count==1&&seg[0][0]==a0&&seg[0][1]==a0+len)) spikeList.Add(("Spike"+si,d));
   else for(int i=0;i<seg.Count;i++){ var c=(Newtonsoft.Json.Linq.JObject)d.DeepClone(); c[vert?"y":"x"]=seg[i][0]; c["len"]=seg[i][1]-seg[i][0]; spikeList.Add(("Spike"+si+(i>0?((char)('a'+i)).ToString():""),c)); } }
 foreach(var item in spikeList){ var d=item.d; expected++; var t=T(item.name); if(!t) continue; var sp=t.GetComponent<New_Scripts.Death.SpikePath>(); var f=(string)d["f"]; bool vert=f=="R"||f=="L"; bool pos=f=="R"||f=="U";
   Ok(t.name+" stil "+sp.style,sp.style==New_Scripts.Death.SpikeStyle.Quartz); { bool fit=(string)J["diken"]=="sinir"; string look2=fit?"Fit":"Tight"; N(t.name+".boy",sp.spikeHeight,fit?0.2f:0.35f); Ok(t.name+" diken ayari",sp.settings!=null&&sp.settings.name=="SpikePathSettings"+look2&&sp.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial.name=="M_SpikePath"+look2); } if(sp.shape==New_Scripts.Death.SpikePathShape.Line) { Ok(t.name+" cizgi disa ve yuzune donuk",sp.direction==New_Scripts.Death.SpikeDirection.Outward&&((f=="U"&&UnityEngine.Mathf.Abs(t.eulerAngles.z)<0.1f)||(f=="D"&&UnityEngine.Mathf.Abs(t.eulerAngles.z-180)<0.1f)||(f=="R"&&UnityEngine.Mathf.Abs(t.eulerAngles.z-270)<0.1f)||(f=="L"&&UnityEngine.Mathf.Abs(t.eulerAngles.z-90)<0.1f))); bag.Add(t.name+" duz cizgi"); } else Ok(t.name+" tilemap",sp.surfaceTilemap==g);
   float cmin=1e9f,cmax=-1e9f,tmin=1e9f,tmax=-1e9f; foreach(var col in sp.GetComponents<UnityEngine.PolygonCollider2D>()) for(int i=0;i<col.pathCount;i++) foreach(var q in col.GetPath(i)){ var w=R(sp.transform.TransformPoint(q)); float c=vert?w.x:w.y, u=vert?w.y:w.x; cmin=UnityEngine.Mathf.Min(cmin,c); cmax=UnityEngine.Mathf.Max(cmax,c); tmin=UnityEngine.Mathf.Min(tmin,u); tmax=UnityEngine.Mathf.Max(tmax,u); }
   float face=F(vert?d["x"]:d["y"]), a=F(vert?d["y"]:d["x"]), len=F(d["len"]);
   N(t.name+".bas",tmin,a); N(t.name+".son",tmax,a+len);
   float outw=pos?cmax-face:face-cmin, inw=pos?face-cmin:cmax-face;
   Ok(t.name+" cikinti "+outw.ToString("0.##")+" iceri "+inw.ToString("0.##"),outw>0.05f&&outw<=0.45f&&inw<=0.05f); }

 Ok("DynamicContent obje sayisi "+content.childCount+" (beklenen "+expected+")",content.childCount==expected);
 foreach(var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)){ missS+=UnityEditor.GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject); if(UnityEditor.PrefabUtility.IsPrefabAssetMissing(t.gameObject)) missP++;
   foreach(var c in t.GetComponents<UnityEngine.Component>()){ if(c==null) continue; var it=new UnityEditor.SerializedObject(c).GetIterator(); while(it.Next(true)) if(it.propertyType==UnityEditor.SerializedPropertyType.ObjectReference && it.objectReferenceValue==null && it.objectReferenceInstanceIDValue!=0){ broken++; diffs.Add("kopuk ref "+t.name+"."+c.GetType().Name+"."+it.propertyPath); } } }
 return path+"\nkontrol="+checks+" fark="+diffs.Count+" hucre="+have+" eksikScript="+missS+" eksikPrefab="+missP+" kopukRef="+broken+"\n"+string.Join("\n",diffs)+(bag.Count>0?"\nBAG: "+string.Join(" | ",bag):"");
} finally { UnityEditor.PrefabUtility.UnloadPrefabContents(go); }
