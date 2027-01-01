using UnityEngine;
namespace Harameya.Film {
[DefaultExecutionOrder(60)]
public sealed class HandsetPose : MonoBehaviour {
    internal Director owner;
    void Update(){if(owner&&FilmLink.Stage==Phase.Play)owner.PhonePose();}
}
}
