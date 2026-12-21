using System;
using System.Linq;
using static Okey.Core.Dice.DiceEventKind;
namespace Okey.Core.Dice {
public sealed class BuyukZarGame:DiceGame {
 public int[] DieA {get;}
 public int[] DieB {get;}
 public bool[] Contenders {get;}
 public int Round {get;private set;}=1;
 public BuyukZarGame(Func<int> die,bool[] present):base(die){
 Contenders=(bool[])present.Clone();
 DieA=new int[present.Length]; DieB=new int[present.Length];
 Turn=Array.IndexOf(present,true);
 if(Turn<0 || present.Length<2 || present.Length>4)throw new ArgumentException(nameof(present));
 }
 public bool Roll(int seat){
 if(Over||seat!=Turn)return Fail(seat);
 Emit(Rolled,DieA[seat]=die(),DieB[seat]=die());
 var seats=Enumerable.Range(0,Contenders.Length).Where(i=>Contenders[i]).ToArray();
 foreach(int i in seats)if(DieA[i]==0){Turn=i;return true;}
 int best=seats.Max(i=>DieA[i]+DieB[i]);
 foreach(int i in seats)Contenders[i]=DieA[i]+DieB[i]==best;
 Turn=Array.IndexOf(Contenders,true);
 if(Contenders.Count(x=>x)==1)Win();
 else {
 Emit(Tie,value:best); Round++;
 foreach(int i in seats)if(Contenders[i])DieA[i]=DieB[i]=0;
 }
 return true;
 }
}
public static class BuyukZarBot {
 public static bool Act(BuyukZarGame g,int seat)=>!g.Over&&seat==g.Turn&&g.Roll(seat);
}
}
