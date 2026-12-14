using System;
using System.Collections.Generic;
namespace Saban.Core
{
    public enum SupplyTile { Trail, Depot, Delivery, Mud, Rest, Tools, Hazard }
    public enum SupplyPhase { Lobby, Roll, Walking, Fork, Action, Finished, Minigame, Flight, MiniWaiting }
    public enum SupplyItem { None, Bicycle, Priority, RestChit, Sand, Swap, Plank, Pull }
    public enum SupplyMove { Roll, Branch, End, TakeRice, Deliver, Slow, SendRest, PlaceSand, Swap, Pull, OpenBox, ChooseFlight, AcceptLoot, MiniReady, MiniPress, ClaimGift }

    [Serializable] public sealed class SupplyPawn
    {
        public string Name;
        public int Node, Cargo=1, Delivered, Slow, Immunity, CargoKinds, ArchiveKinds, LampMarks;
        public int Character=-1,MiniTotal,Health=SupplyMap.MaxHealth;
        public SupplyItem Item, Offer;
        public bool HasBox;
        public SupplyItem[] Gifts=Array.Empty<SupplyItem>();
        public bool Human;
    }

    [Serializable] public sealed class SupplyView
    {
        public SupplyPawn[] Players=Array.Empty<SupplyPawn>();
        public SupplyPhase Phase;
        public int Active, Round=1, Roll, Left, Delivered, Goal, LastFrom=-1, LastTo=-1, Revision;
        public string Notice="";
        public bool GoalMet;
        public int LandingSerial, LandingNode=-1, PrivateTargetMask;
        public int RollSerial;
        public int MapId,RoundLimit=10,DeliveredKinds,ArchiveWinnerMask,SpotlightMask;
        public int[] Next(int node)=>SupplyRoomRules.Next(MapId,node,Round);
        public bool MiniOnly,RuntimeFolk;
        public bool ParallelMini,MiniHasChallenge,RequireMiniReady;
        public bool[] MiniReadySeats=Array.Empty<bool>(),MiniAbsentSeats=Array.Empty<bool>();
        public int MiniId,MiniGoatGate=-1,MiniInputSequence=-1;
        public double MiniDeadline=-1;
        public FolkSeatStatus[] MiniSeatStatuses=Array.Empty<FolkSeatStatus>();
        public int MiniStep,MiniPoints;
        public SupplyFolkKind FolkKind=>SupplyFolkRules.ForRound(Round);
        public double CurrentMiniDuration=>RuntimeFolk?SupplyFolkRules.Duration(FolkKind):SupplyGame.MiniDuration;
        public SupplyTile Tile(int node)=>SupplyRoomRules.Tile(MapId,node);
        public double RollUntil=-1;
        public int[] PrivatePull=Array.Empty<int>();
        public long Traps;
        public bool ForcedStop,RescuePending;
        public int FlightSerial,FlightSeat=-1,FlightFrom=-1,FlightTo=-1;
        public int BurstSerial,BurstNode=-1;
        public int[] MiniScores=Array.Empty<int>(),MiniRanks=Array.Empty<int>();
        public double MiniStart=-1;
        public float MiniTarget=.5f;
        public int MiniWinner=-1,MiniWinnerRound;
    }

    // Forward-only schematic game graph. It does not encode historical supply or military routes.
    public static class SupplyMap
    {
        public const int CellCount=60;
        public const int MaxPlayers=SupplyRoomRules.BoardCapacity;
        public const int MaxHealth=4;
        public static readonly int[][] Next = {
            new[]{1},new[]{2},new[]{3,29},new[]{4},new[]{5,50},new[]{6},new[]{7},new[]{8},
            new[]{9},new[]{10},new[]{11},new[]{12},new[]{13},new[]{14},new[]{15,32},new[]{16,56},
            new[]{17,40},new[]{18},new[]{19},new[]{20},new[]{21},new[]{22},new[]{23,59},new[]{24},
            new[]{25},new[]{26},new[]{27},new[]{28,46},new[]{0},new[]{30},new[]{31},new[]{36,12},
            new[]{33},new[]{34},new[]{35},new[]{24},new[]{37},new[]{38,39},new[]{12},new[]{49},
            new[]{41},new[]{42},new[]{43,45},new[]{44},new[]{24},new[]{22},new[]{47},new[]{48},
            new[]{29},new[]{7},new[]{51},new[]{52},new[]{53},new[]{54},new[]{55},new[]{9},
            new[]{57},new[]{58},new[]{18},new[]{19}
        };

        public static readonly SupplyTile[] Tiles = {
            SupplyTile.Depot,SupplyTile.Trail,SupplyTile.Tools,SupplyTile.Mud,SupplyTile.Delivery,SupplyTile.Depot,SupplyTile.Hazard,SupplyTile.Tools,
            SupplyTile.Delivery,SupplyTile.Trail,SupplyTile.Depot,SupplyTile.Trail,SupplyTile.Delivery,SupplyTile.Tools,SupplyTile.Trail,SupplyTile.Depot,
            SupplyTile.Hazard,SupplyTile.Delivery,SupplyTile.Trail,SupplyTile.Tools,SupplyTile.Mud,SupplyTile.Delivery,SupplyTile.Depot,SupplyTile.Trail,
            SupplyTile.Delivery,SupplyTile.Trail,SupplyTile.Hazard,SupplyTile.Tools,SupplyTile.Delivery,SupplyTile.Delivery,SupplyTile.Depot,SupplyTile.Trail,
            SupplyTile.Delivery,SupplyTile.Depot,SupplyTile.Tools,SupplyTile.Trail,SupplyTile.Hazard,SupplyTile.Tools,SupplyTile.Depot,SupplyTile.Delivery,
            SupplyTile.Delivery,SupplyTile.Depot,SupplyTile.Trail,SupplyTile.Mud,SupplyTile.Tools,SupplyTile.Rest,SupplyTile.Rest,SupplyTile.Depot,
            SupplyTile.Tools,SupplyTile.Trail,SupplyTile.Trail,SupplyTile.Tools,SupplyTile.Mud,SupplyTile.Rest,SupplyTile.Hazard,SupplyTile.Depot,
            SupplyTile.Trail,SupplyTile.Depot,SupplyTile.Tools,SupplyTile.Tools
        };
        public const int HomeNode=0;
        public const int MaxRounds=10;
    }

