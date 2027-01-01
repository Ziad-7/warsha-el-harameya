using UnityEngine;
namespace Harameya.Film {
[DefaultExecutionOrder(20000)]
public class FinalCamera : MonoBehaviour {
 Director director;
 void Awake()=>director=GetComponent<Director>();
 void LateUpdate()=>director.Compose();
}
}
