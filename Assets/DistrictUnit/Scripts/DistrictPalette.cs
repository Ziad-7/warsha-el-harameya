using UnityEngine;

namespace Harameya.District
{
    /// <summary>
    /// Single-source El-Marsa December 2006 art bible palette.
    /// Every procedural material, light, fog, and particle color reads from here.
    /// </summary>
    public static class DistrictPalette
    {
        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            return c;
        }

        // Atmosphere & Sky (Linear-calibrated for readable December 2006 predawn cinema)
        public static readonly Color SkyZenith = Hex("#243447");
        public static readonly Color SkyHorizon = Hex("#546B82");
        public static readonly Color SkyGround = Hex("#202832");
        public static readonly Color DawnBlush = Hex("#C98368");
        public static readonly Color FogPredawn = Hex("#3A4D61");
        public static readonly Color AmbientSky = Hex("#6D86A3");
        public static readonly Color AmbientEquator = Hex("#526273");
        public static readonly Color AmbientGround = Hex("#342E28");

        // Lights
        public static readonly Color KeyMoonDawn = Hex("#B8CEE3");
        public static readonly Color KeySunrise = Hex("#F2C29B");
        public static readonly Color SodiumAmber = Hex("#FFB25C");
        public static readonly Color WarmTungsten = Hex("#FFD18C");
        public static readonly Color FluorescentCool = Hex("#C8DCD8");
        public static readonly Color SignalGreen = Hex("#2FE070");
        public static readonly Color SignalRed = Hex("#E83B2E");
        public static readonly Color HeadlightWarm = Hex("#FFE9C2");
        public static readonly Color BrakeRed = Hex("#D92B24");

        // Architecture & Surfaces
        public static readonly Color WetAsphalt = Hex("#262A30");
        public static readonly Color PlasterOchre = Hex("#9A7D5B");
        public static readonly Color PlasterCream = Hex("#B8AA92");
        public static readonly Color RawRedBrick = Hex("#7C4332");
        public static readonly Color ConcreteIndustrial = Hex("#626568");
        public static readonly Color ShutterTeal = Hex("#2F5359");
        public static readonly Color ShutterRust = Hex("#5F2E2A");
        public static readonly Color MutedOlive = Hex("#4A543E");
        public static readonly Color WeatheredSlate = Hex("#3A444E");
        public static readonly Color DarkIron = Hex("#2A2E33");
        public static readonly Color TimberWarm = Hex("#6E4F34");
        public static readonly Color StoneQuay = Hex("#6B685E");
        public static readonly Color RiverDeep = Hex("#0D171E");
        public static readonly Color RiverShallow = Hex("#182529");
        public static readonly Color CanopyBlue = Hex("#284B63");
        public static readonly Color CanopyBurgundy = Hex("#6B2E29");
        public static readonly Color CanopyOchre = Hex("#8C6936");
        public static readonly Color GlassDark = Hex("#1D2A33");

        // Vehicles (2006 Egypt)
        public static readonly Color TaxiBlack = Hex("#1C1F22");
        public static readonly Color TaxiIvory = Hex("#DCD4C2");
        public static readonly Color PrisonVanNavy = Hex("#2D4866");
        public static readonly Color PrisonVanStripe = Hex("#D0D6DC");
        public static readonly Color SedanSlate = Hex("#4F6A80");
        public static readonly Color SedanMaroon = Hex("#5A2A27");
        public static readonly Color PickupWhite = Hex("#C5BFB3");
        public static readonly Color PickupTrim = Hex("#2B4F70");
        public static readonly Color CoachCream = Hex("#C9BEA6");
        public static readonly Color CoachStripe = Hex("#94322B");
        public static readonly Color TireRubber = Hex("#17191B");
        public static readonly Color InteriorTrim = Hex("#2C2926");
        public static readonly Color ChromeWorn = Hex("#9BA2A8");
        public static readonly Color TrainYellow = Hex("#D8A227");
        public static readonly Color TrainGrey = Hex("#333940");
        public static readonly Color TrainRed = Hex("#9E2A25");

        // Props & Storytelling
        public static readonly Color BarrelBlue = Hex("#294F73");
        public static readonly Color BarrelRust = Hex("#6C3B2B");
        public static readonly Color BarrelOlive = Hex("#4A563C");
        public static readonly Color CrateProduceOrange = Hex("#C46326");
        public static readonly Color CrateProduceGreen = Hex("#4B733C");
        public static readonly Color CrateProduceRed = Hex("#8E312B");
        public static readonly Color LaundryCream = Hex("#BEB8A8");
        public static readonly Color LaundryBlue = Hex("#546F85");
        public static readonly Color LaundryTerracotta = Hex("#9C5B4B");
    }
}
