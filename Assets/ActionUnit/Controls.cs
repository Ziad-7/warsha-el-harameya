using UnityEngine;
namespace Harameya.Gameplay
{
    public interface IControls
    {
        bool Down(KeyCode key);
        bool Held(KeyCode key);
        float Axis(string axis);
    }

    public sealed partial class ActionRig
    {
        public IControls Controls { get; set; }
        bool Press(KeyCode key) => Controls?.Down(key) ?? Input.GetKeyDown(key);
        bool Held(KeyCode key) => Controls?.Held(key) ?? Input.GetKey(key);
        float Axis(string axis) => Controls?.Axis(axis) ?? Input.GetAxisRaw(axis);
    }
}
