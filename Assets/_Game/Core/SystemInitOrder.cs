namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Start order numbers, following the layers in PROJECT_STRUCTURE.md section 4.
    /// Gaps leave room for new systems without renumbering. Inside a band, add a small offset (e.g. Domains + 10).
    /// (시작 순서 번호 — 아래층 시스템이 먼저 켜지고 나중에 꺼진다)
    /// </summary>
    public static class SystemInitOrder
    {
        public const int Time = 100;              // STEP 037 game time
        public const int Events = 200;            // STEP 028 diagnostics / events
        public const int Input = 300;             // STEP 032 mouse/touch to commands
        public const int Economy = 1000;          // STEP 040-043 wallet, inventory, transfer
        public const int Domains = 2000;          // Mining, Vehicles, Processing, Combat
        public const int DependentDomains = 3000; // Workers, Logistics, Raid
        public const int Construction = 4000;
        public const int Services = 5000;         // Save, statistics, online
        public const int Presentation = 6000;     // UI bindings
    }
}
