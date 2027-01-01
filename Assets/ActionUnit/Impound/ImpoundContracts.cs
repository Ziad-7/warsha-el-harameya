using System;
using UnityEngine;

namespace Harameya.Gameplay.Impound
{
    public enum ImpoundOutcome
    {
        None = 0,
        RecoverTape = 1,
        ReturnToOwner = 2,
        TakeBoth = 3,
        Aborted = 4
    }

    public enum ImpoundLightingMode
    {
        NeutralDaylight = 0,
        LateAfternoon = 1
    }

    public enum ImpoundCompartment
    {
        Glovebox = 0,
        SunVisor = 1,
        SeatRail = 2,
        Boot = 3,
        CassetteDeck = 4
    }

    [Flags]
    public enum ImpoundEvidenceFlags
    {
        None = 0,
        PartialPlateKnown = 1 << 0,
        ColorLieKnown = 1 << 1,
        IntakeLedgerRead = 1 << 2,
        TowPhotoInspected = 1 << 3,
        MechanicNoteRead = 1 << 4,
        OwnerInterviewed = 1 << 5,
        MechanicHelped = 1 << 6,
        ClerkReleaseStamp = 1 << 7,
        TapeRecovered = 1 << 8,
        PaintOversprayFound = 1 << 9
    }

    [Serializable]
    public struct ImpoundLaunchOptions
    {
        public int Seed;
        public bool TwoPlayerCoop;
        public ImpoundLightingMode Lighting;
        public Camera ExternalCamera;
        public IControls ControlsOverride;
        public Action<ImpoundResult> OnCompleted;
    }

    [Serializable]
    public struct ImpoundResult
    {
        public int Seed;
        public ImpoundOutcome Outcome;
        public ImpoundEvidenceFlags Evidence;
        public bool TapeRecovered;
        public bool CarReturnedToOwner;
        public bool CarTakenByCrew;
        public bool IdentifiedRisk;
        public bool MechanicHelped;
        public int WrongGuesses;
        public float MaxSuspicion;
        public float DurationSeconds;
        public string TargetChalkNumber;
        public string TargetPlate;
        public ImpoundCompartment TargetCompartment;
        public string AftermathArabic;
        public string AftermathEnglish;
        public string Summary;
    }

    [Serializable]
    public sealed class ImpoundCandidateCar
    {
        public int Index;
        public string ChalkNumber;
        public string PlateDigits;
        public string PlateArabic;
        public string VisibleColorName;
        public Color VisibleBodyColor;
        public Color RoofColor;
        public string UndercoatColorName;
        public Color UndercoatColor;
        public string VisualMarkerId;
        public string VisualMarkerLabel;
        public string IntakeTime;
        public string BayLabel;
        public bool IsTarget;
        public bool MatchesPlateSuffix;
        public bool MatchesVisualPhoto;
        public bool HasColorLieUndercoat;
        public bool[] Inspected = new bool[5];
        public bool[] Jammed = new bool[5];
    }

    [Serializable]
    public sealed class ImpoundCase
    {
        public int Seed;
        public int TargetIndex;
        public ImpoundCompartment TargetCompartment;
        public string KnownPlateSuffix;
        public string DriverClaimedColor;
        public string TowPhotoVisualClue;
        public string MechanicClueArabic;
        public string MechanicClueEnglish;
        public string CaseCode;
        public ImpoundCandidateCar[] Candidates = new ImpoundCandidateCar[3];
    }
}
