using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace CursorDashTests
{
    // No scene setup/EnterPlayMode/PlayerPrefs writes. Pure rules and decimal parsing only.
    public class CursorDashFeverRulesTests
    {
        private static Type Runtime(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);
        private static object New()=>Activator.CreateInstance(Runtime("FeverState"),new object[]{null});
        private static object Call(object m,string method,params object[] args)=>m.GetType().GetMethod(method).Invoke(m,args);
        private static object Get(object m,string name)=>m.GetType().GetProperty(name).GetValue(m);
        private static void Cycle(object m){Call(m,"FillForReview");Call(m,"Tick",100d);}

        [TestCase(3f)]
        [TestCase(9f)]
        [TestCase(24f)]
        public void FlameCrossOnlyHitsTheFloorAheadOfTheFlyingPieces(float reach)
        {
            var type=Runtime("FlameCrossFront");var sweep=type.GetMethod("Sweep");
            bool Hits(Vector2 a,Vector2 b,float start,float end,out float along){
                // A single vertex isolates the floor geometry from the player's outline.
                object[] args={new[]{a},new[]{b},new[]{0},start,end,reach,0f};
                bool hit=(bool)sweep.Invoke(null,args);along=(float)args[6];return hit;
            }
            Vector2 far=new Vector2(reach-.15f,0);
            Assert.IsFalse(Hits(far,far,-.02f,-.001f,out _));
            Assert.IsTrue(Hits(far,far,0,0,out _));
            Assert.IsTrue(Hits(far+Vector2.up*2,far-Vector2.up*2,.010f,.018f,out float entry));
            Assert.That(entry,Is.InRange(.24999f,.26f));
            foreach(float age in new[]{.002f,.013f,.031f,.053f,.079f}){
                object front=type.GetMethod("At").Invoke(null,new object[]{age,reach});
                var low=(Vector2)type.GetField("Low").GetValue(front);
                var bend=(Vector2)type.GetField("Bend").GetValue(front);
                var high=(Vector2)type.GetField("High").GetValue(front);
                foreach(Vector2 edge in new[]{Vector2.Lerp(low,bend,.65f),bend,Vector2.Lerp(bend,high,.55f)}){
                    Vector2 behind=edge-Vector2.right*.09f,ahead=edge+Vector2.right*.11f;
                    Assert.IsFalse(Hits(behind,behind,age,age,out _),"Cleared floor or echo inflicted damage");
                    if(ahead.x<reach-.04f)Assert.IsTrue(Hits(ahead,ahead,age,age,out _),"Remaining floor failed to hit");
                }
            }
            Assert.IsFalse(Hits(Vector2.right*1.24f+Vector2.up*2,Vector2.right*1.24f-Vector2.up*2,.060f,.121f,out _));
            Assert.IsFalse(Hits(far,far,.125f,.14f,out _));
        }

        [TestCase(.12f,.03f)]
        [TestCase(.48f,.12f)]
        [TestCase(.83f,.12f)]
        public void FlameCrossUnrollsTheFaintFloorAndFinishesChargingAtLaunch(float beat,float spread)
        {
            var lengths=Runtime("FlameCrossPose").GetMethod("WarningLengths");
            float launch=6*beat;
            void Check(float age,float floor,float charge){
                object[] args={age,launch,0f,0f};
                lengths.Invoke(null,args);
                Assert.That((float)args[2],Is.EqualTo(floor).Within(.0001f));
                Assert.That((float)args[3],Is.EqualTo(charge).Within(.0001f));
            }
            Check(0,0,0);
            Check(spread*.5f,.75f,0);
            Check(spread,1,0);
            Check((spread+launch)*.5f,1,.5f);
            Check(5*beat,1,(5*beat-spread)/(launch-spread));
            Check(launch-.01f,1,1-.01f/(launch-spread));
            Check(launch,1,1);
            Check(launch+.01f,1,1);
        }

        [TestCase(.12f)] [TestCase(.48f)] [TestCase(.83f)]
        public void FlameCrossRevealsStillThenTakesAtMostTwoShortTurnsAndLocks(float beat)
        {
            var turn=Runtime("OverdriveSquareMotion").GetMethod("CrossWarningAngle");
            bool one=false,two=false;
            for(int sequence=0;sequence<16;sequence++){
                float entry=.37f+sequence*.07f;
                float At(float beats)=>(float)turn.Invoke(null,new object[]{entry,sequence,beats*beat,beat});
                for(int t=0;t<=16;t++)Assert.AreEqual(entry,At(t/8f));
                float first=At(2.5f),last=At(3.5f);
                Assert.Greater(Mathf.Abs(first-entry),.2f);
                Assert.AreEqual(first,At(2.99f));
                if(Mathf.Abs(last-first)>.2f)two=true;else{one=true;Assert.AreEqual(first,last);}
                for(int t=16;t<=24;t++)Assert.AreEqual(last,At(t/4f));
            }
            Assert.IsTrue(one&&two);
        }

        [Test] public void FlameCrossFoldsAndShrinksTogetherUntilTheRelease()
        {
            var type=Runtime("FlameCrossPose");
            float Ring(float t)=>(float)type.GetMethod("ClosedScale").Invoke(null,new object[]{t,.48f});
            Assert.That(Ring(.05f),Is.EqualTo(1.0966f).Within(.001f));
            Assert.That(Ring(.29f),Is.InRange(1.04f,1.07f));
            Assert.Greater(Ring(1.01f),Ring(.53f));
            float previous=1.001f,previousFold=-1;
            for(int ms=-120;ms<=0;ms+=5){
                object pose=type.GetMethod("At").Invoke(null,new object[]{ms*.001f,.48f});
                var x=(Vector4)Get(pose,"StrokeX");var y=(Vector4)Get(pose,"StrokeY");
                float h=y.z,fold=(1-h)/.24f,center=(float)Call(pose,"Center",7f);
                Assert.Less(h,previous);Assert.Greater(fold,previousFold);
                Assert.That(y.x,Is.EqualTo(-h).Within(.0001f));
                Assert.That(y.y,Is.EqualTo(-.60f*h).Within(.0001f));
                Assert.That(center+x.y,Is.EqualTo(h*(1+.25f*fold)).Within(.0001f));
                Assert.That(x.y,Is.EqualTo(.50f*h*fold).Within(.0001f));
                if(ms==0){
                    Assert.That(h,Is.EqualTo(.76f).Within(.0001f));
                    Vector2 shortArm=new Vector2(x.x-x.y,y.x-y.y),longArm=new Vector2(x.z-x.y,y.z-y.y);
                    Assert.That(Vector2.Dot(shortArm.normalized,longArm.normalized),Is.EqualTo(0).Within(.0001f));
                    Assert.That(longArm.magnitude/shortArm.magnitude,Is.EqualTo(2).Within(.0001f));
                    Assert.That((float)Get(pose,"StrokeScale"),Is.EqualTo(1.30f).Within(.0001f));
                }
                previous=h;previousFold=fold;
            }
            object shot=type.GetMethod("At").Invoke(null,new object[]{.015f,.48f});
            Assert.Greater((float)Call(shot,"Center",7f),2f);
            object full=type.GetMethod("At").Invoke(null,new object[]{.025f,.48f});
            Assert.That((float)Get(full,"HalfSpan"),Is.EqualTo(1f).Within(.0001f));
            object gone=type.GetMethod("At").Invoke(null,new object[]{.125f,.48f});
            Assert.AreEqual(0f,((Vector4)Get(gone,"StrokeY")).w);
        }

        [Test] public void FlameAmberReplaysFirstEntranceFromTheExactEndOfTheWipe()
        {
            var type=Runtime("CursorDashOverdrive");
            object overdrive=Activator.CreateInstance(type,new object[]{null,null});
            const BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
            var clock=type.GetField("burstAge",hidden);
            type.GetField("respasm",hidden).SetValue(overdrive,true);
            type.GetField("respasmB",hidden).SetValue(overdrive,127f);
            const float wipeEnd=8f,frameOverrun=1f/32f;
            clock.SetValue(overdrive,wipeEnd+frameOverrun);
            Call(overdrive,"ReformAmber",frameOverrun);
            var entrance=Runtime("OverdriveSquareMotion").GetMethods().Single(m=>m.Name=="Evaluate"&&m.GetParameters().Length==4);
            for(int ms=0;ms<=1000;ms+=5){
                float now=wipeEnd+ms*.001f;clock.SetValue(overdrive,now);
                object[] actual={0f,0f},expected={now-wipeEnd,1,0f,0f};
                type.GetMethod("FreeAmberPose",hidden).Invoke(overdrive,actual);entrance.Invoke(null,expected);
                Assert.That((float)actual[0],Is.EqualTo((float)expected[2]).Within(.0001f));
                Assert.That((float)actual[1],Is.EqualTo((float)expected[3]).Within(.0001f));
                if(ms<775||ms>785)Assert.AreEqual(ms<780,(bool)Get(overdrive,"AmberEntering"));
            }
        }

        private static readonly float[] LaserCornerBeats={1.5f,2.5f,3.5f,4f};
        private static readonly float[] LaserSweepBeats={.5f,.5f,.3125f,.3125f};

        [Test] public void FlameLaserSightAccentsTheFourCornersWithAClosingHalfBeat()
        {
            var pulse=Runtime("FlameCombatMath").GetMethod("LaserWarningPulse");
            float At(float beat)=>(float)pulse.Invoke(null,new object[]{beat/4f});
            Assert.AreEqual(1f,At(0));
            foreach(float corner in LaserCornerBeats)Assert.AreEqual(1f,At(corner));
            foreach(float dip in new[]{.75f,1.75f,2.75f,3.7f})Assert.Less(At(dip),.08f);
        }

        [Test] public void FlameLaserSqueezeFollowsEachEdgeAndSettlesBeforeTheShot()
        {
            var kick=Runtime("FlameCombatMath").GetMethod("LaserChargeKick");
            float At(float beats)=>(float)kick.Invoke(null,new object[]{beats/4f});
            Assert.AreEqual(0f,At(.9f));
            float lastPeak=0;
            for(int edge=0;edge<4;edge++){
                float beat=LaserCornerBeats[edge],duration=LaserSweepBeats[edge];
                Assert.AreEqual(0f,At(beat-duration-.02f));
                float peak=At(beat-duration*.5f);
                Assert.Greater(peak,lastPeak);
                Assert.Greater(peak,.69f+.1f*edge);
                Assert.Less(At(beat),.001f);
                lastPeak=peak;
            }
            Assert.Less(At(4f),.006f);
        }

        [Test]
        public void FlameRailChargesOneEdgeAtATimeAndHoldsBetweenBeats()
        {
            var charge=Runtime("FlameCombatMath").GetMethod("LaserRailCharge");
            float At(float beat)=>(float)charge.Invoke(null,new object[]{beat/4});
            for(int edge=0;edge<4;edge++){
                float start=LaserCornerBeats[edge]-LaserSweepBeats[edge];
                Assert.That(At(start-.02f),Is.EqualTo(edge*.25f).Within(.00001f));
                for(int part=0;part<=8;part++){
                    float fraction=part/8f;
                    Assert.That(At(start+fraction*LaserSweepBeats[edge]),
                        Is.EqualTo((edge+fraction)*.25f).Within(.00001f));
                }
            }
            Assert.Less(At(3.9999f),1);
            Assert.AreEqual(1,At(4));
        }

        [TestCase(.12f)]
        [TestCase(1.8f)]
        [TestCase(6f)]
        public void FlameLaserReachesAnyDistanceInOneHexFlight(float distance)
        {
            var reach=Runtime("FlameCombatMath").GetMethod("LaserReach");
            float At(float setback,float progress)=>(float)reach.Invoke(null,new object[]{distance,setback,progress});
            Assert.That(At(0,.5f),Is.EqualTo(distance*.5f).Within(.00001));
            Assert.AreEqual(distance,At(.22f,1));
            Assert.AreEqual(distance,At(0,2));
            Assert.That(At(.22f,.2f),Is.EqualTo(Math.Min(.22f,distance)*.8f+distance*.2f).Within(.00001));
        }

        [Test] public void FlameLaserOnlyBlocksWhenTheTailIsInFrontOfTheHead()
        {
            var first=Runtime("FlameCombatMath").GetMethod("TailFirst");
            bool Blocks(bool tail,float tailAt,bool head,float headAt)=>(bool)first.Invoke(null,new object[]{tail,tailAt,head,headAt});
            Assert.IsTrue(Blocks(true,.25f,true,.8f));
            Assert.IsTrue(Blocks(true,.499999f,true,.5f));
            Assert.IsTrue(Blocks(true,1f,false,1f));
            Assert.IsFalse(Blocks(true,.8f,true,.25f));
            Assert.IsFalse(Blocks(true,.5f,true,.5f));
            Assert.IsFalse(Blocks(false,0f,true,.2f));
        }

        [Test] public void EighthDistinctCyberpunkKillFillsFeverAtAnyMultiplier()
        {
            for(int multiplier=1;multiplier<=4;multiplier++){
                var m=New();
                for(int i=1;i<multiplier;i++)Cycle(m);
                for(ulong token=1;token<=8;token++){
                    Assert.IsTrue((bool)Call(m,"Kill",42,token));
                    Assert.IsFalse((bool)Call(m,"Kill",42,token));
                    Assert.IsFalse((bool)Call(m,"Kill",42,token-1));
                    Assert.AreEqual(token/8d,Get(m,"Gauge"));
                    Assert.AreEqual(token<8?"Normal":"Closing",Get(m,"Current").ToString());
                }
                Assert.AreEqual((8*multiplier).ToString(),Get(m,"PointsText"));
                Call(m,"Tick",1.27d);Assert.AreEqual("Fever",Get(m,"Current").ToString());
            }
        }

        [Test] public void SeventySecondCollectedFeverBonusTriggersFlameOnceAcrossFeversAndNexusHits()
        {
            var m=New();
            Assert.AreEqual(72,Get(m,"OverdriveThreshold"));
            for(int round=0;round<6;round++){
                Assert.IsFalse((bool)Call(m,"AddHeat"));
                for(ulong token=1;token<=8;token++)Call(m,"Kill",round,token);
                Assert.IsFalse((bool)Call(m,"AddHeat"));
                Call(m,"Tick",1.27d);
                for(int pick=1;pick<=12;pick++){
                    int total=round*12+pick;
                    Assert.AreEqual(total==72,Call(m,"AddHeat"));
                    Assert.AreEqual(total,Get(m,"Heat"));
                    Assert.AreEqual(total==72,Get(m,"Overdriven"));
                }
                if(round==5)break;
                Call(m,"Tick",8d);
                Assert.IsFalse((bool)Call(m,"AddHeat"));
                Call(m,"Tick",.95d);
                if(round==2){
                    Call(m,"Kill",100,1ul);Call(m,"NexusHit");
                    Assert.AreEqual(0d,Get(m,"Gauge"));Assert.AreEqual(1,Get(m,"Multiplier"));
                    Assert.AreEqual(36,Get(m,"Heat"));
                }
            }
            Assert.IsFalse((bool)Call(m,"AddHeat"));Assert.AreEqual(72,Get(m,"Heat"));
            Call(m,"FinishOverdrive");Call(m,"Tick",.95d);
            Assert.IsTrue((bool)Get(m,"Overdriven"));Assert.AreEqual("Normal",Get(m,"Current").ToString());
            Call(m,"ResetRun");Assert.AreEqual(0,Get(m,"Heat"));Assert.IsFalse((bool)Get(m,"Overdriven"));
        }
        [Test] public void ExitCompletionChangesMultiplierOnceAndCapsAtFour()
        {
            var m=New();Call(m,"FillForReview");Call(m,"Tick",.22d);Assert.AreEqual("Entering",Get(m,"Current").ToString());
            Call(m,"Tick",(double)Get(m,"PhaseSeconds"));Assert.AreEqual("Fever",Get(m,"Current").ToString());Call(m,"Kill",1,1ul);Assert.AreEqual("1",Get(m,"PointsText"));
            Call(m,"Tick",8d);Assert.AreEqual("Exiting",Get(m,"Current").ToString());Assert.AreEqual(1,Get(m,"Multiplier"));
            Call(m,"Kill",2,1ul);Assert.AreEqual("2",Get(m,"PointsText"));Call(m,"Tick",(double)Get(m,"PhaseSeconds"));Assert.AreEqual(2,Get(m,"Multiplier"));
            Call(m,"Kill",3,1ul);Assert.AreEqual("4",Get(m,"PointsText"));
            for(int i=0;i<5;i++)Cycle(m);Assert.AreEqual(4,Get(m,"Multiplier"));Assert.AreEqual(6,Get(m,"CompletedFevers"));
            Call(m,"Tick",100d);Assert.AreEqual(6,Get(m,"CompletedFevers"));
        }
        [Test] public void FeverDrainsCompletelyBeforeExitRecallAndExitPauseOrAbortCannotAward()
        {
            var m=New();Call(m,"FillForReview");Call(m,"Tick",.22d);Call(m,"Tick",1.05d);Call(m,"Tick",7.999d);
            Assert.AreEqual("Fever",Get(m,"Current").ToString());Assert.Greater((double)Get(m,"Gauge"),0);
            Assert.That(Flow("OpticsWeight",7.999d,.001d),Is.EqualTo(1));Call(m,"Tick",.001d);
            Assert.AreEqual("Exiting",Get(m,"Current").ToString());Assert.AreEqual(0d,Get(m,"Gauge"));Assert.AreEqual(1d,Flow("ExitRemaining",0d));
            m.GetType().GetProperty("Paused").SetValue(m,true);double held=(double)Get(m,"Elapsed");Call(m,"Tick",10d);Assert.AreEqual(held,Get(m,"Elapsed"));Assert.AreEqual(0,Get(m,"CompletedFevers"));
            Call(m,"Abort");Call(m,"Tick",10d);Assert.AreEqual("Stopped",Get(m,"Current").ToString());Assert.AreEqual(0,Get(m,"CompletedFevers"));
            Call(m,"ResetRun");Assert.AreEqual("Normal",Get(m,"Current").ToString());Assert.AreEqual(1,Get(m,"Multiplier"));
        }
        [Test] public void NexusHitPreservesPointsAndDedupWhileClearingMultiplierAndGauge()
        {
            var m=New();Cycle(m);Call(m,"Kill",7,1ul);Call(m,"NexusHit");Assert.AreEqual("2",Get(m,"PointsText"));
            Assert.AreEqual(1,Get(m,"Multiplier"));Assert.AreEqual(0d,Get(m,"Gauge"));Assert.IsFalse((bool)Call(m,"Kill",7,1ul));
            Assert.AreEqual("NexusHit",Get(m,"LastReset"));
        }
        [Test] public void NaturalDecayToZeroRetainsMultiplier()
        {
            var m=New();
            Cycle(m);Call(m,"Kill",8,1ul);Call(m,"Tick",4d);Assert.AreEqual(.125d,Get(m,"Gauge"));
            Call(m,"Tick",10d);Assert.AreEqual(0d,Get(m,"Gauge"));Assert.AreEqual(2,Get(m,"Multiplier"));
        }
        [Test] public void PauseAndCancelOrRoundEndNeverCompleteFever()
        {
            var m=New();Call(m,"FillForReview");m.GetType().GetProperty("Paused").SetValue(m,true);Call(m,"Tick",100d);
            Assert.AreEqual("Closing",Get(m,"Current").ToString());m.GetType().GetProperty("Paused").SetValue(m,false);
            Call(m,"Tick",2d);Call(m,"CancelFever");Call(m,"Tick",100d);Assert.AreEqual(0,Get(m,"CompletedFevers"));
            Call(m,"FillForReview");Call(m,"Tick",8.7d);Call(m,"Abort");Call(m,"Tick",100d);Assert.AreEqual(1,Get(m,"Multiplier"));
            Assert.IsFalse((bool)Call(m,"Kill",3,1ul));Call(m,"ResetRun");Assert.AreEqual("Normal",Get(m,"Current").ToString());Assert.AreEqual("0",Get(m,"PointsText"));
        }
        [Test] public void FeverKillsNeverRefillAndBoundaryReturnsClockwiseToStart()
        {
            var m=New();Call(m,"FillForReview");Call(m,"Tick",4.57d);double prior=(double)Get(m,"Gauge");Call(m,"Kill",2,1ul);Assert.AreEqual(prior,Get(m,"Gauge"));
            var method=Runtime("FeverState").GetMethod("DrainHead");double previous=0;
            for(int i=0;i<=100;i++){double head=(double)method.Invoke(null,new object[]{i/100d,60d,8d,.12d});Assert.GreaterOrEqual(head,previous);previous=head;}
            Assert.AreEqual(1d,previous);Assert.That(210d+previous*360,Is.EqualTo(570d));
            Assert.That((double)Runtime("FeverState").GetMethod("CloseHead").Invoke(null,new object[]{1d,60d}),Is.EqualTo(1d));
        }
        [Test] public void IntegerPointsParsingDoesNotReinterpretSeconds()
        {
            var parse=Runtime("CursorDashPointsRecord").GetMethod("Parse",BindingFlags.Static|BindingFlags.Public);
            Assert.AreEqual("0",parse.Invoke(null,new object[]{"11.53"}).ToString());Assert.AreEqual("0",parse.Invoke(null,new object[]{"-1"}).ToString());
            string huge="123456789012345678901234567890";Assert.AreEqual(huge,parse.Invoke(null,new object[]{huge}).ToString());
        }
        [Test] public void NormalCombatClockHoldsAcrossTransitionsAndResumesWithRemainder()
        {
            var m=New();Call(m,"Tick",2d);Call(m,"FillForReview");Call(m,"Tick",(double)Get(m,"PhaseSeconds"));
            double clock=(double)Get(m,"NormalCombatSeconds");Assert.IsTrue((bool)Get(m,"SuppressesThreats"));
            foreach(string expected in new[]{"Fever","Exiting","Normal"}){
                Call(m,"Tick",(double)Get(m,"PhaseSeconds"));Assert.AreEqual(expected,Get(m,"Current").ToString());
                Assert.That((double)Get(m,"NormalCombatSeconds"),Is.EqualTo(clock).Within(1e-8));
            }
            Assert.IsFalse((bool)Get(m,"SuppressesThreats"));Call(m,"Tick",.3d);
            Assert.That((double)Get(m,"NormalCombatSeconds"),Is.EqualTo(clock+.3).Within(1e-8));
        }
        [Test] public void CancelAndHitInvalidatePresentationWithoutCompletingOrLosingPoints()
        {
            var m=New();Call(m,"Kill",1,1ul);uint version=(uint)Get(m,"ResetVersion");Call(m,"FillForReview");
            Call(m,"Tick",2d);Call(m,"CancelFever");Assert.Greater((uint)Get(m,"ResetVersion"),version);
            Assert.AreEqual("1",Get(m,"PointsText"));Assert.AreEqual(0,Get(m,"CompletedFevers"));Assert.IsFalse((bool)Get(m,"SuppressesThreats"));
            Call(m,"NexusHit");Call(m,"FillForReview");Assert.AreEqual("",Get(m,"LastReset"));CycleAfterClosing(m);
            Assert.AreEqual(2,Get(m,"Multiplier"));Assert.AreEqual(1,Get(m,"CompletedFevers"));
        }
        private static void CycleAfterClosing(object m)=>Call(m,"Tick",100d);
        [Test] public void BonusFeedbackRequestsAreBoundedForSimultaneousAndContinuousKills()
        {
            var gate=Activator.CreateInstance(Runtime("FeverFeedbackGate"));int stops=0,screens=0;
            for(int i=0;i<1000;i++){double time=i/1000d;
                if((bool)Call(gate,"Stop",time,.18d))stops++;
                if((bool)Call(gate,"Screen",time,.10d))screens++;
            }
            Assert.That(stops,Is.InRange(5,6));Assert.That(screens,Is.InRange(9,10));
            Call(gate,"Reset");Assert.IsTrue((bool)Call(gate,"Stop",0d,.18d));Assert.IsFalse((bool)Call(gate,"Stop",0d,.18d));
        }
        private static double Flow(string name,params object[] values)=>(double)Runtime("FeverFlowMath").GetMethod(name).Invoke(null,values);
        [Test] public void CurvedFieldIsAsymmetricAndCoversViewportAtCompletion()
        {
            double extent=Math.Sqrt(.5*.5+1d);
            Assert.Greater(Math.Abs(Flow("SignedField",.4d,.2d,.4d,extent)-Flow("SignedField",-.4d,-.2d,.4d,extent)),.005);
            for(int x=0;x<=10;x++)for(int y=0;y<=20;y++)
                Assert.Less(Flow("SignedField",x/10d-.5,y/10d-1,1d,extent),0);
        }
        [Test] public void AbsorptionAndExitCurvesRestoreExactlyAndHaveSingleRelease()
        {
            Assert.AreEqual(0d,Flow("EntrySpread",.52d));Assert.AreEqual(1d,Flow("EntrySpread",1d));
            Assert.AreEqual(1d,Flow("DotScale",false,0d));Assert.AreEqual(0d,Flow("DotScale",false,.62d));
            Assert.AreEqual(0d,Flow("DotScale",true,0d));Assert.Greater(Flow("DotScale",true,.20d),.9);Assert.That(Flow("DotScale",true,1d),Is.EqualTo(1d).Within(1e-9));
            double previous=1;for(int i=0;i<=100;i++){double next=Flow("ExitRemaining",i/100d);Assert.LessOrEqual(next,previous);previous=next;}
            Assert.AreEqual(0d,previous);
        }
        [Test] public void ExitShowsEmptyGaugeThenAcceleratesItsInwardTravelWithoutExtendingFever()
        {
            Assert.AreEqual(1,Flow("ExitRemaining",.06d));Assert.AreEqual(0,Flow("ExitRemaining",.90d));
            double early=Flow("ExitRemaining",.18d)-Flow("ExitRemaining",.28d),late=Flow("ExitRemaining",.60d)-Flow("ExitRemaining",.70d);
            Assert.Greater(late,early*3,"Final convergence must accelerate, not ease out like the previous mask.");
            foreach(double aspect in new[]{.4,1d,2.5}){
                double ax=Math.Max(1,aspect),ay=Math.Max(1,1/aspect),extent=Math.Sqrt(ax*ax+ay*ay)*.7;
                for(int i=0;i<12;i++){double a=i*Math.PI/6;Assert.Less(Flow("ExitSignedField",Math.Cos(a)*extent,Math.Sin(a)*extent,.06d,extent),0);}
                Assert.Greater(Flow("ExitSignedField",0d,0d,1d,extent),0,"No central residual mask at completion.");
            }
        }
        [Test] public void FiveSegmentsFillContinuouslyWithoutChangingCharge()
        {
            double previous=0;
            for(int n=0;n<=1000;n++){
                double charge=n/1000d,sum=0;for(int i=0;i<5;i++)sum+=Flow("SegmentFill",charge,i);
                Assert.That(sum/5,Is.EqualTo(charge).Within(1e-9));Assert.GreaterOrEqual(sum,previous);previous=sum;
            }
        }
        [Test] public void OuterArcsLeadDottedAbsorptionAndAllRestore()
        {
            Assert.Less(Flow("OuterScale",0,false,.15d),1);Assert.AreEqual(1d,Flow("DotScale",false,.15d));
            for(int i=0;i<5;i++){Assert.AreEqual(0d,Flow("OuterScale",i,false,.66d));Assert.That(Flow("OuterScale",i,true,1d),Is.EqualTo(1d).Within(1e-9));}
        }
        [Test] public void DottedRepeatedEventsAreBoundedAndSettleWithoutDirectionReversal()
        {
            var spin=Activator.CreateInstance(Runtime("FeverRingSpin"));var normal=Enum.Parse(Runtime("FeverState").GetNestedType("Phase"),"Normal");
            for(int i=0;i<1000;i++)Call(spin,"Pulse",true);
            Assert.That((double)Get(spin,"Boost"),Is.EqualTo(780));Assert.AreEqual(0d,Call(spin,"Advance",0d,normal,0d));
            for(int i=0;i<1000;i++)Assert.Greater((double)Call(spin,"Advance",.01d,normal,0d),0);
            Assert.That((double)Get(spin,"Speed"),Is.EqualTo(24d).Within(.001));
        }
        private static object ExitMotion()=>Activator.CreateInstance(Runtime("FeverExitMotion"),new object[]{.20d,.51d,.24d,3.2d,1260d,.10d,.12d,.28d,.90d,.006d,.0035d,.012d});
        [Test] public void ExitRingLeadsSuctionAndSharesOneFinalPressureAndRecoilPeak()
        {
            var motion=ExitMotion();double impact=(double)Get(motion,"Impact"),total=(double)Get(motion,"Total");
            Assert.That(total,Is.EqualTo(.95).Within(1e-8));Assert.AreEqual(0d,Call(motion,"Suction",.20d));
            Assert.AreEqual(0d,Call(motion,"RingAlpha",0d));Assert.AreEqual(180d,Call(motion,"Speed",.20d));Assert.AreEqual(0d,Call(motion,"Pressure",.20d));Assert.AreEqual(1d,Call(motion,"RingAlpha",.20d));
            foreach(double t in new[]{.40,.50,.6,impact})Assert.AreEqual(1260d,Call(motion,"Speed",t));
            Assert.AreEqual(1d,Call(motion,"Pressure",impact));Assert.AreEqual(.88d,Call(motion,"RingScale",impact));
            Assert.AreEqual(0d,Call(motion,"Pressure",total));Assert.AreEqual(1d,Call(motion,"RingScale",total));Assert.AreEqual(24d,Call(motion,"Speed",total));
        }
        [Test] public void ExitRecallStartsAtTheNodeAndCurvesOnceToTheActualRing()
        {
            var motion=ExitMotion();var method=motion.GetType().GetMethod("Position");
            for(int i=0;i<14;i++){
                double a=i*Math.PI*2/14,sx=1+Math.Cos(a)*3,sy=-2+Math.Sin(a)*3;
                object[] args={sx,sy,1d,-2d,.7d,0d,i,0d,0d};method.Invoke(motion,args);Assert.That((double)args[7],Is.EqualTo(sx).Within(1e-8));Assert.That((double)args[8],Is.EqualTo(sy).Within(1e-8));
                args[5]=.6d;method.Invoke(motion,args);double cross=((double)args[7]-sx)*(-2-sy)-((double)args[8]-sy)*(1-sx);Assert.Greater(Math.Abs(cross),.01,"Each path bends away from a straight radial line.");
                args[5]=1d;method.Invoke(motion,args);double dx=(double)args[7]-1,dy=(double)args[8]+2;Assert.That(Math.Sqrt(dx*dx+dy*dy),Is.EqualTo(.7).Within(1e-8));
            }
            var scale=Runtime("FeverExitMotion").GetMethod("NodeScale");Assert.AreEqual(1d,scale.Invoke(null,new object[]{.68d}));Assert.AreEqual(0d,scale.Invoke(null,new object[]{1d}));
        }
        [Test] public void ExitMaskAndArrivalFinishAtImpactEvenForEmptyOrFullRecall()
        {
            var motion=ExitMotion();var type=motion.GetType();double maximum=4;
            foreach(int count in new[]{0,1,14})for(int i=0;i<count;i++){
                double at=(double)type.GetMethod("Arrival").Invoke(null,new object[]{1d+i*.2,maximum,i,i==count-1});Assert.That(at,Is.InRange(.84d,1d));if(i==count-1)Assert.AreEqual(1d,at);
            }
            double early=(double)type.GetMethod("Travel").Invoke(null,new object[]{.2d,2.6d})-(double)type.GetMethod("Travel").Invoke(null,new object[]{.1d,2.6d});
            double late=(double)type.GetMethod("Travel").Invoke(null,new object[]{1d,2.6d})-(double)type.GetMethod("Travel").Invoke(null,new object[]{.9d,2.6d});Assert.Greater(late,early*5);
            Assert.Greater((double)Runtime("FeverFlowMath").GetMethod("RecallField").Invoke(null,new object[]{0d,0d,1d,2d,2.6d,.90d}),0,"No residual center mask at final absorption, regardless of node count.");
        }

        [Test] public void ExitAppearanceHasNoSuctionAndDistanceShrinkWaitsForTheRing()
        {
            var motion=ExitMotion();double appear=(double)motion.GetType().GetField("Appear").GetValue(motion),impact=(double)Get(motion,"Impact");
            foreach(double t in new[]{0d,.05,.10,.15,appear}){Assert.AreEqual(0d,Call(motion,"Suction",t));Assert.AreEqual(0d,Call(motion,"Pressure",t));Assert.AreEqual(180d,Call(motion,"Speed",t));}
            Assert.AreEqual(1d,Call(motion,"SizeAtDistance",.50d));Assert.AreEqual(1d,Call(motion,"SizeAtDistance",.22d));Assert.AreEqual(0d,Call(motion,"SizeAtDistance",0d));
            Assert.Greater((double)Call(motion,"StretchAt",.5d),1.5);Assert.AreEqual(1d,Call(motion,"StretchAt",0d));
            Assert.AreEqual(.88d,Call(motion,"RingScale",impact+.05d),"Recoil remains visible after the white mask reaches zero.");
            Assert.AreEqual(1d,Call(motion,"RingScale",(double)Get(motion,"Total")));
        }
        [Test] public void ScoreAwardNotificationIsExactAndDuplicateOrResetNeverPulses()
        {
            var model=New();int events=0;System.Numerics.BigInteger delta=0,total=0;
            Action<System.Numerics.BigInteger,System.Numerics.BigInteger> observe=(d,t)=>{events++;delta=d;total=t;};
            model.GetType().GetEvent("PointsAwarded").AddEventHandler(model,observe);
            Assert.IsTrue((bool)Call(model,"Kill",100,1ul));Assert.AreEqual(1,events);Assert.AreEqual(System.Numerics.BigInteger.One,delta);
            Assert.IsFalse((bool)Call(model,"Kill",100,1ul));Assert.AreEqual(1,events);Cycle(model);Assert.IsTrue((bool)Call(model,"Kill",101,1ul));
            Assert.AreEqual(new System.Numerics.BigInteger(2),delta);Assert.AreEqual(Get(model,"PointsText"),total.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Call(model,"NexusHit");Call(model,"ResetRun");Assert.AreEqual(2,events);
        }
        [Test] public void BackgroundScoreUsesOneBoundedSpringAndFitsDigitsAtMaximumPulse()
        {
            object Make()=>Activator.CreateInstance(Runtime("ScoreProjectionPulse"));var small=Make();var large=Make();
            Call(small,"Award",System.Numerics.BigInteger.One);Call(large,"Award",new System.Numerics.BigInteger(4));
            double first=(double)Get(small,"Value"),big=(double)Get(large,"Value");Assert.Greater(big,first);
            // D-055: the requested small scoring undershoot has a .955 floor; all upper/opacity/pause/fit assertions remain.
            for(int i=0;i<600;i++){if(i%7==0)Call(large,"Award",new System.Numerics.BigInteger(4));Call(large,"Advance",1d/60,.32d);Assert.That((double)Call(large,"Scale",.22d,1.22d),Is.InRange(.955d,1.22d));Assert.LessOrEqual((double)Call(large,"Opacity",.105d,.14d,.24d),.24d);}
            double held=(double)Get(large,"Value");Call(large,"Advance",0d,.32d);Assert.AreEqual(held,Get(large,"Value"));Call(large,"Advance",2d,.32d);Assert.That((double)Get(large,"Value"),Is.EqualTo(0).Within(.001));Call(large,"Clear");Assert.AreEqual(0d,Get(large,"Value"));
            foreach(double width in new[]{1d,8d,100d}){double fit=(double)Runtime("ScoreProjectionPulse").GetMethod("Fit").Invoke(null,new object[]{width,2d,3d,5d,4d,1.22d});Assert.LessOrEqual(width*fit*1.22,5d+1e-8);Assert.LessOrEqual(2*fit*1.22,4d+1e-8);}
        }
    }
}