    public sealed class SupplyGame
    {
        public const double MiniDuration=2.65;
        private static readonly SupplyItem[] Loot={SupplyItem.Bicycle,SupplyItem.Priority,SupplyItem.Sand,SupplyItem.Swap,SupplyItem.Plank,SupplyItem.Pull};
        private readonly Func<int> dice;
        private readonly Func<int,int,int> draw;
        private readonly Random random;
        private int[] folkTurnOrder=Array.Empty<int>();
        private FolkParallelRound parallelRound;
        private int miniSerial,parallelState;
        private double parallelResultUntil=-1;
        public SupplyView View { get; } = new SupplyView();

        public SupplyGame(int seed,Func<int> fixedDice=null,Func<int,int,int> fixedDraw=null){
            random=new Random(seed);
            dice=fixedDice??(()=>random.Next(1,7));
            draw=fixedDraw??((a,b)=>random.Next(a,b));
        }

        public void Start(string[] names,bool[] humans,SupplyRoomRules rules=null,int[] characters=null,bool folk=false,bool parallel=false,bool waiting=false){
            var options=(rules??new SupplyRoomRules()).Copy();
            if(names==null||humans==null||names.Length!=humans.Length||names.Length<2||names.Length>options.Capacity)
                throw new ArgumentException($"Match requires two to {options.Capacity} players.");
            var v=View;v.Players=new SupplyPawn[names.Length];
            folkTurnOrder=new int[names.Length];
            for(int i=0;i<folkTurnOrder.Length;i++)folkTurnOrder[i]=i;
            v.MapId=options.Map;v.RoundLimit=options.Rounds;v.MiniOnly=options.MiniOnly;v.RuntimeFolk=folk;v.MiniStep=v.MiniPoints=0;
            v.RequireMiniReady=waiting&&folk;v.MiniReadySeats=v.MiniAbsentSeats=Array.Empty<bool>();v.ParallelMini=parallel&&folk&&options.MiniOnly;parallelRound=null;parallelResultUntil=-1;parallelState=0;
            v.MiniId=0;v.MiniDeadline=-1;v.MiniSeatStatuses=Array.Empty<FolkSeatStatus>();
            for(int i=0;i<names.Length;i++){
                string name=string.IsNullOrWhiteSpace(names[i])?$"Người {i+1}":names[i].Trim();
                v.Players[i]=new SupplyPawn{Name=name.Length>18?name.Substring(0,18):name,Human=humans[i],
                    Node=v.MiniOnly?SupplyMap.HomeNode:SupplyRoomRules.StartNode(v.MapId,i),Cargo=v.MapId==SupplyRoomRules.BachDangMap||SupplyRoomRules.IsArchiveMap(v.MapId)?0:1,Character=characters!=null&&i<characters.Length?Math.Max(0,Math.Min(SupplyRoomRules.CharacterCount-1,characters[i])):-1};
            }
            // The later seat in a two-player river match starts with one cloth crate.
            if(v.MapId==SupplyRoomRules.BachDangMap&&names.Length==2&&!v.MiniOnly){
                v.Players[1].Cargo=1;v.Players[1].CargoKinds=2;
            }
            v.Active=0;v.Round=1;v.Roll=v.Left=v.Delivered=0;v.Goal=SupplyRoomRules.IsArchiveMap(v.MapId)?0:v.MapId==SupplyRoomRules.BachDangMap?3:names.Length*2;v.DeliveredKinds=v.ArchiveWinnerMask=0;v.LastFrom=v.LastTo=-1;
            v.LandingNode=-1;v.LandingSerial=0;v.RollSerial=0;v.RollUntil=-1;v.GoalMet=false;v.Traps=0;v.MiniScores=Array.Empty<int>();v.MiniRanks=Array.Empty<int>();
            v.MiniStart=-1;v.MiniTarget=.5f;v.MiniWinner=-1;v.MiniWinnerRound=0;v.FlightSerial=0;
            v.FlightSeat=v.FlightFrom=v.FlightTo=-1;v.ForcedStop=false;v.RescuePending=false;v.BurstSerial=0;v.BurstNode=-1;
            if(v.MiniOnly){StartMinigame();return;}
            v.Phase=SupplyPhase.Roll;Stamp("Gieo xúc xắc để bắt đầu.");
        }

        private void Stamp(string line){
            var v=View;
            v.SpotlightMask=v.MapId==SupplyRoomRules.CuChiMap&&!v.MiniOnly?SupplyRoomRules.SpotlightForRound(v.Round):0;
            v.Notice=line;v.Revision++;
        }
        private static bool HasTrap(SupplyView v,int node)=>(v.Traps&(1L<<node))!=0;
        private static bool GoodNode(int n)=>n>=0&&n<SupplyMap.CellCount;
        private static int Cap(SupplyPawn p)=>p.Item==SupplyItem.Bicycle?2:1;

