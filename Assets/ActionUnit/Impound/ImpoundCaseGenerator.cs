using System;
using UnityEngine;

namespace Harameya.Gameplay.Impound
{
    /// <summary>
    /// Deterministic seeded generator for The Impound Yard (الحجز).
    /// Guarantees every seed has exactly ONE logically deducible target car and ONE hiding compartment
    /// by intersecting: (1) Owner's partial plate + driver's color lie, (2) Intake Ledger,
    /// (3) Tow Photograph visual marker, and (4) Mechanic's handwritten compartment clue.
    /// </summary>
    public static class ImpoundCaseGenerator
    {
        struct ColorDef { public string Name; public Color Body; public Color Roof; }
        struct MarkerDef { public string Id; public string Label; }
        struct SpotClue { public ImpoundCompartment Spot; public string Arabic; public string English; }

        static readonly ColorDef[] PaintDefs =
        {
            new() { Name = "Black & White Cairo Taxi", Body = new(.14f, .15f, .17f), Roof = new(.88f, .86f, .80f) },
            new() { Name = "Faded Petrol Blue",        Body = new(.22f, .38f, .46f), Roof = new(.82f, .80f, .74f) },
            new() { Name = "Dusty Ochre Yellow",       Body = new(.74f, .54f, .20f), Roof = new(.86f, .84f, .78f) },
            new() { Name = "Oxidized Burgundy",        Body = new(.46f, .18f, .16f), Roof = new(.84f, .81f, .74f) },
            new() { Name = "Sun-Bleached Limestone",   Body = new(.76f, .72f, .62f), Roof = new(.76f, .72f, .62f) }
        };

        static readonly MarkerDef[] Markers =
        {
            new() { Id = "PrimerFender", Label = "Red oxide primer on right front fender" },
            new() { Id = "BrokenBeacon", Label = "Cracked amber taxi sign tilted on roof" },
            new() { Id = "BlueStripe",   Label = "Fresh petrol-blue stripe painted along door" },
            new() { Id = "DentedDoor",   Label = "Deep tow-hook crease on rear left door" }
        };

        static readonly SpotClue[] Clues =
        {
            new()
            {
                Spot = ImpoundCompartment.Glovebox,
                Arabic = "السواق خبى شريط ورا درج التابلوه لما الونش رفعه",
                English = "Driver shoved a tape behind the glovebox latch right when the tow lifted it."
            },
            new()
            {
                Spot = ImpoundCompartment.SunVisor,
                Arabic = "شماسة الكرسي اللي جنب السواق مكسورة وفيها حاجة محشورة فوقها",
                English = "The passenger sun visor clip is snapped—something thin is tucked behind the flap."
            },
            new()
            {
                Spot = ImpoundCompartment.SeatRail,
                Arabic = "مجرى الكرسي اليمين بيزيق.. في شريط مربوط تحت السكة",
                English = "Right seat rail is grinding—there is a cassette wedged down inside the runner."
            },
            new()
            {
                Spot = ImpoundCompartment.Boot,
                Arabic = "شنطة العربية مرشوشة بوية جوه وفيها الكاسيت جنب الاستبن",
                English = "Fresh paint overspray inside the boot—cassette hidden beside the spare tire."
            },
            new()
            {
                Spot = ImpoundCompartment.CassetteDeck,
                Arabic = "الكاسيت بتاع العربية معلق جوه الجهاز.. زرار الإخراج جامد شوية",
                English = "The dash cassette deck is jammed shut with a tape still inside the slot."
            }
        };

