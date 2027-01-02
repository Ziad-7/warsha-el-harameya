using UnityEngine;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        /// <summary>
        /// Phase 4 Period Egyptian Vehicle Interior/Exterior Enhancer & 4-Seat Occupancy Helper:
        /// - Upgrades cloned Taxi (Cairo black/white roof beacon + meter), Getaway Sedan,
        ///   Microbus/Van (side stripe + benches), and Police Car (blue/white stripe + flashing roof bar)
        /// - Adds thick interior A/B pillars, patterned 2006 cloth seat cushions, backlit dash cluster,
        ///   interior rearview mirror frame, steering center horn pad, and spring-damped visual suspension!
        /// - Never mutates District templates; only decorates cloned runtime vehicles once.
        /// </summary>
        void EnhancePeriodVehicle(Vehicle v, bool makePoliceVariant = false)
        {
            if (v == null || !v.root || v.enhanced) return;
            v.enhanced = true;
            v.isPoliceCar = makePoliceVariant;

            Transform decor = Node("P4_VehicleDetail", v.root);
            bool isTaxi = v.root.name.Contains("Taxi");
            bool isBus = v.root.name.Contains("Coach") || v.root.name.Contains("Van");
            bool isPickup = v.root.name.Contains("Pickup");
            v.classVariant = makePoliceVariant ? 4 : isTaxi ? 1 : isPickup ? 2 : isBus ? 3 : 0;

            Color cloth = isTaxi ? new(.34f, .24f, .18f) : makePoliceVariant ? new(.18f, .22f, .28f) : new(.26f, .24f, .21f);
            Color dashCol = new(.10f, .11f, .12f), pillarCol = new(.14f, .15f, .16f),
                  amber = new(.95f, .64f, .16f), policeBlue = new(.12f, .34f, .86f), policeRed = new(.88f, .14f, .12f);

            // The Blender vehicles already have seats, door cards, mirrors, lamps and stripes: only the police livery is added.
            bool modelled = v.root.Find("Real_Body");
            float roofY = modelled ? v.height - .035f : v.height;
            if (!modelled)
            {
            // 1. Interior 2006 patterned cloth seat backs & cushions (4 seats: Driver FL + FR + RL + RR)
            // Aligned behind EyeFL (z = +.32) so the seatback never blocks the driver camera!
            float seatY = isBus ? .56f : .44f;
            Vector3[] seatCoords = { new(-.40f, seatY, .16f), new(.40f, seatY, .16f), new(-.40f, seatY, -.78f), new(.40f, seatY, -.78f) };
            for (int i = 0; i < 4; i++)
            {
                Piece(decor, "SeatCushion_" + i, seatCoords[i], new(.48f, .10f, .44f), cloth, .02f, .12f);
                Piece(decor, "SeatBack_" + i, seatCoords[i] + new Vector3(0, .28f, -.22f), new(.46f, .48f, .09f), cloth, .02f, .12f);
            }

            // 2. Cabin center radio, budget rearview mirror & door armrest cards
            // (Preserves District's native sculpted dashboard, speedometer cluster & windshield A-pillars cleanly!)
            float dashY = isBus ? .90f : .76f;
            float dashZ = isBus ? .96f : .90f;
            Piece(decor, "CabinRadio", new(0, dashY - .02f, dashZ - .13f), new(.19f, .065f, .02f), new(.18f, .19f, .20f), .3f, .4f);
            // Budget rearview mirror tucked high near top windshield header
            Piece(decor, "MirrorHousing", new(0, v.height - .14f, dashZ - .22f), new(.20f, .055f, .028f), dashCol, .2f, .3f);
            Piece(decor, "MirrorGlass", new(0, v.height - .14f, dashZ - .236f), new(.18f, .044f, .006f), new(.56f, .64f, .70f), .85f, .92f);

            // Convincing interior door thickness cards (no duplicate A-pillars crossing District's windshield frame)
            for (int s = -1; s <= 1; s += 2)
                Piece(decor, "DoorCard_" + s, new(s * (v.width * .46f), seatY + .20f, .20f), new(.055f, .38f, 1.00f), dashCol, .06f, .22f);

            // 3. Period Cairo Taxi roof beacon & side trim
            if (isTaxi)
            {
                Piece(decor, "TaxiSignBase", new(0, v.height + .04f, .12f), new(.46f, .06f, .18f), dashCol, .3f, .35f);
                Piece(decor, "TaxiSignGlow", new(0, v.height + .11f, .12f), new(.42f, .10f, .14f), amber, .05f, .55f);
                for (int s = -1; s <= 1; s += 2)
                    Piece(decor, "TaxiChecker_" + s, new(s * (v.width * .505f), .68f, 0), new(.015f, .09f, v.length * .72f), new(.08f, .08f, .08f), .1f, .3f);
            }

            }

            // 4. Period Egyptian Police Car variant (blue/white stripes + functional red/blue roof lightbar!)
            if (makePoliceVariant)
            {
                for (int s = -1; s <= 1; s += 2)
                    Piece(decor, "PoliceStripe_" + s, new(s * (v.width * .506f), .66f, 0), new(.016f, .16f, v.length * .78f), policeBlue, .2f, .45f);
                Piece(decor, "LightbarFrame", new(0, roofY + .05f, .08f), new(1.06f, .07f, .20f), dashCol, .45f, .45f);
                v.sirenL = Piece(decor, "SirenBlue", new(-.30f, roofY + .11f, .08f), new(.36f, .09f, .16f), policeBlue, .1f, .85f).GetComponent<Renderer>();
                v.sirenR = Piece(decor, "SirenRed", new(.30f, roofY + .11f, .08f), new(.36f, .09f, .16f), policeRed, .1f, .85f).GetComponent<Renderer>();
            }

            // 5. Microbus / Van passenger stripe
            if (isBus && !modelled)
            {
                for (int s = -1; s <= 1; s += 2)
                    Piece(decor, "MicrobusStripe_" + s, new(s * (v.width * .506f), 1.05f, 0), new(.016f, .14f, v.length * .82f), new(.14f, .42f, .44f), .15f, .35f);
            }
        }

        Vector3 GetSeatWorldPos(Vehicle v, int seatSlot)
        {
            if (v == null || !v.root) return zero;
            switch (seatSlot)
            {
                case 0: return v.hip ? v.hip.position : v.root.TransformPoint(-.40f, .52f, .32f);
                case 1: return v.guest ? v.guest.position : v.root.TransformPoint(.40f, .52f, .32f);
                case 2: return v.root.TransformPoint(-.40f, .52f, -.66f);
                default: return v.root.TransformPoint(.40f, .52f, -.66f);
            }
        }

        Vehicle FindVehicleById(int id)
        {
            foreach (var v in fleet) if (v.entityId == id) return v;
            return null;
        }

        Vehicle FindNearestUsableVehicle(Vector3 pos, float maxDist)
        {
            Vehicle best = null;
            float bestD = maxDist;
            foreach (var v in fleet)
            {
                if (!v.root || v.integrity <= 0 || Mathf.Abs(v.speed) > 2.2f) continue;
                float d = Distance(pos, v.root.position);
                if (d < bestD) { bestD = d; best = v; }
            }
            return best;
        }

        void ApplyAuthoritativeVehicleDrive(Vehicle v, Vector2 axes, bool brake)
        {
            if (v == null || !v.root) return;
            float speed = Mathf.Abs(v.speed);
            SetBrakes(v, brake || axes.y * v.speed < 0);
            float topFwd = v.weight > 1.6f ? 18.5f : v.weight > 1.3f ? 21f : 24f;
            float accel = axes.y * v.speed < 0 ? v.brakePower : axes.y == 0 ? 2.8f : 7.4f / (1 + speed * .035f);
            v.speed = Mathf.MoveTowards(v.speed, brake ? 0 : axes.y * (axes.y < 0 ? 7f : topFwd), dt * (brake ? v.brakePower * .82f : accel) / Mathf.Sqrt(v.weight));
            v.steer = Mathf.MoveTowards(v.steer, axes.x, dt * (axes.x == 0 ? 4.2f : 2.55f));
            float turn = v.steer * v.speed * dt * v.turnRate / Mathf.Sqrt(v.weight) / (1 + speed * .067f) * (brake ? 1.34f : 1f);
            v.drift = Mathf.Lerp(v.drift, -v.steer * speed * (brake ? .50f : .085f), dt * (brake ? 3.2f : 7.5f));
            Advance(v, turn);
        }
    }
}