        public SupplyView ViewFor(int seat){
            var v=View;
            bool see=!v.ParallelMini&&seat>=0&&seat==v.Active&&seat<v.Players.Length&&v.Phase!=SupplyPhase.MiniWaiting&&v.Phase!=SupplyPhase.Lobby&&v.Phase!=SupplyPhase.Finished;
            var r=new SupplyView{
                Phase=v.Phase,Active=v.Active,Round=v.Round,Roll=v.Roll,Left=v.Left,Delivered=v.Delivered,
                MapId=v.MapId,DeliveredKinds=v.DeliveredKinds,ArchiveWinnerMask=v.ArchiveWinnerMask,SpotlightMask=v.SpotlightMask,RoundLimit=v.RoundLimit,MiniOnly=v.MiniOnly,RuntimeFolk=v.RuntimeFolk,RollSerial=v.RollSerial,RollUntil=v.RollUntil,Goal=v.Goal,LastFrom=v.LastFrom,LastTo=v.LastTo,Revision=v.Revision,Notice=v.Notice,GoalMet=v.GoalMet,
                LandingSerial=v.LandingSerial,LandingNode=v.LandingNode,ForcedStop=v.ForcedStop,RescuePending=v.RescuePending,Traps=v.Traps,
                FlightSerial=v.FlightSerial,FlightSeat=v.FlightSeat,FlightFrom=v.FlightFrom,FlightTo=v.FlightTo,
                BurstSerial=v.BurstSerial,BurstNode=v.BurstNode,
                RequireMiniReady=v.RequireMiniReady,MiniReadySeats=(bool[])v.MiniReadySeats.Clone(),MiniAbsentSeats=(bool[])v.MiniAbsentSeats.Clone(),ParallelMini=v.ParallelMini,MiniId=v.MiniId,MiniDeadline=v.MiniDeadline,MiniSeatStatuses=(FolkSeatStatus[])v.MiniSeatStatuses.Clone(),
                MiniStart=v.MiniStart,MiniTarget=v.RuntimeFolk&&!see ? .5f : v.MiniTarget,MiniStep=see?v.MiniStep:0,MiniPoints=see?v.MiniPoints:0,MiniWinner=v.MiniWinner,MiniWinnerRound=v.MiniWinnerRound,
                MiniScores=(int[])v.MiniScores.Clone(),MiniRanks=(int[])v.MiniRanks.Clone(),Players=new SupplyPawn[v.Players.Length]
            };
            if(v.ParallelMini&&v.Phase==SupplyPhase.Minigame&&parallelRound!=null){
                var own=parallelRound.SnapshotFor(seat).OwnChallenge;
                if(own.HasValue){
                    r.MiniHasChallenge=true;r.MiniTarget=own.Value.Seed;r.MiniStep=own.Value.Step;
                    r.MiniInputSequence=own.Value.LastSequence;
                    if(v.FolkKind==SupplyFolkKind.BlindmansBuff)r.MiniGoatGate=own.Value.GoatGate;
                }
            }
            if(see){r.PrivateTargetMask=Targets(seat);r.PrivatePull=GetPullPreview(seat);}
            for(int i=0;i<v.Players.Length;i++){
                var p=v.Players[i];bool visible=see&&i==seat;
                r.Players[i]=new SupplyPawn{Name=p.Name,Node=p.Node,Human=p.Human,Delivered=p.Delivered,LampMarks=p.LampMarks,Character=p.Character,MiniTotal=p.MiniTotal,
                    Cargo=visible?p.Cargo:0,CargoKinds=visible?p.CargoKinds:0,ArchiveKinds=visible?p.ArchiveKinds:0,Health=visible?p.Health:0,Item=visible?p.Item:SupplyItem.None,Slow=visible?p.Slow:0,
                    Immunity=visible?p.Immunity:0,HasBox=visible&&p.HasBox,Offer=visible?p.Offer:SupplyItem.None,
                    Gifts=visible?(SupplyItem[])p.Gifts.Clone():Array.Empty<SupplyItem>()};
            }
            return r;
        }

        public int Targets(int seat){
            if(seat<0||seat>=View.Players.Length)return 0;
            int mask=0;
            for(int j=0;j<View.Players.Length;j++)
                if(CanAct(seat,SupplyMove.Slow,j)||CanAct(seat,SupplyMove.Swap,j)||
                    CanAct(seat,SupplyMove.Pull,j)||CanAct(seat,SupplyMove.SendRest,j))mask|=1<<j;
            return mask;
        }

        public int[] GetPullPreview(int seat){
            if(seat<0||seat>=View.Players.Length||View.Players[seat].Item!=SupplyItem.Pull)return Array.Empty<int>();
            int[] result=new int[View.Players.Length];
            for(int j=0;j<result.Length;j++)result[j]=CanAct(seat,SupplyMove.Pull,j)?
                SupplyGeometry.PullDestination(View.MapId,View.Players[seat].Node,View.Players[j].Node):-1;
            return result;
        }

        public bool CanAct(int player,SupplyMove move,int arg=0){
            var v=View;
            if(player<0||player!=v.Active||player>=v.Players.Length)return false;
            var p=v.Players[player];var tile=View.Tile(p.Node);
            if(move==SupplyMove.Roll)return v.Phase==SupplyPhase.Roll;
            if(move==SupplyMove.Branch)return v.Phase==SupplyPhase.Fork&&Array.IndexOf(v.Next(p.Node),arg)>=0;
            if(SupplyRoomRules.IsArchiveMap(v.MapId))
                return v.Phase==SupplyPhase.Action&&(move==SupplyMove.End||move==SupplyMove.Deliver&&tile==SupplyTile.Delivery&&p.ArchiveKinds==7);
            if(move==SupplyMove.ChooseFlight)return v.Phase==SupplyPhase.Flight&&GoodNode(arg);
            if(v.Phase!=SupplyPhase.Action)return false;
            if(v.RescuePending)return move==SupplyMove.End;
            switch(move){
                case SupplyMove.End:return true;
                case SupplyMove.TakeRice:return tile==SupplyTile.Depot&&(v.MapId==SupplyRoomRules.BachDangMap?SupplyRoomRules.CanTakeCrate(p.Node,p.CargoKinds,v.DeliveredKinds,Cap(p)):p.Cargo<Cap(p));
                case SupplyMove.Deliver:return tile==SupplyTile.Delivery&&(v.MapId==SupplyRoomRules.BachDangMap?SupplyRoomRules.CanDeliverCrate(p.CargoKinds,v.DeliveredKinds):p.Cargo>0);
                case SupplyMove.AcceptLoot:return p.Offer!=SupplyItem.None;
                case SupplyMove.ClaimGift:return p.Gifts.Length>0;
                case SupplyMove.PlaceSand:return p.Item==SupplyItem.Sand&&!HasTrap(v,p.Node);
                case SupplyMove.OpenBox:return p.HasBox;
                case SupplyMove.Slow:
                case SupplyMove.Swap:
                case SupplyMove.Pull:
                case SupplyMove.SendRest:
                    if(arg<0||arg>=v.Players.Length||arg==player)return false;
                    var target=v.Players[arg];
                    if(target.Immunity>0||!SupplyGeometry.InRange(v.MapId,p.Node,target.Node))return false;
                    return move switch {
                        SupplyMove.Slow=>p.Item==SupplyItem.Priority&&target.Slow==0,
                        SupplyMove.Swap=>p.Item==SupplyItem.Swap&&p.Node!=target.Node,
                        SupplyMove.Pull=>p.Item==SupplyItem.Pull&&SupplyGeometry.PullDestination(v.MapId,p.Node,target.Node)>=0,
                        _=>p.Item==SupplyItem.RestChit&&p.Node==target.Node&&target.Node!=SupplyMap.HomeNode
                    };
                default:return false;
            }
        }

