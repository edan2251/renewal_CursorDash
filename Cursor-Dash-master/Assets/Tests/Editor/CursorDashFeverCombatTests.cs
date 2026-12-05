using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CursorDashTests
{
    // Authored/compiled in C. NOT executed automatically: the shared fixture enters Play and protects prefs.
    public partial class CursorDashSceneRegression
    {
        [UnityTest]
        public IEnumerator FlameLaser_GameCameraChargesTheRailAndTheTipLeavesItsFiringCorner()
        {
            var stage=Find("StageManager");
            Call(Get(stage,"Space"),"Begin",true,Vector2.right);
            yield return WaitForScene("Cyberpunk");
            Call(stage,"DisqualifyRecord");
            DisablePatterns();
            var player=Find("PlayerCharacterController");
            var fever=Get(stage,"Fever");
            var model=Get(fever,"Model");
            var combat=Get(fever,"Flame");
            var overdrive=Get(fever,"Overdrive");
            Vector2 center=(Vector2)Get(stage,"NexusPosition");
            float corner=(float)Get(overdrive,"SquareCornerDistance");
            float savedDelta=Time.captureDeltaTime;
            try{
                Time.captureFramerate=50;
                Call(model,"FillForReview");
                bool heated=false,charged=false;
                for(int frame=0;frame<1400;frame++){
                    yield return null;
                    if(!heated&&Get(model,"Current").ToString()=="Fever"){
                        heated=true;
                        int threshold=(int)Get(model,"OverdriveThreshold");
                        for(int i=0;i<threshold;i++)Call(overdrive,"Collected",(Vector2)player.transform.position);
                    }
                    Vector2 goal=center+Vector2.right*2f;
                    if(Get(combat,"zonePhase").ToString()!="Idle"){
                        Vector2 axis=(Vector2)Get(combat,"zoneAxis");
                        goal=center+(axis+new Vector2(-axis.y,axis.x)).normalized*2f;
                    }
                    Set(player,"MoveVector",Vector2.ClampMagnitude((goal-(Vector2)player.transform.position)*3.2f,1));
                    float charge=(float)Get(combat,"LaserCharge");
                    if(!charged&&Mathf.Approximately(charge,.5f)){
                        var world=Get(fever,"World");
                        var board=(Material)Get(world,"material");
                        Assert.Greater((int)Get(world,"RenderedFrames"),0);
                        // The material was drawn on the previous frame and the second edge holds for most of a beat.
                        if(!Mathf.Approximately(board.GetVector("_LaserRail").y,.5f))continue;
                        Assert.AreEqual("FFD466",ColorUtility.ToHtmlStringRGB(board.GetColor("_LaserGold")));
                        charged=true;
                    }
                    if(Get(combat,"laserPhase").ToString()!="Outgoing"||(float)Get(combat,"LaserRecoil")<.01f)continue;
                    Assert.IsTrue(charged,"The actual board must show the charge before the shot.");
                    var mesh=GameObject.Find("Flame tracking laser").GetComponent<MeshFilter>().sharedMesh;
                    Vector2 direction=(Vector2)Get(combat,"beamDirection");
                    float front=mesh.vertices.Max(v=>Vector2.Dot((Vector2)v-center,direction));
                    float back=mesh.vertices.Min(v=>Vector2.Dot((Vector2)v-center,direction));
                    float head=Vector2.Dot((Vector2)Get(combat,"trackedHead")-center,direction);
                    float elapsed=(float)Get(combat,"CombatSeconds")-(float)Get(combat,"laserFireClock");
                    float flight=(float)TypeFor("CursorDashTuning").GetProperty("HexFlightSeconds").GetValue(null);
                    Assert.That(front,Is.EqualTo(Mathf.Lerp(corner,head,elapsed/flight)).Within(.002f),
                        "The front advances from the firing corner while the square recoils behind it.");
                    Assert.That(back,Is.EqualTo(corner-(float)Get(combat,"LaserRecoil")).Within(.002f),
                        "The beam must stay connected to the visible corner.");
                    yield break;
                }
                Assert.Fail("No recoiling shot reached the real board.");
            }finally{
                Time.captureDeltaTime=savedDelta;
                if(player!=null)Set(player,"MoveVector",Vector2.zero);
            }
        }

        [UnityTest] public IEnumerator Fever_EntryClearsThreatsWithoutRewardsDamageOrDelayedAttacks()
        {
            Call(Find("CursorDashRuntimeUI"),"BrowserCommand","{\"cmd\":\"training\"}");yield return WaitForScene("Cyberpunk");yield return null;DisablePatterns();
            var stage=Find("StageManager");Set(stage,"PracticeInvulnerable",false);
            var player=Find("PlayerCharacterController");player.GetComponent<Rigidbody2D>().position=new Vector2(-2,-3);player.transform.position=new Vector2(-2,-3);
            var creator=(Component)Get(stage,"NodeCreator");Call(creator,"SpawnPreviewAt",0,new Vector2(-1,2));Call(creator,"SpawnPreviewAt",1,new Vector2(1,2));
            Assert.AreEqual(2,Get(creator,"ActiveCount"));var fever=(Component)Get(stage,"Fever");var model=Get(fever,"Model");
            Call(fever,"Review","fill");Call(fever,"Review","step");Assert.AreEqual("Entering",Get(model,"Current").ToString());
            Assert.AreEqual(2,Get(fever,"LastClearedThreats"));Assert.AreEqual(0,Get(creator,"ActiveCount"));Assert.AreEqual("0",Get(model,"PointsText"));
            Assert.IsNull(Call(creator,"SpawnPreviewAt",0,Vector2.up));Call(stage,"DamageNexus",1f);
            Assert.AreEqual(3f,Get(Get(stage,"scoreManager"),"Hp"));
            double clock=(double)Get(stage,"NormalCombatTime");Call(fever,"Review","step");yield return WaitGameplay(.3f);
            Assert.AreEqual("Fever",Get(model,"Current").ToString());Assert.Greater((int)Get(fever,"ActiveBonuses"),0);
            Assert.That((double)Get(stage,"NormalCombatTime"),Is.EqualTo(clock).Within(.00001));
            Assert.AreEqual("0",Get(model,"PointsText"));Assert.AreEqual(3f,Get(Get(stage,"scoreManager"),"Hp"));
            foreach(var node in AllNodes())Assert.AreEqual("Inactive",Get(node,"Phase").ToString());
        }
        [UnityTest] public IEnumerator Fever_BonusBodyContactAwardsOnceButAfterimageExpiryAndCleanupDoNot()
        {
            Call(Find("CursorDashRuntimeUI"),"BrowserCommand","{\"cmd\":\"training\"}");yield return WaitForScene("Cyberpunk");yield return null;DisablePatterns();
            var stage=Find("StageManager");var fever=(Component)Get(stage,"Fever");var model=Get(fever,"Model");
            Call(fever,"Review","fill");Call(fever,"Review","step");Call(fever,"Review","step");yield return WaitGameplay(.32f);
            var bonus=Resources.FindObjectsOfTypeAll(TypeFor("FeverBonusNode")).Cast<Component>().First(b=>b.gameObject.activeInHierarchy);
            double gauge=(double)Get(model,"Gauge");var fakeTrail=new GameObject("Fever test afterimage");var trailCollider=fakeTrail.AddComponent<BoxCollider2D>();
            try{Call(bonus,"OnTriggerEnter2D",trailCollider);Assert.AreEqual("0",Get(model,"PointsText"));Assert.IsTrue(bonus.gameObject.activeSelf);}
            finally{Object.Destroy(fakeTrail);}
            var player=Find("PlayerCharacterController");Call(stage,"SetPaused",true);Call(bonus,"OnTriggerEnter2D",player.GetComponent<Collider2D>());
            Assert.AreEqual("0",Get(model,"PointsText"));Assert.IsTrue(bonus.gameObject.activeSelf);Call(stage,"SetPaused",false);
            Call(bonus,"OnTriggerStay2D",player.GetComponent<Collider2D>());Call(bonus,"OnTriggerStay2D",player.GetComponent<Collider2D>());
            Assert.AreEqual("1",Get(model,"PointsText"));Assert.AreEqual(gauge,Get(model,"Gauge"));Assert.IsFalse(bonus.gameObject.activeSelf);
            var another=Resources.FindObjectsOfTypeAll(TypeFor("FeverBonusNode")).Cast<Component>().First(b=>b.gameObject.activeInHierarchy);
            Call(another,"Advance",100f);Assert.AreEqual("1",Get(model,"PointsText"));
            Call(fever,"Review","abort");Assert.AreEqual(0,Get(fever,"ActiveBonuses"));Assert.AreEqual("1",Get(model,"PointsText"));Assert.AreEqual(0,Get(model,"CompletedFevers"));
        }
        [UnityTest] public IEnumerator Fever_PauseFreezesPhaseAndCancelRestoresDottedTransformAndThreatGate()
        {
            Call(Find("CursorDashRuntimeUI"),"BrowserCommand","{\"cmd\":\"training\"}");yield return WaitForScene("Cyberpunk");yield return null;DisablePatterns();
            var stage=Find("StageManager");var fever=(Component)Get(stage,"Fever");var model=Get(fever,"Model");
            var dotted=((Component)Get(Get(stage,"NexusView"),"Dotted")).transform;Vector3 original=dotted.localScale;
            float deadline=Time.realtimeSinceStartup+3;while(!(bool)Get(stage,"IsPlaying")){Assert.Less(Time.realtimeSinceStartup,deadline,"Wait for the approved shared-scene start transition.");yield return null;}
            Call(fever,"Review","fill");Call(fever,"Review","step");Assert.AreEqual("Entering",Get(model,"Current").ToString());
            deadline=Time.realtimeSinceStartup+3;while((double)Get(model,"Progress")<.40){Assert.AreEqual("Entering",Get(model,"Current").ToString());Assert.Less(Time.realtimeSinceStartup,deadline,"Dotted ring absorption must follow the outer ring.");yield return null;}
            Assert.Less(dotted.localScale.magnitude,original.magnitude);Call(stage,"SetPaused",true);yield return null;
            Vector3 paused=dotted.localScale;double elapsed=(double)Get(model,"Elapsed");yield return WaitRealtime(.12f);
            Assert.AreEqual(paused,dotted.localScale);Assert.AreEqual(elapsed,Get(model,"Elapsed"));
            Call(fever,"Review","abort");Assert.AreEqual(original,dotted.localScale);Assert.IsFalse((bool)Get(stage,"NormalThreatsSuppressed"));Assert.AreEqual(1,Get(model,"Multiplier"));
            Call(stage,"SetPaused",false);yield return WaitGameplay(.05f);Assert.AreEqual(1f,Time.timeScale);
            Assert.IsTrue((bool)Get(fever,"DottedControlled"));Assert.IsFalse(((Behaviour)dotted.GetComponent(TypeFor("Rotator"))).enabled,"New bounded dotted-ring owner replaces the constant rotator during this round.");
            Assert.IsFalse((bool)Get(stage,"RecordEligible"));
        }
    }

    // Standalone EditMode test: no shared Play fixture, scene load/save or PlayerPrefs changes.
    public sealed class CursorDashFeverCompositionTests
    {
        [TestCase(27f, false)]
        [TestCase(-52f, true)]
        public void FlameDeathSplitsTheVisibleCursorAndThrowsThreePiecesForward(float degrees, bool flipped)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("GPU required.");
            const int size = 256;
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var image = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            var material = new Material(Shader.Find("Sprites/Default"));
            var runtime = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("FlameCursorShatter")).First(t => t != null);
            const System.Reflection.BindingFlags methods = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            object effect = null;
            try {
                var item = new GameObject("Cursor silhouette test");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(item, scene);
                var source = item.AddComponent<SpriteRenderer>();
                source.sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Player/cursor.png");
                Assert.IsNotNull(source.sprite);
                source.flipX = flipped;
                item.transform.rotation = Quaternion.Euler(0, 0, degrees);
                item.transform.localScale = new Vector3(.5f, .45f, 1);
                var view = new GameObject("Cursor silhouette camera");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(view, scene);
                var camera = view.AddComponent<Camera>();
                camera.enabled = false; camera.scene = scene; camera.orthographic = true; camera.orthographicSize = 1.3f;
                view.transform.position = new Vector3(.28f, 0, -10);
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black; camera.targetTexture = target;
                Color32[] Frame() {
                    camera.Render(); RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                    return image.GetPixels32();
                }
                var intact = Frame();
                effect = System.Activator.CreateInstance(runtime, methods, null, new object[]{source, material, 0, Vector2.zero, Vector2.right, 1f}, null);
                source.forceRenderingOff = true;
                var first = Frame();
                int white = intact.Count(pixel => pixel.r > 128);
                Assert.Greater(white, 400, "The actual cursor must be visible to the preview camera.");
                int changed = first.Where((pixel, i) => Mathf.Abs(pixel.r - intact[i].r) > 16).Count();
                Assert.Less(changed, white * .02f, "Splitting the sprite changed its original silhouette on the contact frame.");

                var advance = runtime.GetMethod("Advance", methods);
                advance.Invoke(effect, new object[]{.17f, null});
                var later = Frame();
                var ink = new System.Collections.Generic.HashSet<int>(Enumerable.Range(0, later.Length).Where(i => later[i].r > 128));
                float initialX = (float)Enumerable.Range(0, intact.Length).Where(i => intact[i].r > 128).Average(i => i % size);
                var queue = new System.Collections.Generic.Queue<int>();
                int[] neighbors = {-1, 1, -size, size};
                int pieces = 0;
                while (ink.Count > 0) {
                    int seed = ink.First(); ink.Remove(seed); queue.Enqueue(seed);
                    int count = 0, sumX = 0;
                    while (queue.Count > 0) {
                        int p = queue.Dequeue(); count++; sumX += p % size;
                        foreach (int d in neighbors) if (ink.Remove(p + d)) queue.Enqueue(p + d);
                    }
                    if (count < 8) continue;
                    Assert.Greater((float)sumX / count, initialX + 10, "Each visible piece should recoil in the incoming direction.");
                    pieces++;
                }
                Assert.AreEqual(3, pieces, "The cursor tip and both wings should read as separate pieces.");
                advance.Invoke(effect, new object[]{.36f, null});
                Assert.IsFalse(Frame().Any(p => p.r > 12), "The shards must fade completely.");
                camera.targetTexture = null;
            } finally {
                if (effect != null) runtime.GetMethod("Dispose", methods).Invoke(effect, null);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
                RenderTexture.active = previous; RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image); Object.DestroyImmediate(material);
            }
        }

        [TestCase(0f)]
        [TestCase(37f)]
        public void FlameCrossKeepsItsEntryColorAndTrailsEachOutgoingElbow(float degrees)
        {
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)Assert.Ignore("GPU required.");
            var material=new Material(Resources.Load<Shader>("CursorDash/FeverWorld"));
            const int size=768;
            var target=RenderTexture.GetTemporary(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var pixels=new Texture2D(size,size,TextureFormat.RGBA32,false,true);
            var previous=RenderTexture.active;
            try{
                var motion=System.AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("FlameCrossPose")).First(t=>t!=null);
                const float radius=.09f,halfSide=1.34f*radius;
                float angle=degrees*Mathf.Deg2Rad;
                Vector2 axis=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                material.SetVector("_FeverCenterAspect",new Vector4(.5f,.5f,1,1));
                material.SetFloat("_CoreRadius",radius);
                material.SetVector("_SquareShape",new Vector4(1.34f,.13f,1,1));
                material.SetColor("_FlameEmission",new Color32(132,233,234,255));
                void Render(){
                    Graphics.Blit(Texture2D.blackTexture,target,material);RenderTexture.active=target;
                    pixels.ReadPixels(new Rect(0,0,size,size),0,0);
                }
                Color At(Vector2 point){
                    Vector2 uv=Vector2.one*.5f+halfSide*point;
                    return pixels.GetPixel((int)(uv.x*size),(int)(uv.y*size));
                }
                bool Entry(Color ink)=>Mathf.Abs(ink.r-.42f)<.035f&&Mathf.Abs(ink.g-.08f)<.025f&&Mathf.Abs(ink.b-.06f)<.025f;
                bool Aqua(Color ink)=>ink.r>.40f&&ink.r<.63f&&ink.g>.80f&&ink.b>.80f;
                material.SetVector("_Squares",new Vector4(angle,0,angle,1));
                foreach(int mode in new[]{-1,0,1,2}){
                    material.SetVector("_SquareShape",new Vector4(1.34f,.13f,1,mode<0?0:1));
                    material.SetVector("_CrossX",new Vector4(0,0,0,Mathf.Max(0,mode)));Render();
                    Assert.IsTrue(Entry(At(axis))&&Entry(At(-axis)),$"Entry color changed in mode {mode}");
                }
                foreach(float age in new[]{0,.05f,.29f,.53f,1.01f}){
                    float scale=(float)motion.GetMethod("ClosedScale").Invoke(null,new object[]{age,.48f});
                    material.SetVector("_Squares",new Vector4(angle,scale,angle,scale));
                    material.SetVector("_CrossX",new Vector4(0,0,0,1));Render();
                    Vector2 n=axis;
                    for(int face=0;face<4;face++){
                        Vector2 side=new Vector2(n.y,-n.x);
                        foreach(float u in new[]{-.98f,-.6f,0,.6f,.98f,1f})
                            Assert.IsTrue(Entry(At((n+u*side)*scale)),$"Gap or recolored face {face} at {u}, age {age}");
                        n=side;
                    }
                }
                material.SetVector("_Squares",new Vector4(angle+.30f,1,angle,1));
                foreach(float age in new[]{-.06f,-.005f,.025f,.055f}){
                    object pose=motion.GetMethod("At").Invoke(null,new object[]{age,.48f});
                    var x=(Vector4)motion.GetProperty("StrokeX").GetValue(pose);
                    var y=(Vector4)motion.GetProperty("StrokeY").GetValue(pose);
                    object Earlier(float delay)=>age>0?motion.GetMethod("At").Invoke(null,new object[]{Mathf.Max(0,age-delay),.48f}):pose;
                    object nearPose=Earlier(.010f),farPose=Earlier(.022f);
                    float Span(object sample)=>(float)motion.GetProperty("HalfSpan").GetValue(sample);
                    float nearScale=Span(nearPose)/Span(pose),farScale=Span(farPose)/Span(pose);
                    float stroke=(float)motion.GetProperty("StrokeScale").GetValue(pose);
                    Vector4 centers=Vector4.zero,nearLag=Vector4.zero,farLag=Vector4.zero;
                    for(int i=0;i<4;i++){
                        object[] reach={3f+i*.24f};
                        centers[i]=(float)motion.GetMethod("Center").Invoke(pose,reach);
                        nearLag[i]=Mathf.Clamp(centers[i]-(float)motion.GetMethod("Center").Invoke(nearPose,reach),0,.46f);
                        farLag[i]=Mathf.Clamp(centers[i]-(float)motion.GetMethod("Center").Invoke(farPose,reach),0,.96f);
                    }
                    float heat=(float)motion.GetMethod("ReleaseHeat").Invoke(null,new object[]{age});
                    material.SetVector("_FlameMotion",new Vector4(0,heat,0,0));
                    material.SetVector("_CrossX",x);material.SetVector("_CrossY",y);material.SetVector("_CrossCenters",centers);
                    material.SetVector("_CrossStroke",new Vector4(stroke,nearScale,farScale,0));
                    material.SetVector("_CrossNearLag",nearLag);material.SetVector("_CrossFarLag",farLag);Render();
                    bool Matches(Color color)=>age<0?Entry(color):age>.05f?Aqua(color):color.r>.72f&&color.g>.70f&&color.b>.53f;
                    Vector2 n=axis;
                    for(int i=0;i<4;i++){
                        Vector2 side=new Vector2(n.y,-n.x);
                        for(int leg=0;leg<2;leg++){
                            Vector2 point=n*(centers[i]+(x[leg]+x[leg+1])*.5f)+side*((y[leg]+y[leg+1])*.5f);
                            Assert.IsTrue(Matches(At(point)),$"Wrong outgoing leg {leg}, face {i}, age {age}, pixel {At(point)}");
                        }
                        Assert.IsTrue(Matches(At(n*(centers[i]+x.y)+side*y.y)));
                        if(age>0)Assert.IsFalse(Entry(At(n))||Aqua(At(n)),"A stationary cross ring remained under the moving pieces");
                        if(age>.05f){
                            Vector2 ToBoard(float radial,float tangent)=>n*(centers[i]+radial)+side*tangent;
                            Vector2 a=new Vector2(x.x,y.x),bend=new Vector2(x.y,y.y),end=new Vector2(x.z,y.z);
                            Vector2 mid=(bend+end)*.5f,outerNormal=new Vector2(end.y-bend.y,bend.x-end.x).normalized;
                            Color Sample(Vector2 local)=>At(ToBoard(local.x,local.y));
                            Assert.IsTrue(Aqua(Sample(Vector2.Lerp(a,bend,.075f)))&&Aqua(Sample(Vector2.Lerp(end,bend,.025f))),"The stroke stopped short of a lane edge");
                            Assert.IsTrue(Aqua(Sample(mid+outerNormal*(.13f/1.34f*1.11f))),"The solid front did not thicken");
                            Color head=Sample(mid),near=Sample(mid*nearScale-Vector2.right*nearLag[i]),far=Sample(mid*farScale-Vector2.right*farLag[i]);
                            Assert.That(near.g,Is.InRange(.24f,.35f),"Missing first echo");
                            Assert.That(far.g,Is.InRange(.09f,.17f),"Missing second echo");
                            Assert.That(near.r/near.g,Is.EqualTo(head.r/head.g).Within(.06f),"Echo hue differs from front");
                            Assert.Less(Sample(mid-Vector2.right*(nearLag[i]+farLag[i])*.5f).maxColorComponent,.05f,"Space between echoes was filled");
                            Assert.Less(Sample(mid+outerNormal*(.13f/1.34f*1.70f)).maxColorComponent,.05f,"Echo leaked ahead");
                        }
                        n=side;
                    }
                }
            }finally{
                RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(pixels);Object.DestroyImmediate(material);
            }
        }

        [TestCase(0f)]
        [TestCase(37f)]
        [TestCase(82f)]
        public void FlameLaserSqueezesAboutItsMuzzleAndSpendsTheWholeChargedRing(float degrees)
        {
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)Assert.Ignore("GPU required.");
            var shader=Resources.Load<Shader>("CursorDash/FeverWorld");
            Assert.IsNotNull(shader);
            var mat=new Material(shader);
            const int size=512;
            var target=RenderTexture.GetTemporary(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var pixels=new Texture2D(size,size,TextureFormat.RGBA32,false,true);
            var previous=RenderTexture.active;
            try{
                const float radius=.18f,halfSquare=1.34f,halfStroke=.13f;
                float angle=degrees*Mathf.Deg2Rad,midEdge=radius*halfSquare/Mathf.Sqrt(2);
                Vector2 forward=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)),side=new Vector2(-forward.y,forward.x);
                mat.SetVector("_FeverCenterAspect",new Vector4(.5f,.5f,1,1));
                mat.SetFloat("_CoreRadius",radius);
                mat.SetVector("_Squares",new Vector4(angle-Mathf.PI*.25f,1,0,0));
                mat.SetVector("_SquareShape",new Vector4(halfSquare,halfStroke,1,1));
                mat.SetColor("_FlameEmission",new Color32(132,233,234,255));
                void Render(float kick,float charge,float spent,float flash=0){
                    mat.SetVector("_FlameMotion",new Vector4(kick,0,0,0));
                    mat.SetVector("_LaserRail",new Vector4(0,charge,spent,flash));
                    Graphics.Blit(Texture2D.blackTexture,target,mat);
                    RenderTexture.active=target;
                    pixels.ReadPixels(new Rect(0,0,size,size),0,0);
                }
                Color At(Vector2 offset){
                    Vector2 uv=Vector2.one*.5f+offset;
                    return pixels.GetPixel((int)(uv.x*size),(int)(uv.y*size));
                }
                bool Aqua(Color color)=>color.g>.8f&&color.b>.8f&&color.r>.4f&&color.r<.63f;
                for(int step=0;step<=6;step++){
                    Render(0,Mathf.Min(step,4)*.25f,step==5?.5f:step==6?1f:0);
                    for(int edge=0;edge<4;edge++){
                        Vector2 middle=midEdge*((edge<2?-forward:forward)+(edge%2==0?side:-side));
                        Color ink=At(middle);
                        if(step==6||step==5&&edge<2)Assert.Less(ink.maxColorComponent,.12f,$"Spent frame remained on edge {edge}");
                        else if(edge<step)Assert.IsTrue(Aqua(ink),$"Missing aqua edge {edge}, step {step}");
                        else Assert.IsTrue(ink.r>.80f&&ink.g<.35f,$"Missing red edge {edge}, step {step}");
                        if(step==4){
                            Vector2 nearEdge=middle.normalized*(radius*halfStroke*.85f);
                            Assert.IsTrue(Aqua(At(middle+nearEdge))&&Aqua(At(middle-nearEdge)),$"Dark outline on charged edge {edge}");
                        }
                    }
                }
                Render(1,1,0);
                Vector2 muzzle=forward*(2*midEdge);
                Assert.IsTrue(Aqua(At(muzzle)),"Charge moved the firing corner");
                Assert.IsTrue(Aqua(At(-muzzle*.78f)),"Rear corner did not squeeze toward the muzzle");
                Assert.Less(At(-muzzle).maxColorComponent,.12f,"The unsqueezed rear frame remained visible");

                var math=System.AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("FlameCombatMath")).First(t=>t!=null);
                float Cue(string name,float beat)=>(float)math.GetMethod(name).Invoke(null,new object[]{beat/4});
                float corner=2*midEdge;
                for(int edge=0;edge<4;edge++){
                    float finish=edge==3?4f:1.5f+edge,duration=edge<2?.5f:.3125f;
                    Vector2 sideCorner=(edge%2==0?side:-side)*corner;
                    Vector2 from=edge<2?-muzzle:sideCorner,to=edge<2?sideCorner:muzzle;
                    foreach(float fraction in new[]{.25f,.5f,.75f}){
                        float beat=finish-(1-fraction)*duration,kick=Cue("LaserChargeKick",beat);
                        Render(kick,Cue("LaserRailCharge",beat),0,Cue("LaserWarningPulse",beat));
                        Vector2 Position(float position){
                            Vector2 p=Vector2.Lerp(from,to,position);
                            float x=corner+(Vector2.Dot(p,forward)-corner)*(1-.11f*kick);
                            float y=Vector2.Dot(p,side)*(1+.065f*kick);
                            return forward*x+side*y;
                        }
                        Vector2 tangent=(Position(1)-Position(0)).normalized,normal=new Vector2(-tangent.y,tangent.x);
                        foreach(float across in new[]{-.72f,0,.72f}){
                            Vector2 boundary=Position(fraction)+normal*(across*radius*halfStroke);
                            Assert.IsTrue(Aqua(At(boundary-tangent*.006f)),$"Fill lagged on side {edge} at {fraction}, across {across}");
                            var ahead=At(boundary+tangent*.006f);
                            Assert.IsTrue(ahead.r>.8f&&ahead.g<.35f,$"Fill led on side {edge} at {fraction}, across {across}");
                        }
                    }
                }
            }finally{
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(pixels);
                Object.DestroyImmediate(mat);
            }
        }

        [TestCase(.82f, .12f, -.10f)]
        [TestCase(1.12f, -.08f, .13f)]
        public void FlameCoreKeepsItsWarmColorDuringRailChargeAndDischarge(float bodyScale, float shiftX, float shiftY)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("GPU required.");
            var shader = Resources.Load<Shader>("CursorDash/FeverWorld");
            Assert.IsNotNull(shader);
            var material = new Material(shader);
            const int size = 384;
            const float radius = .16f, aspect = 1.25f, pulse = .08f;
            var target = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var pixels = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            var previous = RenderTexture.active;
            try
            {
                material.SetVector("_FeverCenterAspect", new Vector4(.46f, .52f, aspect, 1));
                material.SetVector("_NexusFx", new Vector4(shiftX, shiftY, pulse, 0));
                material.SetFloat("_HeatFlame", 1);
                material.SetFloat("_CoreVisible", 1);
                material.SetFloat("_CoreRadius", radius);
                material.SetFloat("_VisualBodyScale", bodyScale);
                material.SetColor("_FlameEmission", new Color32(132, 233, 234, 255));
                material.SetVector("_SquareShape", new Vector4(1.34f, .13f, 1, 1));
                material.SetVector("_Squares", new Vector4(.3f, 1, 0, 0));
                void Render(float charge, float spent)
                {
                    material.SetVector("_LaserRail", new Vector4(0, charge, spent, 1));
                    material.SetVector("_FlameMotion", new Vector4(.8f, 0, 0, 0));
                    Graphics.Blit(Texture2D.blackTexture, target, material);
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                }
                Vector2 center = new Vector2(.46f + shiftX * radius / aspect, .52f + shiftY * radius);
                Color Sample(Vector2 direction, float fraction)
                {
                    Vector2 offset = direction * (radius * bodyScale * (1 + pulse) * fraction);
                    var uv = center + new Vector2(offset.x / aspect, offset.y);
                    return pixels.GetPixel((int)(uv.x * size), (int)(uv.y * size));
                }
                Render(0, 0);
                var ember = Sample(Vector2.zero, 0);
                Assert.Greater(ember.r - ember.b, .35f);
                foreach (var phase in new[] { new Vector2(.25f, 0), new Vector2(.75f, 0), new Vector2(1, 0), new Vector2(1, .5f) })
                {
                    Render(phase.x, phase.y);
                    Assert.AreEqual(ember, Sample(Vector2.zero, 0));
                    foreach (var direction in new[] { Vector2.right, Vector2.up, Vector2.left, Vector2.down })
                        Assert.AreEqual(ember, Sample(direction, .80f));
                }
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(pixels);
                Object.DestroyImmediate(material);
            }
        }

        [TestCase(0f, 1)]
        [TestCase(37f, 0)]
        public void FlameSquaresPassBehindASolidOrangeCoreWhileItIsSqueezed(float degrees, int combat)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("GPU required.");
            const int size = 256;
            const float radius = .20f;
            var mat = new Material(Resources.Load<Shader>("CursorDash/FeverWorld"));
            var target = RenderTexture.GetTemporary(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var pixels = new Texture2D(size,size,TextureFormat.RGBA32,false,true);
            var previous = RenderTexture.active;
            try {
                mat.SetVector("_FeverCenterAspect",new Vector4(.5f,.5f,1,1));
                mat.SetFloat("_CoreRadius",radius); mat.SetFloat("_CoreVisible",1); mat.SetFloat("_VisualBodyScale",1);
                mat.SetColor("_CoreTint",new Color(.04f,.70f,.90f));
                mat.SetVector("_SquareShape",new Vector4(1.34f,.13f,1,combat));
                mat.SetFloat("_HeatFlame",1);
                Color32[] Frame(float bodyScale, float ringScale) {
                    mat.SetVector("_Squares",new Vector4(degrees*Mathf.Deg2Rad,ringScale,(degrees+42)*Mathf.Deg2Rad,ringScale));
                    mat.SetVector("_NexusFx",new Vector4(0,0,bodyScale-1,0));
                    Graphics.Blit(Texture2D.blackTexture,target,mat); RenderTexture.active=target;
                    pixels.ReadPixels(new Rect(0,0,size,size),0,0);
                    return pixels.GetPixels32();
                }
                int center=size/2*size+size/2;
                Color32 orange=Frame(1,1)[center];
                Assert.Greater(orange.r,orange.g+65);
                Assert.Greater(orange.g,orange.b+25);
                foreach(var pose in new[]{new Vector2(1,1),new Vector2(.95f,.68f),new Vector2(.87f,0)}) {
                    var frame=Frame(pose.x,pose.y);
                    int visibleRing=0;
                    for(int y=0;y<size;y++)for(int x=0;x<size;x++) {
                        Color32 ink=frame[y*size+x];
                        float r=new Vector2((x+.5f)/size-.5f,(y+.5f)/size-.5f).magnitude/radius;
                        if(r<pose.x-.04f&&!ink.Equals(orange))Assert.Fail($"The core lost its orange fill at {x},{y}.");
                        if(r>pose.x+.04f&&ink.r>50&&ink.b<ink.r)visibleRing++;
                    }
                    if(pose.y>0)Assert.Greater(visibleRing,20);
                    else Assert.Zero(visibleRing,"The open space outside the pressed core must clear when the ring goes behind it.");
                }
            } finally {
                RenderTexture.active=previous; RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(pixels); Object.DestroyImmediate(mat);
            }
        }

        [Test] public void BonusVisualUsesSeparateChildAndSurvivesPoolReuse()
        {
            var runtime=System.AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("FeverBonusNode")).First(t=>t!=null);
            var root=new GameObject("Fever composition test"){hideFlags=HideFlags.HideAndDontSave};root.SetActive(false);
            Mesh mesh=null;Material material=null;
            try{
                var sprite=root.AddComponent<SpriteRenderer>();var collider=root.AddComponent<CircleCollider2D>();collider.isTrigger=true;
                var node=root.AddComponent(runtime);
                // EditMode does not depend on automatic Play lifecycle dispatch for the base caches.
                runtime.GetMethod("Awake",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.DeclaredOnly).Invoke(node,null);
                mesh=new Mesh{hideFlags=HideFlags.HideAndDontSave};
                var shader=Shader.Find("Sprites/Default");Assert.IsNotNull(shader);
                material=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
                Assert.DoesNotThrow(()=>runtime.GetMethod("Bind").Invoke(node,new object[]{null,mesh,material}));
                Assert.IsNull(root.GetComponent<MeshFilter>());Assert.IsNull(root.GetComponent<MeshRenderer>());
                var filter=root.GetComponentInChildren<MeshFilter>(true);Assert.IsNotNull(filter);Assert.AreNotSame(root,filter.gameObject);
                var view=filter.GetComponent<MeshRenderer>();Assert.IsNotNull(view);
                Assert.AreSame(mesh,filter.sharedMesh);Assert.AreSame(material,view.sharedMaterial);Assert.AreEqual(22,view.sortingOrder);
                Assert.AreSame(root.transform,filter.transform.parent);Assert.AreEqual(Vector3.zero,filter.transform.localPosition);
                Assert.AreEqual(Quaternion.identity,filter.transform.localRotation);Assert.AreEqual(Vector3.one,filter.transform.localScale);
                for(int cycle=1;cycle<=2;cycle++){
                    runtime.GetMethod("Spawn").Invoke(node,new object[]{new Vector2(1,2),.2f,2.8f,.3f});
                    Assert.AreEqual((ulong)cycle,runtime.GetProperty("ExecutionId").GetValue(node));
                    Assert.IsTrue(root.activeSelf&&view.gameObject.activeInHierarchy&&collider.enabled);
                    Assert.AreEqual(Color.clear,sprite.color);Assert.AreEqual(new Vector3(1,2,0),root.transform.position);
                    Assert.AreEqual(Vector3.one*.14f,root.transform.localScale);
                    runtime.GetMethod("ResetObject").Invoke(node,null);
                    Assert.IsFalse(root.activeSelf);Assert.AreEqual("Inactive",runtime.GetProperty("Phase").GetValue(node).ToString());
                    Assert.AreSame(view,root.GetComponentInChildren<MeshRenderer>(true));Assert.AreEqual(1,root.transform.childCount);
                }
            }finally{
                Object.DestroyImmediate(root);if(mesh!=null)Object.DestroyImmediate(mesh);if(material!=null)Object.DestroyImmediate(material);
            }
        }
    }
}
