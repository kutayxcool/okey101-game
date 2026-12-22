using System;
using System.Linq;
using System.Collections.Generic;
using Okey.Core.Dice;
using NUnit.Framework;
namespace Okey.Tests {
public class TestDiceGames {
static void Check(bool ok){Assert.IsTrue(ok);}
static TavlaGame Game(params int[] dice)=>new TavlaGame(new Queue<int>(dice).Dequeue);
static void Start(TavlaGame g){Check(g.Roll(0)&&g.Roll(1));}
static TavlaGame Home(){
 var g=Game(6,2);Array.Clear(g.Points,0,24);
 g.Off[0]=14;g.Points[0]=1;g.Points[23]=-15;Start(g);return g;
}
[Test] public void TestStart(){var g=Game(1);Check(g.Pips(0)==167&&g.Pips(1)==167);}
[Test] public void TestWrongSeat(){var g=Game(1);Check(!g.Roll(1)&&g.TakeEvents().Single().Kind==DiceEventKind.Error);}
[Test] public void TestOpeningTie(){var g=Game(3,3);Start(g);Check(g.Turn==0&&g.OpeningRoll.Sum()==0);}
[Test] public void TestSecondStarts(){var g=Game(1,4);Start(g);Check(g.Turn==1&&g.Remaining.Length==2);}
[Test] public void TestBarFirst(){var g=Game(5,2);g.Points[23]--;g.Bar[0]++;Start(g);Check(g.LegalMoves().All(m=>m.From==24));}
[Test] public void TestBlocked(){var g=Game(6,2);g.Points[23]--;g.Bar[0]++;Start(g);Check(g.LegalMoves().Single().Die==2);}
[Test] public void TestHit(){var g=Game(5,2);g.Points[18]=-4;g.Points[19]=-1;g.Points[23]--;g.Bar[0]++;Start(g);Check(g.Move(0,23,4)==false);Check(g.Move(0,24,5)&&g.Bar[1]==1);}
[Test] public void TestLarge(){var g=Home();Check(g.LegalMoves().Single().Die==6&&!g.Move(0,0,2));}
[Test] public void TestBear(){var g=Home();Check(g.Move(0,0,6)&&g.Off[0]==15&&g.Over);}
[Test] public void TestMars(){var g=Home();g.Move(0,0,6);Check(g.Mars&&g.Winners.Single()==0);}
[Test] public void TestDouble(){var g=Game(6,2,3,3);Start(g);while(g.Turn==0){var m=g.LegalMoves()[0];Check(g.Move(0,m.From,m.Die));}Check(g.Roll(1)&&g.Remaining.Length==4);}
[Test] public void TestSkip(){var g=new BuyukZarGame(()=>3,new[]{false,true,false,true});Check(g.Roll(1)&&g.Turn==3);}
[Test] public void TestTie(){var q=new Queue<int>(new[]{5,5,1,2,6,4,2,3,6,6});var g=new BuyukZarGame(q.Dequeue,new[]{true,true,true});Check(g.Roll(0)&&g.Roll(1)&&g.Roll(2)&&g.Round==2&&!g.Contenders[1]&&g.DieA[1]==1&&g.DieB[2]==0&&g.Roll(0)&&g.Roll(2)&&g.Winners.Single()==2);}
[Test] public void TestNoMoves(){var g=Game(6,2);g.Points[23]--;g.Bar[0]++;g.Points[18]+=2;g.Points[22]=-2;Start(g);Check(g.Turn==1&&g.Stage==TavlaStage.Rolling&&g.TakeEvents().Any(e=>e.Kind==DiceEventKind.NoMoves));}
[Test] public void TestMaximum(){var g=Game(5,2);Array.Clear(g.Points,0,24);g.Points[4]=1;g.Off[0]=14;g.Points[1]=-2;g.Points[23]=-13;Start(g);Check(g.LegalMoves().Single().Die==2);}
[Test] public void TestBarbutWin(){var g=new BarbutGame(new Queue<int>(new[]{6,5}).Dequeue,new[]{true,true});Check(g.Roll(0)&&g.Over&&g.Winners.Single()==0);}
[Test] public void TestBarbutLose(){var g=new BarbutGame(new Queue<int>(new[]{1,2}).Dequeue,new[]{true,true});Check(g.Roll(0)&&g.Over&&g.Winners.Single()==1);}
[Test] public void TestBarbutPass(){var g=new BarbutGame(new Queue<int>(new[]{4,3}).Dequeue,new[]{true,false,true});Check(g.Roll(0)&&!g.Over&&g.Turn==2);}
[Test] public void TestBarbutStarter(){var p=new[]{true,false,true,true};Check(new BarbutGame(()=>4,p,2).Turn==2&&new BarbutGame(()=>4,p,1).Turn==2&&BarbutGame.Starter(p,4)==0&&BarbutGame.Starter(p,3)==3);}
[Test] public void TestBarbutFair(){var r=new Random(3);var w=new int[4];for(int i=0;i<40000;i++){var g=new BarbutGame(()=>r.Next(1,7),new[]{true,true,true,true},i%4);while(!g.Over)g.Roll(g.Turn);w[g.Winners.Single()]++;}Check(w.All(x=>Math.Abs(x-10000)<400));}
[Test] public void TestBarbutOut(){var g=new BarbutGame(new Queue<int>(new[]{2,2,3,3}).Dequeue,new[]{true,true,true});Check(g.Roll(0)&&g.Out[0]&&g.Turn==1&&g.Roll(1)&&g.Winners.Single()==1);}
}}