        public bool Command(int player,SupplyMove move,int arg=0){
            if(!CanAct(player,move,arg))return false;
            var v=View;var p=v.Players[player];
            if(move==SupplyMove.Roll){
                p.Offer=SupplyItem.None;v.ForcedStop=false;
                v.RollSerial++;
                v.Roll=Math.Max(1,Math.Min(dice(),6));
                bool slow=p.Slow>0;p.Slow=0;v.Left=Math.Max(1,v.Roll-(slow?2:0));
                PrepareWalking(slow?$"Xúc xắc {v.Roll}. Chậm: còn {v.Left} bước.":$"Xúc xắc: {v.Roll} bước.");
                return true;
            }
            if(move==SupplyMove.Branch){Step(arg);return true;}
            if(v.RescuePending&&move==SupplyMove.End){
                p.Node=SupplyMap.HomeNode;p.Health=SupplyMap.MaxHealth;p.Slow=0;v.RescuePending=false;
                Advance($"{p.Name} về ô xuất phát và hồi tim.");return true;
            }
            if(move==SupplyMove.OpenBox){
                p.HasBox=false;
                if(draw(0,3)!=0){v.Phase=SupplyPhase.Flight;Stamp("Hộp đen: có chuyến bay! Chọn một ô để tới.");}
                else{
                    v.BurstSerial++;v.BurstNode=p.Node;
                    p.Node=SupplyMap.HomeNode;p.Cargo=p.CargoKinds=0;
                    Advance($"Hộp đen nổ! {p.Name} về ô đầu và mất gạo đang chở.");
                }
                return true;
            }
            if(move==SupplyMove.ChooseFlight){
                v.FlightSerial++;v.FlightSeat=player;v.FlightFrom=p.Node;v.FlightTo=arg;p.Node=arg;
                Advance($"{p.Name} vừa đáp xuống ô {arg+1}. Hết lượt.");
                return true;
            }
            string outcome;
            switch(move){
                case SupplyMove.TakeRice when v.MapId==SupplyRoomRules.BachDangMap:
                    p.CargoKinds=(p.CargoKinds&~v.DeliveredKinds)|SupplyRoomRules.CrateAt(p.Node);
                    p.Cargo=SupplyRoomRules.CrateCount(p.CargoKinds);
                    outcome=$"{p.Name} đã nhận kiện hàng.";break;
                case SupplyMove.Deliver when SupplyRoomRules.IsArchiveMap(v.MapId):
                    p.ArchiveKinds=0;p.Delivered++;v.Delivered++;
                    int theme=SupplyRoomRules.DeskTheme(v.MapId,p.Node);
                    bool lamp=(theme&SupplyRoomRules.SpotlightForRound(v.Round))!=0;
                    if(lamp)p.LampMarks++;
                    outcome=lamp?$"{p.Name} đã mở trưng bày và nhận 1 Dấu đèn.":$"{p.Name} đã nộp một bộ tư liệu.";break;
                case SupplyMove.Deliver when v.MapId==SupplyRoomRules.BachDangMap:
                    int delivered=p.CargoKinds&~v.DeliveredKinds;
                    p.Delivered+=SupplyRoomRules.CrateCount(delivered);
                    v.DeliveredKinds|=delivered;v.Delivered=SupplyRoomRules.CrateCount(v.DeliveredKinds);
                    p.CargoKinds&=~delivered;p.Cargo=SupplyRoomRules.CrateCount(p.CargoKinds);
                    outcome=$"{p.Name} đã giao kiện hàng về chợ!";break;
                case SupplyMove.TakeRice:p.Cargo=Cap(p);outcome=$"{p.Name} đã nhận gạo.";break;
                case SupplyMove.Deliver:
                    outcome=$"{p.Name} vừa giao {p.Cargo} bao gạo!";
                    p.Delivered+=p.Cargo;v.Delivered+=p.Cargo;p.Cargo=0;break;
                case SupplyMove.AcceptLoot:p.Item=p.Offer;outcome=$"{p.Name} đổi vật dụng.";break;
                case SupplyMove.ClaimGift:
                    p.Item=p.Gifts[0];
                    var remaining=new SupplyItem[p.Gifts.Length-1];
                    Array.Copy(p.Gifts,1,remaining,0,remaining.Length);p.Gifts=remaining;
                    outcome=$"{p.Name} dùng một phần quà minigame.";break;
                case SupplyMove.PlaceSand:v.Traps|=1L<<p.Node;p.Item=SupplyItem.None;outcome=$"{p.Name} đã rải cát.";break;
                case SupplyMove.Slow:
                    v.Players[arg].Slow=1;v.Players[arg].Immunity=1;p.Item=SupplyItem.None;
                    outcome=$"{v.Players[arg].Name} chậm 2 bước ở lượt sau.";break;
                case SupplyMove.Swap:{
                    var q=v.Players[arg];int old=p.Node;p.Node=q.Node;q.Node=old;
                    q.Immunity=1;p.Item=SupplyItem.None;outcome=$"{p.Name} và {q.Name} đổi chỗ.";break;
                }
                case SupplyMove.Pull:{
                    var q=v.Players[arg];
                    q.Node=SupplyGeometry.PullDestination(v.MapId,p.Node,q.Node);q.Immunity=1;p.Item=SupplyItem.None;
                    outcome=$"{q.Name} được kéo sang ô {q.Node+1}.";break;
                }
                case SupplyMove.SendRest:
                    v.Players[arg].Node=SupplyMap.HomeNode;v.Players[arg].Immunity=1;p.Item=SupplyItem.None;
                    outcome=$"{v.Players[arg].Name} về kho xuất phát.";break;
                default:outcome=$"{p.Name} kết thúc lượt.";break;
            }
            Advance(outcome);
            return true;
        }