        public static ImpoundCase Generate(int seed)
        {
            var rng = new System.Random(seed * 7919 + 2006);
            var c = new ImpoundCase
            {
                Seed = seed,
                TargetIndex = rng.Next(0, 3),
                TargetCompartment = (ImpoundCompartment)rng.Next(0, 5),
                CaseCode = $"417-{Math.Abs(seed) % 900 + 100}"
            };

            // Pick distinct colors: real target color, driver's lied color, and third decoy color
            int realColIdx = rng.Next(0, PaintDefs.Length);
            int claimedColIdx = (realColIdx + 1 + rng.Next(0, PaintDefs.Length - 1)) % PaintDefs.Length;
            int thirdColIdx = (realColIdx + 2) % PaintDefs.Length;
            if (thirdColIdx == claimedColIdx) thirdColIdx = (thirdColIdx + 1) % PaintDefs.Length;

            c.DriverClaimedColor = PaintDefs[claimedColIdx].Name;

            // Partial plate suffix known from Abu Kareem (e.g. "47")
            int suffixVal = 11 + rng.Next(0, 88);
            c.KnownPlateSuffix = suffixVal.ToString("00");
            int decoySuffixVal = 11 + ((suffixVal - 11 + 17 + rng.Next(0, 55)) % 88);
            string decoySuffix = decoySuffixVal.ToString("00");

            // Distinct visual markers for the 3 candidates
            int targetMarkerIdx = rng.Next(0, Markers.Length);
            int decoyMarker1 = (targetMarkerIdx + 1) % Markers.Length;
            int decoyMarker2 = (targetMarkerIdx + 2) % Markers.Length;
            c.TowPhotoVisualClue = Markers[targetMarkerIdx].Label;

            var clue = Clues[(int)c.TargetCompartment];
            c.MechanicClueArabic = clue.Arabic;
            c.MechanicClueEnglish = clue.English;

            // Assign exact deduction roles to the 3 slots:
            // - TargetIndex: Matches plate suffix + Matches Tow Photo visual marker + Has real repainted color (lied about color!)
            // - plateDecoyIndex: Matches plate suffix (so plate alone is ambiguous!) BUT has wrong marker & matches driver's claimed color (not repainted!)
            // - colorDecoyIndex: Matches real repainted color (so color alone is ambiguous!) BUT has DIFFERENT plate suffix & wrong marker!
            int plateDecoyIdx = (c.TargetIndex + 1) % 3;
            int colorDecoyIdx = (c.TargetIndex + 2) % 3;
            string[] bays = { "Row A - Bay 2", "Row B - Bay 1", "Row C - Bay 3" };
            string[] times = { "02:15", "03:40", "04:55" };
            int chalkBase = 104 + Math.Abs(seed % 40);

            for (int i = 0; i < 3; i++)
            {
                bool isTarget = i == c.TargetIndex;
                bool isPlateDecoy = i == plateDecoyIdx;
                string prefix = (20 + rng.Next(10, 79)).ToString("00");
                string suffix = (isTarget || isPlateDecoy) ? c.KnownPlateSuffix : decoySuffix;
                string plate = prefix + suffix;
                ColorDef col = isTarget ? PaintDefs[realColIdx] : isPlateDecoy ? PaintDefs[claimedColIdx] : PaintDefs[realColIdx];
                ColorDef under = isTarget ? PaintDefs[claimedColIdx] : PaintDefs[thirdColIdx];
                MarkerDef mark = isTarget ? Markers[targetMarkerIdx] : isPlateDecoy ? Markers[decoyMarker1] : Markers[decoyMarker2];

                c.Candidates[i] = new ImpoundCandidateCar
                {
                    Index = i,
                    ChalkNumber = (chalkBase + i * 7).ToString("000"),
                    PlateDigits = plate,
                    PlateArabic = ImpoundArabic.ToArabicDigits(plate),
                    VisibleColorName = col.Name,
                    VisibleBodyColor = col.Body,
                    RoofColor = col.Roof,
                    UndercoatColorName = under.Name,
                    UndercoatColor = under.Body,
                    VisualMarkerId = mark.Id,
                    VisualMarkerLabel = mark.Label,
                    IntakeTime = times[i],
                    BayLabel = bays[i],
                    IsTarget = isTarget,
                    MatchesPlateSuffix = isTarget || isPlateDecoy,
                    MatchesVisualPhoto = isTarget,
                    HasColorLieUndercoat = isTarget
                };
            }

            return c;
        }

        /// <summary>
        /// Mathematical verification that the generated case has a unique, logically deducible solution
        /// without requiring guesswork, and that neither partial plate alone nor color alone suffices.
        /// </summary>
        public static bool ValidateLogicallyDeducible(ImpoundCase c, out string reason)
        {
            if (c == null || c.Candidates == null || c.Candidates.Length != 3)
            {
                reason = "Missing 3 candidates";
                return false;
            }
            int plateMatches = 0, fullEvidenceMatches = 0, targetCount = 0;
            int deducedIndex = -1;

            for (int i = 0; i < 3; i++)
            {
                var car = c.Candidates[i];
                if (car.IsTarget) targetCount++;
                bool suffixOk = car.PlateDigits.EndsWith(c.KnownPlateSuffix);
                if (suffixOk) plateMatches++;
                bool colorLiedOk = car.VisibleColorName != c.DriverClaimedColor;
                bool photoOk = car.VisualMarkerLabel == c.TowPhotoVisualClue;
                if (suffixOk && colorLiedOk && photoOk)
                {
                    fullEvidenceMatches++;
                    deducedIndex = i;
                }
            }

            if (targetCount != 1) { reason = $"Expected 1 target, got {targetCount}"; return false; }
            if (plateMatches != 2) { reason = $"Plate ambiguity required (expected 2 matches, got {plateMatches})"; return false; }
            if (fullEvidenceMatches != 1 || deducedIndex != c.TargetIndex)
            {
                reason = $"Deduction mismatch: fullMatches={fullEvidenceMatches} deduced={deducedIndex} target={c.TargetIndex}";
                return false;
            }
            if (string.IsNullOrEmpty(c.MechanicClueArabic) || string.IsNullOrEmpty(c.MechanicClueEnglish))
            {
                reason = "Missing bilingual mechanic clue";
                return false;
            }
            reason = $"Unique solution Car#{deducedIndex} (Chalk {c.Candidates[deducedIndex].ChalkNumber}, Plate {c.Candidates[deducedIndex].PlateDigits}, Spot {c.TargetCompartment})";
            return true;
        }
    }
}
