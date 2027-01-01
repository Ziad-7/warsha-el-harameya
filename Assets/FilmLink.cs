using System;
using System.Collections.Generic;
using UnityEngine;

namespace Harameya {
    // Runtime only. Do not attach this file to a GameObject.
    public enum Phase { Menu, Intro, Play, Finale, Results }
    // Reset below also handles entering Play with domain reload disabled.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class FilmLink {
        public static Phase Stage { get; private set; } = Phase.Menu;
        public static float ShotTime;
        public static bool Paused, CaseTaken, Rescued, Alarm;
        public static Camera View;
        public static event Action Ready;
        public static event Action<Phase> Changed;
        public static event Action<string, Vector3> Signal;
        static readonly Dictionary<string, Transform> points = new();
        public static void Register(string id, Transform point) {
            if (!point) throw new ArgumentNullException(nameof(point));
            if (Find(id) && Find(id) != point) throw new InvalidOperationException("Duplicate anchor " + id);
            points[id] = point;
        }
        public static Transform Find(string id) => points.TryGetValue(id,out var t) ? t : null;
        public static void Begin() => Ready?.Invoke();
        public static void SetStage(Phase value) {
            Stage = value;
            ShotTime = 0;
            Changed?.Invoke(value);
        }
        public static void Send(string key, Vector3 position) => Signal?.Invoke(key,position);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() {
            Stage=Phase.Menu; ShotTime=0; Paused=CaseTaken=Rescued=Alarm=false;
            View=null; Ready=null; Changed=null; Signal=null; points.Clear();
        }
    }
}