        public bool StepAutomatic(){
            if(View.Phase!=SupplyPhase.Walking)return false;
            Step(View.Next(View.Players[View.Active].Node)[0]);return true;
        }
        // Host recovery follows a public route without volunteering equipment; normal landing effects still apply.
        // This is deliberately not a network command a guest may send.
        public bool StepMainPathWithoutItems(){
            if(View.Phase!=SupplyPhase.Fork&&View.Phase!=SupplyPhase.Walking)return false;
            var v=View;var next=v.Next(v.Players[v.Active].Node);
            if(next.Length==0)return false;
            int destination=next[0];
            // Prefer the primary path unless it would trigger an obstacle that offers automatic plank use.
            // The choice is based on the public board, never on the pawn's private inventory.
            bool NeedsPlank(int node)=>v.Left>1?HasTrap(v,node):v.Tile(node)==SupplyTile.Mud;
            if(NeedsPlank(destination))
                foreach(int option in next)if(!NeedsPlank(option)){destination=option;break;}
            Step(destination,true);return true;
        }
        private void Step(int destination,bool publicOnly=false){
            var v=View;var p=v.Players[v.Active];
            v.LastFrom=p.Node;v.LastTo=destination;p.Node=destination;v.Left--;
            if(v.Left>0&&HasTrap(v,destination)){
                v.Traps&=~(1L<<destination);
                if(!publicOnly&&p.Item==SupplyItem.Plank){p.Item=SupplyItem.None;PrepareWalking("Ván vượt lầy giúp đi qua bẫy cát.");return;}
                v.ForcedStop=true;v.Left=0;
                Land("Bẫy cát! Dừng ở đây, không nhận đồ từ ô Vật dụng.",publicOnly);
                return;
            }
            if(v.Left>0){PrepareWalking($"Còn {v.Left} bước.");return;}
            Land("",publicOnly);
        }
        private void Land(string forcedNotice,bool publicOnly){
            var v=View;var p=v.Players[v.Active];int tile=p.Node;
            v.LandingSerial++;v.LandingNode=tile;v.Phase=SupplyPhase.Action;
            string notice;
            switch(v.Tile(tile)){
                case SupplyTile.Hazard:
                    if(!v.ForcedStop){
                        p.Health=Math.Max(0,p.Health-1);v.RescuePending=p.Health==0;
                        v.BurstSerial++;v.BurstNode=tile;
                        notice=v.RescuePending?"Hết tim. Về ô xuất phát.":"Ô bom: mất 1 tim.";
                    }else notice="Bẫy cát đã chặn lượt.";
                    break;
                case SupplyTile.Mud:
                    if(!publicOnly&&p.Item==SupplyItem.Plank){p.Item=SupplyItem.None;notice="Dùng ván vượt lầy, không bị chậm.";}
                    else{p.Slow=1;notice="Đường lầy: lượt sau đi ít hơn 2 bước.";}
                    break;
                case SupplyTile.Rest:p.Slow=0;notice="Trạm nghỉ: xóa hiệu ứng chậm.";break;
                case SupplyTile.Tools:
                    if(!v.ForcedStop){
                        var loot=Loot[draw(0,Loot.Length)];
                        if(p.Item==SupplyItem.None)p.Item=loot;else p.Offer=loot;
                    }
                    notice=v.ForcedStop?"Không nhận đồ khi bị bẫy chặn.":"Dừng đúng ô Vật dụng.";
                    break;
                case SupplyTile.Depot when SupplyRoomRules.IsArchiveMap(v.MapId):
                    int archive=SupplyRoomRules.ArchiveAt(v.MapId,tile);
                    p.ArchiveKinds|=archive;
                    notice="Quầy bản sao tư liệu.";break;
                case SupplyTile.Delivery when SupplyRoomRules.IsArchiveMap(v.MapId):
                    notice="Bàn tiếp nhận tư liệu.";break;
                case SupplyTile.Depot when v.MapId==SupplyRoomRules.BachDangMap:notice="Điểm nhận kiện hàng.";break;
                case SupplyTile.Delivery when v.MapId==SupplyRoomRules.BachDangMap:notice="Chợ nhận kiện hàng.";break;
                case SupplyTile.Depot:notice="Kho gạo.";break;
                case SupplyTile.Delivery:notice="Điểm giao gạo.";break;
                default:notice="Đã tới ô đường.";break;
            }
            Stamp(string.IsNullOrEmpty(forcedNotice)?notice:forcedNotice);
        }

        private void PrepareWalking(string notice){
            var v=View;
            v.Phase=v.Next(v.Players[v.Active].Node).Length>1?SupplyPhase.Fork:SupplyPhase.Walking;
            Stamp(notice);
        }
        private bool BoardGoalMet(){
            var v=View;
            return SupplyRoomRules.IsArchiveMap(v.MapId)?v.Delivered>0:v.Delivered>=v.Goal;
        }
        private bool BoardIsFinal(){
            var v=View;
            return v.Round>=v.RoundLimit||!SupplyRoomRules.IsArchiveMap(v.MapId)&&BoardGoalMet();
        }
        private void FinishBoard(string outcome){
            var v=View;
            if(SupplyRoomRules.IsArchiveMap(v.MapId)){
                int best=-1;
                for(int i=0;i<v.Players.Length;i++){
                    var p=v.Players[i];
                    int score=4*(SupplyMap.MaxRounds+1)*p.Delivered+4*p.LampMarks+SupplyRoomRules.CrateCount(p.ArchiveKinds);
                    if(score>best){best=score;v.ArchiveWinnerMask=0;}
                    if(score==best)v.ArchiveWinnerMask|=1<<i;
                }
            }
            v.GoalMet=BoardGoalMet();v.Phase=SupplyPhase.Finished;Stamp(outcome);
        }
        private void Advance(string outcome){
            var v=View;var p=v.Players[v.Active];p.Offer=SupplyItem.None;
            if(p.Immunity>0)p.Immunity--;
            int next=v.RuntimeFolk?Array.IndexOf(folkTurnOrder,v.Active)+1:v.Active+1;
            if(next>=v.Players.Length){
                v.Active=0;
                if(!v.RuntimeFolk&&BoardIsFinal()){
                    FinishBoard(outcome);return;
                }
                StartMinigame();return;
            }
            v.Active=v.RuntimeFolk?folkTurnOrder[next]:next;
            StartTurn(outcome);
        }
        private void StartMinigame(){
            var v=View;
            if(!v.RequireMiniReady){EnterMinigame();return;}
            v.Phase=SupplyPhase.MiniWaiting;v.MiniStart=-1;v.MiniDeadline=-1;v.MiniId=++miniSerial;
            v.MiniReadySeats=new bool[v.Players.Length];v.MiniAbsentSeats=new bool[v.Players.Length];
            Stamp(SupplyFolkRules.DisplayName(v.FolkKind));
            TickMiniWaiting();
        }

