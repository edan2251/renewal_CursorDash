using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CursorDashTests
{
    // Isolated edit-mode objects using the real cursor sprite, ribbon and combat queries.
    public sealed class CursorDashLaserDefenseTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        private Scene preview;
        private GameObject head;
        private BoxCollider2D box;
        private SpriteRenderer sprite;
        private Component trail;

        private static Type Runtime(string name) =>
            AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static void Set(object owner, string name, object value) => owner.GetType().GetField(name, Instance).SetValue(owner, value);
        private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Instance).GetValue(owner);
        private static object Call(object owner, string name, params object[] args) => owner.GetType().GetMethod(name, Instance).Invoke(owner, args);

        private GameObject Item(string name)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, preview);
            return go;
        }

        [SetUp] public void SetUp()
        {
            preview = EditorSceneManager.NewPreviewScene();
            head = Item("cursor");
            head.transform.localScale = Vector3.one * .5f;
            box = head.AddComponent<BoxCollider2D>();
            box.size = Vector2.one * .75f;
            var player = head.AddComponent(Runtime("PlayerCharacterController"));
            var child = Item("CursorVisual");
            child.transform.SetParent(head.transform, false);
            child.transform.localScale = Vector3.one * .5f;
            sprite = child.AddComponent<SpriteRenderer>();
            sprite.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Player/cursor.png");
            Assert.IsNotNull(sprite.sprite);
            Set(player, "cursorVisual", sprite);
            head.AddComponent<TrailRenderer>();
            trail = head.AddComponent(Runtime("PlayerCharacterAfterImage"));
            Set(trail, "trailCollisions", Item("trail pool"));
            var singleton = trail.GetType().GetProperty("instance");
            object previous = singleton.GetValue(null);
            try { Call(trail, "Awake"); }
            finally { singleton.SetValue(null, previous); }
        }

        [TearDown] public void TearDown() => EditorSceneManager.ClosePreviewScene(preview);

        private Vector2 World(float x, float y) =>
            sprite.transform.TransformPoint(new Vector2(sprite.flipX ? -x : x, sprite.flipY ? -y : y));

        private bool Hex(Vector2 start, Vector2 end, float radius, out Vector2 point)
        {
            object[] args = { start, end, radius, Vector2.zero };
            bool hit = (bool)Call(trail, "TryBlockBeam", args);
            point = (Vector2)args[3];
            return hit;
        }

        private object Flame(Vector2 start, Vector2 end, float headRadius, float beamWidth, out bool guarded)
        {
            object[] args = { box, trail, start, end, headRadius, beamWidth, false };
            object contact = Runtime("CursorDashFlameCombat").GetMethod("FirstLaserContact", Static).Invoke(null, args);
            guarded = (bool)args[6];
            return contact;
        }

        [TestCase(0, false, false)]
        [TestCase(90, true, false)]
        [TestCase(-39, false, true)]
        [TestCase(173, true, true)]
        public void OnlyTheVisibleRearParriesFromTheNotchOutToBothWings(float rotation, bool flipX, bool flipY)
        {
            head.transform.SetPositionAndRotation(new Vector3(1.7f, -.36f, 0), Quaternion.Euler(0, 0, rotation));
            sprite.flipX = flipX;
            sprite.flipY = flipY;
            Vector2 center = World(0, 0);
            foreach (float side in new[] { -1.5f, 0, 1.5f })
            {
                Vector2 start = World(side, -3);
                var contact = Flame(start, center, .06f, .12f, out bool guarded);
                Assert.IsTrue(guarded, "A rear approach should parry even with an empty movement history.");
                Assert.IsTrue(Hex(start, center, .06f, out var hex));
                Assert.That(Vector2.Distance(hex, Field<Vector2>(contact, "surface")), Is.LessThan(.0001f));
                Assert.Greater(Field<float>(contact, "along"), 0);
            }
            foreach (float x in new[] { -.45f, .04f, .50f })
            {
                Assert.IsTrue(Hex(World(x, -2), World(x, -.1f), .005f, out var hit));
                float surfaceY = sprite.transform.InverseTransformPoint(hit).y * (flipY ? -1 : 1);
                Assert.That(surfaceY, Is.InRange(-.62f, -.30f));
            }
            foreach (var start in new[] { World(0, 3), World(3, 0), World(-3, .7f) })
            {
                var contact = Flame(start, center, .06f, .12f, out bool guarded);
                Assert.IsFalse(guarded);
                Assert.IsTrue(Field<bool>(contact, "hit"), "The nose and flanks still take a direct hit.");
                Assert.IsFalse(Hex(start, center + (center - start), .06f, out _), "A beam through the front cannot parry on its way out.");
            }
            Vector2 rear = World(0, -2);
            var block = Flame(rear, center, .06f, .12f, out _);
            object[] sweep = { box, rear, center, .06f, 0f };
            Assert.IsTrue((bool)Runtime("CursorDashFlameCombat").GetMethod("SweepHead", Static).Invoke(null, sweep));
            Assert.Greater(Field<float>(block, "along"), (float)sweep[4], "Do not kill or parry early on the empty overhang of the head box.");
        }

        [Test] public void TheFadedEndDefendsThroughItsDisplayedWidthAndExpiresWithTheNextRibbon()
        {
            float now = Time.time;
            float created = now - (float)trail.GetType().GetProperty("Lifetime").GetValue(trail) - .01f;
            Vector2 end = new Vector2(2, 1), bend = new Vector2(2, .3f);
            Call(trail, "RecordMovement", end, bend, created);
            Call(trail, "RecordMovement", bend, Vector2.right, created);
            Call(trail, "RecordMovement", Vector2.right, Vector2.zero, created);
            var ribbon = (LineRenderer)trail.GetType().GetProperty("DisplayRenderer").GetValue(trail);
            ribbon.startWidth = ribbon.endWidth = .18f;
            Call(trail, "DrawMovementPath", Vector2.zero, created + .005f);
            Assert.That((Vector2)ribbon.GetPosition(ribbon.positionCount - 1), Is.EqualTo(end));
            Vector2 start = end + Vector2.right * .35f, graze = end + Vector2.right * .085f;
            Assert.IsTrue(Hex(start, graze, .005f, out _));
            var block = Flame(start, graze, .005f, .01f, out bool guarded);
            Assert.IsTrue(guarded && Field<bool>(block, "hit"), "The sample expired this tick but the player still sees it.");
            Assert.IsFalse(Hex(start, end + Vector2.right * .12f, .005f, out _));
            Call(trail, "DrawMovementPath", Vector2.zero, now);
            Assert.IsFalse(Hex(start, graze, .005f, out _));
            Assert.IsFalse(Field<bool>(Flame(start, graze, .005f, .01f, out _), "hit"));

            Call(trail, "RecordMovement", end, Vector2.zero, now);
            Assert.IsTrue(Hex(start, graze, .005f, out _));
            Call(trail, "ClearTrail");
            Assert.IsFalse(Hex(start, graze, .005f, out _));
        }

        [Test] public void AFrontFacingCursorCanStillParryWithAnEarlierCurveButNotWithATrailBehindIt()
        {
            Vector2 start = Vector2.up * 2;
            Call(trail, "RecordMovement", new Vector2(-1, 1), new Vector2(1, 1), Time.time);
            Call(trail, "RecordMovement", new Vector2(1, 1), Vector2.zero, Time.time);
            var first = Flame(start, Vector2.zero, .06f, .12f, out bool guarded);
            Assert.IsTrue(guarded);
            Assert.Greater(Field<Vector2>(first, "surface").y, .9f);
            Call(trail, "ClearTrail");
            Call(trail, "RecordMovement", Vector2.down, Vector2.zero, Time.time);
            Assert.IsTrue(Field<bool>(Flame(start, Vector2.zero, .06f, .12f, out guarded), "hit"));
            Assert.IsFalse(guarded);
        }

        [TestCase(.06f, true)]
        [TestCase(.085f, true)]
        [TestCase(.15f, false)]
        public void AnAimedBeamGrazingOnlyTheLastFadedPointResolvesBeforeTheHead(float offset, bool expectedGuard)
        {
            Vector2 start = Vector2.up * 3, target = Vector2.zero;
            Vector2 end = new Vector2(offset, 1.4f), corner = new Vector2(1.2f, .8f);
            Call(trail, "RecordMovement", end, corner, Time.time);
            Call(trail, "RecordMovement", corner, Vector2.right, Time.time);
            Call(trail, "RecordMovement", Vector2.right, target, Time.time);
            Call(trail, "DrawMovementPath", target, Time.time);
            // With a .12-wide beam and a .0675-wide ribbon the last point reaches .09375 off axis.
            var contact = Flame(start, target, .04f, .12f, out bool guarded);
            Assert.AreEqual(expectedGuard, guarded);
            Assert.IsTrue(Field<bool>(contact, "hit"));
            float contactY = Field<Vector2>(contact, "surface").y;
            if (guarded) Assert.That(contactY, Is.InRange(1.36f, 1.44f));
            else Assert.Less(contactY, .3f);
            Assert.AreEqual(expectedGuard, Hex(start, Vector2.up * .5f, .06f, out _));
        }

        private void WithFlameCombat(float beat, Action<Component, object> check)
        {
            var host = Item("combat clock");
            host.SetActive(false);
            var stage = host.AddComponent(Runtime("StageManager"));
            var fever = host.AddComponent(Runtime("CursorDashFever"));
            var combat = host.AddComponent(Runtime("CursorDashFlameCombat"));
            var overdrive = Activator.CreateInstance(Runtime("CursorDashOverdrive"), new object[] { fever, stage });
            fever.GetType().GetProperty("Overdrive").SetValue(fever, overdrive);
            fever.GetType().GetProperty("Flame").SetValue(fever, combat);
            fever.GetType().GetProperty("Model").SetValue(fever, Activator.CreateInstance(Runtime("FeverState"), new object[] { null }));
            var state = combat.GetType().GetProperty("Current");
            state.SetValue(combat, Enum.Parse(state.PropertyType, "Running"));
            Set(overdrive, "squaresAge", 3f);
            Set(stage, "nexusRadius", .4f);
            Set(combat, "stage", stage);
            Set(combat, "fever", fever);
            var settings = Activator.CreateInstance(Runtime("FlameCombatSettings"));
            Set(settings, "beatSeconds", beat);
            Set(combat, "settings", settings);
            head.transform.position = Vector2.right * 3;
            var player = head.GetComponent(Runtime("PlayerCharacterController"));
            var silentGame = host.AddComponent(Runtime("GameManager"));
            var playerCache = player.GetType().BaseType.GetField("cachedInstance", Static);
            var gameCache = silentGame.GetType().BaseType.GetField("persistentInstance", Static);
            object previousPlayer = playerCache.GetValue(null), previousGame = gameCache.GetValue(null);
            try
            {
                playerCache.SetValue(null, player);
                gameCache.SetValue(null, silentGame);
                check(combat, overdrive);
            }
            finally
            {
                playerCache.SetValue(null, previousPlayer);
                gameCache.SetValue(null, previousGame);
            }
        }

        private static T Property<T>(object owner,string name) =>
            (T)owner.GetType().GetProperty(name,Instance).GetValue(owner);

        private static void EnableFlameRound(Component combat)
        {
            var stage=Field<Component>(combat,"stage");
            var fever=Field<Component>(combat,"fever");
            Set(fever,"stage",stage);
            Set(stage,"boundaryReady",true);
            Set(stage,"scoreManager",stage.gameObject.AddComponent(Runtime("ScoreManager")));
            var model=Property<object>(fever,"Model");
            model.GetType().GetProperty("Overdriven").SetValue(model,true);
            Set(Field<object>(combat,"settings"),"dotInterval",9999f);
            Call(combat,"StartRunning");
        }

        [Test]
        public void OnlyCollectedFlameDotsUnlockPatternsAfterTheCurrentAttack()
        {
            WithFlameCombat(.48f,(combat,drive)=>{
                EnableFlameRound(combat);
                var model=Property<object>(Field<object>(combat,"fever"),"Model");
                model.GetType().GetProperty("Multiplier").SetValue(model,4);
                var dots=(IList)Field<object>(combat,"dots");
                var breaks=(IList)Field<object>(combat,"dotBreaks");
                var dotType=combat.GetType().GetNestedType("Dot",BindingFlags.NonPublic);
                void Dot(Vector2 point,float age){
                    object dot=Activator.CreateInstance(dotType);
                    Set(dot,"position",point);Set(dot,"age",age);dots.Add(dot);
                }
                var count=combat.GetType().GetProperty("DotsCollected");
                try {
                    Set(combat,"clock",1000f);
                    for(int i=0;i<4;i++) Call(Field<Component>(combat,"fever"),"AwardFlameDefense",2);
                    Dot(Vector2.zero,10f);Call(combat,"AdvanceDots",.1f);
                    Assert.AreEqual(0,dots.Count);
                    Assert.AreEqual(0,Property<int>(combat,"Tier"));
                    Assert.AreEqual("32",Property<string>(model,"PointsText"));
                    Set(combat,"clock",0f);
                    count.SetValue(combat,7);
                    Call(combat,"Advance",1f);
                    float crossAt=Property<float>(combat,"ZoneLaunchClock");
                    Dot((Vector2)head.transform.position,0f);
                    var player=head.GetComponent(Runtime("PlayerCharacterController"));
                    for(int pass=0;pass<2;pass++)
                        Call(combat,"SweepDots",player,Vector2.right*2,Vector2.right*3);
                    Assert.AreEqual(8,count.GetValue(combat));
                    Assert.AreEqual("36",Property<string>(model,"PointsText"));
                    Assert.AreEqual(1,Property<int>(combat,"Tier"));
                    Assert.AreEqual(0,Field<int>(combat,"patternTier"));
                    Assert.AreEqual("Cross",Field<object>(combat,"pattern").ToString());
                    Call(combat,"Advance",0f);
                    Assert.AreEqual(crossAt,Property<float>(combat,"ZoneLaunchClock"));
                    foreach(int n in new[]{15,16,23,24,999}){
                        count.SetValue(combat,n);
                        Assert.AreEqual(Math.Min(3,n/8),Property<int>(combat,"Tier"));
                    }
                } finally {
                    foreach(Component burst in breaks){
                        SceneManager.MoveGameObjectToScene(burst.gameObject,preview);
                        foreach(string name in new[]{"mesh","material"}){
                            var asset=Field<UnityEngine.Object>(burst,name);
                            Set(burst,name,null);UnityEngine.Object.DestroyImmediate(asset);
                        }
                        UnityEngine.Object.DestroyImmediate(burst.gameObject);
                    }
                    breaks.Clear();Call(combat,"ResetCombat");
                }
                Assert.AreEqual(0,count.GetValue(combat));
                Assert.AreEqual(0,Property<int>(combat,"Tier"));
            });
        }

        [Test]
        public void EachUnlockAddsJustOnePatternAndDealsTheWholeBag()
        {
            var bag=Activator.CreateInstance(Runtime("FlamePatternBag"),true);
            var names=new[]{"Cross","Laser","DoubleLaser","Staggered","Simultaneous"};
            Assert.AreEqual("Cross",Call(bag,"Next",0).ToString());
            string last=Call(bag,"Next",0).ToString();
            Assert.AreEqual("Laser",last);
            for(int tier=0;tier<=3;tier++){
                for(int round=0;round<5;round++){
                    var seen=new List<string>();
                    for(int index=0;index<tier+2;index++){
                        string next=Call(bag,"Next",tier).ToString();
                        if(tier>0&&round==0&&index==0)Assert.AreEqual(names[tier+1],next);
                        Assert.AreNotEqual(last,next);
                        seen.Add(next);last=next;
                    }
                    CollectionAssert.AreEquivalent(names.Take(tier+2),seen);
                }
            }
            Call(bag,"Reset");
            Assert.AreEqual("Cross",Call(bag,"Next",0).ToString());
        }

        [TestCase(.48f,4,30)]
        [TestCase(.48f,4,120)]
        [TestCase(.30f,7,60)]
        public void FullCombatDealsAllPatternsWithIndependentWarningsAndOneRewardPerBeam(float beat,int chargeBeats,int fps)
        {
            WithFlameCombat(beat,(combat,drive)=>{
                EnableFlameRound(combat);
                Set(Field<object>(combat,"settings"),"laserWarningBeats",chargeBeats);
                combat.GetType().GetProperty("DotsCollected").SetValue(combat,24);
                var patterns=new List<string>();
                var fires=new List<float>();
                int finished=0,priorGuards=0,priorCrosses=0;
                float crossAt=-1,redReady=0,angle=45;
                float dt=1f/fps;
                for(int frame=0;finished<12&&frame<fps*160;frame++){
                    string before=Field<object>(combat,"pattern")?.ToString();
                    string zone=Field<object>(combat,"zonePhase").ToString(),laser=Field<object>(combat,"laserPhase").ToString();
                    if(zone!="Idle")angle=Property<float>(combat,"ZoneRingAngle")*Mathf.Rad2Deg+45;
                    var outward=Quaternion.Euler(0,0,angle)*Vector3.right;
                    head.transform.SetPositionAndRotation(outward*3,Quaternion.Euler(0,0,angle-90));
                    Set(drive,"squaresAge",3f+frame*dt);
                    Call(combat,"Advance",dt);
                    Assert.IsTrue(Property<bool>(combat,"Running"),"A safe diagonal with the cursor rear toward the beam must survive.");
                    string after=Field<object>(combat,"pattern")?.ToString();
                    if(before==null&&after!=null){
                        patterns.Add(after);fires.Clear();crossAt=-1;redReady=0;
                        Set(Field<object>(combat,"settings"),"minimumRestBeats",after=="Simultaneous"?5:0);
                        priorGuards=Property<int>(combat,"GuardsDefended");
                        priorCrosses=Property<int>(combat,"Attacks");
                    }
                    if(zone=="Idle"&&Field<object>(combat,"zonePhase").ToString()=="Warning")
                        crossAt=Property<float>(combat,"ZoneLaunchClock");
                    if(laser!="Warning"&&Field<object>(combat,"laserPhase").ToString()=="Warning"){
                        float start=Field<float>(combat,"laserChargeClock"),fire=Field<float>(combat,"laserFireClock");
                        Assert.That(fire-start,Is.EqualTo((chargeBeats+.5f)*beat).Within(.00003f));
                        if(fires.Count>0)Assert.GreaterOrEqual(start,redReady);
                        if(after=="DoubleLaser"){
                            float now=Property<float>(combat,"CombatSeconds");
                            foreach(float phase in new[]{.25f,.50f,.75f}){
                                Set(combat,"clock",start+phase*beat);
                                float accent=fires.Count==0&&phase!=.5f?.8f:0;
                                Assert.That(Property<float>(combat,"LaserChargeKick"),Is.EqualTo(accent).Within(.0001f));
                            }
                            Set(combat,"clock",now);
                        }
                        fires.Add(fire);
                    }
                    if(Field<object>(combat,"laserPhase").ToString()=="Blocked")redReady=Property<float>(combat,"RedReadyClock");
                    if(before==null||after!=null)continue;
                    finished++;
                    bool hasCross=before=="Cross"||before=="Staggered"||before=="Simultaneous";
                    int shots=before=="DoubleLaser"?2:before=="Cross"?0:1;
                    Assert.AreEqual(hasCross,crossAt>=0,before);
                    Assert.AreEqual(hasCross?1:0,Property<int>(combat,"Attacks")-priorCrosses,before);
                    Assert.AreEqual(shots,fires.Count,before);
                    Assert.AreEqual(shots,Property<int>(combat,"GuardsDefended")-priorGuards,before);
                    if(before=="Staggered"||before=="Simultaneous")
                        Assert.That(fires[0]-crossAt,Is.EqualTo(before=="Staggered"?2.5f*beat:0).Within(.00003f));
                    if(before=="Simultaneous")
                        Assert.AreEqual(Mathf.CeilToInt(Property<float>(combat,"CombatSeconds")/beat),Field<int>(combat,"nextPatternBeat"));
                }
                Assert.AreEqual(12,finished);
                CollectionAssert.AreEqual(new[]{"Cross","Laser"},patterns.Take(2));
                var five=new[]{"Cross","Laser","DoubleLaser","Staggered","Simultaneous"};
                CollectionAssert.AreEquivalent(five,patterns.Skip(2).Take(5));
                CollectionAssert.AreEquivalent(five,patterns.Skip(7).Take(5));
                for(int i=1;i<patterns.Count;i++)Assert.AreNotEqual(patterns[i-1],patterns[i]);
            });
        }

        [TestCase(true,30)]
        [TestCase(false,60)]
        public void EitherLethalHitDuringSimultaneousFireFinishesTheCrossAndOneDeath(bool onCross,int fps)
        {
            WithFlameCombat(.48f,(combat,drive)=>{
                EnableFlameRound(combat);
                Set(combat,"pattern",Enum.Parse(Runtime("FlameAttackPattern"),"Simultaneous"));
                Call(combat,"SchedulePattern",0,true,true);
                try {
                    for(int frame=0;frame<fps*4&&Property<bool>(combat,"Running");frame++){
                        float angle=Property<float>(combat,"ZoneRingAngle")*Mathf.Rad2Deg+(onCross?0:45);
                        var outward=Quaternion.Euler(0,0,angle)*Vector3.right;
                        head.transform.SetPositionAndRotation(outward*2.6f,Quaternion.Euler(0,0,angle+90));
                        Call(combat,"Advance",1f/fps);
                    }
                    Assert.AreEqual(onCross?"Zone":"Laser",Property<object>(combat,"LastCause").ToString());
                    Assert.IsTrue(Property<bool>(combat,"DeathBeamVisible"));
                    Assert.IsTrue(Property<bool>(combat,"DeathCrossReleased"));
                    Assert.IsTrue(Property<bool>(combat,"ZoneReleasing"));
                    Assert.AreEqual(0,Property<int>(combat,"GuardsDefended"));
                    Assert.AreEqual(1,Property<int>(combat,"Attacks"));
                    for(int i=0;i<8;i++)Call(combat,"AdvanceDeath",.02f);
                    Assert.IsFalse(Property<bool>(combat,"ZoneReleasing"));
                    Assert.IsTrue(Property<bool>(combat,"Dying"));
                } finally {Call(combat,"ResetCombat");Call(drive,"Dispose");}
            });
        }

        private void WithFlameDeath(string cause, bool hasCursorMesh, Action<Component, object> check, Camera board = null, Vector2? hit = null, bool onHeartbeat = false)
        {
            WithFlameCombat(.48f, (combat, overdrive) =>
            {
                var stage = Field<Component>(combat, "stage");
                if (board != null) {
                    var view = stage.gameObject.AddComponent(Runtime("NexusGameboardPresentation"));
                    Set(view, "boardCamera", board);
                    Set(stage, "nexusPresentation", view);
                    stage.GetType().GetProperty("Fever").SetValue(stage, Field<Component>(combat, "fever"));
                }
                if (hit.HasValue) head.transform.position = hit.Value;
                // Observe the exact handoff to FlameDeath without starting a round, recording a score or opening result UI.
                Set(stage, "state", Enum.Parse(stage.GetType().GetField("state", Instance).FieldType, "Main"));
                var material = hasCursorMesh ? new Material(Shader.Find("Sprites/Default")) : null;
                var trailInstance = trail.GetType().GetProperty("instance");
                object priorTrail = trailInstance.GetValue(null);
                try
                {
                    trailInstance.SetValue(null, trail);
                    Set(combat, "material", material);
                    Set(combat, "beamDirection", Vector2.right);
                    if (onHeartbeat) {
                        Set(overdrive, "flameAge", 1f);
                        Set(overdrive, "burstAge", .50f);
                    }
                    if (cause == "Zone") {
                        Set(combat, "zoneBeat", .48f);
                        Set(combat, "zoneLaunchBeat", 4);
                        Set(combat, "clock", 4 * .48f);
                        Set(combat, "zonePhase", Enum.Parse(combat.GetType().GetField("zonePhase", Instance).FieldType, "Releasing"));
                    }
                    Call(combat, "BeginDeath", (Vector2)head.transform.position,
                        Enum.Parse(combat.GetType().GetProperty("LastCause").PropertyType, cause));
                    Assert.IsTrue(sprite.forceRenderingOff);
                    Set(combat, "impactFrame", -1);
                    check(combat, overdrive);
                }
                finally
                {
                    Call(combat, "ResetCombat");
                    Call(overdrive, "Dispose");
                    Set(combat, "material", null);
                    if (material != null) UnityEngine.Object.DestroyImmediate(material);
                    trailInstance.SetValue(null, priorTrail);
                }
            });
        }

        private static void AdvanceDeathTo(Component combat, float elapsed, float maxStep)
        {
            float remaining;
            while ((remaining = elapsed - Field<float>(combat, "deathAge")) > .000001f)
                Call(combat, "AdvanceDeath", Mathf.Min(remaining, maxStep));
        }

        [TestCase("Laser", .016f)]
        [TestCase("Zone", .05f)]
        public void BrokenCursorAndItsTwoSparkWavesShareTheShortSlowMotion(string cause, float frame)
        {
            WithFlameDeath(cause, true, (combat, overdrive) =>
            {
                var shards = Field<object>(combat, "cursorBreak");
                var mesh = Field<Mesh>(shards, "mesh");
                object sparks = overdrive.GetType().GetProperty("CursorSparks", Instance).GetValue(overdrive);
                var reference = Activator.CreateInstance(shards.GetType(), Instance, null, new object[] {
                    sprite, Field<Material>(combat, "material"), 0, Vector2.zero, Vector2.right, Field<float>(shards, "gain")
                }, null);
                void Pose(float elapsed, float expectedAge)
                {
                    AdvanceDeathTo(combat, elapsed, frame);
                    Call(reference, "Advance", expectedAge, null);
                    var expected = Field<Mesh>(reference, "mesh");
                    var vertices = expected.vertices;
                    Assert.That(mesh.vertices.Select((v, i) => Vector3.Distance(v, vertices[i])).Max(), Is.LessThan(.00001f));
                    CollectionAssert.AreEqual(expected.colors32, mesh.colors32);
                }
                var particles = new ParticleSystem.Particle[64];
                try
                {
                    Pose(.04f, .04f);
                    var system = Field<ParticleSystem>(sparks, "system");
                    Assert.IsFalse(system.isPlaying, "Native playback must not add a second tick to cursor sparks.");
                    var ignition = overdrive.GetType().GetProperty("Embers").GetValue(overdrive);
                    Call(ignition, "Explode", Vector2.zero, .4f, 1);
                    var ignitionSystem = Field<ParticleSystem>(ignition, "system");
                    Assert.AreNotSame(ignitionSystem, system);
                    Assert.AreEqual(12, system.GetParticles(particles));
                    var first = particles[0];
                    Pose(.14f, .07f);
                    Assert.AreEqual(12, system.GetParticles(particles));
                    var moved = particles.Take(12).Single(p => p.randomSeed == first.randomSeed);
                    Assert.That(first.remainingLifetime - moved.remainingLifetime, Is.EqualTo(.03f).Within(.0001f));
                    Assert.That(Vector3.Distance(moved.position, first.position + .03f * first.velocity), Is.LessThan(.0002f));
                    Pose(.18f, .082f);
                    Assert.IsTrue(ignitionSystem.isPlaying);
                    Assert.AreEqual(1f, ignitionSystem.main.simulationSpeed);
                    Assert.AreEqual(24, system.GetParticles(particles));
                    Assert.That(particles.Take(24).Min(p => p.startLifetime - p.remainingLifetime), Is.EqualTo(.007f).Within(.0001f),
                        "A frame crossing the second emission must advance the new sparks only for the rest of that frame.");
                    var atRecovery = particles[0];
                    Pose(.24f, .142f);
                    Assert.AreEqual(24, system.GetParticles(particles));
                    moved = particles.Take(24).Single(p => p.randomSeed == atRecovery.randomSeed);
                    Assert.That(atRecovery.remainingLifetime - moved.remainingLifetime, Is.EqualTo(.06f).Within(.0001f));
                    Pose(.36f, .262f);
                    Assert.Greater(mesh.colors32.Max(c => c.a), 0);
                    AdvanceDeathTo(combat, .459f, frame);
                    Assert.IsNull(Field<object>(combat, "cursorBreak"));
                    Assert.Zero(system.particleCount);
                }
                finally { Call(reference, "Dispose"); }
            });
        }

        [TestCase("Laser", false)]
        [TestCase("Zone", true)]
        public void DeathBoardFracturesFromThePressedOrangeDiscAtEmptyHp(string cause, bool onHeartbeat)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("GPU required.");
            const int size = 256;
            var board = Item("death board camera").AddComponent<Camera>();
            var world = board.gameObject.AddComponent(Runtime("FeverWorldTransition"));
            var material = new Material(Resources.Load<Shader>("CursorDash/FeverWorld"));
            var source = RenderTexture.GetTemporary(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var target = RenderTexture.GetTemporary(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var image = new Texture2D(size,size,TextureFormat.RGBA32,false,true);
            var previous = RenderTexture.active;
            board.enabled = false; board.orthographic = true; board.orthographicSize = 2; board.aspect = 1;
            board.transform.position = new Vector3(0,0,-10); board.targetTexture = source; board.scene=preview;
            board.clearFlags=CameraClearFlags.SolidColor; board.backgroundColor=Color.black;
            Component fracture=null, fractureOwner=null;
            try {
                WithFlameDeath(cause,true,(combat,overdrive) => {
                    var stage = Field<Component>(combat,"stage");
                    fractureOwner=stage;
                    var fever = Field<Component>(combat,"fever"); Set(fever,"stage",stage);
                    var energy = stage.gameObject.AddComponent(Runtime("NexusEnergy"));
                    Set(stage,"energy",energy); Call(energy,"SetTarget",0f);
                    Set(world,"stage",stage); Set(world,"fever",fever); Set(world,"board",board); Set(world,"material",material);
                    var hits = new Vector4[8];
                    Color32[] Frame() {
                        board.Render();
                        Call(world,"Composite",source,target,hits,hits,hits,0f,false);
                        RenderTexture.active=target; image.ReadPixels(new Rect(0,0,size,size),0,0);
                        return image.GetPixels32();
                    }
                    var timing = Field<object>(combat,"deathTiming");
                    float start=Field<float>(timing,"AbsorbStart"), finish=Field<float>(timing,"AbsorbEnd"), blast=Field<float>(timing,"Blast");
                    int center=(size/2)*size+size/2;
                    var contact=Frame();
                    Assert.Greater(contact[center].r,contact[center].b+60);
                    float initialScale=1+material.GetVector("_NexusFx").z;
                    Assert.That(initialScale,Is.EqualTo(onHeartbeat?.87f:1f).Within(.005f));
                    AdvanceDeathTo(combat,start,.016f); Frame();
                    Assert.That(1+material.GetVector("_NexusFx").z,Is.EqualTo(initialScale).Within(.0001f));
                    AdvanceDeathTo(combat,Mathf.Lerp(start,finish,.72f),.016f);
                    var mid=Frame();
                    Assert.Greater(mid[center].r,mid[center].b+60);
                    Assert.That(1+material.GetVector("_NexusFx").z,Is.InRange(initialScale*.87f+.001f,initialScale-.001f));
                    AdvanceDeathTo(combat,finish+.001f,.016f);
                    var pressed=Frame();
                    float coreRadius=(float)overdrive.GetType().GetProperty("FractureRadius",Instance).GetValue(overdrive);
                    Assert.That(1+material.GetVector("_NexusFx").z,Is.EqualTo(initialScale*.87f).Within(.0001f));
                    Assert.That(coreRadius,Is.EqualTo(.4f*initialScale*.87f).Within(.0001f));
                    var view=Field<Component>(stage,"nexusPresentation");
                    fracture=Item("pressed flame nexus break").AddComponent(Runtime("NexusImpactVfx"));
                    Call(fracture,"InitializeFlameFinal",Vector2.zero,coreRadius,Vector2.left*coreRadius,Vector2.right,view,(Action)null);
                    Set(stage,"finale",fracture);
                    AdvanceDeathTo(combat,blast+.01f,.016f);
                    Set(stage,"state",Enum.Parse(stage.GetType().GetField("state",Instance).FieldType,"Ended"));
                    var full=Frame();
                    Assert.AreEqual(pressed[center],full[center]);
                    int inner=Mathf.FloorToInt(coreRadius*size/4f)-2;
                    for(int y=-inner;y<=inner;y++)for(int x=-inner;x<=inner;x++)
                        if(x*x+y*y<inner*inner)Assert.AreEqual(pressed[center],full[center+y*size+x]);
                    Assert.AreEqual(1f,view.GetType().GetProperty("FinaleScale").GetValue(view),"A second squeeze would shrink the core away from the shard outline.");
                    AdvanceDeathTo(combat,blast+.0165f,.016f);
                    var broken=Frame();
                    Assert.Zero(material.GetFloat("_CoreVisible"));
                    var mesh=fracture.GetComponent<MeshFilter>().sharedMesh;
                    var owners=Field<System.Collections.Generic.List<int>>(fracture,"owners");
                    int bodyCells=(int)fracture.GetType().GetProperty("PieceCount").GetValue(fracture)-24;
                    float outline=mesh.vertices.Where((v,i)=>owners[i]>=0&&owners[i]<bodyCells).Max(v=>v.magnitude);
                    Assert.That(outline,Is.EqualTo(coreRadius).Within(.006f));
                    foreach(var c in mesh.colors.Where(c=>c.a>.5f))Assert.IsTrue(c.r>c.g+.20f&&c.g>c.b+.10f,"A spark or body shard lost the Flame palette at impact.");
                    Assert.Greater(broken.Count(c=>c.r>c.g+35&&c.g>c.b+22),300,"The actual mesh must cover the fractured disc in warm pixels.");
                    AdvanceDeathTo(combat,blast+.12f,.016f); Frame();
                    Color lastInk=pressed[center];
                    Assert.IsTrue(mesh.colors.Where((c,i)=>owners[i]>=0).All(c=>
                        Mathf.Max(Mathf.Abs(c.r-lastInk.r),Mathf.Abs(c.g-lastInk.g),Mathf.Abs(c.b-lastInk.b))<.008f),
                        "After the hot flash, the shards should match the last solid core.");
                    Assert.Zero((float)energy.GetType().GetProperty("DisplayedLevel").GetValue(energy));
                },board,Vector2.right,onHeartbeat);
            } finally {
                if(fractureOwner!=null)Set(fractureOwner,"finale",null);
                ReleaseFractureMesh(fracture);
                Set(world,"material",null); board.targetTexture=null; RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(source); RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(image); UnityEngine.Object.DestroyImmediate(material);
            }
        }

        private static void ReleaseFractureMesh(Component fracture)
        {
            if(fracture==null||fracture.GetComponent<MeshFilter>()==null)return;
            UnityEngine.Object.DestroyImmediate(fracture.GetComponent<MeshFilter>().sharedMesh);
            UnityEngine.Object.DestroyImmediate(fracture.GetComponent<MeshRenderer>().sharedMaterial);
        }

        [Test] public void OrdinaryFinaleStillUsesItsOwnSqueezeAndConfiguredShardColor()
        {
            var view=Item("ordinary nexus").AddComponent(Runtime("NexusGameboardPresentation"));
            var effect=Item("ordinary nexus break").AddComponent(Runtime("NexusImpactVfx"));
            var ink=new Color(.04f,.7f,.9f);
            try {
                var cause=effect.GetType().GetNestedType("Cause");
                Call(effect,"InitializeFinal",Vector2.zero,.4f,Vector2.left*.4f,Vector2.right,ink,view,(Action)null,Enum.Parse(cause,"Circle"));
                Call(effect,"Present",.008f);
                Assert.That((float)view.GetType().GetProperty("FinaleScale").GetValue(view),Is.EqualTo(.935f).Within(.0001f));
                Call(effect,"Present",.12f);
                var visible=effect.GetComponent<MeshFilter>().sharedMesh.colors.Where(c=>c.a>.5f).ToArray();
                Assert.Greater(visible.Length,0);
                Assert.IsTrue(visible.All(c=>Mathf.Abs(c.r-ink.r)<.005f&&Mathf.Abs(c.g-ink.g)<.005f&&Mathf.Abs(c.b-ink.b)<.005f));
            } finally {ReleaseFractureMesh(effect);}
        }

        [TestCase("Zone", 256, 480, 0f, .05f, .9f)]
        [TestCase("Laser", 480, 256, 23f, .53f, .47f)]
        public void FlameFinaleFinishesWithTheLastVisibleBurnEdge(string cause, int width, int height, float tilt, float x, float y)
        {
            var board = Item("death viewport").AddComponent<Camera>();
            var target = RenderTexture.GetTemporary(width, height);
            board.enabled = false; board.orthographic = true; board.orthographicSize = 5;
            board.targetTexture = target; board.aspect = (float)width / height;
            board.transform.SetPositionAndRotation(new Vector3(.4f, -.2f, -10), Quaternion.Euler(0, 0, tilt));
            Vector2 origin = board.ViewportToWorldPoint(new Vector3(x, y, 10));
            try { WithFlameDeath(cause, false, Check, board, origin); }
            finally { board.targetTexture = null; RenderTexture.ReleaseTemporary(target); }

            void Check(Component combat, object overdrive)
            {
                var stage = Field<Component>(combat, "stage");
                var view = Field<Component>(stage, "nexusPresentation");
                var timing = Field<object>(combat, "deathTiming");
                float blast = Field<float>(timing, "Blast"), end = Field<float>(timing, "End");
                float absorb = Field<float>(timing, "AbsorbEnd");
                Assert.That(end - blast, Is.EqualTo(.64f).Within(.0001f));
                Assert.That(blast - absorb, Is.EqualTo(.065f).Within(.0001f));
                Assert.Less(blast, .88f);
                // Independently check all four edges at a higher resolution than the runtime measurement.
                float last = 0, lip = .025f + 20f / height;
                void Edge(float u, float v) {
                    Vector2 p = (Vector2)board.ViewportToWorldPoint(new Vector3(u, v, 10)) - origin;
                    float a = Mathf.Atan2(p.y, p.x);
                    last = Mathf.Max(last, (p.magnitude + lip) / (1 + .07f * Mathf.Sin(5*a + 1.3f) + .04f * Mathf.Sin(11*a - .7f)));
                }
                for (int i = 0; i <= 512; i++) {
                    float t = i / 512f; Edge(0,t); Edge(1,t); Edge(t,0); Edge(t,1);
                }
                Assert.That((float)Call(timing, "BurnRadius", end), Is.EqualTo(last).Within(.006f));
                Assert.Less((float)Call(timing, "BurnRadius", end - .03f), last);
                var sparks = overdrive.GetType().GetProperty("CursorSparks", Instance).GetValue(overdrive);
                var system = Field<ParticleSystem>(sparks, "system");
                var particles = new ParticleSystem.Particle[24];
                Assert.AreEqual(24, system.GetParticles(particles), "The particles-only fallback starts at contact.");
                float life = particles[0].remainingLifetime;
                AdvanceDeathTo(combat, .124f, .016f);
                if (cause == "Zone") Assert.AreEqual("Releasing", Field<object>(combat, "zonePhase").ToString());
                AdvanceDeathTo(combat, .126f, .016f);
                Assert.AreEqual("Idle", Field<object>(combat, "zonePhase").ToString());
                AdvanceDeathTo(combat, .179f, .016f);
                Assert.IsFalse((bool)overdrive.GetType().GetProperty("DeathBurnActive").GetValue(overdrive));
                AdvanceDeathTo(combat, .18f, .016f);
                Assert.IsTrue((bool)overdrive.GetType().GetProperty("DeathBurnActive").GetValue(overdrive));
                Assert.That(Field<float>(overdrive, "DeathAge"), Is.EqualTo(.18f).Within(.00001f));
                Assert.AreEqual(24, system.GetParticles(particles));
                Assert.That(life - particles[0].remainingLifetime, Is.EqualTo(.082f).Within(.0001f));
                bool Body() => (bool)combat.GetType().GetProperty("DeathCoreVisible", Instance).GetValue(combat);
                AdvanceDeathTo(combat, absorb + .001f, .025f);
                Assert.IsTrue(Body());
                var mat = new Material(Resources.Load<Shader>("CursorDash/FeverWorld"));
                try {
                    Call(overdrive, "Apply", mat, board);
                    var square = mat.GetVector("_Squares");
                    Assert.That(Mathf.Abs(square.y) + Mathf.Abs(square.w), Is.LessThan(.0001f));
                    Assert.AreEqual(1,mat.GetFloat("_HeatFlame"));
                    Assert.That(1+mat.GetVector("_NexusFx").z,Is.EqualTo(.87f).Within(.0001f));
                } finally { UnityEngine.Object.DestroyImmediate(mat); }
                AdvanceDeathTo(combat, blast - .001f, .016f);
                Assert.IsFalse(Field<bool>(combat, "blasted"));
                var finale = Item("isolated nexus finale").AddComponent(Runtime("NexusImpactVfx"));
                Set(finale, "final", true); Set(finale, "duration", .64f);
                int breaks = 0; Set(finale, "hideBody", (Action)(() => breaks++));
                Set(stage, "finale", finale);
                AdvanceDeathTo(combat, blast + .010f, .05f);
                Assert.IsTrue(Field<bool>(combat, "blasted"));
                Assert.IsTrue(Body()); Assert.Zero(breaks);
                Assert.That(Field<float>(finale, "age"), Is.EqualTo(.010f).Within(.0001f));
                AdvanceDeathTo(combat, blast + .023f, .05f);
                Assert.IsFalse(Body()); Assert.AreEqual(1, breaks);
                AdvanceDeathTo(combat, end - .001f, .05f);
                Assert.AreEqual("Dying", combat.GetType().GetProperty("Current").GetValue(combat).ToString());
                Assert.That(Field<float>(finale, "age"), Is.EqualTo(.639f).Within(.0001f));
                if (cause == "Laser") {
                    // A round with particles off still returns on the wipe frame, with no score/prefs fixture involved.
                    Set(stage, "finale", null);
                    Set(stage, "state", Enum.Parse(stage.GetType().GetField("state", Instance).FieldType, "Ended"));
                }
                AdvanceDeathTo(combat, end + .02f, .05f);
                Assert.AreEqual("Done", combat.GetType().GetProperty("Current").GetValue(combat).ToString());
                Assert.IsFalse((bool)overdrive.GetType().GetProperty("DeathBurnActive").GetValue(overdrive));
                if (cause == "Laser") Assert.AreEqual(0f, view.GetType().GetProperty("FinaleAlpha").GetValue(view));
                else Assert.AreEqual(.64f, Field<float>(finale, "age"));
                Set(stage, "finale", null);
                TestContext.WriteLine($"Ring closure {absorb:F3}s, Flame blast {blast:F3}s, last background edge {end:F3}s.");
            }
        }

        [TestCase(.30f)]
        [TestCase(.48f)]
        [TestCase(.74f)]
        public void FullFlameRingTracksForHalfABeatBeforeFiringOnTheNextAccent(float beat)
        {
            var material = new Material(Resources.Load<Shader>("CursorDash/FeverWorld"));
            try { WithFlameCombat(beat, Check); }
            finally { UnityEngine.Object.DestroyImmediate(material); }

            void Check(Component combat, object overdrive)
            {
                Vector4 RailInMaterial()
                {
                    Call(overdrive, "Apply", material, null);
                    Assert.AreEqual(1f, material.GetVector("_SquareShape").w);
                    return material.GetVector("_LaserRail");
                }
                Assert.AreEqual(Vector4.zero, RailInMaterial());
                Call(combat, "StartLaserWarning", 4);
                float full = 8 * beat;
                float fire = Field<float>(combat, "laserFireClock");
                Assert.AreEqual(full, Field<float>(combat, "laserChargeEndClock"));
                Assert.That(fire, Is.EqualTo(8.5f * beat).Within(.00001));
                Set(combat, "clock", 4 * beat);
                Assert.AreEqual(0f, RailInMaterial().y);
                foreach (float elapsedBeats in new[] { 1.55f, 1.85f })
                {
                    Set(combat, "clock", (4 + elapsedBeats) * beat);
                    Assert.AreEqual(.25f, combat.GetType().GetProperty("LaserCharge").GetValue(combat));
                    Assert.AreEqual(.25f, RailInMaterial().y);
                }
                Set(combat, "clock", full - .001f);
                Call(combat, "AdvanceLaser");
                Assert.AreEqual("Warning", Field<object>(combat, "laserPhase").ToString());
                Assert.That((float)combat.GetType().GetProperty("LaserCharge").GetValue(combat), Is.InRange(.98f, .99999f));
                Assert.That(RailInMaterial().y, Is.InRange(.98f, .99999f));
                Set(combat, "clock", full);
                Call(combat, "AdvanceLaser");
                Assert.AreEqual(1f, RailInMaterial().y);
                Assert.AreEqual(1f, RailInMaterial().w, "The final corner must flash at full charge.");
                head.transform.position = Vector3.up * 3;
                Set(combat, "clock", full + beat*.25f);
                Call(combat, "AdvanceLaser");
                var box = head.GetComponent<BoxCollider2D>();
                Assert.That(Field<Vector2>(combat, "trackedHead"), Is.EqualTo((Vector2)box.transform.TransformPoint(box.offset)));
                Assert.That(RailInMaterial().w, Is.EqualTo(.5f).Within(.0001f), "The sight settles between the last flash and the shot.");
                head.transform.position = Vector3.right * 3;
                Set(combat, "clock", fire - .001f);
                Call(combat, "AdvanceLaser");
                Assert.AreEqual("Warning", Field<object>(combat, "laserPhase").ToString());
                var held = RailInMaterial();
                Assert.AreEqual(1f, held.y);
                Assert.AreEqual(0f, held.x, "No firing recoil during the full-ring hold.");
                Assert.AreEqual(0f, held.z, "No energy may leave the ring before the firing accent.");
                Assert.Less(held.w, .001f);
                Set(combat, "clock", fire);
                Call(combat, "AdvanceLaser");
                Assert.AreEqual("Outgoing", Field<object>(combat, "laserPhase").ToString());
                Assert.AreEqual(1f, combat.GetType().GetProperty("LaserCharge").GetValue(combat));
                Assert.AreEqual(1f, RailInMaterial().y);
                float flight = Field<float>(combat, "laserFlightSeconds");
                Assert.That(flight, Is.EqualTo(.10f).Within(.00001));
                Set(combat, "clock", fire + flight * .3f);
                Call(combat, "AdvanceLaser");
                Assert.That((float)combat.GetType().GetProperty("LaserSpent").GetValue(combat), Is.EqualTo(.3f).Within(.0001));
                Assert.That(Field<Vector2>(combat, "laserTip").x, Is.InRange(.9f, 2.5f));
                Assert.That(RailInMaterial().z, Is.EqualTo(.3f).Within(.0001));

                // A frame straddling the launch must already show the outgoing energy.
                Call(combat, "StartLaserWarning", 12);
                Set(combat, "clock", 16.5f * beat + .04f);
                Call(combat, "AdvanceLaser");
                Assert.That((float)combat.GetType().GetProperty("LaserSpent").GetValue(combat), Is.EqualTo(.4f).Within(.0001));
                Assert.That(RailInMaterial().z, Is.EqualTo(.4f).Within(.0001));
            }
        }

        private bool SweepCrossHead(object outline, Vector2 origin, float halfSide, float reach, float age0, float age1, out float at)
        {
            object[] args = { origin, Vector2.right, halfSide, reach, age0, age1, 0f };
            bool hit = (bool)Call(outline, "SweepFace", args);
            at = (float)args[6];
            return hit;
        }

        private float LowerHeadExtent()
        {
            var path = new System.Collections.Generic.List<Vector2>();
            sprite.sprite.GetPhysicsShape(0, path);
            Vector2 center = sprite.sprite.bounds.center;
            return World(center.x, center.y).y - path.Min(p => World(p.x, p.y).y);
        }

        [TestCase("cursor", 0, false)]
        [TestCase("cursor", -42, true)]
        [TestCase("Circle", 73, true)]
        [TestCase("Square", 35, false)]
        public void CrossTouchesTheInnerNinetyPercentOfTheDisplayedHead(string skin, int rotation, bool flip)
        {
            sprite.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Player/" + skin + ".png");
            sprite.flipY = flip;
            sprite.transform.localScale = new Vector3(.65f, .42f, 1);
            head.transform.SetPositionAndRotation(Vector3.right * 8, Quaternion.Euler(0, 0, rotation));
            var outline = Activator.CreateInstance(Runtime("FlameCrossHead"), true);
            float fullExtent = LowerHeadExtent();
            foreach (var gap in new[] { .905f, .895f }) {
                Vector2 center = sprite.sprite.bounds.center;
                head.transform.position += Vector3.up * (1 + fullExtent * gap - World(center.x, center.y).y);
                Call(outline, "Reset"); Call(outline, "Sample", sprite, (Vector2)head.transform.position);
                // At 30 ms the parallel sides of the drawn floor lie exactly at y = +/-1.
                Assert.AreEqual(gap < .90f, SweepCrossHead(outline, Vector2.zero, 1, 10, .030f, .030f, out _));
            }
        }

        [Test] public void CrossUsesTheWingsAndLeavesTheRearNotchEmpty()
        {
            var outline = Activator.CreateInstance(Runtime("FlameCrossHead"), true);
            Call(outline, "Sample", sprite, (Vector2)head.transform.position);
            // Put a small piece of remaining floor inside the notch, then entirely inside each wing.
            foreach (float x in new[] { 0f, -.416f, .43f }) {
                Vector2 target = World(.9f * x, .9f * -.53f);
                const float halfSide = .0015f;
                Vector2 origin = target - Vector2.right * (2 * halfSide);
                Assert.AreEqual(x != 0, SweepCrossHead(outline, origin, halfSide, 3, 0, 0, out _));
            }
        }

        [Test] public void CrossCatchesAWingTurningThroughTheFloorBetweenTwoSafePoses()
        {
            var outline = Activator.CreateInstance(Runtime("FlameCrossHead"), true);
            float Extent(float angle) { head.transform.rotation = Quaternion.Euler(0, 0, angle); return .90f * LowerHeadExtent(); }
            float ends = Mathf.Max(Extent(-72), Extent(-10)), middle = Extent(-41);
            Assert.Greater(middle, ends + .003f);
            head.transform.position = new Vector3(8, 1 + (ends + middle) * .5f, 0);
            void Sample(float angle) {
                head.transform.rotation = Quaternion.Euler(0, 0, angle);
                Call(outline, "Sample", sprite, (Vector2)head.transform.position);
            }
            Sample(-72);
            Assert.IsFalse(SweepCrossHead(outline, Vector2.zero, 1, 10, .030f, .030f, out _));
            Sample(-10);
            Assert.IsFalse(SweepCrossHead(outline, Vector2.zero, 1, 10, .046f, .046f, out _));
            Assert.IsTrue(SweepCrossHead(outline, Vector2.zero, 1, 10, .030f, .046f, out float at));
            Assert.That(at, Is.InRange(.001f, .999f));
        }

        [Test] public void CrossSweepsThroughRemainingFloorButIgnoresClearedGroundAndTail()
        {
            var outline = Activator.CreateInstance(Runtime("FlameCrossHead"), true);
            void Sample(float x, float y) {
                head.transform.position = new Vector2(x, y);
                Call(outline, "Sample", sprite, (Vector2)head.transform.position);
            }
            bool Hit(float x, float y0, float y1, float age0, float age1, out float at) {
                Call(outline, "Reset");
                Sample(x, y0); Sample(x, y1);
                return SweepCrossHead(outline, Vector2.zero, 1, 10, age0, age1, out at);
            }
            Assert.IsFalse(Hit(8, -2, 2, -.031f, -.001f, out _));
            Assert.IsFalse(Hit(8, 0, 2, -.032f, .002f, out _), "Already outside at launch.");
            Assert.IsTrue(Hit(8, -2, 2, .020f, .048f, out float first), "Both end poses are safe.");
            Assert.That(first, Is.InRange(.15f, .25f));
            Assert.IsFalse(Hit(2, -2, 2, .060f, .090f, out _), "The piece has already passed here.");
            Assert.IsFalse(Hit(8, -2, 2, .125f, .145f, out _));

            Call(trail, "RecordMovement", new Vector2(8, 0), new Vector2(8, 2), Time.time);
            Call(trail, "DrawMovementPath", new Vector2(8, 2), Time.time);
            Assert.IsFalse(Hit(8, 2, 2, 0, .035f, out _), "Only the tail crosses this arm.");
        }

        [TestCase(0, 30)] [TestCase(1, 60)] [TestCase(2, 120)] [TestCase(3, 30)]
        public void CrossKillsAGrazingHeadAtLaunchOnEveryArm(int arm, int fps)
        {
            WithFlameCombat(.48f, (combat, drive) => {
                var fever = Field<Component>(combat, "fever");
                var model = fever.GetType().GetProperty("Model").GetValue(fever);
                model.GetType().GetProperty("Overdriven").SetValue(model, true);
                var singleton = trail.GetType().GetProperty("instance");
                object saved = singleton.GetValue(null);
                try {
                    singleton.SetValue(null, trail);
                    Call(combat, "ResetCombat");
                    float step = 1f / fps;
                    for (int i=0; i<8*fps && Field<object>(combat,"zonePhase").ToString()!="Holding"; i++)
                        Call(combat,"Advance",step);
                    Assert.AreEqual("Holding",Field<object>(combat,"zonePhase").ToString());
                    float angle = Field<float>(combat,"zoneAngle") - arm*Mathf.PI*.5f;
                    var axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    var side = new Vector2(axis.y,-axis.x);
                    float half = Field<float>(combat,"zoneHalfSide");
                    float reach = (float)Call(combat,"FaceReach",Camera.main,axis,false);
                    // The head center stays outside even the full-width warning. Its wing overlaps the released floor.
                    head.transform.position = Field<Vector2>(combat,"zoneCenter") + axis * (half*Mathf.Lerp(1,reach,.78f)) + side*(half+.02f);
                    float launch = (float)combat.GetType().GetProperty("ZoneLaunchClock",Instance).GetValue(combat);
                    for (int i=0; i<2*fps && Field<float>(combat,"clock")+step<launch; i++) Call(combat,"Advance",step);
                    Assert.IsTrue((bool)combat.GetType().GetProperty("Running").GetValue(combat));
                    // Skip over launch by one frame. Contact is resolved at the launch beat itself.
                    Call(combat,"Advance",step+.001f);
                    Assert.IsTrue((bool)combat.GetType().GetProperty("Dying").GetValue(combat));
                    Assert.AreEqual("Zone",combat.GetType().GetProperty("LastCause").GetValue(combat).ToString());
                    Assert.That(Field<float>(combat,"clock"),Is.EqualTo(launch).Within(.00001f));
                } finally {
                    Call(combat,"ResetCombat"); Call(drive,"Dispose");
                    singleton.SetValue(null,saved);
                }
            });
        }

        [TestCase(.12f, 1f, 45f)]
        [TestCase(.48f, 1.8f, 0f)]
        [TestCase(.83f, .65f, 90f)]
        public void CrossFloorReachesTheViewportOnTheBeatTheRingFires(float beat, float aspect, float degrees)
        {
            var camera = Item("cross viewport").AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = 5;
            camera.aspect = aspect;
            camera.transform.rotation = Quaternion.Euler(0, 0, 17);
            WithFlameCombat(beat, (combat, _) =>
            {
                head.transform.position = new Vector3(300, 150);
                Call(combat, "LockZone", 0);
                float launch = (float)combat.GetType().GetProperty("ZoneLaunchClock", Instance).GetValue(combat);
                Assert.That(launch, Is.EqualTo(6 * beat).Within(.00001f));
                var floor = Activator.CreateInstance(Runtime("FlameMesh"), new object[] { "cross floor", null, 0, 0 });
                var root = Field<GameObject>(floor, "root");
                var mesh = Field<Mesh>(floor, "mesh");
                SceneManager.MoveGameObjectToScene(root, preview);
                Set(combat, "zoneView", floor);
                try
                {
                    Set(combat, "clock", 5 * beat);
                    Call(combat, "AdvanceRunning", 5 * beat - .01f);
                    Set(combat, "zoneAngle", (17 + degrees) * Mathf.Deg2Rad);
                    float last = 5 * beat;
                    foreach (float now in new[] { last, launch - .075f * beat, launch - .01f * beat })
                    {
                        Set(combat, "clock", now);
                        Call(combat, "AdvanceRunning", last);
                        Call(floor, "Begin");
                        Call(combat, "DrawCross", camera);
                        Call(floor, "End");
                        Assert.AreEqual("Holding", Field<object>(combat, "zonePhase").ToString());
                        var vertices = mesh.vertices;
                        Assert.AreEqual(32, vertices.Length);
                        float spread = Mathf.Min(.12f, beat * .25f);
                        for (int arm = 0; arm < 4; arm++)
                        {
                            int i = arm * 8;
                            Vector2 start = (vertices[i] + vertices[i + 1]) * .5f;
                            Vector2 far = (vertices[i + 2] + vertices[i + 3]) * .5f;
                            Vector2 tip = (vertices[i + 6] + vertices[i + 7]) * .5f;
                            var axis = (far - start).normalized;
                            float viewportEdge = 5 * (aspect * Mathf.Abs(Vector2.Dot(axis, camera.transform.right))
                                                            + Mathf.Abs(Vector2.Dot(axis, camera.transform.up)));
                            Assert.That(far.magnitude, Is.EqualTo(viewportEdge).Within(.001f));
                            float fraction = (tip - start).magnitude / (far - start).magnitude;
                            Assert.That(fraction, Is.EqualTo((now - spread) / (launch - spread)).Within(.0001f));
                            Assert.Less(fraction, 1f);
                        }
                        last = now;
                    }
                    Assert.AreEqual(3f, Field<Vector4>(combat, "crossX").w, "The ring folds as the last stretch of floor fills.");
                    Set(combat, "clock", launch);
                    Call(combat, "AdvanceRunning", last);
                    Assert.AreEqual("Releasing", Field<object>(combat, "zonePhase").ToString());
                    Assert.AreEqual(1, combat.GetType().GetProperty("Attacks").GetValue(combat));
                    Assert.AreEqual(0f, combat.GetType().GetProperty("ZoneReleaseAge").GetValue(combat));
                }
                finally
                {
                    Set(combat, "zoneView", null);
                    UnityEngine.Object.DestroyImmediate(root);
                    UnityEngine.Object.DestroyImmediate(mesh);
                }
            });
        }

        [TestCase(.30f, 4)] [TestCase(.48f, 4)] [TestCase(.74f, 4)]
        [TestCase(.48f, 1)] [TestCase(.48f, 6)]
        public void CircuitHoldsFullForTheFinalWarningBeatAndFadesOnDischarge(float beat, int warningBeats)
        {
            WithFlameCombat(beat, (combat, _) =>
            {
                Vector2 Cue() => (Vector2)combat.GetType().GetProperty("LaserCircuitCharge", Instance).GetValue(combat);
                Assert.AreEqual(Vector2.zero, Cue());
                Set(Field<object>(combat, "settings"), "laserWarningBeats", warningBeats);
                const int startBeat = 11;
                float start = startBeat * beat, fullRing = (startBeat + warningBeats) * beat;
                float hold = (startBeat + warningBeats - .5f) * beat;
                float fire = (startBeat + warningBeats + .5f) * beat;
                Set(combat, "clock", start);
                Call(combat, "StartLaserWarning", startBeat);
                Assert.AreEqual(fire, Field<float>(combat, "laserFireClock"));
                Assert.AreEqual(new Vector2(0, 1), Cue());
                float previous = 0;
                for (int tick = 1; tick < 100; tick++)
                {
                    Set(combat, "clock", Mathf.Lerp(start, hold, tick/100f));
                    var cue = Cue();
                    Assert.Greater(cue.x, previous);
                    Assert.AreEqual(1f, cue.y);
                    previous = cue.x;
                }
                Set(combat, "clock", hold - beat*.001f);
                Assert.Less(Cue().x, 1f, "The circuit must still be filling before the last beat starts.");
                foreach (float time in new[] { hold, fullRing, fullRing + beat*.25f, fire - beat*.001f })
                {
                    Set(combat, "clock", time);
                    Call(combat, "AdvanceLaser");
                    Assert.AreEqual("Warning", Field<object>(combat, "laserPhase").ToString());
                    Assert.AreEqual(Vector2.one, Cue(), "The entire final beat is a fully lit warning.");
                    float rail = (float)combat.GetType().GetProperty("LaserCharge", Instance).GetValue(combat);
                    if (time < fullRing) Assert.Less(rail, 1f, "The last ring edge follows the background circuits.");
                    else Assert.AreEqual(1f, rail, "The full ring must stay visible for the last half beat.");
                }
                Set(combat, "clock", fire);
                Call(combat, "AdvanceLaser");
                Assert.AreEqual("Outgoing", Field<object>(combat, "laserPhase").ToString());
                Assert.AreEqual(Vector2.one, Cue());
                var phase = Field<object>(combat, "laserPhase").GetType();
                Set(combat, "laserPhase", Enum.Parse(phase, "Blocked"));
                Set(combat, "clock", fire + .06f);
                Assert.That(Cue().y, Is.EqualTo(.5f).Within(.00002f));
                Set(combat, "laserPhase", Enum.Parse(phase, "Idle"));
                var state = combat.GetType().GetProperty("Current");
                var cause = combat.GetType().GetProperty("LastCause");
                state.SetValue(combat, Enum.Parse(state.PropertyType, "Dying"));
                cause.SetValue(combat, Enum.Parse(cause.PropertyType, "Laser"));
                Set(combat, "deathAge", .03f);
                Assert.That(Cue().y, Is.InRange(.14f, .17f));
                cause.SetValue(combat, Enum.Parse(cause.PropertyType, "Zone"));
                Assert.AreEqual(Vector2.zero, Cue());
                cause.SetValue(combat, Enum.Parse(cause.PropertyType, "Laser"));
                Set(combat, "deathAge", .07f);
                Assert.AreEqual(Vector2.zero, Cue());
                Call(combat, "ResetCombat");
                Assert.AreEqual(Vector2.zero, Cue());
            });
        }

        [Test]
        public void LaserChangesOnlyRestingCircuitPixelsWhileFlowAndHitWavesTravel()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("GPU required.");
            const float beat = .48f;
            WithFlameCombat(beat, (combat, _) =>
            {
                const int w = 320, h = 480;
                var stage = Field<Component>(combat, "stage");
                var fever = Field<Component>(combat, "fever");
                var circuits = combat.gameObject.AddComponent(Runtime("CursorDashCircuits"));
                var camera = Item("circuit board").AddComponent<Camera>();
                camera.enabled = false; camera.orthographic = true; camera.orthographicSize = 4.5f;
                camera.transform.position = new Vector3(0, 0, -10);
                var world = camera.gameObject.AddComponent(Runtime("FeverWorldTransition"));
                var originalTarget = RenderTexture.active;
                RenderTexture raw = null;
                var screen = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                var readback = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
                var paths = new Material(Resources.Load<Shader>("CursorDash/CircuitPath"));
                var mono = new Material(paths);
                var display = new Material(Resources.Load<Shader>("CursorDash/CircuitComposite"));
                var mesh = new Mesh(); var feverMesh = new Mesh(); var displayMesh = new Mesh();
                var buffer = new UnityEngine.Rendering.CommandBuffer();
                try
                {
                    camera.targetTexture = screen; camera.aspect = (float)w / h;
                    fever.GetType().GetProperty("World").SetValue(fever, world);
                    fever.GetType().GetProperty("Visuals").SetValue(fever, Resources.Load<ScriptableObject>("CursorDash/VisualPrototype"));
                    fever.GetType().GetProperty("Circuits").SetValue(fever, circuits);
                    Set(world, "board", camera); Set(world, "stage", stage); Set(world, "fever", fever);
                    Set(circuits, "stage", stage); Set(circuits, "fever", fever); Set(circuits, "board", camera);
                    Set(circuits, "normalMaterial", paths); Set(circuits, "feverMaterial", mono); Set(circuits, "compositeMaterial", display);
                    Set(circuits, "normalMesh", mesh); Set(circuits, "feverMesh", feverMesh); Set(circuits, "displayMesh", displayMesh);
                    Set(circuits, "buffer", buffer);
                    Call(circuits, "RebuildLayout");
                    raw = Field<RenderTexture>(circuits, "normalMask");
                    Assert.IsTrue(raw != null && raw.IsCreated(), "The live board must supply its circuit texture.");
                    Set(circuits, "flashGain", 1f); Set(circuits, "ambientGain", 1f);
                    Set(circuits, "flameAge", 4f); Set(circuits, "burstAge", 4f);
                    display.SetFloat("_LocalUV", 1);
                    void Draw() => Call(circuits, "DrawFrame", combat.GetType().GetProperty("LaserCircuitCharge", Instance).GetValue(combat));
                    Color32[] Pixels(bool transparent = false)
                    {
                        RenderTexture.active = screen;
                        GL.Clear(false, true, transparent ? Color.clear : new Color(.12f, .035f, .04f));
                        Graphics.Blit(raw, screen, display);
                        RenderTexture.active = screen;
                        readback.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                        return readback.GetPixels32();
                    }
                    bool Different(Color32 a, Color32 b) => Math.Abs(a.r-b.r)>1 || Math.Abs(a.g-b.g)>1 || Math.Abs(a.b-b.b)>1;
                    int Changes(Color32[] a, Color32[] b) => Enumerable.Range(0,a.Length).Count(i=>Different(a[i],b[i]));
                    Draw();
                    var idle = Pixels();
                    var silhouette = Pixels(true);
                    Call(combat, "StartLaserWarning", 0);
                    float fire = Field<float>(combat, "laserFireClock");
                    float earlyTime = 1.2f * beat;
                    Set(combat, "clock", earlyTime); Draw();
                    var early = Pixels();
                    Call(combat, "StartLaserWarning", 11);
                    Set(combat, "clock", Field<float>(combat, "laserChargeClock") + earlyTime); Draw();
                    Assert.Greater(Changes(early, Pixels()), 80, "Consecutive warnings should start in different places.");
                    Call(combat, "StartLaserWarning", 0);
                    Set(combat, "clock", earlyTime); Draw();
                    Assert.IsTrue(early.SequenceEqual(Pixels()), "A warning must repeat the same pattern at the same time.");
                    float finalBeatStart = 3.5f * beat;
                    Set(combat, "clock", finalBeatStart - .15f*beat); Draw();
                    var approaching = Pixels();
                    Set(combat, "clock", finalBeatStart); Draw();
                    var filled = Pixels();
                    int finishing = Changes(approaching, filled);
                    Assert.Greater(finishing, 30, "The last tips must still be filling just before the final beat.");
                    foreach (float time in new[] { finalBeatStart + .5f*beat, fire - .0001f })
                    {
                        Set(combat, "clock", time); Draw();
                        Assert.IsTrue(filled.SequenceEqual(Pixels()), "The fully charged base must hold until discharge.");
                    }
                    TestContext.WriteLine($"Final beat starts at {finalBeatStart:F2}s, shot at {fire:F2}s, {finishing} finishing pixels, identical base throughout the hold.");
                    int earlyCount = Changes(early, idle), filledCount = Changes(filled, idle);
                    var background = idle[(h/2)*w + w/2]; // The authored board leaves the Nexus clear.
                    var resting = Enumerable.Range(0, idle.Length).Where(i => Different(idle[i], background)).ToArray();
                    var gains = resting.Where(i => Different(filled[i], idle[i]))
                        .Select(i => filled[i].g - idle[i].g).OrderBy(gain => gain).ToArray();
                    Assert.IsNotEmpty(gains);
                    int medianGreenGain = gains[gains.Length/2];
                    TestContext.WriteLine($"Resting stroke coverage {gains.Length}/{resting.Length}, median green gain {medianGreenGain}/255.");
                    Assert.GreaterOrEqual(gains.Length, .98 * resting.Length, "Charge must reach the entire visible resting circuit.");
                    Assert.GreaterOrEqual(medianGreenGain, 22, "Charge should have a readable teal contrast on the dark board.");
                    Assert.Greater(earlyCount, 60, "Early charge must color visible outer traces.");
                    Assert.Greater(filledCount, 2 * earlyCount);
                    Assert.IsFalse(Enumerable.Range(0, idle.Length).Any(i => silhouette[i].a == 0 && Different(filled[i], idle[i])),
                        "The board outside the circuit strokes must keep its original color.");
                    float NearestTint(Color32[] frame, bool upper)
                    {
                        float nearest = float.PositiveInfinity;
                        for (int i = 0; i < frame.Length; i++)
                        {
                            int y = i / w;
                            if ((y >= h/2) != upper || !Different(frame[i], idle[i])) continue;
                            var offset = new Vector2(i%w + .5f - w*.5f, y + .5f - h*.5f);
                            nearest = Mathf.Min(nearest, offset.magnitude / w);
                        }
                        Assert.IsFalse(float.IsInfinity(nearest), "The feed must be visible on both halves of the board.");
                        return nearest;
                    }
                    foreach (bool upper in new[] { false, true })
                        Assert.Greater(NearestTint(early, upper), NearestTint(filled, upper) + .10f,
                            "The tint must travel inward across the board.");
                    TestContext.WriteLine($"Resting trace pixels tinted: early {earlyCount}, charged {filledCount}.");

                    var graph = Field<object>(circuits, "graph");
                    var ambient = Field<object>(circuits, "ambient");
                    var waves = Field<object>(circuits, "reactions");
                    var depths = Field<float[]>(circuits, "laserDepths");
                    var center = Activator.CreateInstance(Runtime("CircuitPathGraph+Point"), new object[] { 0d, 0d });
                    Call(ambient, "SeedOn", 0, center, 3, 1d);
                    void Flow(double dt) => Call(ambient, "AdvanceShaped", dt, true, .28d, 2.2d, 3, .28d, .032d, center);
                    Color32[] CheckHighlight(Color32[] before, string name)
                    {
                        Draw();
                        var tinted = Pixels();
                        float strength = display.GetFloat("_FlameLaserStrength");
                        display.SetFloat("_FlameLaserStrength", 0);
                        var original = Pixels();
                        display.SetFloat("_FlameLaserStrength", strength);
                        int overlap = 0, recolored = 0;
                        for (int i = 0; i < original.Length; i++)
                        {
                            if (!Different(original[i], before[i])) continue;
                            if (Different(filled[i], idle[i])) overlap++;
                            if (!original[i].Equals(tinted[i])) recolored++;
                        }
                        Assert.Greater(overlap, 10, name + " must cross the charged feed.");
                        Assert.AreEqual(0, recolored, name + " changed color or brightness.");
                        Assert.Greater(Changes(original, tinted), 60, "Resting parts of the same board should still be teal.");
                        TestContext.WriteLine($"{name}: {overlap} overlapping pixels, {recolored} recolored.");
                        return original;
                    }
                    Flow(.08); var firstFlow = CheckHighlight(idle, "Ambient highlight");
                    Flow(.18); var nextFlow = CheckHighlight(idle, "Moving ambient highlight");
                    Assert.Greater(Changes(firstFlow, nextFlow), 20);
                    var points = Field<Array>(graph, "Points");
                    int node = Array.FindIndex(depths, depth => depth > 1.5f && depth < 1.8f);
                    var contact = points.GetValue(node);
                    Assert.That(Call(waves, "Hit", contact, .18d, 4), Is.EqualTo(true));
                    Call(waves, "Advance", .05d, 1.65d, .34d, .4d, 4);
                    CheckHighlight(nextFlow, "Guard contact wave during charge");
                    Call(waves, "Clear");
                    Call(waves, "HitRadial", contact, 4, 2.6d, .32d);
                    Call(waves, "Advance", .034d, 1.65d, .34d, .4d, 4);
                    Set(combat, "clock", fire); Call(combat, "AdvanceLaser");
                    var hit = CheckHighlight(nextFlow, "Scoring wave at discharge");
                    Set(combat, "clock", fire + .045f);
                    Call(waves, "Advance", .045d, 1.65d, .34d, .4d, 4); Flow(.045);
                    var afterShot = CheckHighlight(idle, "Highlights during tint release");
                    Assert.Greater(Changes(hit, afterShot), 20);
                    Set(combat, "clock", fire + .13f); Draw();
                    Assert.IsNull(Field<RenderTexture>(circuits, "laserMask"));
                    Assert.AreEqual(0, Changes(afterShot, Pixels()));
                    Assert.That(ambient.GetType().GetProperty("Count").GetValue(ambient), Is.EqualTo(1));
                    Assert.That(waves.GetType().GetProperty("Count").GetValue(waves), Is.EqualTo(1));
                }
                finally
                {
                    Call(circuits, "ReleaseLaserMask");
                    foreach (string field in new[] { "normalMask", "normalMesh", "feverMesh", "displayMesh", "normalMaterial", "feverMaterial", "compositeMaterial", "buffer" })
                        Set(circuits, field, null);
                    fever.GetType().GetProperty("Circuits").SetValue(fever, null);
                    fever.GetType().GetProperty("World").SetValue(fever, null);
                    camera.targetTexture = null; RenderTexture.active = originalTarget;
                    if (raw != null) { raw.Release(); UnityEngine.Object.DestroyImmediate(raw); }
                    RenderTexture.ReleaseTemporary(screen);
                    buffer.Release();
                    foreach (var item in new UnityEngine.Object[] { mesh, feverMesh, displayMesh, paths, mono, display, readback })
                        UnityEngine.Object.DestroyImmediate(item);
                }
            });
        }
    }
}
