using System;
using System.Collections.Generic;
using Okey.Core.Bot;
using static Okey.Core.Dice.DiceEventKind;
namespace Okey.Core.Dice {
public enum TavlaStage { Opening, Rolling, Moving, Over }
public readonly struct TavlaMove {
 public readonly int From,To,Die;
 public TavlaMove(int from,int to,int die){From=from;To=to;Die=die;}
}
public sealed class TavlaGame:DiceGame {
 public const int BarPoint=24;
 public int[] Points {get;}=new int[24];
 public int[] Bar {get;}=new int[2];
 public int[] Off {get;}=new int[2];
 public int[] OpeningRoll {get;}=new int[2];
 public int[] Remaining {get;private set;}=Array.Empty<int>();
 public int[] LastRoll {get;private set;}=Array.Empty<int>();
 public TavlaStage Stage {get;private set;}
 public bool Mars {get;private set;}
 readonly Queue<TavlaMove> plan=new();
 public TavlaGame(Func<int> die):base(die){
 Points[23]=2;Points[12]=5;Points[7]=3;Points[5]=5;
 Points[0]=-2;Points[11]=-5;Points[16]=-3;Points[18]=-5;
 }
 static int Sign(int s)=>1-2*s;
 static int Index(int s,int distance)=>s==0?distance-1:24-distance;
 public int Pips(int seat){
 int total=25*Bar[seat];
 for(int d=1;d<=24;d++)total+=d*Math.Max(0,Points[Index(seat,d)]*Sign(seat));
 return total;
 }
 public bool Roll(int seat){
 if(Over||Turn!=seat||Stage==TavlaStage.Moving)return Fail(seat);
 int a=die(),b;
 if(Stage==TavlaStage.Opening){
 Emit(Rolled,a); OpeningRoll[seat]=a;
 if(seat==0){Turn=1;return true;}
 b=a;a=OpeningRoll[0];
 if(a==b){Emit(Tie);OpeningRoll[0]=OpeningRoll[1]=0;Turn=0;return true;}
 Turn=a>b?0:1;
 }else {b=die();Emit(Rolled,a,b);}
 LastRoll=new[]{a,b};
 Remaining=a==b?new[]{a,a,a,a}:new[]{a,b};
 Stage=TavlaStage.Moving;
 if(!Any()){Emit(NoMoves);Pass();}
 return true;
 }
 void Pass(){
 Emit(TurnOver);Turn=1-Turn;Stage=TavlaStage.Rolling;
 Remaining=Array.Empty<int>();plan.Clear();
 }
 // Distances run from 1 at the exit to 25 on the bar.
 IEnumerable<TavlaMove> Candidates(int dieValue){
 int sign=Sign(Turn),far=25;
 if(Bar[Turn]==0){
 far=24;
 while(far>0&&Points[Index(Turn,far)]*sign<=0)far--;
 }
 for(int d=far;d>0;d--){
 int from=d==25?BarPoint:Index(Turn,d);
 if(d!=25&&Points[from]*sign<=0)continue;
 int dest=d-dieValue;
 if(dest>0){
 int to=Index(Turn,dest);
 if(Points[to]*sign>=-1)yield return new TavlaMove(from,to,dieValue);
 }else if(far<=6&&(dest==0||d==far))yield return new TavlaMove(from,-1,dieValue);
 if(d==25)yield break;
 }
 }
 bool Any(){
 foreach(int v in Remaining)foreach(var m in Candidates(v))return true;
 return false;
 }
 bool Apply(TavlaMove m){
 int sign=Sign(Turn);
 if(m.From==24)Bar[Turn]--;else Points[m.From]-=sign;
 if(m.To<0){Off[Turn]++;return false;}
 bool hit=Points[m.To]==-sign;
 if(hit){Bar[1-Turn]++;Points[m.To]=0;}
 Points[m.To]+=sign;return hit;
 }
 void Undo(TavlaMove m,bool hit){
 int sign=Sign(Turn);
 if(m.From==24)Bar[Turn]++;else Points[m.From]+=sign;
 if(m.To<0)Off[Turn]--;
 else Points[m.To]-=sign;
 if(hit){Bar[1-Turn]--;Points[m.To]=-sign;}
 }
 // Explore both die orders. Equal dice share a single branch at each depth.
 List<TavlaMove> Search(bool hard){
 var legal=new List<TavlaMove>();
 var path=new TavlaMove[Remaining.Length];
 int max=0,high=0,score=int.MinValue;
 void Visit(int depth,int mask){
 bool extended=false;
 int previous=0;
 for(int i=0;i<Remaining.Length;i++){
 int v=Remaining[i];
 if((mask&(1<<i))!=0||previous==v)continue;
 previous=v;
 foreach(var m in Candidates(v)){
 extended=true;path[depth]=m;
 bool hit=Apply(m);
 Visit(depth+1,mask|(1<<i));
 Undo(m,hit);
 }
 }
 if(extended||depth==0||depth<max)return;
 var first=path[0];
 if(depth==max&&depth==1&&first.Die<high)return;
 if(depth>max||(depth==1&&first.Die>high)){
 max=depth;high=first.Die;legal.Clear();score=int.MinValue;
 }
 if(!legal.Contains(first))legal.Add(first);
 if(!hard)return;
 int value=Evaluate(Turn)-Evaluate(1-Turn);
 if(value<=score)return;
 score=value;plan.Clear();
 for(int i=0;i<depth;i++)plan.Enqueue(path[i]);
 }
 Visit(0,0);return legal;
 }
 int Evaluate(int s){
 int score=-Pips(s)+Off[s]*5-Bar[s]*15,run=0;
 for(int d=1;d<=24;d++){
 int n=Points[Index(s,d)]*Sign(s);
 if(n>=2){score+=(d<=6?9:4)+3*run++;continue;}
 run=0;
 if(n!=1)continue;
 score-=3;
 for(int k=1;k<=6&&k<d;k++)
 if(Points[Index(s,d-k)]*Sign(s)<0)score-=5;
 if(d<=6&&Bar[1-s]>0)score-=6;
 }
 return score;
 }
 public IReadOnlyList<TavlaMove> LegalMoves()=>Stage==TavlaStage.Moving?Search(false):Array.Empty<TavlaMove>();
 public bool Move(int seat,int from,int die){
 if(Over||Turn!=seat)return Fail(seat);
 foreach(var m in LegalMoves())if(m.From==from&&m.Die==die){
 if(plan.Count>0&&plan.Peek().Equals(m))plan.Dequeue();else plan.Clear();
 bool hit=Apply(m);
 Emit(Moved,from,die,m.To);
 if(hit)Emit(Hit,value:m.To);
 if(m.To<0)Emit(BoreOff,value:from);
 var left=new List<int>(Remaining);left.Remove(die);Remaining=left.ToArray();
 if(Off[Turn]==15){Mars=Off[1-Turn]==0;Stage=TavlaStage.Over;Win();}
 else if(!Any())Pass();
 return true;
 }
 return Fail(seat);
 }
 internal TavlaMove Choose(Difficulty difficulty,Random random){
 if(difficulty==Difficulty.Hard){
 if(plan.Count==0)Search(true);
 return plan.Peek();
 }
 var moves=LegalMoves();
 if(difficulty==Difficulty.Easy)return moves[random.Next(moves.Count)];
 int best=int.MinValue,sign=Sign(Turn);
 var choice=moves[0];
 foreach(var m in moves){
 int n=m.To<0?0:Points[m.To]*sign;
 int src=m.From==24?0:Points[m.From]*sign;
 int value=m.Die+(n==-1?14:n==1?10:n==0&&m.To>=0?-4:0)+(src==2?-8:src==1?4:0);
 if(value>best){best=value;choice=m;}
 }
 return choice;
 }
}
public static class TavlaBot {
 public static bool Act(TavlaGame g,int seat,Difficulty d,Random r){
 if(g.Over||seat!=g.Turn)return false;
 if(g.Stage!=TavlaStage.Moving)return g.Roll(seat);
 var m=g.Choose(d,r);return g.Move(seat,m.From,m.Die);
 }
}
}
