using System;
using UnityEngine;

// Frozen local boundary, not a network serializer. See Briefs/Phase4/00-Contract.md.
namespace Harameya.P4
{
    public enum Mode : byte { Solo, Host, Guest }
    public enum Job : byte { Apartment, LastFerry, WrongNumber, SecondManifest }
    public enum Beat : byte { Lobby, Briefing, Crossing, Yard, Escape, Landing, Outcome }
    public enum Layer : byte { Street, Action, Story, Cast }
    public enum Kind : byte { Player, Vehicle, Officer, Civilian, Prop, Event, Mission }
    public enum Verb : byte
    {
        Move, Use, Equip, Fire, Reload, Enter, Exit, Drive, Revive, Drop, Call,
        Vote, Ready, Inspect, Start, Skip, Interact, Noise, Alarm, Rescue, Payroll,
        Board, Depart, Down, Damage, Pickup, Gate, Weather, Traffic, End
    }

    public struct Context
    {
        public Mode Mode;
        public Job Job;
        public int Epoch, LocalId, Seed;
        public Camera View;
        public Transform World;
        public bool Authority => Mode != Mode.Guest;
    }

    public struct Command
    {
        public int Epoch, Actor, Sequence, Tick, Target, Option;
        public Verb Verb;
        public Vector2 Axes;
        public float Yaw, Pitch;
        public uint Held;
    }

    public struct State
    {
        public int Epoch, Tick, Id, Variant, Parent, Slot;
        public Kind Kind;
        public Vector3 Position, Velocity;
        public Quaternion Rotation;
        public float Health, Value;
        public uint Flags;
    }

    public struct Cue
    {
        public int Epoch, Tick, Sequence, Actor, Target, Option, Recipient;
        public Verb Verb;
        public Vector3 Position;
    }

    // Online owns this for a Crew room. Director owns the offline equivalent.
    public interface IRoom
    {
        Context Current { get; }
        int Tick { get; }
        void Submit(Command input);
        void Publish(State state);
        void Emit(Cue cue);
        bool TryRead(int id, out State state);
    }

    // Director drives attached modules in order from the one active room.
    public interface IUnit
    {
        Layer Layer { get; }
        void Attach(IRoom room);
        void Input(Command input);
        void Step(int tick);
        void Apply(State state);
        void Observe(Cue cue);
        void Detach();
    }

    public interface ICampaign
    {
        void Open(IRoom room);
        void Receive(Command input);
        void Simulate(int tick);
        void Receive(State state);
        void Receive(Cue cue);
        void Close();
    }

    public static class Rules
    {
        public const int Revision = 401, Rate = 30, MaxCrew = 7;
        public const int Mission = 1, FirstPlayer = 100, FirstVehicle = 1000,
            FirstOfficer = 2000, FirstCivilian = 3000, FirstProp = 4000, FirstEvent = 5000;
        public const uint Active = 1, Down = 2, Seated = 4, Carrying = 8,
            Armed = 16, Talking = 32, Sprinting = 64, Crouched = 128;
        public const uint Sprint = 1, Crouch = 2, Aim = 4, Brake = 8, Use = 16;
        public static bool Player(int id) => id >= FirstPlayer && id < FirstPlayer + MaxCrew;
    }
}
