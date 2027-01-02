using System.Collections.Generic;
using UnityEngine;
using Harameya.P4;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay
{
    public sealed partial class ActionRig : IUnit
    {
        public Layer Layer => Layer.Action;

        IRoom p4Room;
        bool p4Attached;
        int p4LocalSeq;
        int p4CurrentTick;
        float p4FixedDt = 1f / Rules.Rate;
        bool p4BlackoutActive;
        bool p4WeddingActive;
        bool p4CheckpointActive;
        bool p4MicrobusBlockActive;
        readonly Queue<Command> p4CommandQueue = new();

        // Stable entity ID tables per 00-Contract.md:
        // Vehicles 1000..1999 (1000 getaway, 1001 pickup, 1002 van)
        // Officers 2000..2999, Civilians 3000..3999
        // Props 4000..4099 (4000 payroll, 4001 workshop key, 4002 service gate, 4003 evidence, 4004 ferry release)
        // Strictly excludes 4100..4199 reserved for Director!
        public const int IdGetaway = 1000, IdPickup = 1001, IdVan = 1002;
        public const int IdPropPayroll = 4000, IdPropKey = 4001, IdPropGate = 4002, IdPropEvidence = 4003, IdPropFerryRelease = 4004;
        int nextVehicleId = 1003, nextOfficerId = 2000, nextCivilianId = 3000, nextPropId = 4005;

        public bool IsAttachedCampaign => p4Attached;
        public bool IsAuthority => !p4Attached || (p4Room != null && p4Room.Current.Authority);
        public int LocalSlotId => p4Attached && p4Room != null ? p4Room.Current.LocalId : Rules.FirstPlayer;

        public void Attach(IRoom room)
        {
            if (room == null) return;
            if (p4Attached) Detach();

            p4Room = room;
            p4Attached = true;
            p4LocalSeq = 0;
            p4CurrentTick = room.Tick;
            p4CommandQueue.Clear();
            slotContexts.Clear();
            nextVehicleId = 1003;
            nextOfficerId = 2000;
            nextCivilianId = 3000;
            nextPropId = 4005;
            p4BlackoutActive = p4WeddingActive = p4CheckpointActive = p4MicrobusBlockActive = false;

            var ctx = room.Current;
            marketSeed = ctx.Seed != 0 ? ctx.Seed : 517;
            cam = ctx.View ? ctx.View : FilmLink.View;

            // Prepare local rig + world anchors cleanly under room.Current.World
            Prepare();
            if (cam)
            {
                originalNear = cam.nearClipPlane;
                originalFov = cam.fieldOfView;
                cam.nearClipPlane = .035f;
                if (hands) { hands.SetParent(cam.transform, false); hands.gameObject.SetActive(true); }
            }

            hero = FilmLink.Find("HeroCar");
            van = FilmLink.Find("PrisonVan");
            rescued = FilmLink.Rescued;
            secured = FilmLink.CaseTaken;
            alarm = FilmLink.Alarm;
            live = true;
            finished = false;

            if (!worldBound)
            {
                BindWorld();
                worldBound = true;
            }

            // Read initial player roster slots 100..106 from IRoom.TryRead before first Step!
            bool anySlotFound = false;
            for (int id = Rules.FirstPlayer; id < Rules.FirstPlayer + Rules.MaxCrew; id++)
            {
                if (room.TryRead(id, out State st) && (st.Flags & Rules.Active) != 0)
                {
                    anySlotFound = true;
                    InitSlotFromState(id, st, id == ctx.LocalId);
                }
            }
            if (!anySlotFound && Rules.Player(ctx.LocalId))
            {
                var local = GetOrCreateSlot(ctx.LocalId, 0, true);
                local.Position = Safe(Point("Spawn", -122, -117));
                local.TargetPosition = local.Position;
                if (player) player.position = local.Position;
                if (body) body.enabled = true;
            }

            // Ensure local player slot mirrors ActionRig primary transform
            if (slotContexts.TryGetValue(ctx.LocalId, out var lp))
            {
                SyncRigFromLocalSlot(lp);
            }
        }

        void InitSlotFromState(int id, State st, bool isLocal)
        {
            var slot = GetOrCreateSlot(id, st.Variant, isLocal);
            slot.Active = true;
            slot.Health = st.Health > 0 ? st.Health : 100f;
            slot.Position = st.Position.sqrMagnitude > .001f ? st.Position : ResolveSlotSpawn(id, st.Variant);
            slot.TargetPosition = slot.Position;
            slot.Yaw = st.Rotation != default ? st.Rotation.eulerAngles.y : 40f;
            slot.Pitch = st.Value;
            slot.VehicleId = st.Parent >= Rules.FirstVehicle && st.Parent < Rules.FirstOfficer ? st.Parent : 0;
            slot.SeatSlot = st.Slot;

            // Special Hesham rule (00-Contract.md): in LastFerry, if a player chooses Hesham (Variant == 3),
            // give them a playable inside-the-van viewpoint until freed — never spawn a duplicate captive!
            if (p4Room != null && p4Room.Current.Job == Job.LastFerry && slot.Variant == 3 && !rescued)
            {
                slot.CaptiveInVan = true;
                slot.VehicleId = IdVan;
                slot.SeatSlot = 2;
                if (van) slot.Position = van.TransformPoint(0f, .85f, -1.6f);
            }

            if (isLocal && player)
            {
                if (body) body.enabled = false;
                player.position = slot.Position;
                if (body && slot.VehicleId == 0 && !slot.CaptiveInVan) body.enabled = true;
            }
        }

        Vector3 ResolveSlotSpawn(int id, int variant)
        {
            int idx = Mathf.Clamp(id - Rules.FirstPlayer, 0, Rules.MaxCrew - 1);
            var flat = FilmLink.Find("Phase4Flat");
            if (p4Room != null && p4Room.Current.Job == Job.Apartment && flat)
            {
                var sp = flat.Find("Spawn" + idx);
                if (sp) return Floor(sp.position, out var fl) ? fl : sp.position;
            }
            var sites = FilmLink.Find("Phase4Sites");
            if (sites)
            {
                var aptExit = sites.Find("ApartmentExit");
                if (aptExit) return Safe(aptExit.position + right * ((idx - 3) * 1.25f));
            }
            return Safe(Point("Spawn", -122, -117) + right * (idx * 1.15f));
        }

        void SyncRigFromLocalSlot(PlayerContext lp)
        {
            if (lp == null) return;
            vitality = lp.Health;
            yaw = lp.Yaw;
            pitch = lp.Pitch;
            carrying = lp.CarryingPayroll || lp.CarryingEvidence;
            hasWorkshopKey = lp.HasKey;
            meds = lp.Meds;
            radios = lp.Radios;
            handsetActive = lp.HandsetOpen;
            if (player && lp.VehicleId == 0 && !lp.CaptiveInVan)
            {
                if (body) body.enabled = false;
                player.position = lp.Position;
                if (body) body.enabled = true;
            }
        }

        public void Input(Command input)
        {
            if (!p4Attached || p4Room == null) return;
            if (input.Epoch != p4Room.Current.Epoch) return;
            if (!Rules.Player(input.Actor)) return;

            // Ignore Director-owned verbs cleanly per 00-Contract.md
            switch (input.Verb)
            {
                case Verb.Vote:
                case Verb.Ready:
                case Verb.Start:
                case Verb.Skip:
                case Verb.Call:
                case Verb.Interact:
                    return;
                case Verb.Inspect:
                    if (input.Target >= 4100 && input.Target <= 4199) return;
                    break;
            }

            // Host-side strict validation: finite floats, sequence monotonicity, range/rate
            if (!IsFinite(input.Axes.x) || !IsFinite(input.Axes.y) || !IsFinite(input.Yaw) || !IsFinite(input.Pitch))
                return;

            var ctx = GetOrCreateSlot(input.Actor, 0, input.Actor == p4Room.Current.LocalId);
            if (ctx == null) return;
            if (input.Sequence <= ctx.LastSequence) return; // Reject stale/replayed command sequence!
            ctx.LastSequence = input.Sequence;

            input.Axes.x = Mathf.Clamp(input.Axes.x, -1f, 1f);
            input.Axes.y = Mathf.Clamp(input.Axes.y, -1f, 1f);
            input.Pitch = Mathf.Clamp(input.Pitch, -82f, 82f);

            p4CommandQueue.Enqueue(input);
        }

        static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

        public void Step(int tick)
        {
            if (!p4Attached || p4Room == null) return;
            p4CurrentTick = tick;
            dt = p4FixedDt;
            clock = tick * p4FixedDt;

            if (!IsAuthority)
            {
                // Guest mode: interpolation and local presentation ONLY — zero authoritative AI/health/seat mutations!
                GuestInterpolateSlots();
                return;
            }

            // 1. Drain validated Host commands for all slots
            while (p4CommandQueue.Count > 0)
            {
                ProcessAuthoritativeCommand(p4CommandQueue.Dequeue(), tick);
            }

            // 2. Step per-slot locomotion, stamina, injury, captive van state & revives
            foreach (var kv in slotContexts)
            {
                StepAuthoritativeSlot(kv.Value, tick);
            }

            // 3. Step shared vehicles, market events, crowds, and 5-stage police AI
            decisionsThisFrame = 0;
            FleetTick();
            UpdatePickupVehicle();
            UpdateMarketEvents();
            PeopleTick();
            UpdatePursuitLifecycle();
            if (!finished) Follow();

            // 4. Publish authoritative States to IRoom
            PublishAuthoritativeStates(tick);
        }

        void ProcessAuthoritativeCommand(Command cmd, int tick)
        {
            var slot = GetOrCreateSlot(cmd.Actor);
            if (slot == null || !slot.Active) return;

            slot.Yaw = cmd.Yaw;
            slot.Pitch = cmd.Pitch;

            switch (cmd.Verb)
            {
                case Verb.Move:
                    if (slot.Down || slot.VehicleId != 0) return;
                    slot.PendingAxes = cmd.Axes;
                    slot.PendingHeld = cmd.Held;
                    slot.LastMoveTick = tick;
                    slot.Crouched = (cmd.Held & Rules.Crouch) != 0;
                    slot.Sprinting = !slot.Crouched && cmd.Axes.y > .2f && (cmd.Held & Rules.Sprint) != 0 && slot.Stamina > 5f && slot.Health > 20f;
                    slot.Aiming = (cmd.Held & Rules.Aim) != 0 && slot.EquipOption is 1 or 2;
                    break;

                case Verb.Drive:
                    if (slot.Down || slot.VehicleId == 0 || slot.SeatSlot != 0) return;
                    var veh = FindVehicleById(slot.VehicleId);
                    if (veh != null)
                    {
                        slot.PendingAxes = cmd.Axes;
                        slot.PendingHeld = cmd.Held;
                        ApplyAuthoritativeVehicleDrive(veh, cmd.Axes, (cmd.Held & Rules.Brake) != 0);
                    }
                    break;

                case Verb.Equip:
                    if (slot.Down) return;
                    int opt = Mathf.Clamp(cmd.Option, 0, 8);
                    // Prevent switching to long gun while carrying payroll or unowned weapon
                    if (opt == 2 && (slot.CarryingPayroll || (!slot.OwnedGuns[1] && !slot.OwnedGuns[2]))) return;
                    slot.EquipOption = opt;
                    slot.HandsetOpen = opt == 8;
                    if (opt == 1) slot.ActiveGun = 0;
                    else if (opt == 2) slot.ActiveGun = slot.OwnedGuns[2] ? 2 : 1;
                    if (opt != 3) slot.TorchOn = false;
                    if (slot.IsLocal) MirrorEquipToLocalRig(slot);
                    break;

                case Verb.Fire:
                    if (slot.Down || slot.VehicleId != 0 || slot.HandsetOpen) return;
                    if (slot.EquipOption != 1 && slot.EquipOption != 2) return;
                    int gIdx = slot.ActiveGun;
                    int cooldownTicks = Mathf.Max(2, Mathf.RoundToInt(cycle[gIdx] * Rules.Rate));
                    if (tick - slot.LastFireTick < cooldownTicks) return;
                    if (slot.Rounds[gIdx] <= 0) return;
                    slot.LastFireTick = tick;
                    slot.Rounds[gIdx]--;
                    ExecuteAuthoritativeShot(slot, tick);
                    break;

                case Verb.Reload:
                    if (slot.Down || slot.VehicleId != 0) return;
                    int rg = slot.ActiveGun;
                    if (tick - slot.LastReloadTick < 15) return;
                    if (slot.Rounds[rg] < capacity[rg] && slot.Reserve[rg] > 0)
                    {
                        slot.LastReloadTick = tick;
                        int take = Mathf.Min(slot.Reserve[rg], capacity[rg] - slot.Rounds[rg]);
                        slot.Rounds[rg] += take;
                        slot.Reserve[rg] -= take;
                    }
                    break;

                case Verb.Enter:
                    if (slot.Down || slot.VehicleId != 0 || slot.CaptiveInVan) return;
                    if (tick - slot.LastSeatTick < 10) return;
                    TryAuthoritativeEnterVehicle(slot, cmd.Target, cmd.Option, tick);
                    break;

                case Verb.Exit:
                    if (slot.VehicleId == 0 || slot.CaptiveInVan) return;
                    if (tick - slot.LastSeatTick < 10) return;
                    TryAuthoritativeExitVehicle(slot, tick);
                    break;

                case Verb.Use:
                    if (slot.Down) return;
                    if (tick - slot.LastUseTick < 8) return;
                    slot.LastUseTick = tick;
                    ExecuteAuthoritativeUse(slot, cmd.Target, cmd.Option, tick);
                    break;

                case Verb.Revive:
                    if (slot.Down || slot.VehicleId != 0) return;
                    ExecuteAuthoritativeRevive(slot, cmd.Target, tick);
                    break;

                case Verb.Drop:
                    if (slot.Down) return;
                    if (tick - slot.LastDropTick < 10) return;
                    slot.LastDropTick = tick;
                    ExecuteAuthoritativeDrop(slot, tick);
                    break;
            }
        }

        void StepAuthoritativeSlot(PlayerContext slot, int tick)
        {
            if (!slot.Active) return;

            if (slot.CaptiveInVan)
            {
                if (rescued)
                {
                    slot.CaptiveInVan = false;
                    slot.VehicleId = 0;
                    slot.Position = Safe(VanDoor + left * 1.4f);
                }
                else if (van)
                {
                    slot.Position = van.TransformPoint(0f, .85f, -1.6f);
                }
                if (slot.IsLocal && player) player.position = slot.Position;
                return;
            }

            if (slot.VehicleId != 0)
            {
                var v = FindVehicleById(slot.VehicleId);
                if (v == null || !v.root || v.integrity <= 0)
                {
                    TryAuthoritativeExitVehicle(slot, tick);
                }
                else
                {
                    slot.Position = GetSeatWorldPos(v, slot.SeatSlot);
                    slot.Velocity = v.root.forward * v.speed;
                    if (slot.IsLocal && player) player.SetPositionAndRotation(slot.Position, v.root.rotation);
                }
                return;
            }

            if (slot.Down)
            {
                slot.Velocity = zero;
                slot.DownTimer += p4FixedDt;
                return;
            }

            // Stamina & injury recovery
            if (slot.Sprinting && slot.PendingAxes.sqrMagnitude > .05f)
                slot.Stamina = Mathf.Max(0f, slot.Stamina - 22f * p4FixedDt);
            else
                slot.Stamina = Mathf.Min(100f, slot.Stamina + 16f * p4FixedDt);

            float injuryScale = slot.Health < 30f ? 0.72f : 1.0f;
            float baseSpeed = (slot.Crouched ? 1.65f : slot.Sprinting ? 6.4f : 3.95f)
                            * (slot.CarryingPayroll ? .82f : 1f)
                            * (slot.Aiming ? .64f : 1f) * injuryScale;

            Quaternion yawRot = Quaternion.Euler(0, slot.Yaw, 0);
            Vector3 desired = yawRot * new Vector3(slot.PendingAxes.x * .88f, 0f, slot.PendingAxes.y) * baseSpeed;
            slot.Velocity = MoveTowards(slot.Velocity, desired, p4FixedDt * (desired.sqrMagnitude < .01f ? 38f : 27f));

            Vector3 stepMove = slot.Velocity * p4FixedDt;
            if (stepMove.sqrMagnitude > .000001f)
            {
                Vector3 candidate = slot.Position + stepMove;
                // Authoritative collision + grounded stair check
                if (!Physics.CheckCapsule(candidate + up * .36f, candidate + up * (slot.Crouched ? 1.05f : 1.68f), .30f, Mask, Solid)
                    && Floor(candidate, out var grounded))
                {
                    slot.Position = grounded;
                }
                else if (Floor(slot.Position + new Vector3(stepMove.x, 0, 0), out var slideX) && Clear(slideX, slot.Crouched ? 1.14f : 1.8f))
                {
                    slot.Position = slideX;
                }
                else if (Floor(slot.Position + new Vector3(0, 0, stepMove.z), out var slideZ) && Clear(slideZ, slot.Crouched ? 1.14f : 1.8f))
                {
                    slot.Position = slideZ;
                }
            }

            if (slot.IsLocal)
            {
                if (player)
                {
                    if (body) body.enabled = false;
                    player.SetPositionAndRotation(slot.Position, yawRot);
                    if (body) body.enabled = true;
                }
                vitality = slot.Health;
            }
            else
            {
                UpdateRemoteAvatar(slot);
            }

            // Decay move input if no fresh command arrived recently (disconnect / idle guard)
            if (tick - slot.LastMoveTick > 4)
            {
                slot.PendingAxes = Vector2.zero;
                slot.Sprinting = false;
            }
        }

        void ExecuteAuthoritativeShot(PlayerContext slot, int tick)
        {
            Vector3 origin = slot.Position + up * (slot.Crouched ? 1.02f : 1.56f);
            Vector3 dir = Quaternion.Euler(slot.Pitch, slot.Yaw, 0) * forward;
            EmitP4Cue(Verb.Noise, slot.Id, 0, 1, origin);
            Disturb(origin, 56f, true, false);

            shotFrom = origin + dir * .5f;
            shotHeard = 0;
            int pellets = slot.ActiveGun == 2 ? 7 : 1;
            int dmg = slot.ActiveGun == 2 ? 17 : slot.ActiveGun == 0 ? 38 : 29;
            for (int i = 0; i < pellets; i++)
            {
                Vector3 rayDir = pellets > 1 ? (dir + Random.insideUnitSphere * .055f).normalized : dir;
                bool met = Physics.Raycast(origin, rayDir, out var h, 140f, Mask, Solid);
                Launch(shotFrom, met ? h.point : origin + rayDir * 140f, pellets > 1);
                if (met) HandleSurfaceImpact(h, rayDir, dmg, slot.Id);
            }
        }

        void ExecuteAuthoritativeUse(PlayerContext slot, int targetId, int option, int tick)
        {
            // Captive Hesham knocks on van rear window to signal teammates!
            if (slot.CaptiveInVan)
            {
                EmitP4Cue(Verb.Noise, slot.Id, IdVan, 2, slot.Position);
                Sound(Cue.Steel, slot.Position, .45f, "Hesham knocks on van glass");
                return;
            }

            // Release Hesham at VanDoor
            if (!rescued && Distance(slot.Position, VanDoor) < 2.8f)
            {
                rescued = true;
                EmitP4Cue(Verb.Rescue, slot.Id, IdVan, 1, VanDoor);
                FilmLink.Send("Rescue", VanDoor);
                return;
            }

            // Pickup payroll or Workshop Key or open service gate
            if (targetId == IdPropPayroll || (!secured && pay && pay.gameObject.activeSelf && Distance(slot.Position, pay.position) < 2.6f))
            {
                secured = true;
                slot.CarryingPayroll = true;
                if (pay) pay.gameObject.SetActive(false);
                EmitP4Cue(Verb.Payroll, slot.Id, IdPropPayroll, 1, slot.Position);
                FilmLink.Send("CaseTaken", slot.Position);
                return;
            }
            if (targetId == IdPropKey || (!hasWorkshopKey && workshopKeyProp && workshopKeyProp.gameObject.activeSelf && Distance(slot.Position, workshopKeyProp.position) < 2.5f))
            {
                hasWorkshopKey = slot.HasKey = true;
                if (workshopKeyProp) workshopKeyProp.gameObject.SetActive(false);
                return;
            }
            if (targetId == IdPropGate || (!marketGateOpened && market.gateLeaf && Distance(slot.Position, market.gateUsePos) < 2.9f))
            {
                if (slot.HasKey || hasWorkshopKey)
                {
                    OpenMarketServiceGate(noisy: false, at: market.gateUsePos);
                    EmitP4Cue(Verb.Gate, slot.Id, IdPropGate, 1, market.gateUsePos);
                }
                else if (slot.EquipOption == 6) // Crowbar
                {
                    OpenMarketServiceGate(noisy: true, at: market.gateUsePos);
                    EmitP4Cue(Verb.Gate, slot.Id, IdPropGate, 1, market.gateUsePos);
                }
                return;
            }

            // Tool uses (3 torch, 4 radio, 5 bandage)
            if (slot.EquipOption == 3) slot.TorchOn = !slot.TorchOn;
            else if (slot.EquipOption == 4 && slot.Radios > 0)
            {
                slot.Radios--;
                Vector3 at = slot.Position + Quaternion.Euler(0, slot.Yaw, 0) * forward * 6f;
                if (Floor(at, out var gf)) at = gf;
                EmitP4Cue(Verb.Noise, slot.Id, 0, 0, at);
                NotifyRadioDiversion(at);
            }
            else if (slot.EquipOption == 5 && slot.Meds > 0 && slot.Health < 100f)
            {
                slot.Meds--;
                slot.Health = Mathf.Min(100f, slot.Health + 46f);
            }
        }

        void ExecuteAuthoritativeRevive(PlayerContext healer, int targetId, int tick)
        {
            if (!slotContexts.TryGetValue(targetId, out var target)) return;
            if (!target.Active || !target.Down) return;
            if (Distance(healer.Position, target.Position) > 2.6f) return;

            target.ReviveProgress += 0.35f;
            if (target.ReviveProgress >= 1f)
            {
                target.Down = false;
                target.Health = 45f;
                target.ReviveProgress = 0f;
                EmitP4Cue(Verb.Revive, healer.Id, target.Id, 1, target.Position);
                Sound(Cue.Breath, target.Position, .35f, "Teammate revived");
            }
        }

        void ExecuteAuthoritativeDrop(PlayerContext slot, int tick)
        {
            if (slot.CarryingPayroll)
            {
                slot.CarryingPayroll = false;
                Vector3 dropAt = slot.Position + Quaternion.Euler(0, slot.Yaw, 0) * forward * 0.9f;
                if (Floor(dropAt, out var g)) dropAt = g;
                if (pay)
                {
                    pay.position = dropAt + up * .24f;
                    pay.gameObject.SetActive(true);
                }
                secured = false;
                EmitP4Cue(Verb.Drop, slot.Id, IdPropPayroll, 0, dropAt);
            }
            else if (slot.CarryingEvidence)
            {
                slot.CarryingEvidence = false;
                EmitP4Cue(Verb.Drop, slot.Id, IdPropEvidence, 0, slot.Position);
            }
        }

        void TryAuthoritativeEnterVehicle(PlayerContext slot, int vehicleId, int requestedSeat, int tick)
        {
            Vehicle v = vehicleId >= Rules.FirstVehicle ? FindVehicleById(vehicleId) : FindNearestUsableVehicle(slot.Position, 3.2f);
            if (v == null || !v.root || v.integrity <= 0 || Mathf.Abs(v.speed) > 2.5f) return;
            if (Distance(slot.Position, v.root.position) > 4.2f) return;

            int desired = Mathf.Clamp(requestedSeat, 0, 3);
            // Resolve simultaneous driver claim cleanly: if Seat 0 is already occupied, assign first open passenger seat (1..3)!
            int chosen = -1;
            if (v.occupants[desired] == 0) chosen = desired;
            else
            {
                for (int s = 0; s < 4; s++)
                {
                    if (v.occupants[s] == 0) { chosen = s; break; }
                }
            }
            if (chosen < 0) return;

            v.occupants[chosen] = slot.Id;
            slot.VehicleId = v.entityId;
            slot.SeatSlot = chosen;
            slot.LastSeatTick = tick;
            if (chosen == 0) v.open = .85f; else v.guestOpen = .85f;

            if (slot.IsLocal)
            {
                current = v;
                seat = v.root;
                if (body) body.enabled = false;
                Hip();
            }
            EmitP4Cue(Verb.Board, slot.Id, v.entityId, chosen, v.root.position);
        }

        void TryAuthoritativeExitVehicle(PlayerContext slot, int tick)
        {
            var v = FindVehicleById(slot.VehicleId);
            if (v != null && slot.SeatSlot >= 0 && slot.SeatSlot < 4 && v.occupants[slot.SeatSlot] == slot.Id)
            {
                v.occupants[slot.SeatSlot] = 0;
                if (slot.SeatSlot == 0) v.open = .85f; else v.guestOpen = .85f;
                float sideSign = (slot.SeatSlot == 0 || slot.SeatSlot == 2) ? -1.65f : 1.65f;
                slot.Position = Safe(v.root.TransformPoint(sideSign, 0f, slot.SeatSlot < 2 ? .35f : -.65f));
            }
            slot.VehicleId = 0;
            slot.SeatSlot = 0;
            slot.LastSeatTick = tick;
            if (slot.IsLocal)
            {
                ClearDriver(false);
                current = null;
                seat = null;
                if (body) body.enabled = true;
            }
            EmitP4Cue(Verb.Exit, slot.Id, v != null ? v.entityId : 0, 0, slot.Position);
        }

        public void EvictDisconnectedSlot(int actorId)
        {
            if (!slotContexts.TryGetValue(actorId, out var slot)) return;
            if (slot.VehicleId != 0) TryAuthoritativeExitVehicle(slot, p4CurrentTick);
            if (slot.CarryingPayroll) ExecuteAuthoritativeDrop(slot, p4CurrentTick);
            slot.Active = false;
            if (remoteAvatars.TryGetValue(actorId, out var av) && av) av.gameObject.SetActive(false);
        }

        void PublishAuthoritativeStates(int tick)
        {
            int epoch = p4Room.Current.Epoch;
            foreach (var kv in slotContexts)
            {
                var s = kv.Value;
                p4Room.Publish(new State
                {
                    Epoch = epoch, Tick = tick, Id = s.Id, Variant = s.Variant,
                    Kind = Kind.Player, Parent = s.VehicleId, Slot = s.SeatSlot,
                    Position = s.Position, Velocity = s.Velocity,
                    Rotation = Quaternion.Euler(0, s.Yaw, 0),
                    Health = s.Health, Value = s.Pitch, Flags = s.BuildPublicFlags()
                });
            }

            foreach (var v in fleet)
            {
                if (!v.root || v.entityId < Rules.FirstVehicle) continue;
                uint vFlags = v.root.gameObject.activeInHierarchy ? Rules.Active : 0;
                if (v.lights) vFlags |= 1u << 8;
                if (v.wipers) vFlags |= 1u << 9;
                if (v.braking) vFlags |= 1u << 10;
                if (v.sirenOn) vFlags |= 1u << 11;
                p4Room.Publish(new State
                {
                    Epoch = epoch, Tick = tick, Id = v.entityId, Variant = v.classVariant,
                    Kind = Kind.Vehicle, Parent = v.occupants[0], Slot = 0,
                    Position = v.root.position, Velocity = v.root.forward * v.speed,
                    Rotation = v.root.rotation, Health = v.integrity, Value = v.speed, Flags = vFlags
                });
            }

            // Publish active Officers & Civilians within bounded relevance
            foreach (var a in people)
            {
                if (!a.root || a.entityId == 0) continue;
                uint f = a.hp > 0 ? Rules.Active : Rules.Down;
                if (!a.civilian && a.alertState >= AlertState.Identification) f |= Rules.Armed;
                p4Room.Publish(new State
                {
                    Epoch = epoch, Tick = tick, Id = a.entityId, Variant = a.civilian ? (int)a.routine : (int)a.alertState,
                    Kind = a.civilian ? Kind.Civilian : Kind.Officer,
                    Position = a.root.position, Rotation = a.root.rotation,
                    Health = Mathf.Max(0, a.hp), Value = a.suspicion, Flags = f
                });
            }

            // Publish key Action props (4000..4004 — NEVER touching 4100..4199!)
            if (pay)
                p4Room.Publish(new State { Epoch = epoch, Tick = tick, Id = IdPropPayroll, Kind = Kind.Prop, Position = pay.position, Rotation = pay.rotation, Flags = pay.gameObject.activeSelf ? Rules.Active : 0 });
            if (workshopKeyProp)
                p4Room.Publish(new State { Epoch = epoch, Tick = tick, Id = IdPropKey, Kind = Kind.Prop, Position = workshopKeyProp.position, Rotation = workshopKeyProp.rotation, Flags = workshopKeyProp.gameObject.activeSelf ? Rules.Active : 0 });
            if (market.gateLeaf)
                p4Room.Publish(new State { Epoch = epoch, Tick = tick, Id = IdPropGate, Kind = Kind.Prop, Position = market.gateLeaf.position, Rotation = market.gateLeaf.rotation, Value = gateOpenProgress, Flags = Rules.Active | (marketGateOpened ? 16u : 0u) });
        }

        void EmitP4Cue(Verb verb, int actor, int target, int option, Vector3 pos, int recipient = 0)
        {
            if (!p4Attached || p4Room == null || !IsAuthority) return;
            p4Room.Emit(new Harameya.P4.Cue
            {
                Epoch = p4Room.Current.Epoch,
                Tick = p4CurrentTick,
                Actor = actor,
                Target = target,
                Option = option,
                Recipient = recipient,
                Verb = verb,
                Position = pos
            });
        }

        public void Apply(State state)
        {
            if (!p4Attached || p4Room == null) return;
            if (state.Epoch != p4Room.Current.Epoch) return;

            // React to District Event states (5000..5005)
            if (state.Kind == Kind.Event)
            {
                if (state.Id == 5001) p4MicrobusBlockActive = state.Variant == 2;
                else if (state.Id == 5002) p4BlackoutActive = state.Variant == 2;
                else if (state.Id == 5003) p4WeddingActive = state.Variant == 2;
                else if (state.Id == 5004) p4CheckpointActive = state.Variant == 2;
                return;
            }

            if (IsAuthority) return; // Authority never echoes its own Apply!

            if (state.Kind == Kind.Player && Rules.Player(state.Id))
            {
                var slot = GetOrCreateSlot(state.Id, state.Variant, state.Id == p4Room.Current.LocalId);
                slot.Active = (state.Flags & Rules.Active) != 0;
                slot.Down = (state.Flags & Rules.Down) != 0;
                slot.Health = state.Health;
                slot.VehicleId = state.Parent;
                slot.SeatSlot = state.Slot;
                slot.EquipOption = (int)((state.Flags >> 8) & 0xFF);
                slot.TargetPosition = state.Position;
                slot.TargetRotation = state.Rotation;
                slot.TargetPitch = state.Value;
                slot.HasSnapshot = true;
            }
            else if (state.Kind == Kind.Vehicle)
            {
                var v = FindVehicleById(state.Id);
                if (v != null && v.root)
                {
                    v.root.SetPositionAndRotation(Lerp(v.root.position, state.Position, .45f), Quaternion.Slerp(v.root.rotation, state.Rotation, .45f));
                    v.speed = state.Value;
                    v.integrity = state.Health;
                    v.lights = (state.Flags & (1u << 8)) != 0;
                    v.wipers = (state.Flags & (1u << 9)) != 0;
                }
            }
        }

        public void Observe(Harameya.P4.Cue cue)
        {
            if (!p4Attached || p4Room == null) return;
            if (cue.Epoch != p4Room.Current.Epoch) return;
            // Local presentation audio/VFX only — never echo or mutate authoritative state!
            switch (cue.Verb)
            {
                case Verb.Noise:
                    Sound(cue.Option == 1 ? Cue.Pistol : Cue.Radio, cue.Position, .45f);
                    break;
                case Verb.Gate:
                    Sound(Cue.Steel, cue.Position, .42f, "Service gate opened");
                    break;
                case Verb.Pickup:
                    if (cue.Option == 2) Sound(Cue.Horn, cue.Position, .38f, "Pickup arrived at curb");
                    break;
                case Verb.Rescue:
                    Sound(Cue.Door, cue.Position, .45f, "Hesham freed");
                    break;
                case Verb.Alarm:
                    if (cue.Option >= 3) Sound(Cue.Gear, cue.Position, .40f, "Police pursuit active");
                    break;
            }
        }

        void GuestInterpolateSlots()
        {
            foreach (var kv in slotContexts)
            {
                var s = kv.Value;
                if (!s.Active || !s.HasSnapshot) continue;
                s.Position = Lerp(s.Position, s.TargetPosition, .35f);
                s.Yaw = Mathf.LerpAngle(s.Yaw, s.TargetRotation.eulerAngles.y, .35f);
                s.Pitch = Mathf.Lerp(s.Pitch, s.TargetPitch, .35f);
                if (s.IsLocal && player)
                {
                    player.SetPositionAndRotation(s.Position, Quaternion.Euler(0, s.Yaw, 0));
                    vitality = s.Health;
                }
                else
                {
                    UpdateRemoteAvatar(s);
                }
            }
        }

        void UpdateRemoteAvatar(PlayerContext slot)
        {
            if (!remoteAvatars.TryGetValue(slot.Id, out var av) || !av)
            {
                var tpl = FilmLink.Find("CivilianModel");
                av = tpl ? Instantiate(tpl, slot.Position, Quaternion.Euler(0, slot.Yaw, 0), transform) : Node("Peer_" + slot.Id, transform);
                av.name = "PeerSlot_" + slot.Id;
                av.gameObject.SetActive(true);
                remoteAvatars[slot.Id] = av;
            }
            av.gameObject.SetActive(slot.Active);
            av.SetPositionAndRotation(slot.Position, Quaternion.Euler(0, slot.Yaw, 0));
            var anim = av.GetComponentInChildren<Animator>();
            if (anim && anim.runtimeAnimatorController)
            {
                anim.SetFloat("Speed", Flat(slot.Velocity).magnitude);
                anim.SetBool("Down", slot.Down);
            }
        }

        void CaptureAttachedInput()
        {
            if (!p4Attached || p4Room == null || FilmLink.Paused || finished) return;
            int localId = p4Room.Current.LocalId;
            if (!Rules.Player(localId)) return;

            float gain = sensitivity * (binocularsOpen ? .32f : (1 - .46f * aim));
            yaw += Axis("Mouse X") * gain;
            pitch = Mathf.Clamp(pitch - Axis("Mouse Y") * gain, -82f, 82f);

            uint held = 0;
            if (Held(KeyCode.LeftShift)) held |= Rules.Sprint;
            if (Held(KeyCode.LeftControl)) held |= Rules.Crouch;
            if (Held(KeyCode.Mouse1)) held |= Rules.Aim;
            if (Held(KeyCode.Space)) held |= Rules.Brake;
            if (Held(KeyCode.E)) held |= Rules.Use;

            Vector2 axes = new(Axis("Horizontal"), Axis("Vertical"));
            bool drivingLocal = slotContexts.TryGetValue(localId, out var ls) && ls.VehicleId != 0 && ls.SeatSlot == 0;

            p4Room.Submit(new Command
            {
                Epoch = p4Room.Current.Epoch,
                Actor = localId,
                Sequence = ++p4LocalSeq,
                Tick = p4Room.Tick,
                Verb = drivingLocal ? Verb.Drive : Verb.Move,
                Axes = axes,
                Yaw = yaw,
                Pitch = pitch,
                Held = held
            });

            if (Press(KeyCode.Mouse0) && !drivingLocal && !handsetActive)
                SubmitEdge(Verb.Fire, 0, 0);
            if (Press(KeyCode.R) && !drivingLocal)
                SubmitEdge(Verb.Reload, 0, 0);
            if (Press(KeyCode.E))
            {
                if (ls != null && ls.VehicleId != 0) SubmitEdge(Verb.Exit, ls.VehicleId, 0);
                else
                {
                    var nearCar = FindNearestUsableVehicle(player ? player.position : zero, 2.6f);
                    if (nearCar != null) SubmitEdge(Verb.Enter, nearCar.entityId, 0);
                    else SubmitEdge(Verb.Use, 0, 0);
                }
            }
            if (Press(KeyCode.F) && !drivingLocal) SubmitEdge(Verb.Use, 0, 1);
            if (Press(KeyCode.G) && !drivingLocal && carrying) SubmitEdge(Verb.Drop, 0, 0);
        }

        void SubmitEdge(Verb verb, int target, int option)
        {
            if (p4Room == null) return;
            p4Room.Submit(new Command
            {
                Epoch = p4Room.Current.Epoch,
                Actor = p4Room.Current.LocalId,
                Sequence = ++p4LocalSeq,
                Tick = p4Room.Tick,
                Verb = verb,
                Target = target,
                Option = option,
                Yaw = yaw,
                Pitch = pitch
            });
        }

        void MirrorEquipToLocalRig(PlayerContext slot)
        {
            if (slot.EquipOption == 1 || slot.EquipOption == 2) { Stow(); gun = slot.ActiveGun; }
            else if (slot.EquipOption >= 3 && slot.EquipOption <= 6) { equipped = true; tool = slot.EquipOption - 3; }
        }

        public void Detach()
        {
            if (!p4Attached) return;
            p4Attached = false;
            p4Room = null;
            p4CommandQueue.Clear();
            foreach (var kv in remoteAvatars) if (kv.Value) Destroy(kv.Value.gameObject);
            remoteAvatars.Clear();
            slotContexts.Clear();
            Release();
        }
    }
}
