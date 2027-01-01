using UnityEngine;
namespace Harameya.Editor {
    public static class FilmLinkCheck {
        public static void Run() {
            if (Application.isPlaying) throw new System.InvalidOperationException("Run outside Play mode");
            var test = new GameObject("Temporary anchor") { hideFlags=HideFlags.HideAndDontSave };
            try {
                FilmLink.Reset();
                int count = 0;
                FilmLink.Ready += () => count++;
                FilmLink.Changed += phase => { if (phase==Phase.Play) count++; };
                FilmLink.Signal += (id,pos) => { if(id=="ExitCar" && pos==Vector3.zero) count++; };
                FilmLink.Register("Player",test.transform);
                FilmLink.Begin();
                FilmLink.SetStage(Phase.Play);
                FilmLink.Send("ExitCar", Vector3.zero);
                if (count!=3 || FilmLink.Find("Player")!=test.transform)
                    throw new System.Exception("FilmLink routing failed");
                FilmLink.Reset();
                FilmLink.Begin();
                FilmLink.Send("ExitCar",Vector3.zero);
                if (count!=3 || FilmLink.Stage!=Phase.Menu || FilmLink.Find("Player"))
                    throw new System.Exception("FilmLink reset failed");
                Debug.Log("FilmLink routing and reset PASS");
            } finally {
                FilmLink.Reset();
                Object.DestroyImmediate(test);
            }
        }
    }
}