        public bool TickMiniWaiting(){
            var v=View;
            if(v.Phase!=SupplyPhase.MiniWaiting)return false;
            bool changed=false,all=true;
            for(int i=0;i<v.Players.Length;i++){
                bool absent=!v.Players[i].Human;
                if(v.MiniAbsentSeats[i]!=absent){v.MiniAbsentSeats[i]=absent;changed=true;}
                if(!absent&&!v.MiniReadySeats[i])all=false;
            }
            if(all){EnterMinigame();return true;}
            if(changed)Stamp(SupplyFolkRules.DisplayName(v.FolkKind));
            return changed;
        }

        private void EnterMinigame(){
            var v=View;
            v.Active=0;v.Phase=SupplyPhase.Minigame;v.MiniStart=-1;v.MiniStep=v.MiniPoints=0;
            if(v.ParallelMini){
                parallelRound=null;parallelResultUntil=-1;parallelState=0;
                v.MiniId=0;v.MiniDeadline=-1;v.MiniTarget=.5f;
                v.MiniRanks=Array.Empty<int>();v.MiniSeatStatuses=new FolkSeatStatus[v.Players.Length];
            }
            else v.MiniTarget=.38f+(float)random.NextDouble()*.28f;
            v.MiniScores=new int[v.Players.Length];
            for(int i=0;i<v.MiniScores.Length;i++)v.MiniScores[i]=-1;
            if(v.RuntimeFolk)Stamp(SupplyFolkRules.DisplayName(v.FolkKind));
            else Stamp(v.MiniOnly?"Canh nhịp · tính điểm qua các vòng.":"Canh nhịp · quà ngẫu nhiên theo hạng.");
        }
        private void StartTurn(string notice){
            var v=View;v.Phase=SupplyPhase.Roll;v.Roll=v.Left=0;v.ForcedStop=false;Stamp(notice);
        }

        // Parallel contests are opt-in and only used by Mini-only matches. Tick with the authoritative network clock.
        public bool TickParallel(double hostNow){
            var v=View;
            if(!v.ParallelMini||v.Phase!=SupplyPhase.Minigame||double.IsNaN(hostNow)||double.IsInfinity(hostNow))return false;
            int revision=v.Revision;
            if(parallelRound==null){
                var ids=new int[v.Players.Length];
                for(int i=0;i<ids.Length;i++)ids[i]=i;
                parallelRound=new FolkParallelRound(++miniSerial,v.FolkKind,ids,hostNow+3,(uint)random.Next());
                v.MiniId=parallelRound.MiniId;v.MiniStart=parallelRound.StartAt;v.MiniDeadline=parallelRound.Deadline;
                parallelState=0;
                RefreshParallelStatuses();
                Stamp(SupplyFolkRules.DisplayName(v.FolkKind));
            }
            if(parallelResultUntil>=0){
                if(hostNow>=parallelResultUntil){
                    if(v.Round>=v.RoundLimit){v.Phase=SupplyPhase.Finished;v.GoalMet=true;Stamp("Đã kết thúc minigame.");}
                    else {v.Round++;StartMinigame();}
                }
                return v.Revision!=revision;
            }

            double elapsed=hostNow-parallelRound.StartAt;
            int state=elapsed<0?0:(v.FolkKind==SupplyFolkKind.BlindmansBuff&&elapsed<SupplyFolkRules.RevealTime?1:2);
            bool changed=state>parallelState;
            if(changed)parallelState=state;
            // Simulated players appear to finish near the end, not instantly on countdown.
            double botTime=parallelRound.StartAt+v.CurrentMiniDuration*.80;
            if(hostNow>=botTime&&!parallelRound.Finished&&parallelState!=3){
                double submitAt=hostNow<parallelRound.Deadline?hostNow:botTime;
                for(int i=0;i<v.Players.Length;i++)
                    if(!v.Players[i].Human)changed|=parallelRound.SubmitBot(i,submitAt,.39+random.NextDouble()*.49);
                parallelState=3;
            }
            if(parallelRound.Advance(hostNow))changed=true;
            if(parallelRound.Finished)PublishParallelResults(hostNow);
            else if(changed){RefreshParallelStatuses();Stamp("Minigame đang diễn ra.");}
            return v.Revision!=revision;
        }

        public bool PressParallel(int authenticatedSeat,int miniId,int sequence,int arg,double hostNow){
            var v=View;
            if(!v.ParallelMini||v.Phase!=SupplyPhase.Minigame||parallelRound==null||
                authenticatedSeat<0||authenticatedSeat>=v.Players.Length||!v.Players[authenticatedSeat].Human)return false;

            var result=parallelRound.Submit(authenticatedSeat,miniId,sequence,arg,hostNow);
            if(result==FolkInputResult.Rejected)return false;
            RefreshParallelStatuses();
            if(parallelRound.Finished)PublishParallelResults(hostNow);
            else Stamp("Minigame đang diễn ra.");
            return true;
        }

