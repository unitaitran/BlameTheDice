using System;
using System.Linq;
using System.Threading.Tasks;
using BlameTheDice.Design.Reconnect;

internal static class Program
{
    private static int passes;
    private static void Need(bool ok,string label){if(!ok)throw new InvalidOperationException(label);}
    private static void Test(string name,Action action){action();passes++;Console.WriteLine("PASS "+name);}

    private static void Main(){
        Test("initial tickets are unique and not names or public sender IDs",()=>{
            var s=new SeatReservations(6);
            Need(s.TryIssue(0,10,out var a,out var x),"initial a");
            Need(s.TryIssue(1,11,out var b,out var y),"initial b");
            Need(a.Room==b.Room&&a.Room==s.Room&&a.Seat==0&&b.Seat==1,"stable room and different seats");
            Need(a.Secret!=b.Secret&&Convert.FromBase64String(a.Secret).Length==32,"each has 256 bits");
            Need(!s.TryIssue(0,20,out _,out _)&&!s.TryIssue(2,11,out _,out _),"no double allocation");
            Need(x.Seat==0&&y.Seat==1&&x.Epoch==1&&y.Epoch==1,"first bind");
        });
        Test("wrong proof, room, or seat leave reservation intact",()=>{
            var s=new SeatReservations(3);
            s.TryIssue(1,12,out var own,out var full);s.TryIssue(2,13,out var other,out _);
            Need(s.Disconnect(full,1),"disconnect");
            Need(!s.TryResume(new ResumeTicket(Guid.NewGuid(),1,own.Secret),22,2,out _),"wrong room");
            Need(!s.TryResume(new ResumeTicket(s.Room,2,own.Secret),22,2,out _),"wrong seat");
            Need(!s.TryResume(new ResumeTicket(s.Room,1,other.Secret),22,2,out _),"wrong proof");
            Need(!s.TryResume(new ResumeTicket(s.Room,1,new string('?',44)),22,2,out _),"malformed");
            Need(s.GetState(1,2)==LeaseState.Reserved,"stay reserved");
            Need(s.TryResume(own,22,2,out var resumed)&&resumed.Seat==1,"right proof");
        });
        Test("grace is exclusive at deadline and never extended by attempts",()=>{
            var s=new SeatReservations(2,30);
            s.TryIssue(1,12,out var own,out var full);s.Disconnect(full,20);
            Need(s.GetState(1,49.99)==LeaseState.Reserved,"before deadline");
            Need(!s.TryResume(own,40,50,out _),"deadline excluded");
            Need(s.GetState(1,50)==LeaseState.Expired,"expired");
            Need(!s.TryResume(own,40,51,out _),"no refresh");
            Need(!s.TryIssue(1,40,out _,out _),"still same roster");
        });
        Test("single rebind wins even if two callbacks race",()=>{
            var s=new SeatReservations(2);
            s.TryIssue(1,12,out var own,out var full);s.Disconnect(full,1);
            var won=new bool[2];
            Parallel.Invoke(()=>won[0]=s.TryResume(own,20,2,out _),()=>won[1]=s.TryResume(own,21,2,out _));
            Need(won.Count(x=>x)==1,"exactly one winner");
            Need(!s.TryResume(own,22,3,out _),"can't evict active connection");
        });
        Test("old reused transport cannot command or release new binding",()=>{
            var s=new SeatReservations(2);
            s.TryIssue(1,12,out var own,out var old);
            Need(s.TryAcceptIntent(12,old.Epoch,1,5,5,out _),"old legitimate intent");
            Need(s.Disconnect(old,1),"old disconnect");
            Need(!s.TryAcceptIntent(12,old.Epoch,2,5,5,out _),"detached sender");
            Need(s.TryResume(own,12,2,out var current),"reuse id via new handshake");
            Need(current.Epoch!=old.Epoch,"epoch changed");
            Need(!s.Disconnect(old,2),"stale disconnect");
            Need(!s.TryAcceptIntent(12,old.Epoch,2,5,5,out _),"old epoch despite reuse");
            Need(s.TryAcceptIntent(12,current.Epoch,1,5,5,out int seat)&&seat==1,"new valid only");
        });
        Test("wrong gameplay window and duplicate sequence have no effect",()=>{
            var s=new SeatReservations(2);s.TryIssue(0,10,out _,out var b);
            Need(!s.TryAcceptIntent(10,b.Epoch,1,18,19,out _),"obsolete phase");
            Need(!s.TryAcceptIntent(10,b.Epoch,0,19,19,out _),"no zero sequence");
            Need(s.TryAcceptIntent(10,b.Epoch,1,19,19,out _),"same sequence works in valid phase");
            Need(!s.TryAcceptIntent(10,b.Epoch,1,19,19,out _),"duplicate does not replay");
        });
        Test("board/mini data is unchanged and private view follows active binding",()=>{
            var s=new SeatReservations(6);s.TryIssue(1,11,out var a,out var before);s.TryIssue(2,12,out _,out _);
            var node=new[]{0,21,8};var inventory=new[]{0,7,4};var progress=new[]{0,2,3};const int active=1;
            int PrivateFor(ulong sender)=>s.TryGetBinding(sender,out var b)&&b.Seat==active?inventory[b.Seat]:0;
            Need(PrivateFor(11)==7&&PrivateFor(12)==0,"before rebind");
            s.Disconnect(before,5);
            Need(PrivateFor(11)==0&&PrivateFor(12)==0&&PrivateFor(99)==0,"detached privacy");
            Need(s.TryResume(a,19,6,out var after),"rebound");
            Need(PrivateFor(19)==7&&PrivateFor(11)==0&&PrivateFor(12)==0,"private delivery only to the authenticated owner");
            Need(node[after.Seat]==21&&progress[after.Seat]==2,"stable domain data");
        });
        Test("invalid clock or host close cannot revive a lease",()=>{
            var s=new SeatReservations(8);s.TryIssue(7,30,out var a,out var b);
            Need(!s.Disconnect(b,double.NaN)&&s.Disconnect(b,3),"clock must be valid");
            Need(!s.TryResume(a,31,2,out _),"clock must be monotonic");
            s.Close();
            Need(!s.TryResume(a,31,4,out _)&&!s.TryGetBinding(30,out _),"host ended");
        });
        Console.WriteLine($"{passes} prototype checks passed");
    }
}

