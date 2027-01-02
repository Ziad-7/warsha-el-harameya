using System.Collections.Generic;
using UnityEngine;
using Harameya.P4;

namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        /// <summary>
        /// Authoritative per-slot player state (Slots 100..106).
        /// Zero shared singleton weapon/ammo/health/seat state between crew members.
        /// </summary>
        public sealed class PlayerContext
        {
            public int Id;                  // Stable room slot 100..106
            public int Variant;             // 0=Ziad, 1=Seif, 2=Gomaa, 3=Hesham, 4=Essmat, 5=Fathallah, 6=Wageeh
            public bool Active;
            public bool IsLocal;
            public bool CaptiveInVan;       // Playable inside-the-van Hesham slot before Rescue

            // Transform & locomotion
            public Vector3 Position;
            public Vector3 Velocity;
            public float Yaw, Pitch, Vertical;
            public float Lean;              // -1..+1 horizontal lean offset
            public float Stamina = 100f;
            public float Health = 100f;
            public bool Crouched, Sprinting, Aiming, Down, Grounded = true;
            public float DownTimer, ReviveProgress;
            public int ReviveTargetId;

            // Vehicle occupancy
            public int VehicleId;           // 0 = on foot, 1000..1999 = vehicle ID
            public int SeatSlot;            // 0 = driver, 1..3 = passenger

            // Per-slot equipment & inventory (Equip.Option 0..8 per Contract)
            // 0 unarmed, 1 pistol, 2 long gun, 3 torch, 4 radio, 5 bandage, 6 crowbar, 7 binoculars, 8 handset
            public int EquipOption = 1;
            public int ActiveGun;           // 0 Nile 9, 1 Kite C, 2 Port 12
            public readonly int[] Rounds = { 12, 24, 5 };
            public readonly int[] Reserve = { 36, 48, 15 };
            public readonly bool[] OwnedGuns = { true, false, false };
            public int Meds = 1, Radios = 2, Smoke = 2, FilmFrames = 6;
            public bool HasKey, HasBoltCutters = true, HasCamera = true, HasRecorder = true;
            public bool CarryingPayroll, CarryingEvidence;
            public bool TorchOn, HandsetOpen;

            // Command validation & rate limiting (Host authority)
            public int LastSequence = -1;
            public int LastMoveTick = -1;
            public int LastFireTick = -30;
            public int LastUseTick = -30;
            public int LastReloadTick = -30;
            public int LastSeatTick = -30;
            public int LastDropTick = -30;
            public Vector2 PendingAxes;
            public uint PendingHeld;

            // Guest-side presentation interpolation buffers
            public Vector3 TargetPosition;
            public Quaternion TargetRotation = Quaternion.identity;
            public float TargetPitch;
            public bool HasSnapshot;

            public uint BuildPublicFlags()
            {
                uint f = 0;
                if (Active) f |= Rules.Active;
                if (Down || Health <= 0f) f |= Rules.Down;
                if (VehicleId != 0 || CaptiveInVan) f |= Rules.Seated;
                if (CarryingPayroll || CarryingEvidence) f |= Rules.Carrying;
                if (EquipOption == 1 || EquipOption == 2) f |= Rules.Armed;
                if (HandsetOpen) f |= Rules.Talking;
                if (Sprinting) f |= Rules.Sprinting;
                if (Crouched) f |= Rules.Crouched;
                // Equipment bits 8..15 per 00-Contract.md
                f |= ((uint)(EquipOption & 0xFF)) << 8;
                return f;
            }
        }

        readonly Dictionary<int, PlayerContext> slotContexts = new();
        readonly Dictionary<int, Transform> remoteAvatars = new();

        public IReadOnlyDictionary<int, PlayerContext> PlayerSlots => slotContexts;

        PlayerContext GetOrCreateSlot(int actorId, int variant = 0, bool isLocal = false)
        {
            if (!Rules.Player(actorId)) return null;
            if (!slotContexts.TryGetValue(actorId, out var ctx))
            {
                ctx = new PlayerContext
                {
                    Id = actorId,
                    Variant = Mathf.Clamp(variant, 0, Rules.MaxCrew - 1),
                    Active = true,
                    IsLocal = isLocal,
                    Health = 100f,
                    Stamina = 100f
                };
                slotContexts[actorId] = ctx;
            }
            else if (isLocal)
            {
                ctx.IsLocal = true;
            }
            return ctx;
        }
    }
}
