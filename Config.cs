using StardewModdingAPI;

namespace AI_Dialogue_Mod
{
    public class ModConfig
    {
        public string ActivationKey { get; set; } = "OemTilde";
        public string ServerUrl { get; set; } = "http://localhost:8000";
        public bool EnableDebug { get; set; } = true;
        public int CooldownSeconds { get; set; } = 5;
        public bool IncludeSVE { get; set; } = true;
        public bool IncludeRidgeside { get; set; } = true;
    }
}