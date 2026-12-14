using System;
using UnityEngine;

namespace CoreBrawl
{
    [Serializable] public class RingoutBurst
    {
        public float x,y,age;
        // One-based so ordinary ring-outs (and snapshots without the field) stay zero.
        public int eliminatedSeat;
    }
    public partial class ArenaSimulation
    {
        public static Vector2 TrainingLaunch(float percent,float force,float direction,bool linking)
        {
            float power=Mathf.Min(55,force*(.55f+Mathf.Max(0,percent)/95));
            float sign=direction<0 ? -1 : 1;
            return linking ? new Vector2(sign*power*.18f,.12f*power)
                : new Vector2(sign*power,2+power*.5f);
        }
        void AgeRingouts(float dt)
        {
            for(int i=state.ringouts.Count-1;i>=0;i--)
            {
                state.ringouts[i].age+=dt;
                if(state.ringouts[i].age>=.65f) state.ringouts.RemoveAt(i);
            }
        }
    }
}
