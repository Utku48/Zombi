using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEditor;
using UnityEngine.TestTools;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using NUnit.Framework;
using System.Linq;
using V = UnityEngine.Vector3;

public class DistrictQATrial {
    const string Folder = "D:/GitHubProjeler/Zombi/Captures/PhysicsQA/";
    [Test] public void SceneContracts(){
        var s = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene("Assets/Scenes/DeadDistrict.unity");
        try{
            var roots=s.GetRootGameObjects();
            var player=roots.First(g=>g.name=="Player");
            var rb=player.GetComponent<Rigidbody>();
            Assert.IsTrue(rb.useGravity && !rb.isKinematic && rb.detectCollisions && !player.GetComponent<Animator>().applyRootMotion);
            Assert.AreEqual(RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ,rb.constraints);
            Assert.AreEqual(1,player.GetComponentsInChildren<Collider>(true).Length);
            Assert.IsTrue(roots.First(g=>g.name=="EquipmentPickup").GetComponent<SphereCollider>().isTrigger);
            Assert.IsNull(player.GetComponent<CharacterController>());
            var env=roots.First(g=>g.name=="Environment");
            foreach(var c in env.GetComponentsInChildren<Collider>(true)){
                Assert.IsTrue(c.enabled&&!c.isTrigger&&!Physics.GetIgnoreLayerCollision(c.gameObject.layer,player.layer),c.name);
                Assert.Less((c.transform.lossyScale-V.one).magnitude,1e-5f,c.name);
                var box = c as BoxCollider;
                if(box)Assert.IsTrue(box.size.x>0&&box.size.y>0&&box.size.z>0,c.name);
            }
        }finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(s);}
    }
    string run;
    PlayerController p; Rigidbody rb; Animator a; CapsuleCollider cap; PlayerCombat fight; EquipmentController eq;
    CameraController cam; Camera view; MobileJoystick joy; EquipmentPickup pick; CombatButton atk,guard;
    PointerEventData left,right,b1,b2; float scale;
    string log=>Folder+run+".txt";
    void Log(string text){ File.AppendAllText(log,text+"\n");}
    void Check(bool good,string what) {Log((good?"PASS ":"FAIL ")+what);}
    PointerEventData Pointer(int id, Vector2 pos)=>new PointerEventData(EventSystem.current){pointerId=id,position=pos,button=PointerEventData.InputButton.Left};
    void Drive(float x,float z,float strength=1){
        var d=Quaternion.Euler(0,-cam.transform.eulerAngles.y,0)*new V(x,0,z).normalized;
        if(x==0&&z==0){joy.OnPointerUp(left);return;}
        left.position=(Vector2)joy.transform.position+new Vector2(d.x,d.z)*(joy.radius*scale*Mathf.Lerp(joy.deadZone,1,strength));
        if(!joy.IsHeld)joy.OnPointerDown(left);else joy.OnDrag(left);
    }
    void Stop()=>Drive(0,0);
    void Rotate(float degrees){right.delta=new Vector2(degrees*Screen.height/(cam.touchSensitivity*cam.horizontalSensitivity),0);cam.touchArea.OnDrag(right);}
    void Attack(){atk.OnPointerDown(b1);atk.OnPointerUp(b1);}
    void ResetAt(float x,float z,float y=0){Stop();rb.velocity=V.zero;rb.angularVelocity=V.zero;rb.position=new V(x,y+.005f,z);rb.rotation=Quaternion.identity;Physics.SyncTransforms();}
    void Shot(string name,V offset, float targetY=.96f){
        var go=new GameObject("QA shot");var c=go.AddComponent<Camera>();c.CopyFrom(view);c.enabled=false;
        var pt=p.transform.position+V.up*targetY;go.transform.position=pt+offset;go.transform.LookAt(pt);
        c.fieldOfView=43;c.nearClipPlane=.03f;
        var rt=RenderTexture.GetTemporary(960,540,24);var prev=RenderTexture.active;c.targetTexture=rt;c.Render();RenderTexture.active=rt;
        var tx=new Texture2D(960,540,TextureFormat.RGB24,false);tx.ReadPixels(new Rect(0,0,960,540),0,0);tx.Apply();
        File.WriteAllBytes(Folder+run+"-"+name+".png",tx.EncodeToPNG());RenderTexture.active=prev;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
        Object.Destroy(tx);Object.Destroy(go);
    }
    bool State(int layer,string shortName)=>a.GetCurrentAnimatorStateInfo(layer).shortNameHash==Animator.StringToHash(shortName);
    string S(int layer){var s=a.GetCurrentAnimatorStateInfo(layer);return s.shortNameHash+" "+s.normalizedTime.ToString("F2")+" loop="+s.loop;}
    float Speed()=>new Vector2(rb.velocity.x,rb.velocity.z).magnitude;
    float Depth(out string contact){
        var at=rb.position;float worst=0;contact="";
        foreach(var other in Physics.OverlapCapsule(at+V.up*cap.radius,at+V.up*(cap.height-cap.radius),cap.radius+.04f,~0,QueryTriggerInteraction.Ignore)){
            if(other==cap||other.transform.parent?.name=="Ground")continue;
            contact=other.name;
            if(Physics.ComputePenetration(cap,at,rb.rotation,other,other.transform.position,other.transform.rotation,out var dir,out float dist))worst=Mathf.Max(worst,dist);
        }return worst;
    }
    IEnumerator Push(string label,float x,float z,float y,float dx,float dz,float strength=1,float seconds=1.45f,string shot=null){
        ResetAt(x,z,y);yield return new WaitForSeconds(.24f);var start=rb.position;Drive(dx,dz,strength);
        float time=Time.time,worst=0,low=999,hi=-999,minY=999,maxY=-999;string contact="";V normal=new V(dx,0,dz).normalized;
        while(Time.time-time<seconds){
            yield return new WaitForFixedUpdate();
            float d=Depth(out string c);worst=Mathf.Max(worst,d);contact=c;
            if(Time.time-time>seconds-.48f){float q=V.Dot(rb.position-start,normal);low=Mathf.Min(low,q);hi=Mathf.Max(hi,q);}
            minY=Mathf.Min(minY,rb.position.y);maxY=Mathf.Max(maxY,rb.position.y);
        }
        bool wall=label!="passage"&&label!="slide"&&!label.StartsWith("curb")&&label!="corner"&&label!="cone"&&label!="alley";
        bool ok=worst<.025f&&minY>-.025f&&maxY<.15f&&(wall?contact!=""&&hi-low<.03f:hi>2);
        Check(ok,$"{label} end={rb.position:F3} wall={contact} gapMotion={hi-low:F4} depth={worst:F4} y={minY:F3}..{maxY:F3} speed={Speed():F3} ran={a.GetBool("isRunning")} travel={hi:F2}");
        if(shot!=null){yield return null;Shot(shot,new V(shot=="door"?1.94f:2.85f,.42f,-.66f));}
        Stop();yield return new WaitForSeconds(.18f);
    }
    IEnumerator Orbit(string label){
        cam.touchArea.OnPointerDown(right);float yaw=cam.transform.eulerAngles.y;int clipped=0;float min=10,max=0;float moved=0;
        for(int i=0;i<76;i++){
            Rotate(i<60?6: i<68?-35:35);yield return null;
            var pos=view.transform.position;var point=p.transform.position+V.up*cam.targetHeight;float d=V.Distance(point,pos);min=Mathf.Min(min,d);max=Mathf.Max(max,d);
            if(Physics.OverlapSphere(pos,.085f,~0,QueryTriggerInteraction.Ignore).Any(c=>c!=cap)||Physics.RaycastAll(point,pos-point,d,~0,QueryTriggerInteraction.Ignore).Any(h=>h.collider!=cap))clipped++;
            float next=cam.transform.eulerAngles.y;moved+=Mathf.Abs(Mathf.DeltaAngle(yaw,next));yaw=next;
        }
        cam.touchArea.OnPointerUp(right);yield return new WaitForSeconds(.7f);var last=view.transform.position;yield return new WaitForSeconds(.35f);
        Check(moved>400&&clipped==0&&V.Distance(last,view.transform.position)<.025f,$"orbit {label} clipped={clipped} travel={moved:F1} min={min:F2} max={max:F2} drift={V.Distance(last,view.transform.position):F4}");
    }
    void UI(){
        foreach(var bt in new[]{atk,guard}){
            var rr=(RectTransform)bt.transform;var pos=rr.TransformPoint(rr.rect.center);
            var ls=new List<RaycastResult>();EventSystem.current.RaycastAll(Pointer(10,pos),ls);
            Check(ls.Count>0&&ls[0].gameObject==bt.gameObject,"raycast "+bt.name+" first="+(ls.Count>0?ls[0].gameObject.name:"none"));
        }
        var canvas=joy.GetComponentInParent<Canvas>();var scaler=canvas.GetComponent<CanvasScaler>();
        var safe=joy.transform.parent;
        var root=new GameObject("QA layout",typeof(RectTransform)).GetComponent<RectTransform>();root.SetParent(canvas.transform,false);
        var cloned=(RectTransform)Object.Instantiate(safe,root,false);var script=cloned.GetComponent<SafeArea>();if(script)script.enabled=false;
        cloned.anchorMin=Vector2.zero;cloned.anchorMax=Vector2.one;cloned.offsetMin=cloned.offsetMax=Vector2.zero;
        Rect R(RectTransform r){var v=new V[4];r.GetWorldCorners(v);var l=root.InverseTransformPoint(v[0]);var h=root.InverseTransformPoint(v[2]);return Rect.MinMaxRect(l.x,l.y,h.x,h.y);}
        foreach(int width in new[]{1440,1920,2340,2520}){
            var refSize=scaler.referenceResolution;
            float ratio=Mathf.Pow(2,Mathf.Lerp(Mathf.Log(width/refSize.x,2),Mathf.Log(1080/refSize.y,2),scaler.matchWidthOrHeight));
            root.sizeDelta=new Vector2(width,1080)/ratio;Canvas.ForceUpdateCanvases();
            var r=cloned.GetComponentsInChildren<CombatButton>().Select(b=>R((RectTransform)b.transform)).ToList();
            r.Add(R((RectTransform)cloned.GetComponentInChildren<MobileJoystick>().transform));
            Check(r.Count==3&&r.All(rect=>root.rect.Contains(rect.min)&&root.rect.Contains(rect.max))&&!r[0].Overlaps(r[1])&&!r[2].Overlaps(r[0])&&!r[2].Overlaps(r[1]),"layout "+width+"x1080");
        }
        root.gameObject.SetActive(false);Object.Destroy(root.gameObject);
    }
    IEnumerator Pose(string label,float duration){
        var l=a.GetBoneTransform(HumanBodyBones.LeftFoot);var r=a.GetBoneTransform(HumanBodyBones.RightFoot);
        var la=a.GetBoneTransform(HumanBodyBones.LeftUpperArm);var lh=a.GetBoneTransform(HumanBodyBones.LeftHand);
        var ra=a.GetBoneTransform(HumanBodyBones.RightUpperArm);var rh=a.GetBoneTransform(HumanBodyBones.RightHand);
        float t=Time.time,minY=20,maxY=-20,last=a.GetCurrentAnimatorStateInfo(0).normalizedTime;int resets=0, frozen=0, tp=0;
        V prev=l.position,prev2=r.position;float foot=0,skid=0;int samples=0;
        while(Time.time-t<duration){
            yield return null;var s=a.GetCurrentAnimatorStateInfo(0);
            if(s.normalizedTime<last-.01f)resets++;if(Mathf.Abs(s.normalizedTime-last)<.00001f)frozen++;last=s.normalizedTime;
            if(Mathf.Abs(lh.position.y-la.position.y)<.08f&&Mathf.Abs(rh.position.y-ra.position.y)<.08f&&V.Distance(lh.position,rh.position)>1.38f)tp++;
            var footY=Mathf.Min(l.position.y,r.position.y)-p.transform.position.y;minY=Mathf.Min(minY,footY);maxY=Mathf.Max(maxY,footY);
            float m=Mathf.Min(V.ProjectOnPlane(l.position-prev,V.up).magnitude,V.ProjectOnPlane(r.position-prev2,V.up).magnitude);
            foot=Mathf.Max(foot,m);if(footY<.115f){skid+=m;samples++;}prev=l.position;prev2=r.position;
        }
        Check(tp==0&&frozen==0&&resets==0,$"pose {label} loops={last:F2} T={tp} resets={resets} frozen={frozen} feetY={minY:F3}..{maxY:F3} groundedN={samples} slowFootPerFrame={skid/Mathf.Max(1,samples):F4} max={foot:F3}");
    }

    IEnumerator AnalyzeGait(string kind){
        var prevDt=Time.captureDeltaTime;Time.captureDeltaTime=1f/60f;
        ResetAt(-1,-8);yield return new WaitForSeconds(.3f);Drive(0,1);yield return new WaitForSeconds(.42f);
        var l=a.GetBoneTransform(HumanBodyBones.LeftFoot);var r=a.GetBoneTransform(HumanBodyBones.RightFoot);
        var lt=a.GetBoneTransform(HumanBodyBones.LeftToes);var rt=a.GetBoneTransform(HumanBodyBones.RightToes);
        var ls=new List<string>{"t phase z Lz Ly Rz Ry LTz LTy RTz RTy vz"};
        for(int i=0;i<66;i++){yield return null;var or=p.transform.position;
            float[] row={Time.time,a.GetCurrentAnimatorStateInfo(0).normalizedTime,or.z,l.position.z-or.z,l.position.y,r.position.z-or.z,r.position.y,lt.position.z-or.z,lt.position.y,rt.position.z-or.z,rt.position.y,Speed()};
            ls.Add(string.Join(" ",row.Select(x=>x.ToString("F5",System.Globalization.CultureInfo.InvariantCulture))));
        }
        File.WriteAllLines(Folder+run+"-"+kind+".txt",ls);Stop();Time.captureDeltaTime=prevDt;
    }
    IEnumerator Body(string label){
        var p0=p.transform;var body=p.GetComponentsInChildren<SkinnedMeshRenderer>();var m=new Mesh();
        float furthest=-10,top=-10,legs=-10,arms=-10;float sword=-10,shield=-10;
        for(int i=0;i<54;i++){
            yield return new WaitForSeconds(.06f);
            foreach(var part in body){
                part.BakeMesh(m);var mat=part.localToWorldMatrix;
                foreach(var v in m.vertices){
                    var world=mat.MultiplyPoint3x4(v);
                    float z=world.z-14.392f;top=Mathf.Max(top,world.y-.08f);
                    furthest=Mathf.Max(furthest,z);
                    if(world.y<.8f)legs=Mathf.Max(legs,z);else arms=Mathf.Max(arms,z);
                }
            }
            if(eq.isEquipped)foreach(var item in p.GetComponentsInChildren<MeshFilter>()){
               var mat=item.transform.localToWorldMatrix;
               foreach(var v in item.sharedMesh.vertices){
                   var world=mat.MultiplyPoint3x4(v);
                   if(item.name.Contains("Sword"))sword=Mathf.Max(sword,world.z-14.392f);else shield=Mathf.Max(shield,world.z-14.392f);
               }
            }
        }
        Object.Destroy(m);Check(furthest<0&&sword<0&&shield<0,"visible door clearance "+label);Log($"SURFACE {label} maxZ={furthest:F3} leg={legs:F3} upper={arms:F3} height={top:F3} sword={sword:F3} shield={shield:F3}");
    }

    IEnumerator Profile(){
        ResetAt(-1,-7);yield return new WaitForSeconds(.25f);Time.captureDeltaTime=0;
        var probes=new List<ProfilerRecorder>();var names=new List<string>();
        void Watch(ProfilerCategory cat,string n){var pr=ProfilerRecorder.StartNew(cat,n,100);if(pr.Valid){probes.Add(pr);names.Add(n);}}
        Watch(ProfilerCategory.Internal,"Main Thread");Watch(ProfilerCategory.Internal,"Render Thread");
        Watch(ProfilerCategory.Memory,"GC Allocated In Frame");Watch(ProfilerCategory.Memory,"Total Used Memory");
        Watch(ProfilerCategory.Render,"Draw Calls Count");Watch(ProfilerCategory.Render,"Triangles Count");Watch(ProfilerCategory.Render,"Batches Count");
        Watch(ProfilerCategory.Physics,"Physics.Simulate");Watch(ProfilerCategory.Scripts,"BehaviourUpdate");Watch(ProfilerCategory.Internal,"PlayerLoop");
        var proc=System.Diagnostics.Process.GetCurrentProcess();var cpu=proc.TotalProcessorTime;double t=Time.realtimeSinceStartupAsDouble;
        for(int i=0;i<96;i++){if(i%24==0)Drive(0,i%48==0?1:-1,.6f);yield return null;}
        double elapsed=Time.realtimeSinceStartupAsDouble-t;
        Log($"PROFILE 96 frames elapsed={elapsed:F2}s cpu_ms={(proc.TotalProcessorTime-cpu).TotalMilliseconds:F0} logical={SystemInfo.processorCount} draws={UnityStats.drawCalls} batches={UnityStats.batches} tris={UnityStats.triangles} mem={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()}");
        for(int i=0;i<probes.Count;i++){var pr=probes[i];var v=pr.ToArray().Skip(6).Select(s=>s.Value).OrderBy(z=>z).ToArray();if(v.Length>0)Log($"PROFILE {names[i]} {pr.UnitType} median={v[v.Length/2]} p95={v[(int)(v.Length*.95)]}");pr.Dispose();}
        Stop();
    }
    void Init(){
        p=GameObject.Find("Player").GetComponent<PlayerController>();a=p.animator;rb=p.GetComponent<Rigidbody>();cap=p.GetComponent<CapsuleCollider>();fight=p.GetComponent<PlayerCombat>();eq=p.GetComponent<EquipmentController>();
        view=Camera.main;cam=view.GetComponent<CameraController>();joy=p.joystick;pick=GameObject.Find("EquipmentPickup").GetComponent<EquipmentPickup>();
        atk=eq.combatControls.transform.Find("AttackButton").GetComponent<CombatButton>();guard=eq.combatControls.transform.Find("DefenseButton").GetComponent<CombatButton>();
        scale=joy.GetComponentInParent<Canvas>().scaleFactor;
        left=Pointer(11,joy.transform.position);right=Pointer(12,new Vector2(Screen.width*.8f,Screen.height*.7f));b1=Pointer(13,atk.transform.position);b2=Pointer(14,guard.transform.position);
    }
    public static string Begin(string label){
        if(!Application.isPlaying)return "edit";
        var qa=new DistrictQATrial();qa.run=label;qa.Init();qa.p.StartCoroutine(qa.Trial());return "started "+label;
    }
    [UnityTest] public IEnumerator Trial(){
        if(!Application.isPlaying){Assert.Ignore("Run inside DeadDistrict Play Mode");yield break;}
        float old=Time.captureDeltaTime;
        try{
        File.WriteAllText(log,"Play "+run+" "+Screen.width+"x"+Screen.height+" dt="+Time.fixedDeltaTime+"\n");Time.captureDeltaTime=.04f;
        yield return new WaitForSeconds(.5f);
        Check(State(0,"Idle")&&!eq.isEquipped&&!eq.combatControls.activeSelf&&!eq.sword.activeSelf&&!eq.shield.activeSelf&&a.GetCurrentAnimatorStateInfo(0).loop,"start idle "+S(0));
        yield return AnalyzeGait("unarmed");yield return new WaitForSeconds(.56f);
        yield return Pose("idle",2.8f);ResetAt(-1,-8);yield return new WaitForSeconds(.3f);Drive(0,1);yield return new WaitForSeconds(.42f);yield return Pose("run",1.12f);Stop();ResetAt(-1.2392f,.8502f);yield return new WaitForSeconds(.48f);
        foreach(var d in new[]{V.forward,V.back,V.right,V.left,V.right+V.forward,V.left+V.back}){
            var start=rb.position;Drive(d.x,d.z);yield return new WaitForSeconds(.42f);
            Check(V.Dot(rb.position-start,d.normalized)>1.25f&&Mathf.Abs(Speed()-p.moveSpeed)<.1f&&State(0,"Running")&&a.GetCurrentAnimatorStateInfo(0).loop,$"move {d} speed={Speed():F2} state={S(0)}");
            Stop();yield return new WaitForSeconds(.22f);
        }
        for(int i=0;i<12;i++){Drive(i%2==0?1:-1,0);yield return new WaitForSeconds(.1f);}
        Stop();yield return new WaitForSeconds(.45f);Check(Speed()<.03f&&State(0,"Idle"),"rapid reversal & stop");
        yield return Push("door",-20.34f,10.5f,.08f,0,1,1,3.5f,"door");
        yield return Body("idle");
        yield return Push("board",14.27f,10.6f,.08f,0,1,.55f,2.8f,"board");
        yield return Push("shutter",46.3f,9.82f,.08f,0,1,1,3.1f,"shutter");
        yield return Push("wall",-7.8f,19,.08f,-1,0,1,3.5f,"wall");
        yield return Orbit("flat");
        yield return Push("slide",-8.5f,18.1f,.08f,-1,1,1,1.18f);
        yield return Push("corner",-8.1f,25.86f,.08f,-1,1,1,1.16f);
        yield return Orbit("corner");
        yield return Push("passage",-29.62f,17,.08f,0,1,1,1.5f);
        yield return Orbit("alley");
        yield return Push("fence",-33.6f,19,0,1,0);
        yield return Push("car",.6f,-2.18f,0,.974f,.225f,1,2.2f,"car");
        yield return Push("barricade",1.26f,11.81f,0,-.309f,.951f);
        yield return Push("barrier",-1.58f,-17.075f,0,.174f,.985f);
        yield return Push("container",49.5f,4.65f,0,0,1);
        yield return Push("border",3,56,0,0,1,1,2.6f);
        yield return Push("curb",-5.5f,18,0,-1,0,1,.94f);
        yield return Push("cone",-.9f,-10,0,0,-1,1,.65f);
        yield return Push("curbSlow",-5.5f,18,0,-1,0,.30f,2.48f);
        yield return Push("curbOblique",-5.5f,18,0,-1,1,.7f,1.36f);
        yield return Push("curbDown",-9.05f,18,.08f,1,0,1,1.1f);
        yield return Push("curbLow",-5.75f,18,0,-1,0,.16f,3.6f);
        yield return Push("bollard",49.272f,9.76f,.08f,0,1,1,2f,"post");
        yield return Push("alley",-18.7f,-18.623f,.08f,1,0,1,1.15f);
        yield return Push("window",-8.5f,17,.08f,-1,0,.33f,2.6f);
        yield return Push("lamp",-5.7f,-11.243f,0,-1,0,1,1.8f);
        yield return Push("ladders",-23.538f,-41.4f,.08f,0,-1,1,1.8f);
        yield return Push("eastEdge",57f,35,0,1,0,1,2);
        yield return Push("westEdge",-57f,35,0,-1,0,1,2);
        yield return Push("southEdge",3,-56,0,0,-1,1,2);
        ResetAt(-1.2392f,.8502f);yield return new WaitForSeconds(.35f);Drive(.861f,4.69f);
        for(int i=0;i<45&&!eq.isEquipped;i++)yield return null;
        Stop();var fx=pick.pickupBurst;yield return new WaitForSeconds(.08f);
        Check(eq.isEquipped&&!pick.gameObject.activeSelf&&eq.combatControls.activeInHierarchy&&eq.sword.activeInHierarchy&&eq.shield.activeInHierarchy&&eq.sword.transform.IsChildOf(a.GetBoneTransform(HumanBodyBones.RightHand))&&eq.shield.transform.IsChildOf(a.GetBoneTransform(HumanBodyBones.LeftHand)),"pickup both hands & UI");
        Check(fx&&fx.isPlaying&&fx.particleCount>0,"burst "+(fx?fx.particleCount:0));
        yield return new WaitForSeconds(.6f);
        Check(State(0,"Sword Idle")&&a.GetCurrentAnimatorStateInfo(0).loop,"sword idle "+S(0));
        yield return Pose("armed idle",4.2f);
        UI();Drive(0,1);yield return new WaitForSeconds(.48f);Check(State(0,"Sword Running")&&a.GetCurrentAnimatorStateInfo(0).loop,"sword running "+S(0));
        Drive(0,-1);yield return new WaitForSeconds(.73f);Stop();yield return new WaitForSeconds(.4f);
        Check(eq.isEquipped&&!pick.gameObject.activeSelf&&(!fx||!fx.isPlaying),"return to pickup without retrigger");
        Attack();yield return new WaitForSeconds(.2f);Check(fight.IsAttacking&&State(1,"Sword Attack")&&!a.GetCurrentAnimatorStateInfo(1).loop,"attack idle "+S(1));
        float prev=-1;bool monotonic=true;
        for(int i=0;i<40&&fight.IsAttacking;i++){var n=a.GetCurrentAnimatorStateInfo(1).normalizedTime;if(n<prev)monotonic=false;prev=n;Attack();yield return null;}
        Attack();Check(!fight.IsAttacking&&monotonic,"spam & cooldown");
        yield return new WaitForSeconds(.32f);Drive(0,-1);yield return new WaitForSeconds(.4f);Attack();guard.OnPointerDown(b2);yield return new WaitForSeconds(.24f);
        Check(fight.IsAttacking&&!fight.IsBlocking&&State(0,"Sword Running")&&Speed()>4.7f,"moving attack & simultaneous defense");
        yield return new WaitForSeconds(.9f);Attack();yield return new WaitForSeconds(.24f);
        Check(!fight.IsAttacking&&fight.IsBlocking&&State(1,"Shield Block")&&Mathf.Abs(Speed()-p.moveSpeed*fight.blockSpeedFactor)<.12f,$"guard speed={Speed():F2} {S(1)}");
        cam.touchArea.OnPointerDown(right);var yaw=cam.transform.eulerAngles.y;Rotate(64);yield return new WaitForSeconds(.44f);
        Check(fight.IsBlocking&&joy.IsHeld&&Speed()>1.8f&&Mathf.Abs(Mathf.DeltaAngle(yaw,cam.transform.eulerAngles.y))>55,"3 pointer ids");
        Rotate(-64);cam.touchArea.OnPointerUp(right);guard.OnPointerUp(b2);yield return new WaitForSeconds(.48f);
        Check(!fight.IsBlocking&&!fight.IsAttacking&&Speed()>4.8f&&a.GetLayerWeight(1)<.01f,$"release speed={Speed():F2}");
        Stop();yield return new WaitForSeconds(.6f);
        cam.SendMessage("CaptureMouse");Log("CURSOR request "+Cursor.lockState+" visible="+Cursor.visible);cam.SendMessage("ReleaseMouse");Log("CURSOR release "+Cursor.lockState+" visible="+Cursor.visible);
        yield return Push("equipped",-20.34f,10.5f,.08f,0,1,1,2.8f,"armed");
        yield return Body("armed");
        foreach(var id in new[]{HumanBodyBones.LeftShoulder,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand})Log(id+" "+p.transform.InverseTransformPoint(a.GetBoneTransform(id).position).ToString("F3"));
        Attack();yield return new WaitForSeconds(.28f);Check(fight.IsAttacking&&a.GetLayerWeight(1)>.98f,"attack against wall");yield return new WaitForSeconds(1.05f);guard.OnPointerDown(b2);yield return new WaitForSeconds(.36f);Check(fight.IsBlocking&&a.GetLayerWeight(1)>.98f,"guard against wall");guard.OnPointerUp(b2);yield return new WaitForSeconds(.45f);Check(!fight.IsAttacking&&!fight.IsBlocking&&a.GetLayerWeight(1)<.01f,"release against wall");Shot("recover",new V(-1.62f,.56f,-3.1f));
        Check(eq.sword.transform.IsChildOf(eq.swordHolder)&&eq.shield.transform.IsChildOf(eq.shieldHolder)&&p.GetComponentsInChildren<Collider>().Length==1&&State(0,"Sword Idle"),"holders stable / no equipment collider");
        yield return Push("passage",-29.62f,17,.08f,0,1,1,1.5f);
        ResetAt(-1,-8);yield return new WaitForSeconds(.3f);Drive(0,1);yield return new WaitForSeconds(.42f);yield return Pose("armed run",1.12f);Stop();
        yield return AnalyzeGait("armed");
        yield return Profile();
        Log("DONE");
        }finally{Time.captureDeltaTime=old;Stop();}
    }
}