        private void RefreshParallelStatuses(){
            var states=parallelRound.SnapshotFor(null).Seats;
            var v=View;
            v.MiniSeatStatuses=new FolkSeatStatus[states.Length];
            foreach(var state in states)v.MiniSeatStatuses[state.SeatId]=state.Status;
        }

        private void PublishParallelResults(double hostNow){
            if(parallelResultUntil>=0)return;
            var v=View;
            var results=parallelRound.GetResults();
            RefreshParallelStatuses();
            v.MiniRanks=new int[v.Players.Length];
            foreach(var result in results){
                v.MiniScores[result.SeatId]=result.Score;
                v.MiniRanks[result.SeatId]=result.Rank;
                v.Players[result.SeatId].MiniTotal+=result.Score;
            }
            v.MiniWinner=results[0].SeatId;v.MiniWinnerRound=v.Round;
            parallelResultUntil=hostNow+2.25;
            Stamp($"{v.Players[v.MiniWinner].Name} nhất minigame.");
        }

        public bool MiniReady(int player,double now){
            var v=View;
            if(v.Phase==SupplyPhase.MiniWaiting){
                if(player<0||player>=v.Players.Length||!v.Players[player].Human||v.MiniReadySeats[player])return false;
                v.MiniReadySeats[player]=true;
                if(!TickMiniWaiting())Stamp(SupplyFolkRules.DisplayName(v.FolkKind));
                return true;
            }
            if(v.ParallelMini||v.Phase!=SupplyPhase.Minigame||v.Active!=player||v.MiniStart>=0)return false;
            v.MiniStart=now+.45;
            Stamp(v.RuntimeFolk?"Sẵn sàng chơi.":"Canh vạch vào vùng vàng, chỉ bấm một lần.");
            return true;
        }
        public bool PressMini(int player,double now,int input=0){
            var v=View;
            if(v.ParallelMini||v.Phase!=SupplyPhase.Minigame||v.Active!=player||v.MiniStart<0||now<v.MiniStart)return false;
            if(v.RuntimeFolk){
                var result=SupplyFolkRules.Step(v.FolkKind,v.MiniTarget,now-v.MiniStart,input,ref v.MiniStep,ref v.MiniPoints);
                if(result==SupplyFolkResult.Ignored)return false;
                if(result==SupplyFolkResult.Finished)FinishMiniSeat(SupplyFolkRules.Score(v.FolkKind,v.MiniStep,v.MiniPoints));
                else Stamp("Minigame đang diễn ra.");
                return true;
            }
            double f=(now-v.MiniStart)/MiniDuration;
            int score=f>1?0:Math.Max(0,(int)Math.Round((1-Math.Abs(f-v.MiniTarget)*2.25)*100000));
            FinishMiniSeat(score);return true;
        }
        public bool SkipMini(){
            if(View.ParallelMini||View.Phase!=SupplyPhase.Minigame)return false;
            FinishMiniSeat(View.RuntimeFolk?SupplyFolkRules.Score(View.FolkKind,View.MiniStep,View.MiniPoints):0);return true;
        }
        private static readonly SupplyItem[] PremiumLoot={SupplyItem.Bicycle,SupplyItem.Swap,SupplyItem.Pull,SupplyItem.Plank};
        private void GiveNormal(SupplyPawn pawn,SupplyItem item){
            if(pawn.Item==SupplyItem.None)pawn.Item=item;
            else{
                Array.Resize(ref pawn.Gifts,pawn.Gifts.Length+1);
                pawn.Gifts[pawn.Gifts.Length-1]=item;
            }
        }

        private void RewardMini(bool giveItems){
            var v=View;
            var sorted=new int[v.Players.Length];
            for(int i=0;i<sorted.Length;i++)sorted[i]=i;
            // Shuffle before the stable score sort, so exact ties do not favor a seat.
            for(int i=sorted.Length-1;i>0;i--){
                int j=random.Next(0,i+1);
                (sorted[i],sorted[j])=(sorted[j],sorted[i]);
            }
            for(int i=1;i<sorted.Length;i++){
                int n=sorted[i],j=i;
                while(j>0&&v.MiniScores[sorted[j-1]]<v.MiniScores[n]){sorted[j]=sorted[j-1];j--;}
                sorted[j]=n;
            }
            v.MiniRanks=new int[v.Players.Length];
            for(int i=0;i<sorted.Length;i++)v.MiniRanks[sorted[i]]=i+1;
            v.MiniWinner=sorted[0];v.MiniWinnerRound=v.Round;
            if(!giveItems)return;
            int winners=Math.Min(sorted.Length,v.Round>=7?4:3);
            for(int place=0;place<winners;place++){
                var p=v.Players[sorted[place]];
                if(place!=0){GiveNormal(p,Loot[draw(0,Loot.Length)]);continue;}
                int total=draw(0,100)<33?2:1;
                bool box=v.Round>=3&&!p.HasBox&&draw(0,100)<30;
                if(box){p.HasBox=true;total--;}
                while(total-->0)GiveNormal(p,PremiumLoot[draw(0,PremiumLoot.Length)]);
            }
        }
        private void FinishMiniSeat(int score){
            var v=View;v.MiniScores[v.Active]=score;
            v.Active++;v.MiniStart=-1;v.MiniStep=v.MiniPoints=0;
            if(v.Active<v.Players.Length){
                if(v.RuntimeFolk)v.MiniTarget=.38f+(float)random.NextDouble()*.28f;
                Stamp("Chuyển người chơi minigame.");return;
            }
            v.Active=0;
            if(v.MiniOnly){
                for(int i=0;i<v.Players.Length;i++)v.Players[i].MiniTotal+=v.MiniScores[i];
                if(v.Round>=v.RoundLimit){v.Phase=SupplyPhase.Finished;v.GoalMet=true;Stamp("Đã kết thúc minigame.");return;}
                v.Round++;StartMinigame();return;
            }
            bool final=v.RuntimeFolk&&BoardIsFinal();
            RewardMini(!final&&!SupplyRoomRules.IsArchiveMap(v.MapId));
            if(final){
                FinishBoard("Đã kết thúc trận.");return;
            }
            string winnerName=v.Players[v.MiniWinner].Name;
            int lastRank=v.Round>=7?4:3;
            v.Round++;
            if(v.RuntimeFolk){
                for(int seat=0;seat<v.MiniRanks.Length;seat++)folkTurnOrder[v.MiniRanks[seat]-1]=seat;
                v.Active=folkTurnOrder[0];
            }
            if(SupplyRoomRules.IsArchiveMap(v.MapId)){StartTurn($"{winnerName} nhất trò dân gian.");return;}
            StartTurn($"{winnerName} nhất minigame. Đã phát quà ngẫu nhiên cho top {Math.Min(lastRank,v.Players.Length)}.");
        }


