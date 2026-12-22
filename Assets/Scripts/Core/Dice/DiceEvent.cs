using System;
using System.Collections.Generic;
namespace Okey.Core.Dice {
public enum DiceEventKind { Rolled, Tie, Won, Lost, NoDecision, Moved, Hit, BoreOff, NoMoves, TurnOver, MatchOver, Error }
public readonly struct DiceEvent {
 public readonly DiceEventKind Kind;
 public readonly int Seat,A,B,Value;
 public readonly string Message;
 public DiceEvent(DiceEventKind kind,int seat,int a=0,int b=0,int value=0,string message=""){
 Kind=kind; Seat=seat; A=a; B=b; Value=value; Message=message;
 }
}
public abstract class DiceGame {
 protected readonly Func<int> die;
 protected DiceGame(Func<int> die){this.die=die;}
 public int Turn {get;protected set;}
 public bool Over=>Turn==-1;
 public int[] Winners {get;private set;}=Array.Empty<int>();
 public string LastError {get;private set;}="";
 List<DiceEvent> events=new();
 public List<DiceEvent> TakeEvents(){var result=events;events=new();return result;}
 protected void Emit(DiceEventKind kind,int a=0,int b=0,int value=0)=>events.Add(new DiceEvent(kind,Turn,a,b,value));
 protected bool Fail(int seat){
 LastError=Over?"Oyun bitti.":seat!=Turn?"Sıra sizde değil.":"Geçersiz işlem.";
 events.Add(new DiceEvent(DiceEventKind.Error,seat,message:LastError));return false;
 }
 protected void Win(){Winners=new[]{Turn};Emit(DiceEventKind.Won);Emit(DiceEventKind.MatchOver);Turn=-1;}
}
}
