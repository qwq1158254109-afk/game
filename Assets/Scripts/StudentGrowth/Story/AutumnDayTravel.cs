using UnityEngine;
namespace StudentGrowth
{
    // Travel choices settle at most once. If a modal blocks a route or a scene refuses to load,
    // restore the proposal rather than billing a journey that never happened.
    internal sealed class AutumnDayTravel
    {
        readonly GameSessionState state;readonly string saved;readonly int energy;bool finished;
        AutumnDayTravel(GameSessionState s){state=s;saved=JsonUtility.ToJson(AutumnDayLife.D(s));energy=s.playerState.energy;}
        internal static AutumnDayTravel Capture(GameSessionState s,string a)=>
            AutumnDayLife.Active(s)&&(a=="dBell"||a=="dLunch"||a=="dRecess"||a=="dField"||a=="dHome"||a=="dSleepYes")?new AutumnDayTravel(s):null;
        internal void Finish(bool accepted){
            if(finished)return;finished=true;if(accepted)return;
            state.summerChallenge.dailyLife=JsonUtility.FromJson<AutumnDailyRecord>(saved);state.playerState.energy=energy;
        }
    }
}