        public void Bot(){
            var v=View;if(v.ParallelMini)return;int i=v.Active;var p=v.Players[i];
            if(v.Phase==SupplyPhase.Minigame){
                if(v.RuntimeFolk){FinishMiniSeat(SupplyFolkRules.BotScore(v.FolkKind,v.MiniTarget,.39+random.NextDouble()*.49));return;}
                if(v.MiniStart<0)MiniReady(i,0);
                var offset=(random.NextDouble()-.5)*.27;
                PressMini(i,v.MiniStart+MiniDuration*(v.MiniTarget+offset));return;
            }
            if(v.Phase==SupplyPhase.Roll){Command(i,SupplyMove.Roll);return;}
            if(v.Phase==SupplyPhase.Flight){
                int best=0,rank=int.MaxValue;
                for(int j=0;j<SupplyMap.CellCount;j++){
                    int q=LandingScore(j,v.MapId==SupplyRoomRules.BachDangMap?0:1,p);
                    if(q<rank){rank=q;best=j;}
                }
                Command(i,SupplyMove.ChooseFlight,best);return;
            }
            if(v.Phase==SupplyPhase.Fork){
                var next=v.Next(p.Node);int choice=next[0],best=int.MaxValue;
                foreach(int n in next){
                    int score=LandingScore(n,v.Left-1,p);
                    if(v.Left>1&&HasTrap(v,n)&&p.Item!=SupplyItem.Plank)score+=7;
                    if(score<best){best=score;choice=n;}
                }
                Command(i,SupplyMove.Branch,choice);return;
            }
            if(v.Phase!=SupplyPhase.Action)return;
            if(Command(i,SupplyMove.Deliver)||Command(i,SupplyMove.TakeRice))return;
            if(p.Offer==SupplyItem.Bicycle&&Command(i,SupplyMove.AcceptLoot))return;
            if(p.Gifts.Length>0&&p.Item==SupplyItem.None&&Command(i,SupplyMove.ClaimGift))return;
            if(Command(i,SupplyMove.PlaceSand))return;
            if(p.Cargo==0&&Command(i,SupplyMove.OpenBox))return;
            for(int j=0;j<v.Players.Length;j++)
                if(Command(i,SupplyMove.Slow,j)||Command(i,SupplyMove.Pull,j))return;
            Command(i,SupplyMove.End);
        }
        public bool HasLandingChoice(){
            int i=View.Active;
            return CanAct(i,SupplyMove.TakeRice)||CanAct(i,SupplyMove.Deliver)||CanAct(i,SupplyMove.PlaceSand)||
                CanAct(i,SupplyMove.AcceptLoot)||CanAct(i,SupplyMove.ClaimGift)||CanAct(i,SupplyMove.OpenBox)||Targets(i)!=0;
        }
        private int ArchiveLandingScore(int node,SupplyPawn pawn){
            var v=View;
            bool Target(int id)=>pawn.ArchiveKinds==7?v.Tile(id)==SupplyTile.Delivery:
                (SupplyRoomRules.ArchiveAt(v.MapId,id)&~pawn.ArchiveKinds)!=0;
            if(v.MapId!=SupplyRoomRules.CuChiMap||pawn.ArchiveKinds!=7)return DistanceToBoardTarget(node,Target);
            if(!Target(node))return 2+DistanceToBoardTarget(node,Target);
            return (SupplyRoomRules.DeskTheme(v.MapId,node)&SupplyRoomRules.SpotlightForRound(v.Round))!=0?0:1;
        }
        private int RiverLandingScore(int node,SupplyPawn pawn){
            var v=View;
            bool deliver=SupplyRoomRules.CanDeliverCrate(pawn.CargoKinds,v.DeliveredKinds);
            bool Target(int id)=>deliver?v.Tile(id)==SupplyTile.Delivery:
                SupplyRoomRules.CanTakeCrate(id,pawn.CargoKinds,v.DeliveredKinds,Cap(pawn));
            return DistanceToBoardTarget(node,Target)+(v.Tile(node)==SupplyTile.Mud?2:0);
        }
        private int DistanceToBoardTarget(int node,Func<int,bool> target){
            var v=View;
            var seen=new bool[SupplyMap.CellCount];var queue=new int[SupplyMap.CellCount];
            int begin=0,end=1,depth=0;queue[0]=node;seen[node]=true;
            while(begin<end){
                int level=end;
                for(;begin<level;begin++){
                    int here=queue[begin];
                    if(target(here))return depth;
                    foreach(int next in v.Next(here))if(!seen[next]){
                        seen[next]=true;queue[end++]=next;
                    }
                }
                depth++;
            }
            return SupplyMap.CellCount;
        }
        private int LandingScore(int node,int steps,SupplyPawn pawn){
            if(steps>0){
                int best=int.MaxValue;
                foreach(int n in View.Next(node))best=Math.Min(best,LandingScore(n,steps-1,pawn));
                return best;
            }
            var tile=View.Tile(node);
            if(View.MapId==SupplyRoomRules.BachDangMap)return RiverLandingScore(node,pawn);
            if(SupplyRoomRules.IsArchiveMap(View.MapId))return ArchiveLandingScore(node,pawn);
            bool rice=pawn.Cargo>0;
            if(rice&&tile==SupplyTile.Delivery||!rice&&tile==SupplyTile.Depot)return 0;
            if(tile==SupplyTile.Tools)return 2;
            if(tile==SupplyTile.Mud)return 6;
            if(tile==SupplyTile.Hazard)return 8;
            return 3;
        }
    }
}
