using System.Collections.Generic;
using UnityEngine;

namespace Adventurer2D
{
    public static class GameState
    {
        public static bool HasCheckpoint;
        public static bool TutorialDone;
        public static Vector3 CheckpointPos = new Vector3(2f, 1.6f, 0f);
        public static int AreaIndex;
        public static int Coins;
        public static int Deaths;
        public static float ElapsedTime;
        public static int PowerCharges = 1;
        public static int PowerKillProgress;
        public static readonly HashSet<string> CollectedCoinIds = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            HasCheckpoint = false;
            TutorialDone = false;
            CheckpointPos = new Vector3(2f, 1.6f, 0f);
            AreaIndex = 0;
            Coins = 0;
            Deaths = 0;
            ElapsedTime = 0f;
            PowerCharges = 1;
            PowerKillProgress = 0;
            CollectedCoinIds.Clear();
        }
    }
}
